using System.Globalization;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;
using Microsoft.Win32;

namespace AuroraTweaks.Core.Engine;

/// <summary>Adds revert steps and persists the record before the matching mutation.</summary>
public sealed class RevertRecorder
{
    private readonly RevertRecord _record;
    private readonly Abstractions.IRevertStore _store;

    public RevertRecorder(RevertRecord record, Abstractions.IRevertStore store)
    {
        _record = record;
        _store = store;
    }

    public RevertRecord Record => _record;

    public async Task AddAsync(RevertStep step, CancellationToken ct = default)
    {
        _record.Steps.Add(step);
        await _store.SaveAsync(_record, ct).ConfigureAwait(false);
    }

    public Task PersistAsync(CancellationToken ct = default) => _store.SaveAsync(_record, ct);
}

/// <summary>
/// Per-apply working context. Catalog tweaks use the recording helpers; reads use the raw providers.
/// A read-only context (Recorder == null) is used by GetStateAsync.
/// </summary>
public sealed class ApplyContext
{
    private readonly HashSet<string> _fallbackBackedUpKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _backupWarnings = [];

    internal ApplyContext(TweakRuntime runtime, RevertRecord record, RevertRecorder? recorder)
    {
        Runtime = runtime;
        Record = record;
        Recorder = recorder;
    }

    public TweakRuntime Runtime { get; }
    public RevertRecord Record { get; }
    public RevertRecorder? Recorder { get; }
    public bool IsWritable => Recorder is not null;

    public RegistryService Registry => Runtime.Registry;
    public ServiceProcessService Services => Runtime.Services;
    public ScheduledTaskService Tasks => Runtime.Tasks;
    public ShellService Shell => Runtime.Shell;
    public PowerPlanService Power => Runtime.Power;
    public AppxService Appx => Runtime.Appx;
    public NetworkService Network => Runtime.Network;

    public IReadOnlyDictionary<string, string> Data => Record.Data;
    public IReadOnlyList<string> BackupWarnings => _backupWarnings;

    private RevertRecorder Writable() => Recorder ?? throw new InvalidOperationException("This apply context is read-only.");

    // ---------------------------------------------------------------- registry

    public Task SetRegistryDwordAsync(RegistryHive hive, string subKeyPath, string valueName, int value, CancellationToken ct = default) =>
        SetRegistryValueCoreAsync(hive, subKeyPath, valueName, value, RegistryValueKind.DWord, ct);

    public Task SetRegistryQwordAsync(RegistryHive hive, string subKeyPath, string valueName, long value, CancellationToken ct = default) =>
        SetRegistryValueCoreAsync(hive, subKeyPath, valueName, value, RegistryValueKind.QWord, ct);

    public Task SetRegistryStringAsync(RegistryHive hive, string subKeyPath, string valueName, string value, CancellationToken ct = default) =>
        SetRegistryValueCoreAsync(hive, subKeyPath, valueName, value, RegistryValueKind.String, ct);

    public Task SetRegistryExpandStringAsync(RegistryHive hive, string subKeyPath, string valueName, string value, CancellationToken ct = default) =>
        SetRegistryValueCoreAsync(hive, subKeyPath, valueName, value, RegistryValueKind.ExpandString, ct);

    public Task SetRegistryBinaryAsync(RegistryHive hive, string subKeyPath, string valueName, byte[] value, CancellationToken ct = default) =>
        SetRegistryValueCoreAsync(hive, subKeyPath, valueName, value, RegistryValueKind.Binary, ct);

    private async Task SetRegistryValueCoreAsync(RegistryHive hive, string subKeyPath, string valueName, object value, RegistryValueKind kind, CancellationToken ct)
    {
        var recorder = Writable();
        var path = NormalizeSubKey(subKeyPath);
        var original = Registry.GetValue(hive, path, valueName);
        var step = new RevertStep
        {
            Kind = RevertStepKind.RegistryValue,
            Hive = RegistryHiveNames.ToName(hive),
            Target = path,
            Name = valueName,
            Existed = original.Exists,
            ValueType = (original.Exists ? original.Kind : kind).ToString(),
            Value = original.Exists ? RegistryService.SerializeValue(original.Value, original.Kind) : null,
            Notes = $"New value: {kind}"
        };

        // Persist the old value first, then back up the key if this session is in fallback mode, then write.
        await recorder.AddAsync(step, ct).ConfigureAwait(false);
        await EnsureFallbackBackupAsync(hive, path, valueName, ct).ConfigureAwait(false);
        Registry.SetValue(hive, path, valueName, value, kind);
    }

    public async Task DeleteRegistryValueAsync(RegistryHive hive, string subKeyPath, string valueName, CancellationToken ct = default)
    {
        var recorder = Writable();
        var path = NormalizeSubKey(subKeyPath);
        var original = Registry.GetValue(hive, path, valueName);
        var step = new RevertStep
        {
            Kind = RevertStepKind.RegistryValue,
            Hive = RegistryHiveNames.ToName(hive),
            Target = path,
            Name = valueName,
            Existed = original.Exists,
            ValueType = original.Exists ? original.Kind.ToString() : RegistryValueKind.String.ToString(),
            Value = original.Exists ? RegistryService.SerializeValue(original.Value, original.Kind) : null,
            Notes = "New value: (removed)"
        };
        await recorder.AddAsync(step, ct).ConfigureAwait(false);
        if (original.Exists)
        {
            await EnsureFallbackBackupAsync(hive, path, valueName, ct).ConfigureAwait(false);
            Registry.DeleteValue(hive, path, valueName);
        }
    }

    /// <summary>Export the parent key to the fallback backup folder once per context (only in fallback mode).</summary>
    private async Task EnsureFallbackBackupAsync(RegistryHive hive, string path, string valueName, CancellationToken ct)
    {
        var fallbackDir = Runtime.FallbackBackupDirectory;
        if (string.IsNullOrWhiteSpace(fallbackDir)) return;
        if (!_fallbackBackedUpKeys.Add($"{hive}|{path}")) return;

        var export = await Runtime.Backups.ExportRegistryKeyAsync(hive, path, fallbackDir, Record.Key, ct).ConfigureAwait(false);
        if (!export.Success)
            _backupWarnings.Add($"Registry backup failed for {RegistryHiveNames.ToName(hive)}\\{path}: {export.Error}");
    }

    // ---------------------------------------------------------------- service / task

    public async Task SetServiceStartupAsync(string serviceName, ServiceStartupType startupType, CancellationToken ct = default)
    {
        var recorder = Writable();
        var original = await Services.GetStartupTypeAsync(serviceName, ct).ConfigureAwait(false);
        if (original is null)
            throw new InvalidOperationException($"Service '{serviceName}' was not found on this system.");

        await recorder.AddAsync(new RevertStep
        {
            Kind = RevertStepKind.ServiceStartup,
            Target = serviceName,
            Existed = true,
            Value = original.Value.ToString(),
            Notes = $"New startup type: {startupType}"
        }, ct).ConfigureAwait(false);

        var ok = await Services.SetStartupTypeAsync(serviceName, startupType, ct).ConfigureAwait(false);
        if (!ok) throw new InvalidOperationException($"Could not set service '{serviceName}' to {startupType}.");
    }

    public async Task SetScheduledTaskAsync(string taskPath, string taskName, bool enabled, CancellationToken ct = default)
    {
        var recorder = Writable();
        var original = await Tasks.GetEnabledAsync(taskPath, taskName, ct).ConfigureAwait(false);
        if (original is null)
            throw new InvalidOperationException($"Scheduled task '{taskPath}{taskName}' was not found on this system.");

        await recorder.AddAsync(new RevertStep
        {
            Kind = RevertStepKind.ScheduledTask,
            Target = taskPath,
            Name = taskName,
            Existed = true,
            Value = original.Value.ToString(),
            Notes = $"New state: {(enabled ? "enabled" : "disabled")}"
        }, ct).ConfigureAwait(false);

        var ok = await Tasks.SetEnabledAsync(taskPath, taskName, enabled, ct).ConfigureAwait(false);
        if (!ok) throw new InvalidOperationException($"Could not {(enabled ? "enable" : "disable")} scheduled task '{taskPath}{taskName}'.");
    }

    // ---------------------------------------------------------------- shell / custom

    /// <summary>Queue an undo command for a custom change. Call this before (or immediately after) the change.</summary>
    public async Task AddUndoCommandAsync(string undoCommand, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(undoCommand))
            throw new ArgumentException("Undo command must not be empty.", nameof(undoCommand));
        await Writable().AddAsync(new RevertStep { Kind = RevertStepKind.ShellUndo, Target = "shell", UndoCommand = undoCommand }, ct).ConfigureAwait(false);
    }

    /// <summary>Persist an undo command, then run a shell command for a custom tweak. Throws on a non-zero exit code.</summary>
    public async Task<ShellResult> RunShellWithUndoAsync(string command, string undoCommand, int timeoutSeconds = 120, CancellationToken ct = default)
    {
        await AddUndoCommandAsync(undoCommand, ct).ConfigureAwait(false);
        var result = await Shell.RunAsync(command, timeoutSeconds, ct).ConfigureAwait(false);
        if (!result.Success)
            throw new InvalidOperationException($"Command failed (exit {result.ExitCode}): {FirstLine(result.Combined)}");
        return result;
    }

    /// <summary>Persist custom revert data (for example a previous power plan GUID).</summary>
    public async Task SetDataAsync(string key, string? value, CancellationToken ct = default)
    {
        var recorder = Writable();
        if (string.IsNullOrEmpty(value)) Record.Data.Remove(key);
        else Record.Data[key] = value;
        await recorder.PersistAsync(ct).ConfigureAwait(false);
    }

    // ---------------------------------------------------------------- helpers

    private static string NormalizeSubKey(string subKeyPath)
    {
        var path = subKeyPath.Trim().Replace('/', '\\').TrimStart('\\');
        foreach (var prefix in new[] { "HKEY_CURRENT_USER\\", "HKEY_LOCAL_MACHINE\\", "HKEY_CLASSES_ROOT\\", "HKEY_USERS\\", "HKEY_CURRENT_CONFIG\\", "HKCU\\", "HKLM\\", "HKCR\\", "HKU\\", "HKCC\\" })
        {
            if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                path = path[prefix.Length..];
                break;
            }
        }
        return path.TrimEnd('\\');
    }

    private static string FirstLine(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "(no output)";
        var line = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? text;
        return line.Length > 240 ? line[..240] + "…" : line.Trim();
    }
}
