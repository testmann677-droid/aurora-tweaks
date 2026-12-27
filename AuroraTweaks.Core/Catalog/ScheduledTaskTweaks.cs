using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;

namespace AuroraTweaks.Core.Catalog;

/// <summary>
/// Shared implementation for scheduled-task tweaks. Each concrete subclass disables one real
/// Windows scheduled task. Revert re-enables it if it was enabled before the change.
/// </summary>
public abstract class ScheduledTaskTweakBase : BaseOptimization
{
    /// <summary>Task Scheduler folder, including the leading and trailing backslash.</summary>
    protected abstract string TaskPath { get; }
    protected abstract string TaskName { get; }

    public override TweakCategory Category => TweakCategory.ScheduledTasks;

    public override string Details
    {
        get
        {
            var fullName = TaskPath + TaskName;
            return
                $"Task: {fullName}\n" +
                "Change: disable the scheduled task\n" +
                $"Command: schtasks.exe /Change /TN \"{fullName}\" /DISABLE\n" +
                $"Task Scheduler store: C:\\Windows\\System32\\Tasks{fullName}";
        }
    }

    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        ctx.SetScheduledTaskAsync(TaskPath, TaskName, enabled: false, ct);

    protected override async Task<TweakState> ReadStateAsync(ApplyContext ctx, CancellationToken ct)
    {
        var enabled = await ctx.Tasks.GetEnabledAsync(TaskPath, TaskName, ct).ConfigureAwait(false);
        var recorded = await ctx.Runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false);
        var atTarget = enabled == false;
        var status = enabled is null
            ? "Not applied (task not found)"
            : recorded
                ? atTarget
                    ? "Disabled (applied, verified live)"
                    : "Revert record present; the task is currently enabled"
                : atTarget
                    ? "Disabled (already set; Apply to record it)"
                    : "Enabled";
        // IsApplied tracks Aurora's revert record so the card always offers a working action.
        return new TweakState(Id, recorded, true, null, status);
    }
}

// ---------------------------------------------------------------- telemetry and compatibility data

public sealed class DisableCompatibilityAppraiserTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.appraiser.disabled";
    public override string Name => "Disable Microsoft Compatibility Appraiser";
    public override string ShortDescription => "Stops the scheduled compatibility scan that checks installed programs and sends readiness data to Microsoft.";
    protected override string TaskPath => @"\Microsoft\Windows\Application Experience\";
    protected override string TaskName => "Microsoft Compatibility Appraiser";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Privacy", "Telemetry"];
}

public sealed class DisableProgramDataUpdaterTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.programdataupdater.disabled";
    public override string Name => "Disable Program Data Updater";
    public override string ShortDescription => "Stops the Application Experience task that collects program usage and compatibility data for telemetry.";
    protected override string TaskPath => @"\Microsoft\Windows\Application Experience\";
    protected override string TaskName => "ProgramDataUpdater";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Privacy", "Telemetry"];
}

public sealed class DisableStartupAppTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.startupapptask.disabled";
    public override string Name => "Disable Startup App Impact Tracking";
    public override string ShortDescription => "Stops the scheduled task that measures startup app impact and records it for the Startup Apps recommendations.";
    protected override string TaskPath => @"\Microsoft\Windows\Application Experience\";
    protected override string TaskName => "StartupAppTask";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Performance", "Telemetry"];
}

public sealed class DisableAutochkProxyTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.autochkproxy.disabled";
    public override string Name => "Disable Autochk Program Compatibility Proxy";
    public override string ShortDescription => "Disables the Autochk Proxy task that gathers Program Compatibility Assistant data during sessions.";
    protected override string TaskPath => @"\Microsoft\Windows\Autochk\";
    protected override string TaskName => "Proxy";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Privacy", "Telemetry"];
}

public sealed class DisableCeipConsolidatorTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.ceipconsolidator.disabled";
    public override string Name => "Disable Customer Experience Improvement Consolidator";
    public override string ShortDescription => "Stops the task that consolidates and uploads Customer Experience Improvement Program usage data.";
    protected override string TaskPath => @"\Microsoft\Windows\Customer Experience Improvement Program\";
    protected override string TaskName => "Consolidator";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Privacy", "Telemetry"];
}

public sealed class DisableUsbCeipTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.usbceip.disabled";
    public override string Name => "Disable USB Customer Experience Improvement Task";
    public override string ShortDescription => "Stops the Customer Experience Improvement task that reports USB device usage statistics.";
    protected override string TaskPath => @"\Microsoft\Windows\Customer Experience Improvement Program\";
    protected override string TaskName => "UsbCeip";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Privacy", "Telemetry"];
}

public sealed class DisableFeedbackDmClientTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.dmclient.disabled";
    public override string Name => "Disable Feedback Siuf DmClient";
    public override string ShortDescription => "Stops the Feedback Siuf task that checks for and prepares Windows feedback survey requests.";
    protected override string TaskPath => @"\Microsoft\Windows\Feedback\Siuf\";
    protected override string TaskName => "DmClient";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Privacy", "Telemetry"];
}

public sealed class DisableFeedbackDmClientDownloadTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.dmclientonscenariodownload.disabled";
    public override string Name => "Disable Feedback Siuf DmClientOnScenarioDownload";
    public override string ShortDescription => "Stops the Feedback Siuf task that downloads feedback scenario configuration in the background.";
    protected override string TaskPath => @"\Microsoft\Windows\Feedback\Siuf\";
    protected override string TaskName => "DmClientOnScenarioDownload";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Privacy", "Telemetry"];
}

// ---------------------------------------------------------------- error reporting, diagnostics, maintenance

public sealed class DisableQueueReportingTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.queuereporting.disabled";
    public override string Name => "Disable Windows Error Reporting Queue";
    public override string ShortDescription => "Stops the scheduled task that uploads queued Windows Error Reporting crash and hang reports.";
    protected override string TaskPath => @"\Microsoft\Windows\Windows Error Reporting\";
    protected override string TaskName => "QueueReporting";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Privacy", "ErrorReporting"];
    public override string? RiskNote => "Queued crash and hang reports stay on the PC and are not uploaded, so app vendors may not receive automatic crash details.";
}

public sealed class DisableDiskDiagnosticCollectorTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.diskdiagnosticdatacollector.disabled";
    public override string Name => "Disable Disk Diagnostic Data Collector";
    public override string ShortDescription => "Stops the scheduled Disk Diagnostic task that collects drive reliability and diagnostic data for Microsoft.";
    protected override string TaskPath => @"\Microsoft\Windows\DiskDiagnostic\";
    protected override string TaskName => "Microsoft-Windows-DiskDiagnosticDataCollector";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Privacy", "Storage"];
}

public sealed class DisableWinSatTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.winsat.disabled";
    public override string Name => "Disable Windows Experience Index Assessment (WinSAT)";
    public override string ShortDescription => "Stops the scheduled WinSAT assessment that benchmarks the CPU, memory, graphics, and disk for the Windows Experience Index.";
    protected override string TaskPath => @"\Microsoft\Windows\Maintenance\";
    protected override string TaskName => "WinSAT";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Performance", "Maintenance"];
    public override string? RiskNote => "Scheduled Windows Experience Index benchmarks stop running, so the performance rating and its history no longer update.";
}

public sealed class DisableRegIdleBackupTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.regidlebackup.disabled";
    public override string Name => "Disable Registry Idle Backup";
    public override string ShortDescription => "Disables the idle-time task that saves a backup copy of the registry hives to the RegBack folder.";
    protected override string TaskPath => @"\Microsoft\Windows\Registry\";
    protected override string TaskName => "RegIdleBackup";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Performance", "Maintenance"];
    public override string? RiskNote => "Automatic registry hive backups stop running. System Restore points and Aurora revert files still cover changes made by this app.";
}

public sealed class DisableSilentCleanupTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.silentcleanup.disabled";
    public override string Name => "Disable Automatic Disk Cleanup (SilentCleanup)";
    public override string ShortDescription => "Disables the scheduled SilentCleanup task that removes temporary files and update leftovers when disk space runs low.";
    protected override string TaskPath => @"\Microsoft\Windows\DiskCleanup\";
    protected override string TaskName => "SilentCleanup";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Performance", "Storage"];
    public override string? RiskNote => "Automatic disk cleanup stops, so temporary files, logs, and old update files can build up and reduce free disk space.";
}

public sealed class DisableScheduledDefragTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.scheduleddefrag.disabled";
    public override string Name => "Disable Scheduled Drive Optimization";
    public override string ShortDescription => "Disables the weekly ScheduledDefrag task that runs drive optimization, including scheduled retrim on SSDs.";
    protected override string TaskPath => @"\Microsoft\Windows\Defrag\";
    protected override string TaskName => "ScheduledDefrag";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Performance", "Storage", "Gaming"];
    public override string? RiskNote => "Automatic drive optimization stops. Hard disks are not defragmented and SSDs do not receive scheduled retrim passes unless you run Optimize Drives manually.";
}

// ---------------------------------------------------------------- consumer apps

public sealed class DisableMapsToastTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.mapstoasttask.disabled";
    public override string Name => "Disable Maps Toast Task";
    public override string ShortDescription => "Disables the Maps task that shows promotional and suggestion notifications from the Windows Maps app.";
    protected override string TaskPath => @"\Microsoft\Windows\Maps\";
    protected override string TaskName => "MapsToastTask";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Debloat", "Maps"];
}

public sealed class DisableMapsUpdateTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.mapsupdatetask.disabled";
    public override string Name => "Disable Offline Maps Update Task";
    public override string ShortDescription => "Disables the scheduled task that checks for and downloads updates to offline maps.";
    protected override string TaskPath => @"\Microsoft\Windows\Maps\";
    protected override string TaskName => "MapsUpdateTask";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Debloat", "Maps"];
    public override string? RiskNote => "Offline maps no longer update automatically. Download the regions you need manually before you travel.";
}

public sealed class DisableMediaSharingUpdateLibraryTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.mediasharing.updatelibrary.disabled";
    public override string Name => "Disable Windows Media Sharing Library Update";
    public override string ShortDescription => "Disables the scheduled task that refreshes the Windows Media Player network sharing library.";
    protected override string TaskPath => @"\Microsoft\Windows\Windows Media Sharing\";
    protected override string TaskName => "UpdateLibrary";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Debloat", "Network"];
}

public sealed class DisableXboxGameSaveTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.xblgamesavetask.disabled";
    public override string Name => "Disable Xbox Live Game Save Task";
    public override string ShortDescription => "Disables the scheduled task that syncs Xbox game saves with Xbox cloud storage.";
    protected override string TaskPath => @"\Microsoft\Windows\Xbox\";
    protected override string TaskName => "XblGameSaveTask";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Gaming", "Debloat"];
}

public sealed class DisableXboxGameSaveLogonTaskTweak : ScheduledTaskTweakBase
{
    public override string Key => "task.xblgamesavetasklogon.disabled";
    public override string Name => "Disable Xbox Live Game Save Logon Task";
    public override string ShortDescription => "Disables the sign-in task that starts Xbox game save synchronization when a user logs on.";
    protected override string TaskPath => @"\Microsoft\Windows\Xbox\";
    protected override string TaskName => "XblGameSaveTaskLogon";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["ScheduledTasks", "Gaming", "Debloat"];
}
