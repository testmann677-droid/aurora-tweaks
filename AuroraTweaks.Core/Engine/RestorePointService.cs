using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;

namespace AuroraTweaks.Core.Engine;

/// <summary>
/// Creates at most one System Restore checkpoint per app session. Windows allows one checkpoint
/// per day; when the command fails, the session switches to registry fallback backups.
/// </summary>
public class RestorePointService
{
    public const string Description = "Aurora Tweaks";
    public const string DailyLimitMessage = "Daily restore point limit reached — registry backup created instead.";

    private readonly ShellService _shell;
    private readonly BackupService _backups;
    private readonly object _sync = new();
    private RestorePointResult? _sessionOutcome;

    public RestorePointService(ShellService? shell, BackupService backups)
    {
        _shell = shell ?? new ShellService();
        _backups = backups;
    }

    /// <summary>The outcome of the first apply in this session, or null if no apply has happened.</summary>
    public RestorePointResult? SessionOutcome
    {
        get { lock (_sync) return _sessionOutcome; }
    }

    /// <summary>Run once before the first apply in a session.</summary>
    public virtual async Task<RestorePointResult> EnsureSessionAsync(CancellationToken ct = default)
    {
        lock (_sync)
        {
            if (_sessionOutcome is not null) return _sessionOutcome;
        }

        var result = await CreateRestorePointNowAsync(ct).ConfigureAwait(false);
        lock (_sync)
        {
            _sessionOutcome ??= result;
            return _sessionOutcome;
        }
    }

    /// <summary>Attempt a restore point now. Fall back to a registry backup folder on failure.</summary>
    public virtual async Task<RestorePointResult> CreateRestorePointNowAsync(CancellationToken ct = default)
    {
        // Enable System Restore on the system drive only when it is already configured; do not change storage policy silently.
        var command = $"Checkpoint-Computer -Description '{Description}' -RestorePointType 'MODIFY_SETTINGS'";
        var result = OperatingSystem.IsWindows()
            ? await _shell.RunAsync(command, 180, ct).ConfigureAwait(false)
            : new ShellResult(-1, "", "System Restore requires Windows.");

        if (result.Success)
        {
            var ok = new RestorePointResult(true, false, "Restore point created: " + Description);
            lock (_sync) _sessionOutcome = ok;
            return ok;
        }

        var dir = _backups.CreateBatchDirectory();
        var fallback = new RestorePointResult(false, true, DailyLimitMessage, dir);
        lock (_sync) _sessionOutcome ??= fallback;
        return fallback;
    }

    /// <summary>Clear the once-per-session state. Intended for tests and a new app session.</summary>
    public void ResetSession()
    {
        lock (_sync) _sessionOutcome = null;
    }
}
