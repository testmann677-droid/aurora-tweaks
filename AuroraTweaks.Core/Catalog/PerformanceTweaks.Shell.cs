using System.Globalization;
using System.Text.RegularExpressions;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;

namespace AuroraTweaks.Core.Catalog;

internal static class PerfPowerPlanCommands
{
    /// <summary>Set an AC value on a scheme, then reactivate the scheme so the change takes effect.</summary>
    public static string SetAc(Guid scheme, Guid subgroup, Guid setting, int value) =>
        $"powercfg.exe -setacvalueindex {scheme:D} {subgroup:D} {setting:D} {value.ToString(CultureInfo.InvariantCulture)}; " +
        $"if ($LASTEXITCODE -ne 0) {{ exit $LASTEXITCODE }}; powercfg.exe -setactive {scheme:D}";
}

public sealed class PerfDisableCoreParkingTweak : BaseOptimization
{
    public override string Key => "perf.disable-core-parking";
    public override string Name => "Disable CPU Core Parking";
    public override string ShortDescription => "Keeps every logical CPU core unparked so game threads are never placed on a parked core at the wrong moment.";
    public override string Details =>
        """
        powercfg.exe -setacvalueindex <active scheme> 54533251-82be-4824-96c1-47b60b740d00 0cc5b647-c1df-4637-891a-dec35c318583 0
        powercfg.exe -setactive <active scheme>
        Setting: Processor power management > Processor performance core parking minimum cores (AC) = 0%.
        Revert restores the previous AC value from the revert JSON.
        """;
    public override TweakCategory Category => TweakCategory.Performance;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Latency", "Power", "CPU"];
    public override string? RiskNote =>
        "Keeps all cores active instead of parking idle ones. This raises idle power draw and heat, and it is not recommended on laptops on battery. X3D CPUs are skipped because parking the non-cache cores can help games.";
    public override TweakCondition? Condition =>
        TweakCondition.NotX3D("Core parking stays enabled on X3D CPUs, where parking the non-cache cores can help games.");

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var active = await ctx.Power.GetActiveAsync(ct).ConfigureAwait(false)
            ?? throw new InvalidOperationException("No active power plan was found.");

        var previous = await ctx.Power.QueryValueAsync(
            active.Id, PowerSettingGuids.ProcessorSubgroup, PowerSettingGuids.CoreParkingMin, dc: false, ct).ConfigureAwait(false) ?? 100;

        await ctx.SetDataAsync("previousAcValue", previous.ToString(CultureInfo.InvariantCulture), ct).ConfigureAwait(false);
        var apply = PerfPowerPlanCommands.SetAc(active.Id, PowerSettingGuids.ProcessorSubgroup, PowerSettingGuids.CoreParkingMin, 0);
        var undo = PerfPowerPlanCommands.SetAc(active.Id, PowerSettingGuids.ProcessorSubgroup, PowerSettingGuids.CoreParkingMin, previous);
        await ctx.RunShellWithUndoAsync(apply, undo, 30, ct).ConfigureAwait(false);
    }

    protected override async Task<TweakState> ReadStateAsync(ApplyContext ctx, CancellationToken ct)
    {
        var active = await ctx.Power.GetActiveAsync(ct).ConfigureAwait(false);
        if (active is null) return TweakState.NotApplied(Id);
        var value = await ctx.Power.QueryValueAsync(
            active.Id, PowerSettingGuids.ProcessorSubgroup, PowerSettingGuids.CoreParkingMin, dc: false, ct).ConfigureAwait(false);
        var hasRecord = await ctx.Runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false);
        var applied = value == 0 && hasRecord;
        var status = value is null
            ? "Power setting not readable"
            : applied
                ? "Applied (all cores unparked on AC)"
                : value == 0
                    ? "Unparked without revert record"
                    : "Not applied";
        return new TweakState(Id, applied, true, null, status);
    }
}

public sealed class PerfDisableCpuIdleStatesTweak : BaseOptimization
{
    public override string Key => "perf.disable-cpu-idle-states";
    public override string Name => "Disable CPU Idle States (C-States) on AC";
    public override string ShortDescription => "Tells the active power plan to keep the CPU in its active C0 state instead of entering low-power idle states, reducing wake latency.";
    public override string Details =>
        """
        powercfg.exe -setacvalueindex <active scheme> 54533251-82be-4824-96c1-47b60b740d00 5d76a2ca-e8c0-402f-a133-2158492d58ad 1
        powercfg.exe -setactive <active scheme>
        Setting: Processor power management > Processor idle disable (AC) = 1 (disabled).
        Revert restores the previous AC value from the revert JSON.
        """;
    public override TweakCategory Category => TweakCategory.Performance;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Gaming", "Latency", "Power", "CPU"];
    public override string? RiskNote =>
        "Stops the CPU from entering low-power idle states. Idle temperatures, fan noise, and power use will rise. Use only on a desktop with good cooling, and revert if the CPU runs hot.";
    public override TweakCondition? Condition =>
        TweakCondition.DesktopOnly("Only for desktops. Laptops need C-states for battery life and thermals.");

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var active = await ctx.Power.GetActiveAsync(ct).ConfigureAwait(false)
            ?? throw new InvalidOperationException("No active power plan was found.");

        var setting = new Guid("5d76a2ca-e8c0-402f-a133-2158492d58ad");
        var previous = await ctx.Power.QueryValueAsync(active.Id, PowerSettingGuids.ProcessorSubgroup, setting, dc: false, ct).ConfigureAwait(false) ?? 0;

        await ctx.SetDataAsync("previousAcValue", previous.ToString(CultureInfo.InvariantCulture), ct).ConfigureAwait(false);
        var apply = PerfPowerPlanCommands.SetAc(active.Id, PowerSettingGuids.ProcessorSubgroup, setting, 1);
        var undo = PerfPowerPlanCommands.SetAc(active.Id, PowerSettingGuids.ProcessorSubgroup, setting, previous);
        await ctx.RunShellWithUndoAsync(apply, undo, 30, ct).ConfigureAwait(false);
    }

    protected override async Task<TweakState> ReadStateAsync(ApplyContext ctx, CancellationToken ct)
    {
        var active = await ctx.Power.GetActiveAsync(ct).ConfigureAwait(false);
        if (active is null) return TweakState.NotApplied(Id);
        var setting = new Guid("5d76a2ca-e8c0-402f-a133-2158492d58ad");
        var value = await ctx.Power.QueryValueAsync(active.Id, PowerSettingGuids.ProcessorSubgroup, setting, dc: false, ct).ConfigureAwait(false);
        var hasRecord = await ctx.Runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false);
        var applied = value == 1 && hasRecord;
        var status = value is null
            ? "Power setting not readable"
            : applied
                ? "Applied (idle states disabled on AC)"
                : "Not applied";
        return new TweakState(Id, applied, true, null, status);
    }
}

public sealed class PerfInstallTimerResolutionHolderTweak : BaseOptimization
{
    private const string TaskPath = @"\AuroraTweaks\";
    private const string TaskName = "AuroraTimerResolution";

    public override string Key => "perf.install-timer-resolution-holder";
    public override string Name => "Install 0.5 ms Timer Resolution Holder";
    public override string ShortDescription => "Creates a hidden helper that asks Windows for a 0.5 ms system timer while you play, then releases it when stopped.";
    public override string Details =>
        """
        Scheduled task: \AuroraTweaks\TimerResolution (runs at sign-in as the current user, highest privileges)
        Action: powershell.exe -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "%LOCALAPPDATA%\AuroraTweaks\TimerResolution.ps1"
        Script calls ntdll!NtSetTimerResolution(5000, true, ...) and sleeps until stopped; 5000 = 0.5 ms (100-ns units).
        Revert stops and deletes the task, then deletes TimerResolution.ps1.
        Pair with "Allow Global Timer Resolution Requests" on Windows 11 so the request applies system-wide.
        """;
    public override TweakCategory Category => TweakCategory.Performance;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Gaming", "Latency", "Timer", "Power"];
    public override string? RiskNote =>
        "Starts a hidden PowerShell process at every sign-in to hold a 0.5 ms timer. This uses a little extra CPU and battery, and Windows only honors one global request at a time. Revert removes the task and script.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var apply = """
            $ErrorActionPreference = 'Stop'
            $dir = Join-Path $env:LOCALAPPDATA 'AuroraTweaks'
            New-Item -ItemType Directory -Force -Path $dir | Out-Null
            $script = Join-Path $dir 'TimerResolution.ps1'
            $content = @'
            Add-Type -TypeDefinition @"
            using System;
            using System.Runtime.InteropServices;
            public static class AuroraTimer {
                [DllImport("ntdll.dll", SetLastError = true)]
                public static extern int NtSetTimerResolution(uint DesiredResolution, [MarshalAs(UnmanagedType.U1)] bool SetResolution, out uint CurrentResolution);
            }
            "@
            $requested = 5000
            $current = 0
            [void][AuroraTimer]::NtSetTimerResolution($requested, $true, [ref]$current)
            try {
                while ($true) { Start-Sleep -Seconds 3600 }
            }
            finally {
                [void][AuroraTimer]::NtSetTimerResolution($requested, $false, [ref]$current)
            }
            '@
            Set-Content -LiteralPath $script -Value $content -Encoding UTF8
            $action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument ('-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "' + $script + '"')
            $trigger = New-ScheduledTaskTrigger -AtLogOn
            $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero) -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 1)
            Register-ScheduledTask -TaskName 'AuroraTimerResolution' -TaskPath '\AuroraTweaks\' -Action $action -Trigger $trigger -Settings $settings -RunLevel Highest -Force | Out-Null
            Start-ScheduledTask -TaskPath '\AuroraTweaks\' -TaskName 'AuroraTimerResolution'
            """;

        var undo = """
            $ErrorActionPreference = 'Stop'
            Stop-ScheduledTask -TaskName 'AuroraTimerResolution' -TaskPath '\AuroraTweaks\' -ErrorAction SilentlyContinue
            Unregister-ScheduledTask -TaskName 'AuroraTimerResolution' -TaskPath '\AuroraTweaks\' -Confirm:$false -ErrorAction SilentlyContinue
            Remove-Item -LiteralPath (Join-Path $env:LOCALAPPDATA 'AuroraTweaks\TimerResolution.ps1') -Force -ErrorAction SilentlyContinue
            exit 0
            """;

        await ctx.RunShellWithUndoAsync(apply, undo, 60, ct).ConfigureAwait(false);
    }

    protected override async Task<TweakState> ReadStateAsync(ApplyContext ctx, CancellationToken ct)
    {
        var enabled = await ctx.Tasks.GetEnabledAsync(TaskPath, TaskName, ct).ConfigureAwait(false);
        var hasRecord = await ctx.Runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false);
        var applied = enabled == true && hasRecord;
        return new TweakState(Id, applied, true, null, applied ? "Applied (timer holder task registered)" : "Not applied");
    }
}

public sealed class PerfDisableDynamicTickTweak : BaseOptimization
{
    public override string Key => "perf.disable-dynamic-tick";
    public override string Name => "Disable Dynamic Tick (BCD)";
    public override string ShortDescription => "Tells the Windows kernel to use a fixed periodic timer tick instead of stretching ticks while idle, which can steady frame pacing.";
    public override string Details =>
        """
        bcdedit.exe /set disabledynamictick yes
        Undo: bcdedit.exe /set disabledynamictick <previous value> when the value existed, otherwise bcdedit.exe /deletevalue disabledynamictick.
        This is a boot configuration change and requires a restart.
        """;
    public override TweakCategory Category => TweakCategory.Performance;
    public override RiskLevel Risk => RiskLevel.Risky;
    public override IReadOnlyList<string> Tags => ["Gaming", "Latency", "Timer", "Boot"];
    public override bool RequiresReboot => true;
    public override string? RiskNote =>
        "Turns off dynamic ticks at boot. On some laptops and desktops this can raise idle power, cause timer stalls, or interact badly with BitLocker and sleep. Only apply if you can recover with bcdedit if Windows will not start or boot loops. Reboot required.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var query = await ctx.Shell.RunAsync("bcdedit.exe /enum {current}", 30, ct).ConfigureAwait(false);
        var undo = "bcdedit.exe /deletevalue disabledynamictick";
        if (query.Success)
        {
            var match = Regex.Match(query.StdOut, @"disabledynamictick\s+(Yes|No)", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var previous = match.Groups[1].Value.Equals("Yes", StringComparison.OrdinalIgnoreCase) ? "yes" : "no";
                undo = $"bcdedit.exe /set disabledynamictick {previous}";
            }
        }

        await ctx.RunShellWithUndoAsync("bcdedit.exe /set disabledynamictick yes", undo, 30, ct).ConfigureAwait(false);
    }
}

public sealed class PerfDisableMemoryCompressionTweak : BaseOptimization
{
    public override string Key => "perf.disable-memory-compression";
    public override string Name => "Disable Windows Memory Compression";
    public override string ShortDescription => "Stops Windows from compressing pages in RAM with the CPU, trading some extra RAM use for fewer CPU stalls during games.";
    public override string Details =>
        """
        PowerShell: Disable-MMAgent -MemoryCompression
        Undo: Enable-MMAgent -MemoryCompression (only when compression was enabled before applying).
        A restart is required. Check the current state with (Get-MMAgent).MemoryCompression.
        """;
    public override TweakCategory Category => TweakCategory.Performance;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Memory", "CPU"];
    public override bool RequiresReboot => true;
    public override string? RiskNote =>
        "Turns off memory compression. Programs use more physical RAM, so 16 GB or more is recommended. On a low-memory PC this can cause stutter or heavy paging. Restart to apply.";
    public override TweakCondition? Condition =>
        TweakCondition.MinRam(16, "Recommended only with 16 GB RAM or more.");

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var query = await ctx.Shell.RunAsync("(Get-MMAgent).MemoryCompression", 30, ct).ConfigureAwait(false);
        var wasEnabled = true;
        if (query.Success && bool.TryParse(query.StdOut.Trim(), out var parsed))
            wasEnabled = parsed;
        await ctx.SetDataAsync("wasEnabledBefore", wasEnabled ? "true" : "false", ct).ConfigureAwait(false);

        if (!wasEnabled)
        {
            // Compression is already off. Record a no-op pair so the card can still be reverted cleanly.
            await ctx.RunShellWithUndoAsync(
                "Write-Output 'Memory compression was already disabled.'",
                "Write-Output 'Memory compression was already disabled before Aurora Tweaks.'",
                30, ct).ConfigureAwait(false);
            return;
        }

        await ctx.RunShellWithUndoAsync(
            "Disable-MMAgent -MemoryCompression -ErrorAction Stop",
            "Enable-MMAgent -MemoryCompression -ErrorAction Stop",
            30, ct).ConfigureAwait(false);
    }
}
