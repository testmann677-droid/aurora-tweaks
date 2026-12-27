using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Catalog;
using AuroraTweaks.Core.Models;

namespace AuroraTweaks.Core.Engine;

public sealed record RevertAllResult(int Attempted, int Reverted, int Failed, IReadOnlyList<string> Errors);

/// <summary>Orchestrates discovery, restore points, risky-tweak confirmation, revert, and logging.</summary>
public sealed class TweakEngine
{
    private readonly TweakRuntime _runtime;

    public TweakEngine(TweakRuntime runtime, IEnumerable<IOptimization>? tweaks = null)
    {
        _runtime = runtime;
        Tweaks = (tweaks ?? TweakDiscovery.DiscoverAll()).OrderBy(t => t.Category).ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public TweakRuntime Runtime => _runtime;
    public IReadOnlyList<IOptimization> Tweaks { get; }

    public IReadOnlyList<TweakInfo> GetCatalog() => Tweaks.Select(t => t.GetInfo()).ToList();

    public Task<TweakState> GetStateAsync(IOptimization tweak, CancellationToken ct = default) => tweak.GetStateAsync(ct);

    public async Task<IReadOnlyList<TweakState>> GetAllStatesAsync(CancellationToken ct = default)
    {
        var tasks = Tweaks.Select(t => t.GetStateAsync(ct)).ToList();
        return await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    public async Task<int> GetAppliedCountAsync(CancellationToken ct = default) =>
        (await _runtime.Reverts.GetAllAsync(ct).ConfigureAwait(false)).Count;

    public async Task<RestorePointResult> CreateRestorePointNowAsync(CancellationToken ct = default)
    {
        var result = await _runtime.RestorePoints.CreateRestorePointNowAsync(ct).ConfigureAwait(false);
        await LogAsync("restore-point", "Restore point", "RestorePoint", result.Success, result.Message, ct).ConfigureAwait(false);
        return result;
    }

    public async Task<ApplyResult> ApplyAsync(IOptimization tweak, bool confirmRisky = false, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(tweak);

        if (tweak.Risk == RiskLevel.Risky && !confirmRisky)
            return ApplyResult.Fail("This tweak is marked Risky. Review its warning and confirm explicitly.");

        var restorePoint = await _runtime.RestorePoints.EnsureSessionAsync(ct).ConfigureAwait(false);
        _runtime.FallbackBackupDirectory = restorePoint.UsedFallback ? restorePoint.BackupDirectory : null;
        ApplyResult result;
        try
        {
            result = await tweak.ApplyAsync(ct).ConfigureAwait(false);
        }
        finally
        {
            _runtime.FallbackBackupDirectory = null;
        }

        if (!result.Success)
        {
            await LogAsync(tweak.Key, tweak.Name, "ApplyFailed", false, result.Message, ct).ConfigureAwait(false);
            return result;
        }

        var message = result.Message;
        if (restorePoint.UsedFallback)
            message += " " + RestorePointService.DailyLimitMessage;

        await LogAsync(tweak.Key, tweak.Name, "Applied", true, message, ct).ConfigureAwait(false);
        return result with { Message = message };
    }

    public async Task<ApplyResult> RevertAsync(IOptimization tweak, CancellationToken ct = default)
    {
        var result = await tweak.RevertAsync(ct).ConfigureAwait(false);
        await LogAsync(tweak.Key, tweak.Name, result.Success ? "Reverted" : "RevertFailed", result.Success, result.Message, ct).ConfigureAwait(false);
        return result;
    }

    /// <summary>Revert every applied record, newest first. Continues after a failed item and reports all errors.</summary>
    public async Task<RevertAllResult> RevertAllAsync(CancellationToken ct = default)
    {
        var records = (await _runtime.Reverts.GetAllAsync(ct).ConfigureAwait(false))
            .OrderByDescending(r => r.AppliedAtUtc).ToList();
        var errors = new List<string>();
        var reverted = 0;
        var failed = 0;

        foreach (var record in records)
        {
            var tweak = Tweaks.FirstOrDefault(t => t.Id == record.Id) ?? AppxChecklistRemovalTweak.TryRehydrate(record);
            if (tweak is null)
            {
                failed++;
                errors.Add($"{record.Name}: tweak class not found in this build.");
                continue;
            }

            var result = await RevertAsync(tweak, ct).ConfigureAwait(false);
            if (result.Success) reverted++;
            else
            {
                failed++;
                errors.Add(result.Message);
            }
        }

        return new RevertAllResult(records.Count, reverted, failed, errors);
    }

    public Task<IReadOnlyList<ChangeLogEntry>> GetRecentChangesAsync(int count = 20, CancellationToken ct = default) =>
        _runtime.ChangeLog.GetRecentAsync(count, ct);

    private Task LogAsync(string key, string name, string action, bool success, string message, CancellationToken ct) =>
        _runtime.ChangeLog.AddAsync(new ChangeLogEntry(DateTimeOffset.UtcNow, "", key, name, action, success, message), ct);
}
