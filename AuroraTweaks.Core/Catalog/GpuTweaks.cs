using System.Text.RegularExpressions;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using Microsoft.Win32;

namespace AuroraTweaks.Core.Catalog;

/// <summary>Finds the active vendor display class key (0000, 0001, ...) at runtime.</summary>
internal static class GpuClassPathResolver
{
    public const string DisplayClassBase = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
    private const string Query =
        "$base = 'HKLM:\\SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}'; " +
        "$vendor = '__VENDOR__'; " +
        "$keys = Get-ChildItem -LiteralPath $base -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match '^\\d{4}$' }; " +
        "foreach ($k in $keys) { $p = Get-ItemProperty -LiteralPath $k.PSPath -ErrorAction SilentlyContinue; " +
        "$text = [string]$p.ProviderName + ' ' + [string]$p.DriverDesc; " +
        "if ($text -like ('*' + $vendor + '*') -and $text -notlike '*Microsoft Basic*') { $k.PSChildName; break } }";

    public static async Task<string> ResolveSubKeyAsync(ApplyContext ctx, string vendor, CancellationToken ct)
    {
        var result = await ctx.Shell.RunAsync(Query.Replace("__VENDOR__", vendor), 25, ct).ConfigureAwait(false);
        var instance = result.Success
            ? result.StdOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim()).FirstOrDefault(l => Regex.IsMatch(l, @"^\d{4}$"))
            : null;
        return DisplayClassBase + "\\" + (instance ?? "0000");
    }
}

/// <summary>Base for vendor registry tweaks applied to the active display class instance.</summary>
public abstract class GpuRegistryTweakBase : BaseOptimization
{
    public override TweakCategory Category => TweakCategory.Gpu;
    public override IReadOnlyList<string> Tags => ["GPU", "Gaming"];
    public override bool RequiresReboot => true;

    protected abstract string Vendor { get; }
    protected abstract IReadOnlyList<(string Name, int Value)> Values { get; }
    protected virtual string InstancePathNote => @"\{4d36e968-e325-11ce-bfc1-08002be10318}\<active instance, usually 0000>";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var path = await GpuClassPathResolver.ResolveSubKeyAsync(ctx, Vendor, ct).ConfigureAwait(false);
        foreach (var (name, value) in Values)
        {
            await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, path, name, value, ct).ConfigureAwait(false);
        }
    }

    protected string BuildDetails()
    {
        var lines = Values.Select(v => $@"HKLM\SYSTEM\CurrentControlSet\Control\Class{InstancePathNote}\{v.Name} = {v.Value} (DWORD)");
        return string.Join("\n", lines);
    }
}

public sealed class AmdDisableUlpsTweak : GpuRegistryTweakBase
{
    public override string Key => "gpu.amd-disable-ulps";
    public override string Name => "AMD: Disable ULPS";
    public override string ShortDescription => "Keeps AMD graphics clocks awake by turning off Ultra Low Power State.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override TweakCondition? Condition => TweakCondition.GpuVendor("AMD", "Applies only to AMD Radeon graphics adapters.");
    public override string? RiskNote => "Raises idle power use and heat. Laptop battery life will drop.";
    protected override string Vendor => "AMD";
    protected override IReadOnlyList<(string Name, int Value)> Values => [("EnableULPS", 0)];
}

public sealed class AmdDisablePowerGatingTweak : GpuRegistryTweakBase
{
    public override string Key => "gpu.amd-disable-power-gating";
    public override string Name => "AMD: Disable GPU Power Gating";
    public override string ShortDescription => "Stops deep AMD GPU power gating to reduce clock ramp latency in games.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Risky;
    public override TweakCondition? Condition => TweakCondition.GpuVendor("AMD", "Applies only to AMD Radeon graphics adapters.");
    public override string? RiskNote => "Disables AMD GPU power gating and dynamic P-states. The card runs hotter and uses much more power, and laptops may throttle or become unstable. Revert if you see artifacts or crashes.";
    protected override string Vendor => "AMD";
    protected override IReadOnlyList<(string Name, int Value)> Values =>
    [
        ("DisablePowerGating", 1),
        ("PP_GPUPowerDownEnabled", 0),
        ("DisableDynamicPstate", 1)
    ];
}

public sealed class AmdDisableVideoClockGatingTweak : GpuRegistryTweakBase
{
    public override string Key => "gpu.amd-disable-video-clock-gating";
    public override string Name => "AMD: Disable Video Clock Gating";
    public override string ShortDescription => "Keeps AMD media engines clocked for steadier video playback and capture.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override TweakCondition? Condition => TweakCondition.GpuVendor("AMD", "Applies only to AMD Radeon graphics adapters.");
    public override string? RiskNote => "Increases idle video-engine power use, which matters most on laptops.";
    protected override string Vendor => "AMD";
    protected override IReadOnlyList<(string Name, int Value)> Values =>
    [
        ("DisableVCEPowerGating", 1),
        ("DisableVceClockGating", 1),
        ("EnableUvdClockGating", 0),
        ("EnableVceSwClockGating", 0)
    ];
}

public sealed class AmdDisableAspmTweak : GpuRegistryTweakBase
{
    public override string Key => "gpu.amd-disable-aspm";
    public override string Name => "AMD: Disable PCIe ASPM for GPU";
    public override string ShortDescription => "Turns off AMD GPU PCIe link power saving for a faster, steadier link.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override TweakCondition? Condition => TweakCondition.GpuVendor("AMD", "Applies only to AMD Radeon graphics adapters.");
    public override string? RiskNote => "Disables L0s/L1 link power saving on the GPU. Raises idle power and can affect laptops on battery.";
    protected override string Vendor => "AMD";
    protected override IReadOnlyList<(string Name, int Value)> Values => [("EnableAspmL0s", 0), ("EnableAspmL1", 0)];
}

public sealed class NvidiaDisableDynamicPstateTweak : GpuRegistryTweakBase
{
    public override string Key => "gpu.nvidia-disable-dynamic-pstate";
    public override string Name => "NVIDIA: Disable Dynamic P-States";
    public override string ShortDescription => "Pins NVIDIA performance states so the core does not downclock between frames.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Risky;
    public override TweakCondition? Condition => TweakCondition.GpuVendor("NVIDIA", "Applies only to NVIDIA graphics adapters.");
    public override string? RiskNote => "Disables dynamic P-state switching. The GPU stays at a high clock, so idle temperatures, fan noise, and power draw increase sharply. Laptops can overheat or throttle.";
    protected override string Vendor => "NVIDIA";
    protected override IReadOnlyList<(string Name, int Value)> Values => [("DisableDynamicPstate", 1)];
}

public sealed class NvidiaDisableAsyncPstatesTweak : GpuRegistryTweakBase
{
    public override string Key => "gpu.nvidia-disable-async-pstates";
    public override string Name => "NVIDIA: Disable Async P-States";
    public override string ShortDescription => "Stops asynchronous NVIDIA clock changes that can cause small frame-time spikes.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override TweakCondition? Condition => TweakCondition.GpuVendor("NVIDIA", "Applies only to NVIDIA graphics adapters.");
    public override string? RiskNote => "Raises idle power draw. Some driver builds ignore this value.";
    protected override string Vendor => "NVIDIA";
    protected override IReadOnlyList<(string Name, int Value)> Values => [("DisableASyncPstates", 1)];
}

public sealed class NvidiaEnablePreemptionTweak : GpuRegistryTweakBase
{
    public override string Key => "gpu.nvidia-enable-preemption";
    public override string Name => "NVIDIA: Enable Driver Preemption";
    public override string ShortDescription => "Lets the NVIDIA driver preempt long-running work so game rendering keeps priority.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override TweakCondition? Condition => TweakCondition.GpuVendor("NVIDIA", "Applies only to NVIDIA graphics adapters.");
    public override string? RiskNote => "Changes how the driver schedules compute work. Revert if a creative or compute app shows stalls.";
    protected override string Vendor => "NVIDIA";
    protected override IReadOnlyList<(string Name, int Value)> Values => [("EnablePreemption", 1)];
}

public sealed class AmdEnableComputePreemptionTweak : GpuRegistryTweakBase
{
    public override string Key => "gpu.amd-enable-compute-preemption";
    public override string Name => "AMD: Enable Compute Preemption";
    public override string ShortDescription => "Lets the AMD kernel driver preempt compute queues for smoother game presentation.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override TweakCondition? Condition => TweakCondition.GpuVendor("AMD", "Applies only to AMD Radeon graphics adapters.");
    public override string? RiskNote => "Driver scheduling change. Revert if a compute workload shows lower throughput or instability.";
    protected override string Vendor => "AMD";
    protected override IReadOnlyList<(string Name, int Value)> Values => [("KMD_EnableComputePreemption", 1)];
}

public sealed class IntelDisableAsyncFlipsTweak : GpuRegistryTweakBase
{
    public override string Key => "gpu.intel-disable-async-flips";
    public override string Name => "Intel: Disable Async Flips";
    public override string ShortDescription => "Uses synchronous display flips on Intel graphics for more consistent frame pacing.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override TweakCondition? Condition => TweakCondition.GpuVendor("Intel", "Applies only to Intel graphics adapters.");
    public override string? RiskNote => "Can remove a small latency benefit from async flips. Revert if you see stutter in windowed games.";
    protected override string Vendor => "Intel";
    protected override IReadOnlyList<(string Name, int Value)> Values => [("Display1_DisableAsyncFlips", 1)];
}

public sealed class IntelDisableAdaptiveVsyncTweak : GpuRegistryTweakBase
{
    public override string Key => "gpu.intel-disable-adaptive-vsync";
    public override string Name => "Intel: Disable Adaptive VSync";
    public override string ShortDescription => "Turns off Intel's automatic VSync switching to avoid unexpected frame pacing changes.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override TweakCondition? Condition => TweakCondition.GpuVendor("Intel", "Applies only to Intel graphics adapters.");
    public override string? RiskNote => "Screen tearing may be more visible when the frame rate is not capped. Revert if you prefer adaptive sync.";
    protected override string Vendor => "Intel";
    protected override IReadOnlyList<(string Name, int Value)> Values => [("AdaptiveVsyncEnable", 0)];
}

public sealed class GpuTdrDelayTweak : BaseOptimization
{
    public override string Key => "gpu.tdr-delay";
    public override string Name => "Increase GPU TDR Delay";
    public override string ShortDescription => "Gives the GPU driver 10 seconds to recover before Windows resets it.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\TdrDelay = 10 (DWORD, default 2)";
    public override TweakCategory Category => TweakCategory.Gpu;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["GPU", "Stability", "Gaming"];
    public override bool RequiresReboot => true;
    public override string? RiskNote => "A hung GPU takes longer to reset, so a frozen screen can last up to 10 seconds instead of 2.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "TdrDelay", 10, ct).ConfigureAwait(false);
    }
}

public sealed class GpuTdrDdiDelayTweak : BaseOptimization
{
    public override string Key => "gpu.tdr-ddi-delay";
    public override string Name => "Increase GPU TDR DDI Delay";
    public override string ShortDescription => "Extends the display-driver interface timeout for heavy GPU workloads.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\TdrDdiDelay = 10 (DWORD, default 5)";
    public override TweakCategory Category => TweakCategory.Gpu;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["GPU", "Stability", "Gaming"];
    public override bool RequiresReboot => true;
    public override string? RiskNote => "A stuck display operation takes longer to time out. Revert if driver recovery behaves worse.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "TdrDdiDelay", 10, ct).ConfigureAwait(false);
    }
}

public sealed class GpuMsiModeTweak : BaseOptimization
{
    private const string DeviceQuery =
        "$d = Get-PnpDevice -Class Display -Status OK -ErrorAction SilentlyContinue | Select-Object -First 1; " +
        "if ($d) { $p = 'HKLM:\\SYSTEM\\CurrentControlSet\\Enum\\' + $d.InstanceId + '\\Device Parameters\\Interrupt Management\\MessageSignaledInterruptProperties'; " +
        "$v = (Get-ItemProperty -LiteralPath $p -Name MSISupported -ErrorAction SilentlyContinue).MSISupported; " +
        "if ($null -ne $v) { [string]$v } else { 'missing' } }";
    private const string DevicePath =
        "$d = Get-PnpDevice -Class Display -Status OK -ErrorAction SilentlyContinue | Select-Object -First 1; " +
        "if (-not $d) { throw 'No active display adapter was found.' }; " +
        "$p = 'HKLM:\\SYSTEM\\CurrentControlSet\\Enum\\' + $d.InstanceId + '\\Device Parameters\\Interrupt Management\\MessageSignaledInterruptProperties'; ";

    public override string Key => "gpu.msi-mode-display";
    public override string Name => "Enable MSI Mode for the Display Adapter";
    public override string ShortDescription => "Switches the primary GPU from line interrupts to message-signaled interrupts.";
    public override string Details =>
        "PowerShell: for the first active display device, set\n" +
        @"HKLM\SYSTEM\CurrentControlSet\Enum\<device InstanceId>\Device Parameters\Interrupt Management\MessageSignaledInterruptProperties\MSISupported = 1 (DWORD)" +
        "\nOriginal value (or value absence) is recorded and restored on revert.";
    public override TweakCategory Category => TweakCategory.Gpu;
    public override RiskLevel Risk => RiskLevel.Risky;
    public override IReadOnlyList<string> Tags => ["GPU", "Gaming", "Latency", "MSI"];
    public override bool RequiresReboot => true;
    public override string? RiskNote => "MSI mode can lower interrupt latency, but some GPUs, risers, or virtual machines do not boot correctly with it. A reboot is required. If the display fails after reboot, start Windows in Safe Mode and run Aurora Tweaks to revert.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var read = await ctx.Shell.RunAsync(DeviceQuery, 30, ct).ConfigureAwait(false);
        var original = read.Success
            ? read.StdOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim()).LastOrDefault()
            : null;
        var hadOriginal = int.TryParse(original, out var originalValue) && originalValue is 0 or 1;

        var apply = DevicePath + "New-Item -Path $p -Force | Out-Null; Set-ItemProperty -LiteralPath $p -Name MSISupported -Value 1 -Type DWord -ErrorAction Stop; exit 0";
        var undo = hadOriginal
            ? DevicePath + $"if (Test-Path -LiteralPath $p) {{ Set-ItemProperty -LiteralPath $p -Name MSISupported -Value {originalValue} -Type DWord -ErrorAction SilentlyContinue }}; exit 0"
            : DevicePath + "if (Test-Path -LiteralPath $p) { Remove-ItemProperty -LiteralPath $p -Name MSISupported -ErrorAction SilentlyContinue }; exit 0";

        await ctx.RunShellWithUndoAsync(apply, undo, 45, ct).ConfigureAwait(false);
    }
}
