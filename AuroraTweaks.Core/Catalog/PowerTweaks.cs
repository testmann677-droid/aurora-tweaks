using System.Globalization;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;
using Microsoft.Win32;

namespace AuroraTweaks.Core.Catalog;

/// <summary>Well-known power setting GUIDs that are not in the shared PowerSettingGuids table.</summary>
public static class AuroraPowerGuids
{
    public static readonly Guid DisplaySubgroup = new("7516b95f-f776-4464-8c53-06167f40cc99");
    public static readonly Guid VideoIdleTimeout = new("3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e");
    public static readonly Guid StandbyIdleTimeout = new("29f6c1db-86da-48c5-9fdb-f2b67b1f44da");
    public static readonly Guid EnergySaverSubgroup = new("de830923-a562-41af-a086-e3a2c6bad2da");
    public static readonly Guid EnergySaverPolicy = new("e69653ca-cf7f-4f05-aa73-cb833fa90ad4");
    public static readonly Guid SystemCoolingPolicy = new("94d3a615-a899-4ac5-ae2b-e4d8f634367f");
    public static readonly Guid WirelessSubgroup = new("19cbb8fa-5279-450e-9fac-8a3d5fedd0c1");
    public static readonly Guid WirelessPowerSavingMode = new("12bbebe6-58d6-4636-95bb-3217ef867c1a");
    public static readonly Guid ProcessorBoostMode = new("be337238-0d82-4146-a960-4f3749d470c7");
    public static readonly Guid PowerButtonsSubgroup = new("4f971e89-eebd-4455-a8de-9e59040e7347");
    public static readonly Guid LidCloseAction = new("5ca83367-6e45-459f-a27b-476b1d01c936");
    public static readonly Guid AllowHybridSleep = new("94ac6d29-73ce-41a6-809f-6363ba21b47e");
}

/// <summary>
/// Installs, tunes, and activates the Aurora PowerPlan. The previous plan and the new GUID are saved
/// in the revert JSON before activation. Revert restores the previous plan and removes the new plan.
/// </summary>
public sealed class AuroraPowerPlanTweak : BaseOptimization
{
    public const string PlanName = "Aurora PowerPlan";
    public const string PlanDescription = "Tune. Debloat. Dominate.";

    public override string Key => "power.aurora-powerplan";
    public override string Name => "Install and activate Aurora PowerPlan";
    public override string ShortDescription =>
        "Creates a high-performance power plan named Aurora PowerPlan, tunes it for low latency, and makes it active.";
    public override string Details =>
        "powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61 (Ultimate Performance, or the active plan when unavailable)\n" +
        "powercfg -changename <newGUID> \"Aurora PowerPlan\" \"" + PlanDescription + "\"\n" +
        "Processor minimum state: 100% AC / 5% DC\n" +
        "Core parking minimum: 0% AC / 0% DC (all cores unparked on AC)\n" +
        "USB selective suspend: 0 AC / 0 DC (disabled)\n" +
        "Hard disk sleep: 0 AC / 20 DC\n" +
        "PCIe ASPM: 0 AC / 0 DC (off)\n" +
        "Wake timers: 0 AC / 0 DC (disabled)\n" +
        "powercfg -setactive <newGUID>\n" +
        "Revert: powercfg -setactive <previousGUID>; powercfg -delete <newGUID>";
    public override TweakCategory Category => TweakCategory.Power;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Power", "Gaming", "FPS", "PowerPlan"];
    public override string? RiskNote => null;

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var plans = await ctx.Power.ListAsync(ct).ConfigureAwait(false);
        var active = await ctx.Power.GetActiveAsync(ct).ConfigureAwait(false)
                     ?? plans.FirstOrDefault(p => p.IsActive)
                     ?? throw new InvalidOperationException("No active power plan was found.");

        // Save the previous active plan before any change.
        await ctx.SetDataAsync("previousPlan", active.Id.ToString("D"), ct).ConfigureAwait(false);

        var existing = plans.FirstOrDefault(p => string.Equals(p.Name, PlanName, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            // The plan already exists: reactivate it instead of making a duplicate. Revert restores the previous plan and keeps this plan.
            await ctx.SetDataAsync("auroraPlan", existing.Id.ToString("D"), ct).ConfigureAwait(false);
            await ctx.SetDataAsync("created", "false", ct).ConfigureAwait(false);
            await ctx.AddUndoCommandAsync($"powercfg.exe -setactive {active.Id:D}", ct).ConfigureAwait(false);
            if (existing.Id != active.Id && !await ctx.Power.SetActiveAsync(existing.Id, ct).ConfigureAwait(false))
                throw new InvalidOperationException("Could not activate the existing Aurora PowerPlan.");
            return;
        }

        var source = plans.Any(p => p.Id == PowerSettingGuids.UltimatePerformance)
            ? PowerSettingGuids.UltimatePerformance
            : active.Id;

        var newId = await ctx.Power.DuplicateAsync(source, ct).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("powercfg could not duplicate a power scheme.");

        // Persist the new GUID before renaming, tuning, or activating so a revert always knows what to remove.
        await ctx.SetDataAsync("auroraPlan", newId.ToString("D"), ct).ConfigureAwait(false);
        await ctx.SetDataAsync("created", "true", ct).ConfigureAwait(false);

        try
        {
            if (!await ctx.Power.RenameAsync(newId, PlanName, PlanDescription, ct).ConfigureAwait(false))
                throw new InvalidOperationException("powercfg could not rename the new scheme to Aurora PowerPlan.");

            await TuneAsync(ctx, newId, PowerSettingGuids.ProcessorSubgroup, PowerSettingGuids.ProcessorMinState, 100, 5, "Processor minimum state", ct).ConfigureAwait(false);
            await TuneAsync(ctx, newId, PowerSettingGuids.ProcessorSubgroup, PowerSettingGuids.CoreParkingMin, 0, 0, "Core parking minimum", ct).ConfigureAwait(false);
            await TuneAsync(ctx, newId, PowerSettingGuids.UsbSubgroup, PowerSettingGuids.UsbSelectiveSuspend, 0, 0, "USB selective suspend", ct).ConfigureAwait(false);
            await TuneAsync(ctx, newId, PowerSettingGuids.DiskSubgroup, PowerSettingGuids.DiskSleep, 0, 20, "Hard disk sleep", ct).ConfigureAwait(false);
            await TuneAsync(ctx, newId, PowerSettingGuids.PcieSubgroup, PowerSettingGuids.PcieAspm, 0, 0, "PCIe ASPM", ct).ConfigureAwait(false);
            await TuneAsync(ctx, newId, PowerSettingGuids.SleepSubgroup, PowerSettingGuids.WakeTimers, 0, 0, "Wake timers", ct).ConfigureAwait(false);

            // Generic undo step: switch back to the previous plan, then delete the Aurora plan.
            await ctx.AddUndoCommandAsync($"powercfg.exe -setactive {active.Id:D}; powercfg.exe -delete {newId:D}", ct).ConfigureAwait(false);

            if (!await ctx.Power.SetActiveAsync(newId, ct).ConfigureAwait(false))
                throw new InvalidOperationException("powercfg could not activate Aurora PowerPlan.");
        }
        catch
        {
            // Do not leave an orphaned or active half-configured Aurora plan behind if apply fails.
            await CleanupFailedApplyAsync(ctx, active.Id, newId).ConfigureAwait(false);
            throw;
        }
    }

    protected override async Task RevertCoreAsync(ApplyContext ctx, RevertRecord record, CancellationToken ct)
    {
        if (!record.Data.TryGetValue("previousPlan", out var previousText) || !Guid.TryParse(previousText, out var previousId))
            return;

        Guid? auroraId = record.Data.TryGetValue("auroraPlan", out var auroraText) && Guid.TryParse(auroraText, out var parsedAurora)
            ? parsedAurora
            : null;
        var created = record.Data.TryGetValue("created", out var createdText) &&
                      string.Equals(createdText, "true", StringComparison.OrdinalIgnoreCase);

        var active = await ctx.Power.GetActiveAsync(ct).ConfigureAwait(false);
        if (active?.Id != previousId && !await ctx.Power.SetActiveAsync(previousId, ct).ConfigureAwait(false))
            throw new InvalidOperationException("Could not restore the previous power plan.");

        if (!created || auroraId is null) return;

        var plans = await ctx.Power.ListAsync(ct).ConfigureAwait(false);
        if (plans.All(p => p.Id != auroraId.Value)) return;

        var nowActive = await ctx.Power.GetActiveAsync(ct).ConfigureAwait(false);
        if (nowActive?.Id == auroraId.Value && nowActive.Id != previousId &&
            !await ctx.Power.SetActiveAsync(previousId, ct).ConfigureAwait(false))
            throw new InvalidOperationException("Could not switch away from Aurora PowerPlan before deleting it.");

        if (!await ctx.Power.DeleteAsync(auroraId.Value, ct).ConfigureAwait(false))
        {
            var after = await ctx.Power.ListAsync(ct).ConfigureAwait(false);
            if (after.Any(p => p.Id == auroraId.Value))
                throw new InvalidOperationException("Could not delete Aurora PowerPlan.");
        }
    }

    private static async Task TuneAsync(ApplyContext ctx, Guid scheme, Guid subgroup, Guid setting, int ac, int dc, string label, CancellationToken ct)
    {
        if (!await ctx.Power.SetAcDcValueAsync(scheme, subgroup, setting, ac, dc, ct).ConfigureAwait(false))
            throw new InvalidOperationException($"powercfg could not set {label} to AC {ac} / DC {dc}.");
    }

    private static async Task CleanupFailedApplyAsync(ApplyContext ctx, Guid previousId, Guid newId)
    {
        try
        {
            var nowActive = await ctx.Power.GetActiveAsync(CancellationToken.None).ConfigureAwait(false);
            if (nowActive?.Id == newId)
                await ctx.Power.SetActiveAsync(previousId, CancellationToken.None).ConfigureAwait(false);
            await ctx.Power.DeleteAsync(newId, CancellationToken.None).ConfigureAwait(false);
        }
        catch
        {
            // Best-effort cleanup. The revert JSON still holds enough data for a later revert.
        }
    }
}

/// <summary>
/// Base for tweaks that change one setting on the active power plan. Previous AC/DC values and the
/// plan GUID are saved in revert JSON before the change. Revert restores them directly and also
/// through a powercfg undo step.
/// </summary>
public abstract class ActivePlanSettingTweak : BaseOptimization
{
    private readonly string _key;
    private readonly string _name;
    private readonly string _description;
    private readonly string _settingLabel;
    private readonly Guid _subgroup;
    private readonly Guid _setting;
    private readonly int _acValue;
    private readonly int _dcValue;
    private readonly int _fallbackAc;
    private readonly int _fallbackDc;
    private readonly RiskLevel _risk;
    private readonly string? _riskNote;
    private readonly string[] _tags;
    private readonly bool _hasCondition;
    private readonly bool _desktopOnly;
    private readonly bool _laptopOnly;
    private readonly bool _notX3D;
    private readonly bool _requiresReboot;

    protected ActivePlanSettingTweak(
        string key,
        string name,
        string description,
        string settingLabel,
        Guid subgroup,
        Guid setting,
        int acValue,
        int dcValue,
        RiskLevel risk,
        string[] tags,
        string? riskNote = null,
        int fallbackAc = 0,
        int fallbackDc = 0,
        bool desktopOnly = false,
        bool laptopOnly = false,
        bool notX3D = false,
        bool requiresReboot = false)
    {
        _key = key;
        _name = name;
        _description = description;
        _settingLabel = settingLabel;
        _subgroup = subgroup;
        _setting = setting;
        _acValue = acValue;
        _dcValue = dcValue;
        _fallbackAc = fallbackAc;
        _fallbackDc = fallbackDc;
        _risk = risk;
        _riskNote = riskNote;
        _tags = tags;
        _desktopOnly = desktopOnly;
        _laptopOnly = laptopOnly;
        _notX3D = notX3D;
        _requiresReboot = requiresReboot;
        _hasCondition = desktopOnly || laptopOnly || notX3D;
    }

    public override string Key => _key;
    public override string Name => _name;
    public override string ShortDescription => _description;
    public override string Details =>
        $"{_settingLabel} on the active power plan\n" +
        $"powercfg /setacvalueindex SCHEME {_subgroup:D} {_setting:D} {_acValue}\n" +
        $"powercfg /setdcvalueindex SCHEME {_subgroup:D} {_setting:D} {_dcValue}";
    public override TweakCategory Category => TweakCategory.Power;
    public override RiskLevel Risk => _risk;
    public override IReadOnlyList<string> Tags => _tags;
    public override string? RiskNote => _riskNote;
    public override bool RequiresReboot => _requiresReboot;
    public override TweakCondition? Condition =>
        !_hasCondition ? null
        : _desktopOnly ? TweakCondition.DesktopOnly("Only applies to desktop PCs; laptops keep their battery sleep settings.")
        : _laptopOnly ? TweakCondition.LaptopOnly("Only applies to laptops.")
        : TweakCondition.NotX3D("Skipped on X3D CPUs, where core parking helps the 3D V-Cache CCD.");

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var active = await ctx.Power.GetActiveAsync(ct).ConfigureAwait(false)
                     ?? throw new InvalidOperationException("No active power plan was found.");
        var oldAc = await ctx.Power.QueryValueAsync(active.Id, _subgroup, _setting, dc: false, ct).ConfigureAwait(false) ?? _fallbackAc;
        var oldDc = await ctx.Power.QueryValueAsync(active.Id, _subgroup, _setting, dc: true, ct).ConfigureAwait(false) ?? _fallbackDc;

        // Persist the plan and previous values before changing anything.
        await ctx.SetDataAsync("planId", active.Id.ToString("D"), ct).ConfigureAwait(false);
        await ctx.SetDataAsync("oldAc", oldAc.ToString(CultureInfo.InvariantCulture), ct).ConfigureAwait(false);
        await ctx.SetDataAsync("oldDc", oldDc.ToString(CultureInfo.InvariantCulture), ct).ConfigureAwait(false);

        await ctx.AddUndoCommandAsync(
            $"powercfg.exe -setacvalueindex {active.Id:D} {_subgroup:D} {_setting:D} {oldAc}; " +
            $"powercfg.exe -setdcvalueindex {active.Id:D} {_subgroup:D} {_setting:D} {oldDc}", ct).ConfigureAwait(false);

        if (!await ctx.Power.SetAcDcValueAsync(active.Id, _subgroup, _setting, _acValue, _dcValue, ct).ConfigureAwait(false))
            throw new InvalidOperationException($"powercfg could not change {_settingLabel}.");
    }

    protected override async Task RevertCoreAsync(ApplyContext ctx, RevertRecord record, CancellationToken ct)
    {
        if (!record.Data.TryGetValue("planId", out var planText) || !Guid.TryParse(planText, out var planId)) return;
        if (!record.Data.TryGetValue("oldAc", out var acText) || !int.TryParse(acText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var oldAc)) return;
        if (!record.Data.TryGetValue("oldDc", out var dcText) || !int.TryParse(dcText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var oldDc)) return;

        if (!await ctx.Power.SetAcDcValueAsync(planId, _subgroup, _setting, oldAc, oldDc, ct).ConfigureAwait(false))
            throw new InvalidOperationException($"Could not restore {_settingLabel} to AC {oldAc} / DC {oldDc}.");
    }
}

public sealed class DisableHibernationTweak : BaseOptimization
{
    public override string Key => "power.disable-hibernation";
    public override string Name => "Disable hibernation";
    public override string ShortDescription => "Turns off hibernation and deletes hiberfil.sys, freeing disk space equal to a large part of your RAM.";
    public override string Details => "powercfg.exe /hibernate off\nRevert: powercfg.exe /hibernate on";
    public override TweakCategory Category => TweakCategory.Power;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Power", "Disk", "Laptop"];
    public override string? RiskNote => "Hibernation and Fast Startup stop working. The hiberfil.sys file is removed.";

    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        ctx.RunShellWithUndoAsync("powercfg.exe /hibernate off; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }", "powercfg.exe /hibernate on", 60, ct);
}

public sealed class DisableFastStartupTweak : BaseOptimization
{
    public override string Key => "power.disable-fast-startup";
    public override string Name => "Disable fast startup";
    public override string ShortDescription => "Makes Shut down perform a full cold boot so drivers and the kernel start from a clean state.";
    public override string Details => "HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Power\\HiberbootEnabled = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.Power;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Power", "Boot"];
    public override string? RiskNote => "Shutdown and startup take slightly longer because Windows no longer saves the kernel session to disk.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0, ct).ConfigureAwait(false);
    }

    protected override async Task<TweakState> ReadStateAsync(ApplyContext ctx, CancellationToken ct)
    {
        var value = ctx.Registry.GetDword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled");
        var applied = value == 0 && await ctx.Runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false);
        var status = applied ? "Disabled" : value is null ? "Enabled (Windows default)" : "Enabled";
        return new TweakState(Id, applied, true, null, status);
    }
}

public sealed class DisableUsbSelectiveSuspendTweak : ActivePlanSettingTweak
{
    public DisableUsbSelectiveSuspendTweak() : base(
        "power.disable-usb-selective-suspend", "Disable USB selective suspend",
        "Keeps USB ports powered so mice, keyboards, controllers, and audio devices do not stall or wake slowly.",
        "USB selective suspend", PowerSettingGuids.UsbSubgroup, PowerSettingGuids.UsbSelectiveSuspend, 0, 0,
        RiskLevel.Safe, ["Power", "Gaming", "Latency", "USB"], fallbackAc: 1, fallbackDc: 1, requiresReboot: false) { }
}

public sealed class ProcessorMinState100Tweak : ActivePlanSettingTweak
{
    public ProcessorMinState100Tweak() : base(
        "power.processor-min-state-100-ac", "Keep processor at 100% minimum state on AC",
        "Holds the CPU at its full clock while plugged in so games do not start on a low-frequency state.",
        "Processor minimum state", PowerSettingGuids.ProcessorSubgroup, PowerSettingGuids.ProcessorMinState, 100, 5,
        RiskLevel.Moderate, ["Power", "Gaming", "FPS"],
        riskNote: "The CPU stays at high clock on AC, raising idle temperature and power draw.",
        fallbackAc: 5, fallbackDc: 5) { }
}

public sealed class DisableHardDiskSleepTweak : ActivePlanSettingTweak
{
    public DisableHardDiskSleepTweak() : base(
        "power.disable-hard-disk-sleep", "Disable hard disk sleep on AC",
        "Stops Windows from spinning down or parking drives while the PC is plugged in, avoiding wake delays.",
        "Hard disk sleep", PowerSettingGuids.DiskSubgroup, PowerSettingGuids.DiskSleep, 0, 20,
        RiskLevel.Safe, ["Power", "Disk"], fallbackAc: 20, fallbackDc: 10) { }
}

public sealed class DisablePcieAspmTweak : ActivePlanSettingTweak
{
    public DisablePcieAspmTweak() : base(
        "power.disable-pcie-aspm", "Disable PCIe link state power management",
        "Keeps PCIe links in their active power state to avoid latency spikes on graphics cards, SSDs, and network cards.",
        "PCI Express link state power management (ASPM)", PowerSettingGuids.PcieSubgroup, PowerSettingGuids.PcieAspm, 0, 0,
        RiskLevel.Moderate, ["Power", "Gaming", "Latency", "Laptop"],
        riskNote: "PCIe devices stay in their active state, which raises idle power use and can shorten laptop battery life.",
        fallbackAc: 1, fallbackDc: 1) { }
}

public sealed class DisableWakeTimersTweak : ActivePlanSettingTweak
{
    public DisableWakeTimersTweak() : base(
        "power.disable-wake-timers", "Disable wake timers",
        "Stops scheduled tasks and apps from waking the PC from sleep.",
        "Wake timers", PowerSettingGuids.SleepSubgroup, PowerSettingGuids.WakeTimers, 0, 0,
        RiskLevel.Safe, ["Power", "Sleep"], fallbackAc: 1, fallbackDc: 1) { }
}

public sealed class DisableSleepOnAcTweak : ActivePlanSettingTweak
{
    public DisableSleepOnAcTweak() : base(
        "power.disable-sleep-ac", "Disable automatic sleep on AC",
        "Keeps a plugged-in desktop awake so downloads, game servers, and long benchmarks are not interrupted.",
        "Sleep after (standby idle timeout)", PowerSettingGuids.SleepSubgroup, AuroraPowerGuids.StandbyIdleTimeout, 0, 15,
        RiskLevel.Moderate, ["Power", "Desktop"],
        riskNote: "The PC no longer sleeps automatically while plugged in, so it uses more electricity.",
        fallbackAc: 30, fallbackDc: 15, desktopOnly: true) { }
}

public sealed class ReduceDisplayTimeoutTweak : ActivePlanSettingTweak
{
    public ReduceDisplayTimeoutTweak() : base(
        "power.reduce-display-timeout", "Turn off the display after 10 minutes on AC",
        "Saves power by turning off the screen after 10 minutes of inactivity while plugged in, and 5 minutes on battery.",
        "Turn off display after", AuroraPowerGuids.DisplaySubgroup, AuroraPowerGuids.VideoIdleTimeout, 10, 5,
        RiskLevel.Safe, ["Power", "Display"], fallbackAc: 10, fallbackDc: 5) { }
}

public sealed class DisableEnergySaverTweak : ActivePlanSettingTweak
{
    public DisableEnergySaverTweak() : base(
        "power.disable-energy-saver", "Disable Energy Saver policy",
        "Stops Energy Saver from limiting background activity and brightness when the battery is low.",
        "Energy Saver policy", AuroraPowerGuids.EnergySaverSubgroup, AuroraPowerGuids.EnergySaverPolicy, 0, 0,
        RiskLevel.Safe, ["Power", "Gaming", "FPS"], fallbackAc: 0, fallbackDc: 0) { }
}

public sealed class ActiveCoolingPolicyTweak : ActivePlanSettingTweak
{
    public ActiveCoolingPolicyTweak() : base(
        "power.active-cooling-policy", "Use active cooling for the processor",
        "Tells Windows to raise fan speed before slowing the CPU when the system gets hot.",
        "System cooling policy", PowerSettingGuids.ProcessorSubgroup, AuroraPowerGuids.SystemCoolingPolicy, 1, 1,
        RiskLevel.Moderate, ["Power", "Gaming", "Thermal"],
        riskNote: "Fans run more often and are louder; dust builds up faster.",
        fallbackAc: 1, fallbackDc: 0) { }
}

public sealed class WirelessAdapterMaxPerformanceTweak : ActivePlanSettingTweak
{
    public WirelessAdapterMaxPerformanceTweak() : base(
        "power.wireless-adapter-max-performance", "Set wireless adapter power saving to maximum performance",
        "Stops Wi-Fi adapters from reducing power in ways that add latency spikes and packet loss.",
        "Wireless Adapter Settings - Power Saving Mode", AuroraPowerGuids.WirelessSubgroup, AuroraPowerGuids.WirelessPowerSavingMode, 0, 0,
        RiskLevel.Moderate, ["Power", "Gaming", "Network", "Latency", "Laptop"],
        riskNote: "Wi-Fi adapters stay at maximum performance, which uses more battery on laptops.",
        fallbackAc: 3, fallbackDc: 3) { }
}

public sealed class AggressiveProcessorBoostTweak : ActivePlanSettingTweak
{
    public AggressiveProcessorBoostTweak() : base(
        "power.aggressive-processor-boost", "Set processor performance boost mode to Aggressive on AC",
        "Lets the CPU boost to its highest allowed clocks aggressively while plugged in, and disables boost on battery.",
        "Processor performance boost mode", PowerSettingGuids.ProcessorSubgroup, AuroraPowerGuids.ProcessorBoostMode, 2, 0,
        RiskLevel.Moderate, ["Power", "Gaming", "FPS"],
        riskNote: "Aggressive boosting increases heat and power draw on AC.",
        fallbackAc: 1, fallbackDc: 0) { }
}

public sealed class LidCloseDoNothingTweak : ActivePlanSettingTweak
{
    public LidCloseDoNothingTweak() : base(
        "power.lid-close-awake-ac", "Keep laptop awake when the lid closes on AC",
        "Lets a plugged-in laptop keep running with the lid closed, useful when it drives an external monitor.",
        "Lid close action", AuroraPowerGuids.PowerButtonsSubgroup, AuroraPowerGuids.LidCloseAction, 0, 1,
        RiskLevel.Moderate, ["Power", "Laptop"],
        riskNote: "Closing the lid no longer puts the laptop to sleep on AC. On battery it still sleeps, which prevents overheating inside a bag.",
        fallbackAc: 1, fallbackDc: 1, laptopOnly: true) { }
}

public sealed class DisableHybridSleepTweak : ActivePlanSettingTweak
{
    public DisableHybridSleepTweak() : base(
        "power.disable-hybrid-sleep", "Disable hybrid sleep",
        "Stops Windows from writing a hibernation file every time the PC sleeps, reducing disk writes and wake time.",
        "Allow hybrid sleep", PowerSettingGuids.SleepSubgroup, AuroraPowerGuids.AllowHybridSleep, 0, 0,
        RiskLevel.Safe, ["Power", "Sleep"], fallbackAc: 1, fallbackDc: 1) { }
}
