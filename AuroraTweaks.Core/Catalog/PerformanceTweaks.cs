using System.Globalization;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;
using Microsoft.Win32;

namespace AuroraTweaks.Core.Catalog;

/// <summary>
/// Base for Performance tweaks made only of registry values. Apply writes each value through the
/// recording helpers; live state checks whether every value currently matches.
/// </summary>
public abstract class RegistryPerformanceTweakBase : BaseOptimization
{
    public override TweakCategory Category => TweakCategory.Performance;

    protected enum RegistryValueKindAurora
    {
        Dword,
        Qword,
        String
    }

    protected sealed record RegistrySetting(
        RegistryHive Hive,
        string SubKeyPath,
        string ValueName,
        RegistryValueKindAurora Kind,
        int DwordValue = 0,
        long QwordValue = 0,
        string? TextValue = null);

    protected static RegistrySetting Dword(RegistryHive hive, string subKeyPath, string valueName, int value) =>
        new(hive, subKeyPath, valueName, RegistryValueKindAurora.Dword, DwordValue: value);

    protected static RegistrySetting Qword(RegistryHive hive, string subKeyPath, string valueName, long value) =>
        new(hive, subKeyPath, valueName, RegistryValueKindAurora.Qword, QwordValue: value);

    protected static RegistrySetting Str(RegistryHive hive, string subKeyPath, string valueName, string value) =>
        new(hive, subKeyPath, valueName, RegistryValueKindAurora.String, TextValue: value);

    protected abstract IReadOnlyList<RegistrySetting> Settings { get; }

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        foreach (var setting in Settings)
        {
            switch (setting.Kind)
            {
                case RegistryValueKindAurora.Dword:
                    await ctx.SetRegistryDwordAsync(setting.Hive, setting.SubKeyPath, setting.ValueName, setting.DwordValue, ct).ConfigureAwait(false);
                    break;
                case RegistryValueKindAurora.Qword:
                    await ctx.SetRegistryQwordAsync(setting.Hive, setting.SubKeyPath, setting.ValueName, setting.QwordValue, ct).ConfigureAwait(false);
                    break;
                case RegistryValueKindAurora.String:
                    await ctx.SetRegistryStringAsync(setting.Hive, setting.SubKeyPath, setting.ValueName, setting.TextValue ?? string.Empty, ct).ConfigureAwait(false);
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported registry value kind {setting.Kind}.");
            }
        }
    }

    protected override async Task<TweakState> ReadStateAsync(ApplyContext ctx, CancellationToken ct)
    {
        var matches = Settings.All(setting => Matches(ctx.Registry, setting));
        var hasRecord = await ctx.Runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false);
        var applied = matches && hasRecord;
        var status = applied
            ? "Applied"
            : matches
                ? "Values present (no revert record)"
                : "Not applied";
        return new TweakState(Id, applied, true, null, status);
    }

    private static bool Matches(RegistryService registry, RegistrySetting setting)
    {
        var snapshot = registry.GetValue(setting.Hive, setting.SubKeyPath, setting.ValueName);
        if (!snapshot.Exists) return false;
        return setting.Kind switch
        {
            RegistryValueKindAurora.Dword => RegistryService.TryGetInt(snapshot) == setting.DwordValue,
            RegistryValueKindAurora.Qword => RegistryService.TryGetLong(snapshot) == setting.QwordValue,
            RegistryValueKindAurora.String => string.Equals(
                Convert.ToString(snapshot.Value, CultureInfo.InvariantCulture),
                setting.TextValue ?? string.Empty,
                StringComparison.Ordinal),
            _ => false
        };
    }
}

// ---------------------------------------------------------------------------------------------
// Capture, Game Bar, and Game Mode
// ---------------------------------------------------------------------------------------------

public sealed class PerfDisableGameDvrTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-game-dvr";
    public override string Name => "Disable Game DVR";
    public override string ShortDescription => "Stops Xbox Game DVR from recording game clips in the background.";
    public override string Details =>
        """
        HKCU\System\GameConfigStore\GameDVR_Enabled = 0 (DWORD)
        HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR\AppCaptureEnabled = 0 (DWORD)
        HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR\HistoricalCaptureEnabled = 0 (DWORD)
        HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR\AllowGameDVR = 0 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Capture"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 0),
        Dword(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0),
        Dword(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR", "HistoricalCaptureEnabled", 0),
        Dword(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0)
    ];
}

public sealed class PerfDisableGameBarTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-game-bar";
    public override string Name => "Hide Xbox Game Bar Startup Panel";
    public override string ShortDescription => "Stops the Xbox Game Bar startup panel and Nexus overlay from loading with games.";
    public override string Details =>
        """
        HKCU\Software\Microsoft\GameBar\ShowStartupPanel = 0 (DWORD)
        HKCU\Software\Microsoft\GameBar\UseNexusForGameBarEnabled = 0 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Overlay"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\GameBar", "ShowStartupPanel", 0),
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\GameBar", "UseNexusForGameBarEnabled", 0)
    ];
}

public sealed class PerfEnableGameModeTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.enable-game-mode";
    public override string Name => "Enable Game Mode";
    public override string ShortDescription => "Lets Windows pause background work and favor the running game.";
    public override string Details =>
        """
        HKCU\Software\Microsoft\GameBar\AutoGameModeEnabled = 1 (DWORD)
        HKCU\Software\Microsoft\GameBar\AllowAutoGameMode = 1 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Scheduler"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1),
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\GameBar", "AllowAutoGameMode", 1)
    ];
}

// ---------------------------------------------------------------------------------------------
// GPU scheduling and timer resolution
// ---------------------------------------------------------------------------------------------

public sealed class PerfEnableHagsTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.enable-hags";
    public override string Name => "Enable Hardware-Accelerated GPU Scheduling";
    public override string ShortDescription => "Lets the GPU manage its own video memory scheduling instead of the CPU.";
    public override string Details =>
        """
        HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\HwSchMode = 2 (DWORD)
        Values: 1 = disabled, 2 = enabled. A restart is required.
        """;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "GPU", "Latency"];
    public override bool RequiresReboot => true;
    public override string? RiskNote =>
        "Requires a supported graphics card and driver. A few capture overlays stutter with this on. Restart Windows to apply, and revert if games crash or stutter.";
    public override TweakCondition? Condition =>
        TweakCondition.WindowsBuildAtLeast(19041, "Requires Windows 10 version 2004 (build 19041) or newer.");

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2)
    ];
}

public sealed class PerfEnableGlobalTimerResolutionTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.enable-global-timer-resolution";
    public override string Name => "Allow Global Timer Resolution Requests";
    public override string ShortDescription => "Lets a game that asks for a 0.5 ms timer apply that resolution system-wide.";
    public override string Details =>
        """
        HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\kernel\GlobalTimerResolutionRequests = 1 (DWORD)
        A restart is required. Pair with "0.5 ms Timer Resolution Holder" to request the higher resolution.
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "Latency", "Timer"];
    public override bool RequiresReboot => true;
    public override TweakCondition? Condition =>
        TweakCondition.WindowsBuildAtLeast(22000, "Requires Windows 11. Windows 10 keeps timer requests per process.");

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests", 1)
    ];
}

// ---------------------------------------------------------------------------------------------
// Power throttling and multimedia scheduler
// ---------------------------------------------------------------------------------------------

public sealed class PerfDisablePowerThrottlingTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-power-throttling";
    public override string Name => "Disable Power Throttling";
    public override string ShortDescription => "Stops Windows from slowing background and foreground apps to save power while a game is running.";
    public override string Details =>
        """
        HKLM\SYSTEM\CurrentControlSet\Control\Power\PowerThrottling\PowerThrottlingOff = 1 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Power", "Performance"];
    public override string? RiskNote =>
        "Turns off the Windows power throttling feature. This can raise battery drain and heat on laptops. Revert on battery-powered systems if you need longer run time.";

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1)
    ];
}

public sealed class PerfDisableNetworkThrottlingTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-network-throttling";
    public override string Name => "Disable Multimedia Network Throttling";
    public override string ShortDescription => "Stops Windows from limiting network packets during multimedia playback.";
    public override string Details =>
        """
        HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\NetworkThrottlingIndex = 0xFFFFFFFF (DWORD, -1)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "Latency", "Network", "Multimedia"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF))
    ];
}

public sealed class PerfLowerSystemResponsivenessTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.mmcss-system-responsiveness";
    public override string Name => "Reserve No CPU for Background Multimedia";
    public override string ShortDescription => "Lets multimedia and game threads use the full CPU instead of reserving part for background tasks.";
    public override string Details =>
        """
        HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\SystemResponsiveness = 0 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "Latency", "Multimedia", "Scheduler"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 0)
    ];
}

public sealed class PerfBoostMmcssGameGpuPriorityTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.mmcss-game-gpu-priority";
    public override string Name => "Raise MMCSS Game GPU and CPU Priority";
    public override string ShortDescription => "Gives games grouped under the MMCSS Games task a higher GPU and CPU scheduling priority.";
    public override string Details =>
        """
        HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games\GPU Priority = 8 (DWORD)
        HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games\Priority = 6 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Latency", "Multimedia"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "GPU Priority", 8),
        Dword(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Priority", 6)
    ];
}

public sealed class PerfSetMmcssGameSchedulingTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.mmcss-game-scheduling";
    public override string Name => "Set MMCSS Games to High Scheduling";
    public override string ShortDescription => "Places game threads in the MMCSS High scheduling category with high-priority file I/O.";
    public override string Details =>
        """
        HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games\Scheduling Category = "High" (STRING)
        HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games\SFIO Priority = "High" (STRING)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Latency", "Multimedia"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Str(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Scheduling Category", "High"),
        Str(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "SFIO Priority", "High")
    ];
}

public sealed class PerfTuneWin32PrioritySeparationTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.win32-priority-separation";
    public override string Name => "Favor the Foreground Game With Short CPU Quanta";
    public override string ShortDescription => "Uses short, variable CPU time slices and gives the foreground game three times the CPU time of background tasks.";
    public override string Details =>
        """
        HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl\Win32PrioritySeparation = 38 (0x26, DWORD)
        A restart is required.
        """;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Gaming", "Latency", "Scheduler", "CPU"];
    public override bool RequiresReboot => true;
    public override string? RiskNote =>
        "Changes how Windows shares CPU time between the foreground game and background programs. Background tasks may feel slower while a game runs. Restart to apply.";

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 0x26)
    ];
}

// ---------------------------------------------------------------------------------------------
// Fullscreen, mouse, and accessibility
// ---------------------------------------------------------------------------------------------

public sealed class PerfDisableFullscreenOptimizationsTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-fullscreen-optimizations";
    public override string Name => "Disable Fullscreen Optimizations Globally";
    public override string ShortDescription => "Makes games use true fullscreen exclusive mode instead of the Windows fullscreen compositor.";
    public override string Details =>
        """
        HKCU\System\GameConfigStore\GameDVR_FSEBehaviorMode = 2 (DWORD)
        HKCU\System\GameConfigStore\GameDVR_HonorUserFSEBehaviorMode = 1 (DWORD)
        HKCU\System\GameConfigStore\GameDVR_DXGIHonorFSEWindowsCompatible = 1 (DWORD)
        HKCU\System\GameConfigStore\GameDVR_EFSEFeatureFlags = 0 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Latency", "Fullscreen"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", 2),
        Dword(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode", 1),
        Dword(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_DXGIHonorFSEWindowsCompatible", 1),
        Dword(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_EFSEFeatureFlags", 0)
    ];
}

public sealed class PerfDisableMouseAccelerationTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-mouse-acceleration";
    public override string Name => "Disable Mouse Acceleration";
    public override string ShortDescription => "Turns off Enhance Pointer Precision so mouse movement always matches your hand speed.";
    public override string Details =>
        """
        HKCU\Control Panel\Mouse\MouseSpeed = "0" (STRING)
        HKCU\Control Panel\Mouse\MouseThreshold1 = "0" (STRING)
        HKCU\Control Panel\Mouse\MouseThreshold2 = "0" (STRING)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "Input", "Latency", "Mouse"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Str(RegistryHive.CurrentUser, @"Control Panel\Mouse", "MouseSpeed", "0"),
        Str(RegistryHive.CurrentUser, @"Control Panel\Mouse", "MouseThreshold1", "0"),
        Str(RegistryHive.CurrentUser, @"Control Panel\Mouse", "MouseThreshold2", "0")
    ];
}

public sealed class PerfDisableStickyKeysHotkeyTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-sticky-keys-hotkey";
    public override string Name => "Disable Sticky Keys Hotkey";
    public override string ShortDescription => "Stops the Shift key pressed five times from opening the Sticky Keys prompt during a game.";
    public override string Details =>
        """
        HKCU\Control Panel\Accessibility\StickyKeys\Flags = "506" (STRING)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "Input", "Accessibility"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Str(RegistryHive.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags", "506")
    ];
}

public sealed class PerfDisableToggleKeysHotkeyTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-toggle-keys-hotkey";
    public override string Name => "Disable Toggle Keys Hotkey";
    public override string ShortDescription => "Stops holding Num Lock for five seconds from opening the Toggle Keys prompt.";
    public override string Details =>
        """
        HKCU\Control Panel\Accessibility\ToggleKeys\Flags = "58" (STRING)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "Input", "Accessibility"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Str(RegistryHive.CurrentUser, @"Control Panel\Accessibility\ToggleKeys", "Flags", "58")
    ];
}

public sealed class PerfDisableFilterKeysHotkeyTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-filter-keys-hotkey";
    public override string Name => "Disable Filter Keys Hotkey";
    public override string ShortDescription => "Stops holding the right Shift key for eight seconds from turning on Filter Keys and dropping key presses.";
    public override string Details =>
        """
        HKCU\Control Panel\Accessibility\FilterKeys\Flags = "122" (STRING)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "Input", "Accessibility"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Str(RegistryHive.CurrentUser, @"Control Panel\Accessibility\FilterKeys", "Flags", "122")
    ];
}

// ---------------------------------------------------------------------------------------------
// Explorer and visual effects
// ---------------------------------------------------------------------------------------------

public sealed class PerfDisableWindowsAnimationsTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-windows-animations";
    public override string Name => "Disable Window and Taskbar Animations";
    public override string ShortDescription => "Turns off minimize and maximize animations and taskbar animation effects to free GPU time for games.";
    public override string Details =>
        """
        HKCU\Control Panel\Desktop\WindowMetrics\MinAnimate = "0" (STRING)
        HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarAnimations = 0 (DWORD)
        HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ListviewAlphaSelect = 0 (DWORD)
        HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ListviewShadow = 0 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "UX", "Performance", "Visuals"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Str(RegistryHive.CurrentUser, @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0"),
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAnimations", 0),
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ListviewAlphaSelect", 0),
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ListviewShadow", 0)
    ];
}

public sealed class PerfDisableTransparencyTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-transparency";
    public override string Name => "Disable Transparency Effects";
    public override string ShortDescription => "Turns off translucent Start menu, taskbar, and window backgrounds to reduce composition work.";
    public override string Details =>
        """
        HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\EnableTransparency = 0 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Performance", "Visuals"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0)
    ];
}

public sealed class PerfDisableAeroPeekTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-aero-peek";
    public override string Name => "Disable Aero Peek Desktop Preview";
    public override string ShortDescription => "Stops the transparent desktop preview from rendering when you point at the Show Desktop button.";
    public override string Details =>
        """
        HKCU\Software\Microsoft\Windows\DWM\EnableAeroPeek = 0 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Performance", "Visuals"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\DWM", "EnableAeroPeek", 0)
    ];
}

public sealed class PerfOptimizeVisualEffectsTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.optimize-visual-effects";
    public override string Name => "Set Visual Effects to Best Performance";
    public override string ShortDescription => "Selects the Windows Best Performance visual effects preset for the smoothest frame times.";
    public override string Details =>
        """
        HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects\VisualFXSetting = 2 (DWORD)
        Values: 0 = let Windows choose, 1 = best appearance, 2 = best performance, 3 = custom.
        Sign out and back in to refresh every window.
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "UX", "Performance", "Visuals"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 2)
    ];
}

public sealed class PerfDisableAeroShakeTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-aero-shake";
    public override string Name => "Disable Aero Shake";
    public override string ShortDescription => "Stops shaking a window with the mouse from minimizing every other window during a game or stream.";
    public override string Details =>
        """
        HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\DisallowShaking = 1 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Performance", "Explorer"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "DisallowShaking", 1)
    ];
}

public sealed class PerfDisableDragFullWindowsTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-drag-full-windows";
    public override string Name => "Show Only Window Outlines While Dragging";
    public override string ShortDescription => "Stops Windows from redrawing the full window contents while you move a window.";
    public override string Details =>
        """
        HKCU\Control Panel\Desktop\DragFullWindows = "0" (STRING)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Performance", "Visuals"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Str(RegistryHive.CurrentUser, @"Control Panel\Desktop", "DragFullWindows", "0")
    ];
}

public sealed class PerfDisableStartupDelayTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-startup-delay";
    public override string Name => "Remove Explorer Startup Delay";
    public override string ShortDescription => "Stops File Explorer from waiting before it opens startup apps and folders.";
    public override string Details =>
        """
        HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize\StartupDelayInMSec = 0 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Performance", "Startup", "Explorer"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0)
    ];
}

public sealed class PerfReduceMenuShowDelayTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.reduce-menu-show-delay";
    public override string Name => "Remove Menu Show Delay";
    public override string ShortDescription => "Makes menus open instantly instead of waiting 400 milliseconds.";
    public override string Details =>
        """
        HKCU\Control Panel\Desktop\MenuShowDelay = "0" (STRING)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Performance", "UX", "Responsiveness"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Str(RegistryHive.CurrentUser, @"Control Panel\Desktop", "MenuShowDelay", "0")
    ];
}

public sealed class PerfDisableTaskbarThumbnailPreviewsTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-taskbar-thumbnail-previews";
    public override string Name => "Delay Taskbar Thumbnail Previews";
    public override string ShortDescription => "Waits 30 seconds before showing live taskbar thumbnails so hovering the taskbar does not waste GPU time.";
    public override string Details =>
        """
        HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ExtendedUIHoverTime = 30000 (DWORD, milliseconds)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Performance", "Explorer"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ExtendedUIHoverTime", 30000)
    ];
}

// ---------------------------------------------------------------------------------------------
// Edge, Store, background apps, and storage
// ---------------------------------------------------------------------------------------------

public sealed class PerfDisableEdgeBackgroundModeTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-edge-background-mode";
    public override string Name => "Stop Microsoft Edge Background Apps";
    public override string ShortDescription => "Stops Edge from staying in memory and running background tasks after you close its windows.";
    public override string Details =>
        """
        HKLM\SOFTWARE\Policies\Microsoft\Edge\BackgroundModeEnabled = 0 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Performance", "Browser", "Memory", "Privacy"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "BackgroundModeEnabled", 0)
    ];
}

public sealed class PerfDisableEdgeStartupBoostTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-edge-startup-boost";
    public override string Name => "Disable Microsoft Edge Startup Boost";
    public override string ShortDescription => "Stops Edge from launching background processes at sign-in and keeping them ready.";
    public override string Details =>
        """
        HKLM\SOFTWARE\Policies\Microsoft\Edge\StartupBoostEnabled = 0 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Performance", "Browser", "Startup"];

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "StartupBoostEnabled", 0)
    ];
}

public sealed class PerfDisableBackgroundAppsTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-background-apps";
    public override string Name => "Block Store Apps From Running in the Background";
    public override string ShortDescription => "Stops Microsoft Store apps from using CPU, memory, and battery while you are not using them.";
    public override string Details =>
        """
        HKCU\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications\GlobalUserDisabled = 1 (DWORD)
        HKCU\Software\Microsoft\Windows\CurrentVersion\Search\BackgroundAppGlobalToggle = 0 (DWORD)
        """;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Performance", "Privacy", "Battery", "Background"];
    public override string? RiskNote =>
        "Store apps cannot run in the background. Some apps will not sync, download, or show notifications until you open them.";

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1),
        Dword(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Search", "BackgroundAppGlobalToggle", 0)
    ];
}

public sealed class PerfDisableStoreAutoUpdatesTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-store-auto-updates";
    public override string Name => "Disable Microsoft Store App Auto-Updates";
    public override string ShortDescription => "Stops the Store from downloading and installing app updates in the background.";
    public override string Details =>
        """
        HKLM\SOFTWARE\Policies\Microsoft\WindowsStore\AutoDownload = 2 (DWORD)
        Values: 2 = auto-download disabled, 4 = enabled.
        """;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Performance", "Storage", "Updates"];
    public override string? RiskNote =>
        "New Store app versions will not install until you update them by hand in the Microsoft Store. Update important apps yourself to keep them secure.";

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\WindowsStore", "AutoDownload", 2)
    ];
}

public sealed class PerfDisablePrefetchSuperfetchTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-prefetch-superfetch";
    public override string Name => "Disable Prefetch and Superfetch Caching";
    public override string ShortDescription => "Stops Windows from preloading apps and tracking launch patterns in the background, reducing disk activity on SSDs.";
    public override string Details =>
        """
        HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters\EnablePrefetcher = 0 (DWORD)
        HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters\EnableSuperfetch = 0 (DWORD)
        A restart is required.
        """;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Performance", "Storage", "Gaming"];
    public override bool RequiresReboot => true;
    public override string? RiskNote =>
        "Turns off file and app prefetching. This can reduce background disk work on an SSD, but it can make apps start slower on a hard drive or a low-RAM PC. Restart to apply.";

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", "EnablePrefetcher", 0),
        Dword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", "EnableSuperfetch", 0)
    ];
}

// ---------------------------------------------------------------------------------------------
// Game process priorities (anti-cheat safe: Below Normal only)
// ---------------------------------------------------------------------------------------------

public sealed class PerfSetValorantIfeoPriorityTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.ifeo-valorant-priority";
    public override string Name => "Set VALORANT Game Process to Below Normal";
    public override string ShortDescription => "Keeps voice chat, recording tools, and Windows responsive by running valorant.exe at Below Normal CPU priority.";
    public override string Details =>
        """
        HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\valorant.exe\PerfOptions\CpuPriorityClass = 5 (DWORD)
        CpuPriorityClass: 1 = Idle, 2 = Normal, 3 = High, 4 = Realtime, 5 = Below Normal, 6 = Above Normal.
        This tweak uses Below Normal (5) only. It never uses High or Realtime.
        """;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Gaming", "Latency", "VALORANT", "IFEO"];
    public override string? RiskNote =>
        "Sets valorant.exe to Below Normal priority. This is safe for Vanguard, but the game may get slightly less CPU when other apps compete for it. Do not replace this with High or Realtime. Restart the game after applying.";

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\valorant.exe\PerfOptions", "CpuPriorityClass", 5)
    ];
}

// ---------------------------------------------------------------------------------------------
// Risky CPU vulnerability mitigations and virtualization-based security
// ---------------------------------------------------------------------------------------------

public sealed class PerfDisableSpectreMeltdownMitigationsTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-spectre-meltdown-mitigations";
    public override string Name => "Disable Spectre and Meltdown CPU Mitigations";
    public override string ShortDescription => "Turns off Windows software mitigations for speculative-execution CPU flaws to recover some CPU speed.";
    public override string Details =>
        """
        HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\FeatureSettingsOverride = 3 (DWORD)
        HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\FeatureSettingsOverrideMask = 3 (DWORD)
        A restart is required.
        """;
    public override RiskLevel Risk => RiskLevel.Risky;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "CPU", "Security"];
    public override bool RequiresReboot => true;
    public override string? RiskNote =>
        "Removes protection against Spectre, Meltdown, and related CPU side-channel attacks. Malicious code can read memory it should not access. Firmware and Windows updates may ignore these values. Apply only if you accept the security risk.";

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "FeatureSettingsOverride", 3),
        Dword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "FeatureSettingsOverrideMask", 3)
    ];
}

public sealed class PerfDisableVbsTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-vbs";
    public override string Name => "Disable Virtualization-Based Security (VBS)";
    public override string ShortDescription => "Turns off VBS so Windows does not keep a secure virtual machine around for credential and kernel protection.";
    public override string Details =>
        """
        HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard\EnableVirtualizationBasedSecurity = 0 (DWORD)
        HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard\RequirePlatformSecurityFeatures = 0 (DWORD)
        A restart is required. Memory Integrity is turned off by a separate tweak.
        """;
    public override RiskLevel Risk => RiskLevel.Risky;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Security", "Virtualization"];
    public override bool RequiresReboot => true;
    public override string? RiskNote =>
        "VBS protects credentials and the Windows kernel with hardware virtualization. Turning it off weakens that protection and may conflict with organization or anti-cheat requirements. Some virtual machines and Android emulators need VBS off. Reboot to apply.";

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity", 0),
        Dword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "RequirePlatformSecurityFeatures", 0)
    ];
}

public sealed class PerfDisableCoreIsolationTweak : RegistryPerformanceTweakBase
{
    public override string Key => "perf.disable-core-isolation";
    public override string Name => "Disable Core Isolation (Memory Integrity)";
    public override string ShortDescription => "Turns off Hypervisor-Protected Code Integrity so the kernel can run without that virtualization check.";
    public override string Details =>
        """
        HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity\Enabled = 0 (DWORD)
        A restart is required. This does not turn off VBS by itself; use the VBS tweak for that.
        """;
    public override RiskLevel Risk => RiskLevel.Risky;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Security", "Virtualization"];
    public override bool RequiresReboot => true;
    public override string? RiskNote =>
        "Memory Integrity blocks vulnerable kernel drivers from loading. Turning it off lets such drivers run and lowers your protection against kernel malware. Some old drivers and anti-cheat tools require it off. Reboot to apply.";

    protected override IReadOnlyList<RegistrySetting> Settings =>
    [
        Dword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", 0)
    ];
}
