using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using Microsoft.Win32;

namespace AuroraTweaks.Core.Catalog;

/// <summary>Shared implementation for single-DWORD registry network tweaks.</summary>
public abstract class NetworkDwordTweakBase : BaseOptimization
{
    protected abstract RegistryHive Hive { get; }
    protected abstract string SubKey { get; }
    protected abstract string ValueName { get; }
    protected abstract int TargetValue { get; }

    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        ctx.SetRegistryDwordAsync(Hive, SubKey, ValueName, TargetValue, ct);

    protected override async Task<TweakState> ReadStateAsync(ApplyContext ctx, CancellationToken ct)
    {
        var current = ctx.Registry.GetDword(Hive, SubKey, ValueName);
        var applied = current == TargetValue && await ctx.Runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false);
        var status = applied
            ? $"Applied ({ValueName} = {TargetValue})"
            : current is null ? $"Not applied ({ValueName} is not set)" : $"Not applied ({ValueName} = {current})";
        return new TweakState(Id, applied, true, null, status);
    }
}

/// <summary>Shared implementation for DisabledComponents bitmask tweaks under Tcpip6\Parameters.</summary>
public abstract class NetworkIpv6MaskTweakBase : BaseOptimization
{
    private const string Tcpip6Parameters = @"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters";

    protected abstract int Mask { get; }
    protected virtual bool ReplaceAllBits => false;

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var current = ctx.Registry.GetDword(RegistryHive.LocalMachine, Tcpip6Parameters, "DisabledComponents") ?? 0;
        var target = ReplaceAllBits ? Mask : current | Mask;
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, Tcpip6Parameters, "DisabledComponents", target, ct).ConfigureAwait(false);
    }

    protected override async Task<TweakState> ReadStateAsync(ApplyContext ctx, CancellationToken ct)
    {
        var current = ctx.Registry.GetDword(RegistryHive.LocalMachine, Tcpip6Parameters, "DisabledComponents");
        var applied = (ReplaceAllBits ? current == Mask : current is not null && (current.Value & Mask) == Mask)
                      && await ctx.Runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false);
        var status = applied
            ? $"Applied (DisabledComponents = 0x{(current ?? 0):X2})"
            : current is null ? "Not applied (DisabledComponents is not set)" : $"Not applied (DisabledComponents = 0x{current:X2})";
        return new TweakState(Id, applied, true, null, status);
    }
}

// ====================================================================== TCP / IP registry

public sealed class DisableTcpTimestampsTweak : NetworkDwordTweakBase
{
    public override string Key => "net.tcp-timestamps-disable";
    public override string Name => "Disable TCP timestamps";
    public override string ShortDescription => "Stops TCP from adding timestamp options to packets while keeping window scaling enabled.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Tcp1323Opts = 1 (DWORD; bit 0 keeps window scaling, clears timestamps)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "Latency", "TCP"];
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
    protected override string ValueName => "Tcp1323Opts";
    protected override int TargetValue => 1;
}

public sealed class DisableTcpChimneyTweak : NetworkDwordTweakBase
{
    public override string Key => "net.tcp-chimney-disable";
    public override string Name => "Disable TCP chimney offload";
    public override string ShortDescription => "Turns off the legacy TCP chimney state that hands connections to a network adapter.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\EnableTCPChimney = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "TCP", "Latency"];
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
    protected override string ValueName => "EnableTCPChimney";
    protected override int TargetValue => 0;
}

public sealed class DisableTcpTaskOffloadTweak : NetworkDwordTweakBase
{
    public override string Key => "net.tcp-offload-disable";
    public override string Name => "Disable TCP/IP task offload";
    public override string ShortDescription => "Keeps TCP/IP processing on the CPU instead of offloading tasks to the network adapter.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\DisableTaskOffload = 1 (DWORD)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override string? RiskNote => "Offloading work to the NIC saves CPU time. Turning it off can raise CPU use during downloads, but can reduce latency spikes on buggy drivers.";
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "Latency", "TCP"];
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
    protected override string ValueName => "DisableTaskOffload";
    protected override int TargetValue => 1;
}

public sealed class DisableTcpRssTweak : NetworkDwordTweakBase
{
    public override string Key => "net.tcp-rss-disable";
    public override string Name => "Disable receive-side scaling (RSS)";
    public override string ShortDescription => "Forces network receive processing onto one CPU core instead of spreading it across cores.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\EnableRSS = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override string? RiskNote => "RSS spreads network load across CPU cores. Disabling it can lower peak throughput on fast links and is intended for latency experiments.";
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "Latency", "TCP"];
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
    protected override string ValueName => "EnableRSS";
    protected override int TargetValue => 0;
}

public sealed class DisableIcmpRedirectsTweak : NetworkDwordTweakBase
{
    public override string Key => "net.disable-icmp-redirects";
    public override string Name => "Disable ICMP redirects";
    public override string ShortDescription => "Stops Windows from changing its routes when an ICMP redirect packet arrives.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\EnableICMPRedirect = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "Security", "TCP"];
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
    protected override string ValueName => "EnableICMPRedirect";
    protected override int TargetValue => 0;
}

public sealed class DisableIpSourceRoutingTweak : NetworkDwordTweakBase
{
    public override string Key => "net.disable-source-routing";
    public override string Name => "Disable IP source routing";
    public override string ShortDescription => "Blocks source-routed IPv4 packets, a technique used to bypass network paths.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\DisableIPSourceRouting = 2 (DWORD; highest protection)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "Security", "TCP"];
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
    protected override string ValueName => "DisableIPSourceRouting";
    protected override int TargetValue => 2;
}

public sealed class DisableDeadGatewayDetectionTweak : NetworkDwordTweakBase
{
    public override string Key => "net.disable-dead-gateway-detect";
    public override string Name => "Disable dead gateway detection";
    public override string ShortDescription => "Stops TCP from switching to a backup gateway based on failed retransmissions.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\EnableDeadGWDetect = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override string? RiskNote => "With this off, Windows keeps using the current default gateway even when many retransmissions fail. Multi-gateway networks may fail over more slowly.";
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "TCP"];
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
    protected override string ValueName => "EnableDeadGWDetect";
    protected override int TargetValue => 0;
}

public sealed class DisableRouterDiscoveryTweak : NetworkDwordTweakBase
{
    public override string Key => "net.disable-router-discovery";
    public override string Name => "Disable router discovery";
    public override string ShortDescription => "Stops Windows from listening for ICMP router discovery advertisements.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\EnableRouterDiscovery = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "Security", "TCP"];
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
    protected override string ValueName => "EnableRouterDiscovery";
    protected override int TargetValue => 0;
}

public sealed class SetDefaultTtlTweak : NetworkDwordTweakBase
{
    public override string Key => "net.default-ttl-64";
    public override string Name => "Set default packet TTL to 64";
    public override string ShortDescription => "Sets a consistent starting hop limit for locally sent packets.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\DefaultTTL = 64 (DWORD)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "TCP"];
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
    protected override string ValueName => "DefaultTTL";
    protected override int TargetValue => 64;
}

public sealed class EphemeralPortRangeTweak : BaseOptimization
{
    private const string TcpipParameters = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";

    public override string Key => "net.ephemeral-port-range";
    public override string Name => "Expand ephemeral port range";
    public override string ShortDescription => "Raises the outbound port ceiling and shortens TIME_WAIT so busy connections are released sooner.";
    public override string Details =>
        @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\MaxUserPort = 65534 (DWORD)" + "\n" +
        @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\TcpTimedWaitDelay = 30 (DWORD)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "TCP", "Ports"];
    public override bool RequiresReboot => true;

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, TcpipParameters, "MaxUserPort", 65534, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, TcpipParameters, "TcpTimedWaitDelay", 30, ct).ConfigureAwait(false);
    }

    protected override async Task<TweakState> ReadStateAsync(ApplyContext ctx, CancellationToken ct)
    {
        var ports = ctx.Registry.GetDword(RegistryHive.LocalMachine, TcpipParameters, "MaxUserPort");
        var wait = ctx.Registry.GetDword(RegistryHive.LocalMachine, TcpipParameters, "TcpTimedWaitDelay");
        var applied = ports == 65534 && wait == 30 && await ctx.Runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false);
        return new TweakState(Id, applied, true, null, applied
            ? "Applied (MaxUserPort = 65534, TcpTimedWaitDelay = 30)"
            : $"Not applied (MaxUserPort = {ports?.ToString() ?? "default"}, TcpTimedWaitDelay = {wait?.ToString() ?? "default"})");
    }
}

public sealed class DisablePmtuBlackHoleDetectionTweak : BaseOptimization
{
    private const string TcpipParameters = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";

    public override string Key => "net.pmtu-settings";
    public override string Name => "Enable PMTU discovery, disable black-hole detection";
    public override string ShortDescription => "Lets TCP find the largest packet size on the path instead of guessing or reducing it.";
    public override string Details =>
        @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\EnablePMTUDiscovery = 1 (DWORD)" + "\n" +
        @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\EnablePMTUBHDetect = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "TCP"];
    public override bool RequiresReboot => true;

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, TcpipParameters, "EnablePMTUDiscovery", 1, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, TcpipParameters, "EnablePMTUBHDetect", 0, ct).ConfigureAwait(false);
    }

    protected override async Task<TweakState> ReadStateAsync(ApplyContext ctx, CancellationToken ct)
    {
        var discovery = ctx.Registry.GetDword(RegistryHive.LocalMachine, TcpipParameters, "EnablePMTUDiscovery");
        var blackHole = ctx.Registry.GetDword(RegistryHive.LocalMachine, TcpipParameters, "EnablePMTUBHDetect");
        var applied = discovery == 1 && blackHole == 0 && await ctx.Runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false);
        return new TweakState(Id, applied, true, null, applied ? "Applied" : "Not applied");
    }
}

// ====================================================================== IPv6 / tunnel components

public sealed class DisableTeredoTweak : NetworkIpv6MaskTweakBase
{
    public override string Key => "net.disable-teredo";
    public override string Name => "Disable Teredo tunnel";
    public override string ShortDescription => "Turns off the Teredo IPv6-over-UDP tunnel adapter.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters\DisabledComponents |= 0x02 (DWORD; Teredo disabled)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "IPv6", "Security", "Gaming"];
    public override bool RequiresReboot => true;
    protected override int Mask => 0x02;
}

public sealed class Disable6To4Tweak : NetworkIpv6MaskTweakBase
{
    public override string Key => "net.disable-6to4";
    public override string Name => "Disable 6to4 relay";
    public override string ShortDescription => "Turns off the 6to4 IPv6 transition adapter.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters\DisabledComponents |= 0x04 (DWORD; 6to4 disabled)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "IPv6", "Security"];
    public override bool RequiresReboot => true;
    protected override int Mask => 0x04;
}

public sealed class DisableIsatapTweak : NetworkIpv6MaskTweakBase
{
    public override string Key => "net.disable-isatap";
    public override string Name => "Disable ISATAP";
    public override string ShortDescription => "Turns off the Intra-Site Automatic Tunnel Addressing Protocol adapter.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters\DisabledComponents |= 0x08 (DWORD; ISATAP disabled)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "IPv6", "Security"];
    public override bool RequiresReboot => true;
    protected override int Mask => 0x08;
}

public sealed class DisableIpv6Tweak : NetworkIpv6MaskTweakBase
{
    public override string Key => "net.disable-ipv6";
    public override string Name => "Disable IPv6";
    public override string ShortDescription => "Disables IPv6 and all IPv6 transition technologies on this PC.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters\DisabledComponents = 0xFF (DWORD; all IPv6 except loopback disabled)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Risky;
    public override string? RiskNote => "Disabling IPv6 can break IPv6-only networks, some VPNs, Xbox networking, and services that prefer IPv6. Microsoft does not recommend disabling IPv6. The original mask is restored on revert.";
    public override IReadOnlyList<string> Tags => ["Network", "IPv6", "Gaming"];
    public override bool RequiresReboot => true;
    protected override int Mask => 0xFF;
    protected override bool ReplaceAllBits => true;
}

// ====================================================================== name resolution / privacy

public sealed class DisableLlmnrTweak : NetworkDwordTweakBase
{
    public override string Key => "net.disable-llmnr";
    public override string Name => "Disable LLMNR";
    public override string ShortDescription => "Stops multicast name lookups on the local network that can be spoofed or leak names.";
    public override string Details => @"HKLM\SOFTWARE\Policies\Microsoft\Windows NT\DNSClient\EnableMulticast = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "DNS", "Security", "Privacy"];
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SOFTWARE\Policies\Microsoft\Windows NT\DNSClient";
    protected override string ValueName => "EnableMulticast";
    protected override int TargetValue => 0;
}

public sealed class DisableMdnsTweak : NetworkDwordTweakBase
{
    public override string Key => "net.disable-mdns";
    public override string Name => "Disable mDNS responder";
    public override string ShortDescription => "Stops the DNS Client service from answering multicast .local name queries.";
    public override string Details => @"HKLM\SYSTEM\CurrentControlSet\Services\Dnscache\Parameters\EnableMDNS = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "DNS", "Privacy"];
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SYSTEM\CurrentControlSet\Services\Dnscache\Parameters";
    protected override string ValueName => "EnableMDNS";
    protected override int TargetValue => 0;
}

public sealed class DisableSmartNameResolutionTweak : NetworkDwordTweakBase
{
    public override string Key => "net.disable-smart-name-resolution";
    public override string Name => "Disable smart multi-homed name resolution";
    public override string ShortDescription => "Sends DNS queries on all adapters at once only to the fastest reply, which can leak names.";
    public override string Details => @"HKLM\SOFTWARE\Policies\Microsoft\Windows NT\DNSClient\DisableSmartNameResolution = 1 (DWORD)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "DNS", "Privacy", "Security"];
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SOFTWARE\Policies\Microsoft\Windows NT\DNSClient";
    protected override string ValueName => "DisableSmartNameResolution";
    protected override int TargetValue => 1;
}

public sealed class DisableWpadTweak : NetworkDwordTweakBase
{
    public override string Key => "net.disable-wpad";
    public override string Name => "Disable WPAD auto-proxy discovery";
    public override string ShortDescription => "Stops WinHTTP from searching the local network for a proxy configuration file.";
    public override string Details => @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Internet Settings\WinHttp\DisableWpad = 1 (DWORD)";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "Privacy", "Security", "Proxy"];
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SOFTWARE\Microsoft\Windows\CurrentVersion\Internet Settings\WinHttp";
    protected override string ValueName => "DisableWpad";
    protected override int TargetValue => 1;
}

// ====================================================================== shell-backed: Nagle, NetBIOS, DNS

public sealed class DisableNagleTweak : BaseOptimization
{
    private const string ApplyScript =
        "$keys = @(Get-ChildItem 'HKLM:\\SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces' -ErrorAction SilentlyContinue); " +
        "if ($keys.Count -eq 0) { Write-Error 'No TCP/IP interface keys were found.'; exit 1 }; " +
        "$keys | ForEach-Object { $p = $_.PSPath; " +
        "New-ItemProperty -Path $p -Name TcpAckFrequency -Value 1 -PropertyType DWord -Force | Out-Null; " +
        "New-ItemProperty -Path $p -Name TCPNoDelay -Value 1 -PropertyType DWord -Force | Out-Null; " +
        "New-ItemProperty -Path $p -Name TcpDelAckTicks -Value 0 -PropertyType DWord -Force | Out-Null }";

    public override string Key => "net.nagle-disable";
    public override string Name => "Disable Nagle's algorithm";
    public override string ShortDescription => "Sends small game packets right away instead of waiting to bundle them with later data.";
    public override string Details =>
        "PowerShell: for each key under HKLM\\SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces:" + "\n" +
        "TcpAckFrequency = 1 (DWORD), TCPNoDelay = 1 (DWORD), TcpDelAckTicks = 0 (DWORD)" + "\n" +
        "Disable-Nagle apply command: New-ItemProperty -Path <interface> -Name TCPNoDelay -Value 1 -PropertyType DWord -Force";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "Latency", "TCP"];
    public override bool RequiresReboot => true;

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var undo = await NetworkTweakShell.CaptureNagleUndoAsync(ctx, ct).ConfigureAwait(false);
        await ctx.RunShellWithUndoAsync(ApplyScript, undo, 60, ct).ConfigureAwait(false);
    }
}

public sealed class DisableNetBiosOverTcpIpTweak : BaseOptimization
{
    private const string ApplyScript =
        "$keys = @(Get-ChildItem 'HKLM:\\SYSTEM\\CurrentControlSet\\Services\\NetBT\\Parameters\\Interfaces' -ErrorAction SilentlyContinue); " +
        "if ($keys.Count -eq 0) { Write-Error 'No NetBIOS interface keys were found.'; exit 1 }; " +
        "$keys | ForEach-Object { New-ItemProperty -Path $_.PSPath -Name NetbiosOptions -Value 2 -PropertyType DWord -Force | Out-Null }";

    public override string Key => "net.netbios-disable";
    public override string Name => "Disable NetBIOS over TCP/IP";
    public override string ShortDescription => "Stops legacy NetBIOS name broadcasts and session traffic on all adapters.";
    public override string Details =>
        "PowerShell: for each key under HKLM\\SYSTEM\\CurrentControlSet\\Services\\NetBT\\Parameters\\Interfaces:" + "\n" +
        "NetbiosOptions = 2 (DWORD; Disabled)" + "\n" +
        "Apply command: New-ItemProperty -Path <interface> -Name NetbiosOptions -Value 2 -PropertyType DWord -Force";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override string? RiskNote => "Old file-sharing apps and some LAN games find PCs by NetBIOS name. Turn this off only if your network uses DNS or IP addresses. Original per-adapter values are restored on revert.";
    public override IReadOnlyList<string> Tags => ["Network", "Security", "LAN"];
    public override bool RequiresReboot => true;

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var undo = await NetworkTweakShell.CaptureNetBiosUndoAsync(ctx, ct).ConfigureAwait(false);
        await ctx.RunShellWithUndoAsync(ApplyScript, undo, 60, ct).ConfigureAwait(false);
    }
}

public sealed class CloudflareDnsTweak : BaseOptimization
{
    public override string Key => "net.dns-cloudflare";
    public override string Name => "Set DNS to Cloudflare";
    public override string ShortDescription => "Points active physical adapters at Cloudflare's public DNS resolver.";
    public override string Details =>
        "PowerShell: Set-DnsClientServerAddress -InterfaceAlias <active adapter> -ServerAddresses @('1.1.1.1','1.0.0.1')" + "\n" +
        "Previous per-adapter DNS servers are captured and restored on revert.";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "DNS", "Gaming", "Latency"];
    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        NetworkTweakShell.ApplyDnsPresetAsync(ctx, ["1.1.1.1", "1.0.0.1"], ct);
}

public sealed class GoogleDnsTweak : BaseOptimization
{
    public override string Key => "net.dns-google";
    public override string Name => "Set DNS to Google";
    public override string ShortDescription => "Points active physical adapters at Google Public DNS.";
    public override string Details =>
        "PowerShell: Set-DnsClientServerAddress -InterfaceAlias <active adapter> -ServerAddresses @('8.8.8.8','8.8.4.4')" + "\n" +
        "Previous per-adapter DNS servers are captured and restored on revert.";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "DNS", "Gaming", "Latency"];
    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        NetworkTweakShell.ApplyDnsPresetAsync(ctx, ["8.8.8.8", "8.8.4.4"], ct);
}

public sealed class Quad9DnsTweak : BaseOptimization
{
    public override string Key => "net.dns-quad9";
    public override string Name => "Set DNS to Quad9";
    public override string ShortDescription => "Points active physical adapters at Quad9's security-filtered DNS resolver.";
    public override string Details =>
        "PowerShell: Set-DnsClientServerAddress -InterfaceAlias <active adapter> -ServerAddresses @('9.9.9.9','149.112.112.112')" + "\n" +
        "Previous per-adapter DNS servers are captured and restored on revert.";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "DNS", "Security"];
    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        NetworkTweakShell.ApplyDnsPresetAsync(ctx, ["9.9.9.9", "149.112.112.112"], ct);
}

// ====================================================================== shell-backed: global TCP settings

public sealed class DisableTcpAutotuningTweak : BaseOptimization
{
    public override string Key => "net.tcp-window-autotuning-off";
    public override string Name => "Disable TCP receive-window auto-tuning";
    public override string ShortDescription => "Fixes the receive window instead of growing it, which can cut bufferbloat on slow links.";
    public override string Details =>
        "netsh int tcp set global autotuninglevel=disabled" + "\n" +
        "Revert runs: netsh int tcp set global autotuninglevel=<captured level>";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override string? RiskNote => "A fixed receive window can lower download speed on fast or high-latency links. Use this only when latency under load matters more than peak throughput.";
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "Latency", "Bufferbloat", "TCP"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var original = await NetworkTweakShell.CaptureTcpSettingAsync(ctx, "AutoTuningLevelLocal", "normal", ct).ConfigureAwait(false);
        var undo = $"netsh int tcp set global autotuninglevel={NetworkTweakShell.ToNetshValue(original)}";
        await ctx.RunShellWithUndoAsync("netsh int tcp set global autotuninglevel=disabled", undo, 30, ct).ConfigureAwait(false);
    }
}

public sealed class DisableTcpHeuristicsTweak : BaseOptimization
{
    public override string Key => "net.tcp-heuristics-disable";
    public override string Name => "Disable TCP window-scaling heuristics";
    public override string ShortDescription => "Stops Windows from overriding window scaling when it sees unusual gateway behavior.";
    public override string Details =>
        "netsh int tcp set global heuristics=disabled" + "\n" +
        "Revert runs: netsh int tcp set global heuristics=<captured state>";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "Latency", "TCP"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var original = await NetworkTweakShell.CaptureTcpSettingAsync(ctx, "ScalingHeuristics", "disabled", ct).ConfigureAwait(false);
        var undo = $"netsh int tcp set global heuristics={NetworkTweakShell.ToNetshValue(original)}";
        await ctx.RunShellWithUndoAsync("netsh int tcp set global heuristics=disabled", undo, 30, ct).ConfigureAwait(false);
    }
}

public sealed class DisableTcpEcnTweak : BaseOptimization
{
    public override string Key => "net.tcp-ecn-disable";
    public override string Name => "Disable ECN capability negotiation";
    public override string ShortDescription => "Stops TCP from negotiating Explicit Congestion Notification with peers.";
    public override string Details =>
        "netsh int tcp set global ecncapability=disabled" + "\n" +
        "Revert runs: netsh int tcp set global ecncapability=<captured state>";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "Latency", "TCP"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var original = await NetworkTweakShell.CaptureTcpSettingAsync(ctx, "EcnCapability", "disabled", ct).ConfigureAwait(false);
        var undo = $"netsh int tcp set global ecncapability={NetworkTweakShell.ToNetshValue(original)}";
        await ctx.RunShellWithUndoAsync("netsh int tcp set global ecncapability=disabled", undo, 30, ct).ConfigureAwait(false);
    }
}

public sealed class UseBbr2CongestionProviderTweak : BaseOptimization
{
    public override string Key => "net.tcp-bbr2";
    public override string Name => "Use BBR2 congestion control";
    public override string ShortDescription => "Switches the Internet TCP template from CUBIC to BBR2 for better throughput on lossy links.";
    public override string Details =>
        "netsh int tcp set supplemental template=internet congestionprovider=bbr2" + "\n" +
        "Revert runs: netsh int tcp set supplemental template=internet congestionprovider=<captured provider>";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override string? RiskNote => "BBR2 must be supported by your Windows build and NIC drivers. Apply fails cleanly when it is not. BBR2 can use more CPU and does not suit every link.";
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "Latency", "Throughput", "TCP"];
    public override TweakCondition? Condition => TweakCondition.WindowsBuildAtLeast(19041, "Requires Windows 10 version 2004 (build 19041) or newer for BBR2.");

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var original = await NetworkTweakShell.CaptureTcpSettingAsync(ctx, "CongestionProvider", "CUBIC", ct).ConfigureAwait(false);
        var undo = $"netsh int tcp set supplemental template=internet congestionprovider={NetworkTweakShell.ToNetshValue(original)}";
        await ctx.RunShellWithUndoAsync("netsh int tcp set supplemental template=internet congestionprovider=bbr2", undo, 30, ct).ConfigureAwait(false);
    }
}

public sealed class LowerInitialRtoTweak : BaseOptimization
{
    public override string Key => "net.tcp-initial-rto";
    public override string Name => "Lower TCP initial retransmission timeout";
    public override string ShortDescription => "Uses a 1 second initial RTO so lost packets are noticed faster.";
    public override string Details =>
        "netsh int tcp set supplemental template=internet initialrto=1000" + "\n" +
        "Revert runs: netsh int tcp set supplemental template=internet initialrto=<captured value>";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override string? RiskNote => "A shorter initial RTO can cause extra retransmits on high-latency or lossy links. If Windows does not report the old value, revert uses 3000 ms.";
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "Latency", "TCP"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var original = await NetworkTweakShell.CaptureInitialRtoAsync(ctx, ct).ConfigureAwait(false);
        var undo = $"netsh int tcp set supplemental template=internet initialrto={original}";
        await ctx.RunShellWithUndoAsync("netsh int tcp set supplemental template=internet initialrto=1000", undo, 30, ct).ConfigureAwait(false);
    }
}

// ====================================================================== shell-backed: adapter offloads

public sealed class DisableLargeSendOffloadTweak : BaseOptimization
{
    public override string Key => "net.lso-disable";
    public override string Name => "Disable Large Send Offload (LSO)";
    public override string ShortDescription => "Stops the network adapter from splitting large sends into packets in hardware.";
    public override string Details =>
        "PowerShell: Get-NetAdapter -Physical + Get-NetAdapterLso, then Disable-NetAdapterLso -Name <adapter> -Confirm:$false for each active adapter that had LSO enabled" + "\n" +
        "Revert runs: Enable-NetAdapterLso -Name <the same adapters> -Confirm:$false";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override string? RiskNote => "LSO reduces CPU load and can raise peak throughput. Turning it off can smooth latency on some NICs. Revert re-enables LSO only on the adapters that had it enabled before this tweak.";
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "Latency", "Adapter"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var names = await NetworkTweakShell.CaptureAdaptersWithFeatureAsync(ctx,
            "$l = Get-NetAdapterLso -Name $n.Name -ErrorAction SilentlyContinue; " +
            "if ($l -and @($l.PSObject.Properties | Where-Object { $_.Name -in @('IPv4Enabled','IPv6Enabled','V1IPv4Enabled') -and $_.Value -eq $true }).Count -gt 0) { $out += $n.Name }", ct).ConfigureAwait(false);
        if (names.Count == 0)
            throw new InvalidOperationException("No active physical adapter has Large Send Offload enabled.");

        var apply = NetworkTweakShell.ForEachAdapter(names, "Disable-NetAdapterLso", "-Confirm:$false -ErrorAction Stop");
        var undo = NetworkTweakShell.ForEachAdapter(names, "Enable-NetAdapterLso", "-Confirm:$false -ErrorAction SilentlyContinue");
        await ctx.RunShellWithUndoAsync(apply, undo, 60, ct).ConfigureAwait(false);
    }
}

public sealed class DisableReceiveSegmentCoalescingTweak : BaseOptimization
{
    public override string Key => "net.rsc-disable";
    public override string Name => "Disable Receive Segment Coalescing (RSC)";
    public override string ShortDescription => "Stops the adapter from merging incoming packets before the CPU sees them.";
    public override string Details =>
        "PowerShell: Get-NetAdapter -Physical + Get-NetAdapterRsc, then Disable-NetAdapterRsc -Name <adapter> -IPv4 -IPv6 -Confirm:$false for each active adapter that had RSC enabled" + "\n" +
        "Revert runs: Enable-NetAdapterRsc -Name <the same adapters> -IPv4 -IPv6 -Confirm:$false";
    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override string? RiskNote => "RSC lowers CPU use during downloads. Disabling it can reduce latency spikes at the cost of more CPU work. Revert re-enables RSC only on adapters that had IPv4 or IPv6 RSC enabled before this tweak.";
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "Latency", "Adapter"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var names = await NetworkTweakShell.CaptureAdaptersWithFeatureAsync(ctx,
            "$r = Get-NetAdapterRsc -Name $n.Name -ErrorAction SilentlyContinue; " +
            "if ($r -and @($r.PSObject.Properties | Where-Object { $_.Name -in @('IPv4Enabled','IPv6Enabled') -and $_.Value -eq $true }).Count -gt 0) { $out += $n.Name }", ct).ConfigureAwait(false);
        if (names.Count == 0)
            throw new InvalidOperationException("No active physical adapter has Receive Segment Coalescing enabled.");

        var apply = NetworkTweakShell.ForEachAdapter(names, "Disable-NetAdapterRsc", "-IPv4 -IPv6 -Confirm:$false -ErrorAction Stop");
        var undo = NetworkTweakShell.ForEachAdapter(names, "Enable-NetAdapterRsc", "-IPv4 -IPv6 -Confirm:$false -ErrorAction SilentlyContinue");
        await ctx.RunShellWithUndoAsync(apply, undo, 60, ct).ConfigureAwait(false);
    }
}

// ====================================================================== QoS / DSCP 46

/// <summary>Shared implementation for per-application DSCP 46 (Expedited Forwarding) QoS policies.</summary>
public abstract class QosDscp46TweakBase : BaseOptimization
{
    protected abstract string PolicyName { get; }
    protected abstract string ExecutableName { get; }

    public override TweakCategory Category => TweakCategory.Network;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Network", "Gaming", "QoS", "DSCP", "Latency"];
    public override string Details =>
        $"PowerShell: New-NetQosPolicy -Name '{PolicyName}' -AppPathNameMatchCondition '{ExecutableName}' -DSCPAction 46 -NetworkProfile All -PolicyStore PersistentStore" + "\n" +
        $"Pre-check: fails without changes if a policy named '{PolicyName}' already exists" + "\n" +
        $"Revert runs: Remove-NetQosPolicy -Name '{PolicyName}' -PolicyStore PersistentStore -Confirm:$false";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        // Never overwrite or later remove a policy that existed before this tweak. The undo step is
        // recorded only after this pre-check confirms the name is free.
        var check = await ctx.Shell.RunAsync(
            $"if (Get-NetQosPolicy -Name {NetworkTweakShell.PsQuotePublic(PolicyName)} -PolicyStore PersistentStore -ErrorAction SilentlyContinue) {{ 'EXISTS' }} else {{ 'MISSING' }}",
            30, ct).ConfigureAwait(false);
        if (!check.Success)
            throw new InvalidOperationException("Could not check existing QoS policies: " + FirstLine(check.Combined));
        if (check.StdOut.Contains("EXISTS", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"A QoS policy named '{PolicyName}' already exists. Aurora leaves it untouched; remove it first if you want this tweak to manage it.");

        await ctx.RunShellWithUndoAsync(
            NetworkTweakShell.BuildQosApplyCommand(PolicyName, ExecutableName),
            NetworkTweakShell.BuildQosUndoCommand(PolicyName),
            60, ct).ConfigureAwait(false);
    }

    private static string FirstLine(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "unknown error";
        var line = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? text;
        return line.Length > 220 ? line[..220] + "…" : line.Trim();
    }
}

public sealed class FortniteDscp46QosTweak : QosDscp46TweakBase
{
    public override string Key => "net.qos-dscp46-fortnite";
    public override string Name => "Mark Fortnite traffic DSCP 46";
    public override string ShortDescription => "Adds a QoS policy that tags Fortnite game traffic for priority queuing on routers that honor DSCP.";
    public override string? RiskNote => null;
    protected override string PolicyName => "Aurora-DSCP46-Fortnite";
    protected override string ExecutableName => "FortniteClient-Win64-Shipping.exe";
}

public sealed class ValorantDscp46QosTweak : QosDscp46TweakBase
{
    public override string Key => "net.qos-dscp46-valorant";
    public override string Name => "Mark VALORANT traffic DSCP 46";
    public override string ShortDescription => "Adds a QoS policy that tags VALORANT game traffic for priority queuing on routers that honor DSCP.";
    public override string? RiskNote => null;
    protected override string PolicyName => "Aurora-DSCP46-VALORANT";
    protected override string ExecutableName => "VALORANT-Win64-Shipping.exe";
}

public sealed class Cs2Dscp46QosTweak : QosDscp46TweakBase
{
    public override string Key => "net.qos-dscp46-cs2";
    public override string Name => "Mark CS2 traffic DSCP 46";
    public override string ShortDescription => "Adds a QoS policy that tags Counter-Strike 2 game traffic for priority queuing on routers that honor DSCP.";
    public override string? RiskNote => null;
    protected override string PolicyName => "Aurora-DSCP46-CS2";
    protected override string ExecutableName => "cs2.exe";
}

// ====================================================================== shared shell helpers

internal static class NetworkTweakShell
{
    /// <summary>Returns active physical adapter names where the supplied per-adapter probe finds the feature enabled.</summary>
    public static async Task<List<string>> CaptureAdaptersWithFeatureAsync(ApplyContext ctx, string perAdapterProbe, CancellationToken ct)
    {
        var command =
            "$out = @(); $adapters = @(Get-NetAdapter -Physical -ErrorAction Stop | Where-Object { $_.Status -eq 'Up' }); " +
            "if ($adapters.Count -eq 0) { Write-Error 'No active physical network adapters were found.'; exit 1 }; " +
            "foreach ($n in $adapters) { try { " + perAdapterProbe + " } catch {} }; $out -join \"|\"";
        var result = await ctx.Shell.RunAsync(command, 45, ct).ConfigureAwait(false);
        if (!result.Success)
            throw new InvalidOperationException("Could not read adapter state: " + (string.IsNullOrWhiteSpace(result.Combined) ? "unknown error" : result.Combined.Split('\n')[0].Trim()));
        return result.StdOut.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static string ForEachAdapter(IReadOnlyList<string> adapterNames, string verb, string arguments)
    {
        var list = string.Join(",", adapterNames.Select(PsQuote));
        return $"$names = @({list}); foreach ($n in $names) {{ {verb} -Name $n {arguments} }}; exit 0";
    }

    private const string InterfacesRegPath = @"HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces";
    private const string NetBiosRegPath = @"HKLM:\SYSTEM\CurrentControlSet\Services\NetBT\Parameters\Interfaces";

    public static async Task ApplyDnsPresetAsync(ApplyContext ctx, IReadOnlyList<string> servers, CancellationToken ct)
    {
        var undo = await CaptureDnsUndoAsync(ctx, ct).ConfigureAwait(false);
        await ctx.RunShellWithUndoAsync(BuildDnsApplyCommand(servers), undo, 60, ct).ConfigureAwait(false);
    }

    public static string BuildDnsApplyCommand(IReadOnlyList<string> servers)
    {
        var list = string.Join(",", servers.Select(PsQuote));
        return "$a = @(Get-NetAdapter -Physical -ErrorAction SilentlyContinue | Where-Object { $_.Status -eq 'Up' }); " +
               "if ($a.Count -eq 0) { Write-Error 'No active physical network adapter was found.'; exit 1 }; " +
               $"foreach ($n in $a) {{ Set-DnsClientServerAddress -InterfaceAlias $n.Name -ServerAddresses @({list}) -ErrorAction Stop }}";
    }

    public static async Task<string> CaptureDnsUndoAsync(ApplyContext ctx, CancellationToken ct)
    {
        const string script =
            "$rows = @(); Get-NetAdapter -Physical -ErrorAction SilentlyContinue | Where-Object { $_.Status -eq 'Up' } | ForEach-Object { " +
            "$s = @(Get-DnsClientServerAddress -InterfaceAlias $_.Name -AddressFamily IPv4 -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty ServerAddresses); " +
            "$rows += [pscustomobject]@{ Name = $_.Name; Servers = $s } }; if ($rows.Count -eq 0) { '[]' } else { $rows | ConvertTo-Json -Compress -Depth 4 }";
        var result = await ctx.Shell.RunAsync(script, 45, ct).ConfigureAwait(false);
        var undo = new StringBuilder();
        var count = 0;

        if (result.Success && TryParseItems(result.StdOut, out var items))
        {
            foreach (var item in items)
            {
                var name = GetString(item, "Name");
                if (string.IsNullOrWhiteSpace(name)) continue;
                var servers = GetStringArray(item, "Servers");
                count++;
                if (servers.Count > 0)
                {
                    var list = string.Join(",", servers.Select(PsQuote));
                    undo.Append($"Set-DnsClientServerAddress -InterfaceAlias {PsQuote(name)} -ServerAddresses @({list}) -ErrorAction SilentlyContinue; ");
                }
                else
                {
                    undo.Append($"Set-DnsClientServerAddress -InterfaceAlias {PsQuote(name)} -ResetServerAddresses -ErrorAction SilentlyContinue; ");
                }
            }
        }

        if (count == 0)
        {
            // Unknown previous state: fall back to DHCP-provided DNS on active adapters.
            undo.Append("Get-NetAdapter -Physical -ErrorAction SilentlyContinue | ForEach-Object { Set-DnsClientServerAddress -InterfaceAlias $_.Name -ResetServerAddresses -ErrorAction SilentlyContinue }");
        }
        return undo.ToString();
    }

    public static async Task<string> CaptureNagleUndoAsync(ApplyContext ctx, CancellationToken ct)
    {
        const string script =
            "$items = @(); Get-ChildItem 'HKLM:\\SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces' -ErrorAction SilentlyContinue | ForEach-Object { " +
            "$p = Get-ItemProperty -Path $_.PSPath -ErrorAction SilentlyContinue; if ($null -ne $p) { $items += [pscustomobject]@{ " +
            "Name = $_.PSChildName; Ack = $p.TcpAckFrequency; NoDelay = $p.TCPNoDelay; Ticks = $p.TcpDelAckTicks } } }; " +
            "if ($items.Count -eq 0) { '[]' } else { $items | ConvertTo-Json -Compress -Depth 3 }";
        var result = await ctx.Shell.RunAsync(script, 45, ct).ConfigureAwait(false);
        var undo = new StringBuilder();
        var count = 0;

        if (result.Success && TryParseItems(result.StdOut, out var items))
        {
            foreach (var item in items)
            {
                var name = GetString(item, "Name");
                if (string.IsNullOrWhiteSpace(name)) continue;
                count++;
                var path = PsQuote($@"{InterfacesRegPath}\{name}");
                AppendDwordRestore(undo, path, "TcpAckFrequency", GetNumericText(item, "Ack"));
                AppendDwordRestore(undo, path, "TCPNoDelay", GetNumericText(item, "NoDelay"));
                AppendDwordRestore(undo, path, "TcpDelAckTicks", GetNumericText(item, "Ticks"));
            }
        }

        if (count == 0)
        {
            undo.Append($"Get-ChildItem {PsQuote(InterfacesRegPath)} -ErrorAction SilentlyContinue | ForEach-Object {{ " +
                        "Remove-ItemProperty -Path $_.PSPath -Name TcpAckFrequency,TCPNoDelay,TcpDelAckTicks -ErrorAction SilentlyContinue }");
        }
        return undo.ToString();
    }

    public static async Task<string> CaptureNetBiosUndoAsync(ApplyContext ctx, CancellationToken ct)
    {
        const string script =
            "$items = @(); Get-ChildItem 'HKLM:\\SYSTEM\\CurrentControlSet\\Services\\NetBT\\Parameters\\Interfaces' -ErrorAction SilentlyContinue | ForEach-Object { " +
            "$p = Get-ItemProperty -Path $_.PSPath -ErrorAction SilentlyContinue; if ($null -ne $p) { $items += [pscustomobject]@{ " +
            "Name = $_.PSChildName; Value = $p.NetbiosOptions } } }; " +
            "if ($items.Count -eq 0) { '[]' } else { $items | ConvertTo-Json -Compress -Depth 3 }";
        var result = await ctx.Shell.RunAsync(script, 45, ct).ConfigureAwait(false);
        var undo = new StringBuilder();
        var count = 0;

        if (result.Success && TryParseItems(result.StdOut, out var items))
        {
            foreach (var item in items)
            {
                var name = GetString(item, "Name");
                if (string.IsNullOrWhiteSpace(name)) continue;
                count++;
                var path = PsQuote($@"{NetBiosRegPath}\{name}");
                AppendDwordRestore(undo, path, "NetbiosOptions", GetNumericText(item, "Value"));
            }
        }

        if (count == 0)
        {
            undo.Append($"Get-ChildItem {PsQuote(NetBiosRegPath)} -ErrorAction SilentlyContinue | ForEach-Object {{ " +
                        "Remove-ItemProperty -Path $_.PSPath -Name NetbiosOptions -ErrorAction SilentlyContinue }");
        }
        return undo.ToString();
    }

    public static async Task<string> CaptureTcpSettingAsync(ApplyContext ctx, string propertyName, string fallback, CancellationToken ct)
    {
        var script = $"(Get-NetTCPSetting -SettingName Internet -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty {propertyName})";
        var result = await ctx.Shell.RunAsync(script, 30, ct).ConfigureAwait(false);
        var value = result.Success ? FirstNonEmptyLine(result.StdOut) : null;
        if (string.IsNullOrWhiteSpace(value) || value.Length > 40 || value.Any(char.IsWhiteSpace)) return fallback;
        return value;
    }

    public static async Task<string> CaptureInitialRtoAsync(ApplyContext ctx, CancellationToken ct)
    {
        var result = await ctx.Shell.RunAsync("netsh int tcp show supplemental template=internet", 30, ct).ConfigureAwait(false);
        if (result.Success)
        {
            // English Windows prints "Initial Rto : 3000". Other locales fall back to the Windows default.
            var match = Regex.Match(result.StdOut, @"(?im)^\s*Initial\s*Rto\s*:\s*(\d+)");
            if (match.Success && int.TryParse(match.Groups[1].Value, out var value) && value is >= 300 and <= 3000)
                return value.ToString();
        }
        return "3000";
    }

    public static string BuildQosApplyCommand(string policyName, string executableName) =>
        $"New-NetQosPolicy -Name {PsQuote(policyName)} -AppPathNameMatchCondition {PsQuote(executableName)} " +
        "-DSCPAction 46 -NetworkProfile All -PolicyStore PersistentStore -ErrorAction Stop | Out-Null";

    public static string BuildQosUndoCommand(string policyName) =>
        $"Remove-NetQosPolicy -Name {PsQuote(policyName)} -PolicyStore PersistentStore -Confirm:$false -ErrorAction SilentlyContinue";

    public static string ToNetshValue(string value)
    {
        var chars = value.Trim().Where(c => char.IsLetterOrDigit(c)).Select(char.ToLowerInvariant).ToArray();
        return chars.Length == 0 ? "normal" : new string(chars);
    }

    private static void AppendDwordRestore(StringBuilder undo, string path, string valueName, string? previousValue)
    {
        if (previousValue is not null)
            undo.Append($"New-ItemProperty -Path {path} -Name {PsQuote(valueName)} -Value {previousValue} -PropertyType DWord -Force | Out-Null; ");
        else
            undo.Append($"Remove-ItemProperty -Path {path} -Name {PsQuote(valueName)} -ErrorAction SilentlyContinue; ");
    }

    public static string PsQuotePublic(string value) => PsQuote(value);

    private static string PsQuote(string value) => "'" + value.Replace("'", "''") + "'";

    private static string? FirstNonEmptyLine(string? text) =>
        text?.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0);

    private static bool TryParseItems(string? stdout, out List<JsonElement> items)
    {
        items = [];
        if (string.IsNullOrWhiteSpace(stdout)) return false;
        var text = stdout.Trim();

        // PowerShell can print warnings before the JSON output. Start at the first array/object token.
        var arrayStart = text.IndexOf('[');
        var objectStart = text.IndexOf('{');
        int start;
        if (arrayStart < 0) start = objectStart;
        else if (objectStart < 0) start = arrayStart;
        else start = Math.Min(arrayStart, objectStart);
        if (start < 0) return false;

        try
        {
            using var doc = JsonDocument.Parse(text[start..]);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var element in doc.RootElement.EnumerateArray())
                    if (element.ValueKind == JsonValueKind.Object) items.Add(element.Clone());
            }
            else if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                items.Add(doc.RootElement.Clone());
            }
        }
        catch (JsonException)
        {
            return false;
        }
        return items.Count > 0;
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        if (element.TryGetProperty(name, out value)) return true;
        foreach (var property in element.EnumerateObject())
        {
            if (property.NameEquals(name) || string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    private static string? GetString(JsonElement element, string name)
    {
        if (!TryGetProperty(element, name, out var value)) return null;
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null
        };
    }

    private static string? GetNumericText(JsonElement element, string name)
    {
        if (!TryGetProperty(element, name, out var value)) return null;
        if (value.ValueKind == JsonValueKind.Number) return value.GetRawText();
        if (value.ValueKind == JsonValueKind.String && long.TryParse(value.GetString(), out _)) return value.GetString();
        return null;
    }

    private static List<string> GetStringArray(JsonElement element, string name)
    {
        var list = new List<string>();
        if (!TryGetProperty(element, name, out var value)) return list;
        if (value.ValueKind == JsonValueKind.String)
        {
            var single = value.GetString();
            if (!string.IsNullOrWhiteSpace(single)) list.Add(single);
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                    list.Add(item.GetString()!);
            }
        }
        return list;
    }
}
