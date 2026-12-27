using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;
using AuroraTweaks.Core.Services;

namespace AuroraTweaks.Core.Engine;

/// <summary>Owns the providers and stores used by all tweaks. Set <see cref="Current"/> once at startup.</summary>
public sealed class TweakRuntime
{
    public static TweakRuntime? Current { get; set; }

    public TweakRuntime(
        AppPaths paths,
        RegistryService? registry = null,
        ShellService? shell = null,
        ServiceProcessService? services = null,
        ScheduledTaskService? tasks = null,
        PowerPlanService? power = null,
        AppxService? appx = null,
        NetworkService? network = null,
        IRevertStore? reverts = null,
        BackupService? backups = null,
        SystemProfileService? profiles = null)
    {
        Paths = paths;
        paths.EnsureCreated();
        Shell = shell ?? new ShellService();
        Registry = registry ?? new RegistryService();
        Services = services ?? new ServiceProcessService(Shell);
        Tasks = tasks ?? new ScheduledTaskService(Shell);
        Power = power ?? new PowerPlanService(Shell);
        Appx = appx ?? new AppxService(Shell);
        Network = network ?? new NetworkService(Shell);
        Reverts = reverts ?? new JsonRevertStore(paths.Reverts);
        Backups = backups ?? new BackupService(paths, Shell);
        RestorePoints = new RestorePointService(Shell, Backups);
        RevertExecutor = new RevertExecutor();
        ChangeLog = new ChangeLogService(paths.ChangeLog);
        Profiles = profiles ?? new SystemProfileService(Registry, Shell);
    }

    public AppPaths Paths { get; }
    public RegistryService Registry { get; }
    public ShellService Shell { get; }
    public ServiceProcessService Services { get; }
    public ScheduledTaskService Tasks { get; }
    public PowerPlanService Power { get; }
    public AppxService Appx { get; }
    public NetworkService Network { get; }
    public IRevertStore Reverts { get; }
    public BackupService Backups { get; }
    public RestorePointService RestorePoints { get; }
    public RevertExecutor RevertExecutor { get; }
    public ChangeLogService ChangeLog { get; }
    public SystemProfileService Profiles { get; }

    /// <summary>Non-null after a restore point failure: registry keys are exported here before their first write.</summary>
    public string? FallbackBackupDirectory { get; set; }

    public ApplyContext CreateContext(RevertRecord record, RevertRecorder recorder) => new(this, record, recorder);

    public ApplyContext CreateReadOnlyContext(IOptimization tweak) =>
        new(this, new RevertRecord { Id = tweak.Id, Key = tweak.Key, Name = tweak.Name, Category = tweak.Category, Risk = tweak.Risk }, null);
}
