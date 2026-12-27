using System.Security.Cryptography;
using System.Text;
using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Models;

namespace AuroraTweaks.Core.Engine;

/// <summary>
/// Base class for every tweak. Subclasses describe metadata and queue reversible changes in
/// <see cref="ApplyCoreAsync"/>. BaseOptimization handles revert JSON, atomicity, and state.
/// </summary>
public abstract class BaseOptimization : IOptimization
{
    private static readonly Guid IdNamespace = new("6d2f6a7e-3c1a-5b8e-9f4d-2a7c0e1b9d33");
    private readonly Lazy<string> _id;

    protected BaseOptimization()
    {
        _id = new Lazy<string>(() => CreateDeterministicId(Key));
    }

    public string Id => _id.Value;

    public abstract string Key { get; }
    public abstract string Name { get; }
    public abstract string ShortDescription { get; }
    public abstract string Details { get; }
    public abstract TweakCategory Category { get; }
    public abstract RiskLevel Risk { get; }

    public virtual IReadOnlyList<string> Tags => [];
    public virtual bool RequiresReboot => false;
    public virtual string? RiskNote => null;
    public virtual TweakCondition? Condition => null;
    public string? ConditionDescription => Condition?.Description;

    public TweakInfo GetInfo() => new(
        Id, Key, Name, ShortDescription, Details, Category, Category.DisplayName(), Risk, Risk.DisplayName(),
        Tags, RequiresReboot, RiskNote, ConditionDescription);

    // ---------------------------------------------------------------- overrides

    /// <summary>Queue or make the tweak's changes through a writable ApplyContext.</summary>
    protected abstract Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct);

    /// <summary>Undo custom changes that are not represented by recorded revert steps. Runs after steps.</summary>
    protected virtual Task RevertCoreAsync(ApplyContext ctx, RevertRecord record, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Read live state. The default reports whether a revert record exists.</summary>
    protected virtual async Task<TweakState> ReadStateAsync(ApplyContext ctx, CancellationToken ct)
    {
        var applied = await ctx.Runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false);
        return new TweakState(Id, applied, true, null, applied ? "Applied" : "Not applied");
    }

    // ---------------------------------------------------------------- IOptimization

    public virtual async Task<TweakState> GetStateAsync(CancellationToken ct = default)
    {
        var runtime = RequireRuntime();
        var condition = await runtime.Profiles.EvaluateAsync(Condition, ct).ConfigureAwait(false);
        if (!condition.IsSupported)
            return new TweakState(Id, false, false, condition.Reason, "Not applicable");

        try
        {
            var context = runtime.CreateReadOnlyContext(this);
            var state = await ReadStateAsync(context, ct).ConfigureAwait(false);
            return state with { IsSupported = true, SupportNote = condition.Reason };
        }
        catch (Exception ex)
        {
            // A failing live-state probe must not hide the card. Fall back to the revert record.
            var applied = await runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false);
            return new TweakState(Id, applied, true, null, applied ? "Applied" : "Not applied (" + FirstLine(ex.Message) + ")");
        }
    }

    public async Task<ApplyResult> ApplyAsync(CancellationToken ct = default)
    {
        var runtime = RequireRuntime();
        var condition = await runtime.Profiles.EvaluateAsync(Condition, ct).ConfigureAwait(false);
        if (!condition.IsSupported)
            return ApplyResult.Skip($"Not applicable: {condition.Reason}");

        if (await runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false))
            return ApplyResult.Fail($"{Name} is already applied. Revert it first.");

        var record = new RevertRecord
        {
            Id = Id,
            Key = Key,
            Name = Name,
            Category = Category,
            Risk = Risk,
            AppliedAtUtc = DateTimeOffset.UtcNow
        };
        var recorder = new RevertRecorder(record, runtime.Reverts);

        // The provisional record exists before the first mutation. Each helper adds its previous value first.
        await runtime.Reverts.SaveAsync(record, ct).ConfigureAwait(false);
        var context = runtime.CreateContext(record, recorder);

        try
        {
            await ApplyCoreAsync(context, ct).ConfigureAwait(false);
            if (record.IsEmpty)
                throw new InvalidOperationException("The tweak recorded no reversible change.");

            await recorder.PersistAsync(ct).ConfigureAwait(false);
            return ApplyResult.Ok($"{Name} applied.");
        }
        catch (OperationCanceledException)
        {
            await RollbackAsync(runtime, context, record).ConfigureAwait(false);
            return ApplyResult.Fail($"{Name} was cancelled before it finished.");
        }
        catch (Exception ex)
        {
            var rollbackErrors = await RollbackAsync(runtime, context, record).ConfigureAwait(false);
            var message = $"{Name} failed: {FirstLine(ex.Message)}";
            if (rollbackErrors.Count > 0) message += $" Rollback issues: {string.Join("; ", rollbackErrors)}";
            return ApplyResult.Fail(message);
        }
    }

    public async Task<ApplyResult> RevertAsync(CancellationToken ct = default)
    {
        var runtime = RequireRuntime();
        var record = await runtime.Reverts.GetAsync(Id, ct).ConfigureAwait(false);
        if (record is null) return ApplyResult.Fail($"{Name} has no revert record.");

        var context = runtime.CreateContext(record, new RevertRecorder(record, runtime.Reverts));
        var errors = new List<string>();

        var stepResult = await runtime.RevertExecutor.ExecuteStepsAsync(context, record, ct).ConfigureAwait(false);
        errors.AddRange(stepResult.Errors);

        try
        {
            await RevertCoreAsync(context, record, ct).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            errors.Add("Custom revert: " + FirstLine(ex.Message));
        }

        if (errors.Count > 0)
            return ApplyResult.Fail($"{Name} revert incomplete: {string.Join("; ", errors)}");

        await runtime.Reverts.DeleteAsync(Id, ct).ConfigureAwait(false);
        return ApplyResult.Ok($"{Name} reverted.");
    }

    private async Task<List<string>> RollbackAsync(TweakRuntime runtime, ApplyContext context, RevertRecord record)
    {
        var errors = new List<string>();
        try
        {
            var stepResult = await runtime.RevertExecutor.ExecuteStepsAsync(context, record, CancellationToken.None).ConfigureAwait(false);
            errors.AddRange(stepResult.Errors);

            // Custom data means a custom change may have happened before the failure. ReRun the
            // same custom revert that a normal Revert uses, after the generic steps.
            if (record.Data.Count > 0)
            {
                try
                {
                    await RevertCoreAsync(context, record, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    errors.Add("Custom rollback: " + FirstLine(ex.Message));
                }
            }
        }
        catch (Exception ex)
        {
            errors.Add(FirstLine(ex.Message));
        }
        await runtime.Reverts.DeleteAsync(record.Id, CancellationToken.None).ConfigureAwait(false);
        return errors;
    }

    private static TweakRuntime RequireRuntime() =>
        TweakRuntime.Current ?? throw new InvalidOperationException("Tweak runtime is not initialized.");

    private static string FirstLine(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "unknown error";
        var line = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? text;
        return line.Length > 240 ? line[..240] + "…" : line.Trim();
    }

    /// <summary>RFC 4122 name-based GUID (v5) so the same Key always maps to the same revert file.</summary>
    public static string CreateDeterministicId(string key)
    {
        var namespaceBytes = IdNamespace.ToByteArray();
        var nameBytes = Encoding.UTF8.GetBytes("auroratweaks:" + key.Trim().ToLowerInvariant());
        var input = new byte[namespaceBytes.Length + nameBytes.Length];
        Buffer.BlockCopy(namespaceBytes, 0, input, 0, namespaceBytes.Length);
        Buffer.BlockCopy(nameBytes, 0, input, namespaceBytes.Length, nameBytes.Length);
        var hash = SHA1.HashData(input);
        var guidBytes = new byte[16];
        Array.Copy(hash, guidBytes, 16);
        guidBytes[6] = (byte)((guidBytes[6] & 0x0F) | 0x50);
        guidBytes[8] = (byte)((guidBytes[8] & 0x3F) | 0x80);
        return new Guid(guidBytes).ToString("D");
    }
}
