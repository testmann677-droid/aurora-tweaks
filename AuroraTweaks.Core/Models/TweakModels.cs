using System.Text.Json.Serialization;
using Microsoft.Win32;

namespace AuroraTweaks.Core.Models;

/// <summary>A registry key target used for fallback backups.</summary>
public sealed record RegistryTarget(RegistryHive Hive, string SubKeyPath)
{
    public string HiveName => RegistryHiveNames.ToName(Hive);
    public override string ToString() => $"{HiveName}\\{SubKeyPath}";
}

public enum RegistryHiveName
{
    HKCU,
    HKLM,
    HKCR,
    HKU,
    HKCC
}

public static class RegistryHiveNames
{
    public static string ToName(RegistryHive hive) => hive switch
    {
        RegistryHive.CurrentUser => "HKCU",
        RegistryHive.LocalMachine => "HKLM",
        RegistryHive.ClassesRoot => "HKCR",
        RegistryHive.Users => "HKU",
        RegistryHive.CurrentConfig => "HKCC",
        _ => throw new ArgumentOutOfRangeException(nameof(hive), hive, "Unsupported registry hive.")
    };

    public static RegistryHive Parse(string name) => name.Trim().ToUpperInvariant() switch
    {
        "HKCU" or "HKEY_CURRENT_USER" => RegistryHive.CurrentUser,
        "HKLM" or "HKEY_LOCAL_MACHINE" => RegistryHive.LocalMachine,
        "HKCR" or "HKEY_CLASSES_ROOT" => RegistryHive.ClassesRoot,
        "HKU" or "HKEY_USERS" => RegistryHive.Users,
        "HKCC" or "HKEY_CURRENT_CONFIG" => RegistryHive.CurrentConfig,
        _ => throw new ArgumentException($"Unknown registry hive '{name}'.", nameof(name))
    };

    public static string ShortName(RegistryHive hive) => ToName(hive);
}

public sealed record RegistryValueSnapshot(bool Exists, object? Value, RegistryValueKind Kind);

/// <summary>Live host details used by optional tweak conditions.</summary>
public sealed record SystemProfile(
    int? WindowsBuild,
    string? GpuVendor,
    int? RamGb,
    bool? IsLaptop,
    bool? IsX3DCpu,
    string? CpuName = null,
    bool? IsAdmin = null)
{
    public static SystemProfile Unknown { get; } = new(null, null, null, null, null, null, null);
}

/// <summary>Optional condition. Null profile fields mean "unknown" and conditions fail open.</summary>
public sealed class TweakCondition
{
    private TweakCondition(string description, Func<SystemProfile, bool> predicate)
    {
        Description = description;
        Predicate = predicate;
    }

    public string Description { get; }
    public Func<SystemProfile, bool> Predicate { get; }

    public static TweakCondition When(string description, Func<SystemProfile, bool> predicate) => new(description, predicate);

    /// <summary>Supported on Windows builds at or above the given build, or when the build is unknown.</summary>
    public static TweakCondition WindowsBuildAtLeast(int build, string? note = null) =>
        new(note ?? $"Requires Windows build {build} or newer.", p => p.WindowsBuild is null || p.WindowsBuild >= build);

    public static TweakCondition NotX3D(string? note = null) =>
        new(note ?? "Skipped on X3D CPUs, where core parking helps the 3D V-Cache CCD.", p => p.IsX3DCpu != true);

    public static TweakCondition GpuVendor(string vendor, string? note = null) =>
        new(note ?? $"Only applies to {vendor} graphics adapters.", p =>
            p.GpuVendor is null || p.GpuVendor.Contains(vendor, StringComparison.OrdinalIgnoreCase));

    public static TweakCondition DesktopOnly(string? note = null) =>
        new(note ?? "Not intended for laptops on battery.", p => p.IsLaptop != true);

    public static TweakCondition LaptopOnly(string? note = null) =>
        new(note ?? "Only applies to laptops.", p => p.IsLaptop != false);

    public static TweakCondition MinRam(int gigabytes, string? note = null) =>
        new(note ?? $"Recommended only with {gigabytes} GB RAM or more.", p => p.RamGb is null || p.RamGb >= gigabytes);
}

public sealed record ConditionEvaluation(bool IsSupported, string? Reason)
{
    public static ConditionEvaluation Supported { get; } = new(true, null);
    public static ConditionEvaluation Unsupported(string reason) => new(false, reason);
}

/// <summary>Current state shown on a tweak card.</summary>
public sealed record TweakState(
    string Id,
    bool IsApplied,
    bool IsSupported = true,
    string? SupportNote = null,
    string StatusText = "")
{
    public static TweakState NotApplied(string id, bool supported = true, string? note = null) =>
        new(id, false, supported, note, supported ? "Not applied" : "Not applicable");
}

public sealed record ApplyResult(bool Success, string Message, bool Skipped = false)
{
    public static ApplyResult Ok(string message) => new(true, message);
    public static ApplyResult Fail(string message) => new(false, message);
    public static ApplyResult Skip(string message) => new(false, message, true);
}

/// <summary>UI-facing, immutable view of a tweak.</summary>
public sealed record TweakInfo(
    string Id,
    string Key,
    string Name,
    string ShortDescription,
    string Details,
    TweakCategory Category,
    string CategoryName,
    RiskLevel Risk,
    string RiskLabel,
    IReadOnlyList<string> Tags,
    bool RequiresReboot,
    string? RiskNote,
    string? ConditionDescription);

public enum RevertStepKind
{
    RegistryValue = 0,
    ServiceStartup = 1,
    ScheduledTask = 2,
    ShellUndo = 3,
    FileRestore = 4,
    AppxReinstall = 5
}

/// <summary>One reversible action. Steps are replayed in reverse order.</summary>
public sealed class RevertStep
{
    public RevertStepKind Kind { get; set; }
    public string Target { get; set; } = "";
    public string? Hive { get; set; }
    public string? Name { get; set; }
    public bool Existed { get; set; }
    public string? Value { get; set; }
    public string? ValueType { get; set; }
    public string? UndoCommand { get; set; }
    public string? BackupPath { get; set; }
    public string? Notes { get; set; }

    public string Describe() => Kind switch
    {
        RevertStepKind.RegistryValue => $"Registry {Hive}\\{Target}\\{Name} → {(Existed ? Value : "(remove)")}",
        RevertStepKind.ServiceStartup => $"Service {Target} → {Value}",
        RevertStepKind.ScheduledTask => $"Task {Target}\\{Name} → {(Value == "True" ? "enabled" : "disabled")}",
        RevertStepKind.ShellUndo => $"Command: {UndoCommand}",
        RevertStepKind.FileRestore => $"Restore file {BackupPath} → {Target}",
        RevertStepKind.AppxReinstall => $"Re-register package {Target}",
        _ => Kind.ToString()
    };
}

/// <summary>Persisted revert record. File name is {Id}.json under Revert.</summary>
public sealed class RevertRecord
{
    public string Id { get; set; } = "";
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public TweakCategory Category { get; set; }
    public RiskLevel Risk { get; set; }
    public DateTimeOffset AppliedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<RevertStep> Steps { get; set; } = [];
    public Dictionary<string, string> Data { get; set; } = [];
    [JsonIgnore] public bool IsEmpty => Steps.Count == 0 && Data.Count == 0;
}

public sealed record BackupInfo(string Path, string Name, DateTimeOffset Timestamp, bool IsDirectory, long SizeBytes);

public sealed record ChangeLogEntry(
    DateTimeOffset TimestampUtc,
    string TweakId,
    string TweakKey,
    string TweakName,
    string Action,
    bool Success,
    string Message);

public sealed record ShellResult(int ExitCode, string StdOut, string StdErr, bool TimedOut = false)
{
    public bool Success => ExitCode == 0 && !TimedOut;
    public string Combined => string.IsNullOrWhiteSpace(StdErr) ? StdOut : string.IsNullOrWhiteSpace(StdOut) ? StdErr : StdOut + Environment.NewLine + StdErr;
}

public sealed record RestorePointResult(bool Success, bool UsedFallback, string Message, string? BackupDirectory = null);

public sealed record AppPaths(string Root)
{
    public string Reverts => Path.Combine(Root, "Revert");
    public string Backups => Path.Combine(Root, "Backups");
    public string Logs => Path.Combine(Root, "Logs");
    public string ChangeLog => Path.Combine(Logs, "changes.jsonl");
    public string SettingsFile => Path.Combine(Root, "settings.json");
    public string OnboardingFile => Path.Combine(Root, "onboarding.json");

    public static AppPaths Default => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AuroraTweaks"));

    public void EnsureCreated()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Reverts);
        Directory.CreateDirectory(Backups);
        Directory.CreateDirectory(Logs);
    }
}
