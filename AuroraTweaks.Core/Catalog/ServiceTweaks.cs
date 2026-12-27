using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;

namespace AuroraTweaks.Core.Catalog;

/// <summary>
/// Shared implementation for service startup-type tweaks. Each concrete subclass is one real
/// Windows service. Revert restores the original startup type recorded before the change.
/// </summary>
public abstract class ServiceStartupTweakBase : BaseOptimization
{
    protected abstract string ServiceName { get; }
    protected abstract string ServiceDisplayName { get; }

    /// <summary>Startup type applied by this tweak. Service tweaks in this catalog disable the service.</summary>
    protected virtual ServiceStartupType TargetStartup => ServiceStartupType.Disabled;

    public override TweakCategory Category => TweakCategory.Services;

    public override string Details
    {
        get
        {
            var startDword = TargetStartup switch
            {
                ServiceStartupType.Boot => 0,
                ServiceStartupType.System => 1,
                ServiceStartupType.Automatic or ServiceStartupType.AutomaticDelayed => 2,
                ServiceStartupType.Manual => 3,
                ServiceStartupType.Disabled => 4,
                _ => 4
            };

            return
                $"Service: {ServiceName} ({ServiceDisplayName})\n" +
                $"Change: startup type → {TargetStartup.DisplayName()}\n" +
                $"Command: sc.exe config {ServiceName} start= {TargetStartup.ToScStartValue()}\n" +
                $"Registry: HKLM\\SYSTEM\\CurrentControlSet\\Services\\{ServiceName}\\Start = {startDword} ({TargetStartup.DisplayName()})";
        }
    }

    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        ctx.SetServiceStartupAsync(ServiceName, TargetStartup, ct);

    protected override async Task<TweakState> ReadStateAsync(ApplyContext ctx, CancellationToken ct)
    {
        var current = await ctx.Services.GetStartupTypeAsync(ServiceName, ct).ConfigureAwait(false);
        var recorded = await ctx.Runtime.Reverts.ExistsAsync(Id, ct).ConfigureAwait(false);
        var atTarget = current == TargetStartup;
        var status = current is null
            ? "Not applied (service not found)"
            : recorded
                ? atTarget
                    ? $"{current.Value.DisplayName()} (applied, verified live)"
                    : $"Revert record present; live startup is {current.Value.DisplayName()}"
                : atTarget
                    ? $"{current.Value.DisplayName()} (already set; Apply to record it)"
                    : $"Startup: {current.Value.DisplayName()}";
        // IsApplied tracks Aurora's revert record so the card always offers a working action.
        return new TweakState(Id, recorded, true, null, status);
    }
}

// ---------------------------------------------------------------- telemetry, diagnostics, compatibility

public sealed class DisableDiagTrackServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.diagtrack.disabled";
    public override string Name => "Disable DiagTrack Telemetry Service";
    public override string ShortDescription => "Stops the Connected User Experiences and Telemetry service that sends diagnostic data to Microsoft.";
    protected override string ServiceName => "DiagTrack";
    protected override string ServiceDisplayName => "Connected User Experiences and Telemetry";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Privacy", "Telemetry"];
    public override string? RiskNote => "Windows Insider feedback, some enterprise telemetry reports, and a few support tools stop working until you revert.";
}

public sealed class DisableDmwappushServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.dmwappushservice.disabled";
    public override string Name => "Disable WAP Push Message Routing";
    public override string ShortDescription => "Disables the Device Management WAP Push service used for mobile-operator configuration messages.";
    protected override string ServiceName => "dmwappushservice";
    protected override string ServiceDisplayName => "Device Management WAP Push Service";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Services", "Privacy", "Telemetry"];
}

public sealed class DisableWerServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.wersvc.disabled";
    public override string Name => "Disable Windows Error Reporting Service";
    public override string ShortDescription => "Stops Windows Error Reporting from collecting and sending crash dumps and error reports.";
    protected override string ServiceName => "WerSvc";
    protected override string ServiceDisplayName => "Windows Error Reporting Service";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Privacy", "Debloat"];
    public override string? RiskNote => "Crash reports are not sent to Microsoft or app vendors, so some vendors cannot diagnose crashes you report.";
}

public sealed class DisablePcaServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.pcasvc.disabled";
    public override string Name => "Disable Program Compatibility Assistant";
    public override string ShortDescription => "Stops the Program Compatibility Assistant from watching programs and offering compatibility fixes.";
    protected override string ServiceName => "PcaSvc";
    protected override string ServiceDisplayName => "Program Compatibility Assistant Service";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Performance", "Debloat"];
    public override string? RiskNote => "Windows stops offering automatic compatibility fixes for older programs. Run them with compatibility settings manually if needed.";
}

public sealed class DisableRetailDemoServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.retaildemo.disabled";
    public override string Name => "Disable Retail Demo Service";
    public override string ShortDescription => "Disables the retail demonstration service used only in stores and showroom demo mode.";
    protected override string ServiceName => "RetailDemo";
    protected override string ServiceDisplayName => "Retail Demo Service";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Services", "Debloat"];
}

public sealed class DisableDeviceSetupManagerServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.dsmsvc.disabled";
    public override string Name => "Disable Device Setup Manager";
    public override string ShortDescription => "Stops Device Setup Manager from downloading device metadata, icons, and manufacturer apps from Windows Update.";
    protected override string ServiceName => "DsmSvc";
    protected override string ServiceDisplayName => "Device Setup Manager";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Privacy", "Debloat"];
    public override string? RiskNote => "Windows may not fetch device metadata and manufacturer companion apps automatically for newly connected devices.";
}

public sealed class DisableDataUsageServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.dusmsvc.disabled";
    public override string Name => "Disable Data Usage Service";
    public override string ShortDescription => "Stops the Data Usage service that tracks per-network and per-app bandwidth statistics.";
    protected override string ServiceName => "DusmSvc";
    protected override string ServiceDisplayName => "Data Usage";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Privacy", "Network"];
    public override string? RiskNote => "Data usage history and per-app network counters stop updating in Settings until you revert.";
}

public sealed class DisablePushToInstallServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.pushtoinstall.disabled";
    public override string Name => "Disable Windows Push To Install Service";
    public override string ShortDescription => "Stops the service that lets the Microsoft Store push app installs to this PC from another device or the web.";
    protected override string ServiceName => "PushToInstall";
    protected override string ServiceDisplayName => "Windows Push To Install Service";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Debloat"];
    public override string? RiskNote => "Remote app installations started from the Microsoft Store website or another device may not complete.";
}

// ---------------------------------------------------------------- performance / storage

public sealed class DisableSysMainServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.sysmain.disabled";
    public override string Name => "Disable SysMain (Superfetch)";
    public override string ShortDescription => "Stops SysMain, which preloads frequently used apps into memory and adds background disk activity.";
    protected override string ServiceName => "SysMain";
    protected override string ServiceDisplayName => "SysMain (Superfetch)";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Performance", "Gaming"];
    public override string? RiskNote => "App launches may be slower on hard disk drives and systems with little free RAM. SSDs usually see little or no loss.";
}

public sealed class DisableWSearchServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.wsearch.disabled";
    public override string Name => "Disable Windows Search Indexing Service";
    public override string ShortDescription => "Stops the Windows Search service and its background file indexing to reduce disk and CPU use.";
    protected override string ServiceName => "WSearch";
    protected override string ServiceDisplayName => "Windows Search";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Performance", "Debloat"];
    public override string? RiskNote => "Start menu search, File Explorer search, and Outlook search become slow or incomplete until you revert and rebuild the index.";
}

public sealed class DisableTrkWksServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.trkwks.disabled";
    public override string Name => "Disable Distributed Link Tracking Client";
    public override string ShortDescription => "Stops the service that keeps track of shortcuts and OLE links when files are moved or renamed on NTFS volumes.";
    protected override string ServiceName => "TrkWks";
    protected override string ServiceDisplayName => "Distributed Link Tracking Client";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Privacy", "Performance"];
    public override string? RiskNote => "Shortcuts, linked documents, and shell links can break when their target file is moved or renamed.";
}

public sealed class DisableTabletInputServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.tabletinputservice.disabled";
    public override string Name => "Disable Touch Keyboard and Handwriting Service";
    public override string ShortDescription => "Stops the Touch Keyboard and Handwriting Panel service used for touch input, pen input, and the on-screen keyboard.";
    protected override string ServiceName => "TabletInputService";
    protected override string ServiceDisplayName => "Touch Keyboard and Handwriting Panel Service";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Performance", "Debloat"];
    public override string? RiskNote => "The touch keyboard, handwriting panel, and some pen input features stop working. Do not disable on touch or pen devices.";
}

public sealed class DisableWmpNetworkServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.wmpnetworksvc.disabled";
    public override string Name => "Disable Windows Media Player Network Sharing";
    public override string ShortDescription => "Disables the Windows Media Player Network Sharing Service that streams media libraries over a home network.";
    protected override string ServiceName => "WMPNetworkSvc";
    protected override string ServiceDisplayName => "Windows Media Player Network Sharing Service";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Services", "Debloat", "Network"];
}

public sealed class DisableLmHostsServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.lmhosts.disabled";
    public override string Name => "Disable TCP/IP NetBIOS Helper";
    public override string ShortDescription => "Stops the TCP/IP NetBIOS Helper, which resolves legacy NetBIOS computer names and supports NetBIOS over TCP/IP.";
    protected override string ServiceName => "lmhosts";
    protected override string ServiceDisplayName => "TCP/IP NetBIOS Helper";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Network", "Performance"];
    public override string? RiskNote => "Legacy network browsing and old apps or LAN games that rely on NetBIOS names may fail to find other computers.";
}

// ---------------------------------------------------------------- consumer apps and legacy features

public sealed class DisableMapsBrokerServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.mapsbroker.disabled";
    public override string Name => "Disable Downloaded Maps Manager";
    public override string ShortDescription => "Disables the Downloaded Maps Manager that updates and serves offline maps for the Windows Maps app.";
    protected override string ServiceName => "MapsBroker";
    protected override string ServiceDisplayName => "Downloaded Maps Manager";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Services", "Debloat", "Privacy"];
}

public sealed class DisableFaxServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.fax.disabled";
    public override string Name => "Disable Fax Service";
    public override string ShortDescription => "Disables the legacy Fax service that sends and receives faxes through a fax modem or fax server.";
    protected override string ServiceName => "Fax";
    protected override string ServiceDisplayName => "Fax";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Services", "Debloat"];
}

public sealed class DisablePhoneServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.phonesvc.disabled";
    public override string Name => "Disable Phone Service";
    public override string ShortDescription => "Disables the Phone Service that manages telephony and cellular modem connections for the Phone Link app.";
    protected override string ServiceName => "PhoneSvc";
    protected override string ServiceDisplayName => "Phone Service";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Services", "Debloat", "Privacy"];
}

public sealed class DisableTelephonyServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.tapisrv.disabled";
    public override string Name => "Disable Telephony (TAPI) Service";
    public override string ShortDescription => "Disables the Telephony service that provides legacy TAPI support for dial-up, fax, and some VoIP call apps.";
    protected override string ServiceName => "TapiSrv";
    protected override string ServiceDisplayName => "Telephony";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Services", "Debloat"];
}

public sealed class DisablePaymentsNfcServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.semgrsvc.disabled";
    public override string Name => "Disable Payments and NFC/SE Manager";
    public override string ShortDescription => "Disables the Payments and NFC/SE Manager service used for NFC payments and secure element cards.";
    protected override string ServiceName => "SEMgrSvc";
    protected override string ServiceDisplayName => "Payments and NFC/SE Manager";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Services", "Debloat", "Privacy"];
}

public sealed class DisableAllJoynRouterServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.ajrouter.disabled";
    public override string Name => "Disable AllJoyn Router Service";
    public override string ShortDescription => "Disables the AllJoyn Router Service used by older Internet-of-Things devices and apps that discover each other on a local network.";
    protected override string ServiceName => "AJRouter";
    protected override string ServiceDisplayName => "AllJoyn Router Service";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Services", "Debloat", "Network"];
}

public sealed class DisableWindowsImageAcquisitionServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.stisvc.disabled";
    public override string Name => "Disable Windows Image Acquisition (WIA)";
    public override string ShortDescription => "Disables the Windows Image Acquisition service that lets imaging apps scan and capture from scanners and cameras.";
    protected override string ServiceName => "stisvc";
    protected override string ServiceDisplayName => "Windows Image Acquisition (WIA)";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Debloat"];
    public override string? RiskNote => "Scanners and cameras that use WIA stop working until you revert. TWAIN-only scanner software may still work.";
}

public sealed class DisableUpnpDeviceHostServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.upnphost.disabled";
    public override string Name => "Disable UPnP Device Host";
    public override string ShortDescription => "Disables the UPnP Device Host that advertises this PC and its media or device services to other UPnP devices on the LAN.";
    protected override string ServiceName => "upnphost";
    protected override string ServiceDisplayName => "UPnP Device Host";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Network", "Debloat"];
    public override string? RiskNote => "DLNA media sharing, UPnP port mapping in some apps, and device discovery features may stop working until you revert.";
}

public sealed class DisableSsdpDiscoveryServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.ssdpsrv.disabled";
    public override string Name => "Disable SSDP Discovery";
    public override string ShortDescription => "Disables SSDP Discovery, which finds UPnP devices and media servers on the local network.";
    protected override string ServiceName => "SSDPSRV";
    protected override string ServiceDisplayName => "SSDP Discovery";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Network", "Debloat"];
    public override string? RiskNote => "Apps and games that discover UPnP media servers, routers, consoles, or other devices on the LAN may fail to find them.";
}

public sealed class DisableFunctionDiscoveryResourcePublicationTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.fdrespub.disabled";
    public override string Name => "Disable Function Discovery Resource Publication";
    public override string ShortDescription => "Stops publishing this PC and its shared resources to other devices on the network.";
    protected override string ServiceName => "FDResPub";
    protected override string ServiceDisplayName => "Function Discovery Resource Publication";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Network", "Privacy"];
    public override string? RiskNote => "This PC may disappear from the Network view on other computers and from some discovery-based file-sharing tools.";
}

// ---------------------------------------------------------------- Xbox / gaming services

public sealed class DisableXboxLiveAuthManagerTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.xblauthmanager.disabled";
    public override string Name => "Disable Xbox Live Auth Manager";
    public override string ShortDescription => "Disables the Xbox Live Auth Manager that signs in Xbox apps, Game Pass games, and Xbox network features.";
    protected override string ServiceName => "XblAuthManager";
    protected override string ServiceDisplayName => "Xbox Live Auth Manager";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Services", "Gaming", "Debloat"];
}

public sealed class DisableXboxLiveGameSaveTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.xblgamesave.disabled";
    public override string Name => "Disable Xbox Live Game Save";
    public override string ShortDescription => "Disables the Xbox Live Game Save service that syncs game saves to Xbox cloud storage.";
    protected override string ServiceName => "XblGameSave";
    protected override string ServiceDisplayName => "Xbox Live Game Save";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Services", "Gaming", "Debloat"];
}

public sealed class DisableXboxAccessoryManagementTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.xboxgipsvc.disabled";
    public override string Name => "Disable Xbox Accessory Management Service";
    public override string ShortDescription => "Disables the Xbox Accessory Management service that supports Xbox controllers and accessories, including the Xbox Accessories app.";
    protected override string ServiceName => "XboxGipSvc";
    protected override string ServiceDisplayName => "Xbox Accessory Management Service";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Services", "Gaming", "Debloat"];
}

public sealed class DisableXboxLiveNetworkingTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.xboxnetapisvc.disabled";
    public override string Name => "Disable Xbox Live Networking Service";
    public override string ShortDescription => "Disables the Xbox Live Networking service used for Xbox network multiplayer, party chat, and remote play connections.";
    protected override string ServiceName => "XboxNetApiSvc";
    protected override string ServiceDisplayName => "Xbox Live Networking Service";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Gaming", "Debloat"];
    public override string? RiskNote => "Xbox network multiplayer, party chat, console remote play, and some Game Bar networking features stop working. Keep it enabled if you play Xbox network titles.";
}

// ---------------------------------------------------------------- privacy, security, and device services

public sealed class DisablePushNotificationsServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.wpnservice.disabled";
    public override string Name => "Disable Windows Push Notifications System Service";
    public override string ShortDescription => "Disables the Windows Push Notifications System Service that delivers toast notifications and live tile updates from the cloud.";
    protected override string ServiceName => "WpnService";
    protected override string ServiceDisplayName => "Windows Push Notifications System Service";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Privacy", "Notifications"];
    public override string? RiskNote => "App notifications, calendar and mail alerts, and some system toast messages stop appearing until you revert.";
}

public sealed class DisableGeolocationServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.lfsvc.disabled";
    public override string Name => "Disable Geolocation Service";
    public override string ShortDescription => "Disables the Geolocation Service so Windows and apps cannot use location sensors or Wi-Fi positioning.";
    protected override string ServiceName => "lfsvc";
    protected override string ServiceDisplayName => "Geolocation Service";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Services", "Privacy", "Location"];
}

public sealed class DisableRadioManagementServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.rmsvc.disabled";
    public override string Name => "Disable Radio Management Service";
    public override string ShortDescription => "Disables the Radio Management Service that controls Airplane mode and radio on/off switches for Wi-Fi and Bluetooth.";
    protected override string ServiceName => "RmSvc";
    protected override string ServiceDisplayName => "Radio Management Service";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Privacy", "Debloat"];
    public override string? RiskNote => "Airplane mode and some radio on/off toggles may stop working. Wi-Fi and Bluetooth settings can still be changed directly in Settings.";
}

public sealed class DisableSmartCardServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.scardsvr.disabled";
    public override string Name => "Disable Smart Card Service";
    public override string ShortDescription => "Disables the Smart Card service that supports smart card readers, smart card sign-in, and some banking security tokens.";
    protected override string ServiceName => "SCardSvr";
    protected override string ServiceDisplayName => "Smart Card";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Security"];
    public override string? RiskNote => "Smart card sign-in, banking or government smart card tokens, and virtual smart cards stop working until you revert.";
}

public sealed class DisableWinRmServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.winrm.disabled";
    public override string Name => "Disable Windows Remote Management";
    public override string ShortDescription => "Disables the WinRM service that allows remote PowerShell and WS-Management connections to this PC.";
    protected override string ServiceName => "WinRM";
    protected override string ServiceDisplayName => "Windows Remote Management (WS-Management)";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Security"];
    public override string? RiskNote => "Remote PowerShell, remote management tools, and some enterprise monitoring or configuration scripts can no longer connect to this PC.";
}

public sealed class DisableBiometricServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.wbiosrvc.disabled";
    public override string Name => "Disable Windows Biometric Service";
    public override string ShortDescription => "Disables the Windows Biometric Service that powers fingerprint and facial recognition sign-in and Windows Hello.";
    protected override string ServiceName => "WbioSrvc";
    protected override string ServiceDisplayName => "Windows Biometric Service";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Privacy", "Security"];
    public override string? RiskNote => "Windows Hello fingerprint and face sign-in stop working. Use your PIN or password, and make sure you know them before you apply this.";
}

public sealed class DisablePrintSpoolerServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.spooler.disabled";
    public override string Name => "Disable Print Spooler Service";
    public override string ShortDescription => "Stops the Print Spooler service, removing a common privilege-escalation target on PCs that never print.";
    protected override string ServiceName => "Spooler";
    protected override string ServiceDisplayName => "Print Spooler";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Security"];
    public override string? RiskNote => "Printing stops completely, including physical printers, Print to PDF, and some virtual printer apps. Do not apply on a print server or a shared-print PC.";
}

public sealed class DisableMobileHotspotServiceTweak : ServiceStartupTweakBase
{
    public override string Key => "svc.icssvc.disabled";
    public override string Name => "Disable Windows Mobile Hotspot Service";
    public override string ShortDescription => "Disables the Windows Mobile Hotspot Service that shares this PC's internet connection over Wi-Fi, Bluetooth, or Ethernet.";
    protected override string ServiceName => "icssvc";
    protected override string ServiceDisplayName => "Windows Mobile Hotspot Service";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Services", "Network", "Debloat"];
    public override string? RiskNote => "The Mobile hotspot feature in Settings stops working until you revert. Normal Wi-Fi and Ethernet connections are not affected.";
}
