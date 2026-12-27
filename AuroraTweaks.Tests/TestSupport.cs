using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;
using AuroraTweaks.Core.Services;
using Microsoft.Win32;

namespace AuroraTweaks.Tests;

/// <summary>Thread-safe in-memory registry used by all non-destructive tests.</summary>
public sealed class InMemoryRegistryBackend : IRegistryBackend
{
    private readonly object _sync = new();
    private readonly Dictionary<string, RegistryValueSnapshot> _values = new(StringComparer.OrdinalIgnoreCase);

    private static string Id(RegistryHive hive, string path, string name) =>
        $"{RegistryHiveNames.ToName(hive)}|{Normalize(path)}|{name}";

    private static string Normalize(string path) => path.Trim().Replace('/', '\\').Trim('\\');

    public RegistryValueSnapshot GetValue(RegistryHive hive, string subKeyPath, string valueName)
    {
        lock (_sync)
            return _values.TryGetValue(Id(hive, subKeyPath, valueName), out var snapshot)
                ? snapshot
                : new RegistryValueSnapshot(false, null, RegistryValueKind.Unknown);
    }

    public void SetValue(RegistryHive hive, string subKeyPath, string valueName, object value, RegistryValueKind kind)
    {
        lock (_sync)
            _values[Id(hive, subKeyPath, valueName)] = new RegistryValueSnapshot(true, value, kind);
    }

    public void DeleteValue(RegistryHive hive, string subKeyPath, string valueName)
    {
        lock (_sync) _values.Remove(Id(hive, subKeyPath, valueName));
    }

    public bool KeyExists(RegistryHive hive, string subKeyPath)
    {
        lock (_sync)
        {
            var prefix = $"{RegistryHiveNames.ToName(hive)}|{Normalize(subKeyPath)}|";
            return _values.Keys.Any(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }
    }

    public int Count { get { lock (_sync) return _values.Count; } }
}

/// <summary>Shell fake. Commands containing "Checkpoint-Computer" succeed when CheckpointSucceeds is true.</summary>
public class FakeShellService : ShellService
{
    public bool CheckpointSucceeds { get; set; } = true;
    public List<string> Commands { get; } = [];
    public Func<string, ShellResult>? Handler { get; set; }

    public override Task<ShellResult> RunAsync(string command, int timeoutSeconds = 120, CancellationToken ct = default)
    {
        Commands.Add(command);
        if (Handler is not null) return Task.FromResult(Handler(command));
        if (command.Contains("Checkpoint-Computer", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(CheckpointSucceeds
                ? new ShellResult(0, "", "")
                : new ShellResult(1, "", "A restore point could not be created: the frequency limit was reached."));
        }
        return Task.FromResult(new ShellResult(0, "", ""));
    }
}

public class FakeServiceProcessService : ServiceProcessService
{
    public Dictionary<string, ServiceStartupType> Startups { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DiagTrack"] = ServiceStartupType.Automatic,
        ["dmwappushservice"] = ServiceStartupType.Automatic,
        ["SysMain"] = ServiceStartupType.Automatic,
        ["WSearch"] = ServiceStartupType.Automatic,
        ["MapsBroker"] = ServiceStartupType.AutomaticDelayed,
        ["RetailDemo"] = ServiceStartupType.Manual,
        ["Fax"] = ServiceStartupType.Manual,
        ["PhoneSvc"] = ServiceStartupType.Manual,
        ["WerSvc"] = ServiceStartupType.Manual,
        ["Spooler"] = ServiceStartupType.Automatic,
        ["XblAuthManager"] = ServiceStartupType.Manual,
        ["XblGameSave"] = ServiceStartupType.Manual,
        ["XboxGipSvc"] = ServiceStartupType.Manual,
        ["XboxNetApiSvc"] = ServiceStartupType.Manual,
        ["XboxLiveAuthManager"] = ServiceStartupType.Manual
    };

    public override Task<ServiceStartupType?> GetStartupTypeAsync(string serviceName, CancellationToken ct = default) =>
        Task.FromResult(Startups.TryGetValue(serviceName, out var type) ? type : (ServiceStartupType?)null);

    public override Task<bool> SetStartupTypeAsync(string serviceName, ServiceStartupType startupType, CancellationToken ct = default)
    {
        if (!Startups.ContainsKey(serviceName)) return Task.FromResult(false);
        Startups[serviceName] = startupType;
        return Task.FromResult(true);
    }
}

public class FakeScheduledTaskService : ScheduledTaskService
{
    public Dictionary<string, bool> Tasks { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        [@"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser"] = true,
        [@"\Microsoft\Windows\Application Experience\ProgramDataUpdater"] = true,
        [@"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator"] = true,
        [@"\Microsoft\Windows\Feedback\Siuf\DmClient"] = true,
        [@"\Microsoft\Windows\Windows Error Reporting\QueueReporting"] = true
    };

    public override Task<bool?> GetEnabledAsync(string taskPath, string taskName, CancellationToken ct = default) =>
        Task.FromResult(Tasks.TryGetValue(ScheduledTaskService.Combine(taskPath, taskName), out var enabled) ? enabled : (bool?)null);

    public override Task<bool> SetEnabledAsync(string taskPath, string taskName, bool enabled, CancellationToken ct = default)
    {
        var key = ScheduledTaskService.Combine(taskPath, taskName);
        if (!Tasks.ContainsKey(key)) return Task.FromResult(false);
        Tasks[key] = enabled;
        return Task.FromResult(true);
    }
}

public class FakePowerPlanService : PowerPlanService
{
    public Dictionary<Guid, string> Plans { get; } = new()
    {
        [PowerSettingGuids.Balanced] = "Balanced",
        [PowerSettingGuids.HighPerformance] = "High performance",
        [PowerSettingGuids.UltimatePerformance] = "Ultimate Performance"
    };
    public Guid ActiveId { get; set; } = PowerSettingGuids.Balanced;
    public Dictionary<(Guid Scheme, Guid Subgroup, Guid Setting), (int Ac, int Dc)> Values { get; } = [];
    public int DuplicateCount { get; private set; }

    public override Task<IReadOnlyList<PowerPlanInfo>> ListAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<PowerPlanInfo>>(Plans.Select(p => new PowerPlanInfo(p.Key, p.Value, p.Key == ActiveId)).ToList());

    public override Task<PowerPlanInfo?> GetActiveAsync(CancellationToken ct = default) =>
        Task.FromResult(Plans.TryGetValue(ActiveId, out var name) ? new PowerPlanInfo(ActiveId, name, true) : null);

    public override Task<Guid?> DuplicateAsync(Guid sourceScheme, CancellationToken ct = default)
    {
        if (!Plans.ContainsKey(sourceScheme)) return Task.FromResult<Guid?>(null);
        var id = Guid.NewGuid();
        Plans[id] = Plans[sourceScheme] + " (copy)";
        DuplicateCount++;
        return Task.FromResult<Guid?>(id);
    }

    public override Task<bool> RenameAsync(Guid scheme, string name, string? description = null, CancellationToken ct = default)
    {
        if (!Plans.ContainsKey(scheme)) return Task.FromResult(false);
        Plans[scheme] = name;
        return Task.FromResult(true);
    }

    public override Task<bool> SetActiveAsync(Guid scheme, CancellationToken ct = default)
    {
        if (!Plans.ContainsKey(scheme)) return Task.FromResult(false);
        ActiveId = scheme;
        return Task.FromResult(true);
    }

    public override Task<bool> DeleteAsync(Guid scheme, CancellationToken ct = default)
    {
        if (scheme == ActiveId) return Task.FromResult(false);
        return Task.FromResult(Plans.Remove(scheme));
    }

    public override Task<bool> SetAcDcValueAsync(Guid scheme, Guid subgroup, Guid setting, int acValue, int dcValue, CancellationToken ct = default)
    {
        if (!Plans.ContainsKey(scheme)) return Task.FromResult(false);
        Values[(scheme, subgroup, setting)] = (acValue, dcValue);
        return Task.FromResult(true);
    }

    public override Task<int?> QueryValueAsync(Guid scheme, Guid subgroup, Guid setting, bool dc = false, CancellationToken ct = default)
    {
        if (!Values.TryGetValue((scheme, subgroup, setting), out var pair)) return Task.FromResult<int?>(null);
        return Task.FromResult<int?>(dc ? pair.Dc : pair.Ac);
    }
}

public class FakeAppxService : AppxService
{
    public List<string> RemovedInstalled { get; } = [];
    public List<string> RemovedProvisioned { get; } = [];
    public List<string> RestoreCalls { get; } = [];
    public string ManifestsJson { get; set; } = "{\"Microsoft.XboxApp\":\"C:\\\\WindowsApps\\\\Microsoft.XboxApp\"}";
    public override Task<bool> RemoveInstalledAsync(IEnumerable<string> packageNames, CancellationToken ct = default)
    {
        RemovedInstalled.AddRange(packageNames);
        return Task.FromResult(true);
    }

    public override Task<bool> RemoveProvisionedAsync(IEnumerable<string> packageNames, CancellationToken ct = default)
    {
        RemovedProvisioned.AddRange(packageNames);
        return Task.FromResult(true);
    }

    public override Task<string> CaptureManifestsAsync(IEnumerable<string> packageNames, CancellationToken ct = default) =>
        Task.FromResult(ManifestsJson);

    public override Task<bool> RestoreFromManifestsAsync(string manifestsJson, CancellationToken ct = default)
    {
        RestoreCalls.Add(manifestsJson);
        return Task.FromResult(AppxService.ParseStringMap(manifestsJson).Count > 0);
    }
}

public class FakeNetworkService : NetworkService
{
    public List<NetworkAdapterInfo> Adapters { get; } = [];
    public string? Gateway { get; set; }

    public override Task<IReadOnlyList<NetworkAdapterInfo>> GetAdaptersAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<NetworkAdapterInfo>>(Adapters);

    public override Task<string?> GetDefaultGatewayAsync(CancellationToken ct = default) => Task.FromResult(Gateway);
}

/// <summary>Isolated runtime with temp folders and fakes. Always dispose after a test.</summary>
public sealed class TestHost : IDisposable
{
    public string Root { get; }
    public AppPaths Paths { get; }
    public InMemoryRegistryBackend RegistryBackend { get; } = new();
    public FakeShellService Shell { get; }
    public FakeServiceProcessService Services { get; } = new();
    public FakeScheduledTaskService Tasks { get; } = new();
    public FakePowerPlanService Power { get; } = new();
    public FakeAppxService Appx { get; } = new();
    public FakeNetworkService Network { get; } = new();
    public TweakRuntime Runtime { get; }
    public TweakEngine Engine { get; }

    public TestHost(bool checkpointSucceeds = true, IEnumerable<IOptimization>? tweaks = null, bool discover = true)
    {
        Root = Path.Combine(Path.GetTempPath(), "AuroraTweaksTests", Guid.NewGuid().ToString("N"));
        Paths = new AppPaths(Root);
        Shell = new FakeShellService { CheckpointSucceeds = checkpointSucceeds };
        var registry = new RegistryService(RegistryBackend);
        Runtime = new TweakRuntime(
            Paths,
            registry,
            Shell,
            Services,
            Tasks,
            Power,
            Appx,
            Network,
            new JsonRevertStore(Paths.Reverts),
            new BackupService(Paths, Shell),
            new SystemProfileService(registry, Shell));
        TweakRuntime.Current = Runtime;
        Engine = discover || tweaks is not null
            ? new TweakEngine(Runtime, tweaks)
            : new TweakEngine(Runtime, []);
    }

    public void Dispose()
    {
        if (ReferenceEquals(TweakRuntime.Current, Runtime)) TweakRuntime.Current = null;
        try { if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true); } catch { /* best effort cleanup */ }
    }
}
