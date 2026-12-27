using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using Microsoft.Win32;

namespace AuroraTweaks.Core.Catalog;

/// <summary>Reusable base for registry-only privacy policies with standard metadata.</summary>
public abstract class PrivacyTweakBase : BaseOptimization
{
    public override TweakCategory Category => TweakCategory.Privacy;
    public override IReadOnlyList<string> Tags => ["Privacy"];
}

public sealed class DisableTelemetryTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-telemetry";
    public override string Name => "Disable Windows Telemetry";
    public override string ShortDescription => "Sets the diagnostic data policy to the lowest level and keeps the device name out of diagnostic data.";
    public override string Details =>
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection\AllowTelemetry = 0 (DWORD)" + "\n" +
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection\AllowDeviceNameInDiagnosticData = 0 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Privacy", "Telemetry"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        const string path = @"SOFTWARE\Policies\Microsoft\Windows\DataCollection";
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, path, "AllowTelemetry", 0, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, path, "AllowDeviceNameInDiagnosticData", 0, ct).ConfigureAwait(false);
    }
}

public sealed class DisableAdvertisingIdTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-advertising-id";
    public override string Name => "Disable Advertising ID";
    public override string ShortDescription => "Stops apps from using your advertising ID to profile you across apps.";
    public override string Details =>
        @"HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo\Enabled = 0 (DWORD)" + "\n" +
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\AdvertisingInfo\DisabledByGroupPolicy = 1 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Privacy", "Telemetry"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\AdvertisingInfo", "DisabledByGroupPolicy", 1, ct).ConfigureAwait(false);
    }
}

public sealed class DisableTailoredExperiencesTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-tailored-experiences";
    public override string Name => "Disable Tailored Experiences";
    public override string ShortDescription => "Stops Windows from using diagnostic data to personalize tips, ads, and suggestions.";
    public override string Details =>
        @"HKCU\Software\Policies\Microsoft\Windows\CloudContent\DisableTailoredExperiencesWithDiagnosticData = 1 (DWORD)" + "\n" +
        @"HKCU\Software\Microsoft\Windows\CurrentVersion\Privacy\TailoredExperiencesWithDiagnosticDataEnabled = 0 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Safe;

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Policies\Microsoft\Windows\CloudContent", "DisableTailoredExperiencesWithDiagnosticData", 1, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0, ct).ConfigureAwait(false);
    }
}

public sealed class DisableActivityHistoryTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-activity-history";
    public override string Name => "Disable Activity History";
    public override string ShortDescription => "Stops Windows from publishing and uploading your activity timeline.";
    public override string Details =>
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\System\EnableActivityFeed = 0 (DWORD)" + "\n" +
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\System\PublishUserActivities = 0 (DWORD)" + "\n" +
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\System\UploadUserActivities = 0 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Privacy", "Telemetry"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        const string path = @"SOFTWARE\Policies\Microsoft\Windows\System";
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, path, "EnableActivityFeed", 0, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, path, "PublishUserActivities", 0, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, path, "UploadUserActivities", 0, ct).ConfigureAwait(false);
    }
}

public sealed class DisableClipboardSyncTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-clipboard-sync";
    public override string Name => "Disable Clipboard Sync";
    public override string ShortDescription => "Keeps copied text and files from syncing between this PC and other devices.";
    public override string Details => @"HKLM\SOFTWARE\Policies\Microsoft\Windows\System\AllowCrossDeviceClipboard = 0 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Safe;

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "AllowCrossDeviceClipboard", 0, ct).ConfigureAwait(false);
    }
}

public sealed class DisableCloudContentSuggestionsTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-cloud-content";
    public override string Name => "Disable Cloud Content Suggestions";
    public override string ShortDescription => "Turns off Microsoft account and cloud-backed suggestions in Windows surfaces.";
    public override string Details =>
        @"HKCU\Software\Policies\Microsoft\Windows\CloudContent\DisableCloudOptimizedContent = 1 (DWORD)" + "\n" +
        @"HKCU\Software\Policies\Microsoft\Windows\CloudContent\DisableConsumerAccountStateContent = 1 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Safe;

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        const string path = @"Software\Policies\Microsoft\Windows\CloudContent";
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, path, "DisableCloudOptimizedContent", 1, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, path, "DisableConsumerAccountStateContent", 1, ct).ConfigureAwait(false);
    }
}

public sealed class DisableLocationTrackingTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-location";
    public override string Name => "Disable Location Tracking";
    public override string ShortDescription => "Blocks Windows location services and denies location access to apps.";
    public override string Details =>
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors\DisableLocation = 1 (DWORD)" + "\n" +
        @"HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location\Value = Deny (String)" + "\n" +
        @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location\Value = Deny (String)";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Privacy", "Location"];
    public override string? RiskNote => "Maps, Find My Device, and automatic time zone will not work until you revert.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        const string consent = @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location";
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors", "DisableLocation", 1, ct).ConfigureAwait(false);
        await ctx.SetRegistryStringAsync(RegistryHive.CurrentUser, consent, "Value", "Deny", ct).ConfigureAwait(false);
        await ctx.SetRegistryStringAsync(RegistryHive.LocalMachine, consent, "Value", "Deny", ct).ConfigureAwait(false);
    }
}

public sealed class DisableFeedbackRequestsTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-feedback-requests";
    public override string Name => "Disable Feedback Requests";
    public override string ShortDescription => "Stops Windows from asking for feedback and limits automatic feedback prompts.";
    public override string Details =>
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection\DoNotShowFeedbackNotifications = 1 (DWORD)" + "\n" +
        @"HKCU\Software\Microsoft\Siuf\Rules\NumberOfSIUFInPeriod = 0 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Safe;

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "DoNotShowFeedbackNotifications", 1, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0, ct).ConfigureAwait(false);
    }
}

public sealed class DisableOnlineSpeechRecognitionTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-online-speech";
    public override string Name => "Disable Online Speech Recognition";
    public override string ShortDescription => "Keeps voice typing and dictation from sending your voice to Microsoft cloud servers.";
    public override string Details =>
        @"HKCU\Software\Policies\Microsoft\InputPersonalization\AllowInputPersonalization = 0 (DWORD)" + "\n" +
        @"HKCU\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy\HasAccepted = 0 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Privacy", "Voice"];
    public override string? RiskNote => "Cloud voice typing and online dictation stop working. Offline speech features are unaffected.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Policies\Microsoft\InputPersonalization", "AllowInputPersonalization", 0, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 0, ct).ConfigureAwait(false);
    }
}

public sealed class DisableInkingTypingPersonalizationTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-inking-typing";
    public override string Name => "Disable Inking and Typing Personalization";
    public override string ShortDescription => "Stops Windows from building a personal dictionary and contact hints from your typing and handwriting.";
    public override string Details =>
        @"HKCU\Software\Microsoft\InputPersonalization\RestrictImplicitInkCollection = 1 (DWORD)" + "\n" +
        @"HKCU\Software\Microsoft\InputPersonalization\RestrictImplicitTextCollection = 1 (DWORD)" + "\n" +
        @"HKCU\Software\Microsoft\InputPersonalization\TrainedDataStore\HarvestContacts = 0 (DWORD)" + "\n" +
        @"HKCU\Software\Microsoft\Personalization\Settings\AcceptedPrivacyPolicy = 0 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Privacy", "Input"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        const string path = @"Software\Microsoft\InputPersonalization";
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, path, "RestrictImplicitInkCollection", 1, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, path, "RestrictImplicitTextCollection", 1, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\InputPersonalization\TrainedDataStore", "HarvestContacts", 0, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Personalization\Settings", "AcceptedPrivacyPolicy", 0, ct).ConfigureAwait(false);
    }
}

public sealed class DisableAppLaunchTrackingTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-app-launch-tracking";
    public override string Name => "Disable App Launch Tracking";
    public override string ShortDescription => "Stops Windows from tracking which apps you start to improve Start and search suggestions.";
    public override string Details => @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Start_TrackProgs = 0 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Safe;

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackProgs", 0, ct).ConfigureAwait(false);
    }
}

public sealed class DisableWindowsConsumerFeaturesTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-consumer-features";
    public override string Name => "Disable Windows Consumer Features";
    public override string ShortDescription => "Stops Windows from installing promoted apps and showing soft-landing suggestions.";
    public override string Details =>
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent\DisableWindowsConsumerFeatures = 1 (DWORD)" + "\n" +
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent\DisableSoftLanding = 1 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override string? RiskNote => "Suggested and promoted apps will no longer appear automatically. You can still install apps yourself.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        const string path = @"SOFTWARE\Policies\Microsoft\Windows\CloudContent";
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, path, "DisableWindowsConsumerFeatures", 1, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, path, "DisableSoftLanding", 1, ct).ConfigureAwait(false);
    }
}

public sealed class DisableCopilotTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-copilot";
    public override string Name => "Disable Windows Copilot";
    public override string ShortDescription => "Turns off the Copilot policy and removes its taskbar and shell integration.";
    public override string Details =>
        @"HKCU\Software\Policies\Microsoft\Windows\WindowsCopilot\TurnOffWindowsCopilot = 1 (DWORD)" + "\n" +
        @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ShowCopilotButton = 0 (DWORD)" + "\n" +
        @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked\{CB3B0003-8088-4EDE-8769-8B354AB2FF8C} = (empty String)";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Privacy", "AI", "Windows11"];
    public override TweakCondition? Condition => TweakCondition.WindowsBuildAtLeast(22621, "The Copilot policy applies to Windows 11 22H2 (build 22621) and newer.");

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", 0, ct).ConfigureAwait(false);
        await ctx.SetRegistryStringAsync(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{CB3B0003-8088-4EDE-8769-8B354AB2FF8C}", "", ct).ConfigureAwait(false);
    }
}

public sealed class DisableRecallTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-recall";
    public override string Name => "Disable Recall Snapshots";
    public override string ShortDescription => "Stops Recall from saving screen snapshots and turns off Recall enablement.";
    public override string Details =>
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI\DisableAIDataAnalysis = 1 (DWORD)" + "\n" +
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI\AllowRecallEnablement = 0 (DWORD)" + "\n" +
        @"HKCU\Software\Policies\Microsoft\Windows\WindowsAI\DisableAIDataAnalysis = 1 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Privacy", "AI", "Recall", "Windows11"];
    public override string? RiskNote => "Turns off Recall and deletes existing Recall snapshots. You cannot use Recall until you revert.";
    public override TweakCondition? Condition => TweakCondition.WindowsBuildAtLeast(26100, "Recall policies apply to Windows 11 24H2 (build 26100) and newer.");

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        const string machine = @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI";
        const string user = @"Software\Policies\Microsoft\Windows\WindowsAI";
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, machine, "DisableAIDataAnalysis", 1, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, machine, "AllowRecallEnablement", 0, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, user, "DisableAIDataAnalysis", 1, ct).ConfigureAwait(false);
    }
}

public sealed class DisableClickToDoTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-click-to-do";
    public override string Name => "Disable Click to Do";
    public override string ShortDescription => "Turns off the Click to Do AI actions that appear over content on screen.";
    public override string Details =>
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI\DisableClickToDo = 1 (DWORD)" + "\n" +
        @"HKCU\Software\Policies\Microsoft\Windows\WindowsAI\DisableClickToDo = 1 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Privacy", "AI", "Windows11"];
    public override TweakCondition? Condition => TweakCondition.WindowsBuildAtLeast(26100, "Click to Do policies apply to Windows 11 24H2 (build 26100) and newer.");

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableClickToDo", 1, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableClickToDo", 1, ct).ConfigureAwait(false);
    }
}

public sealed class DisableEdgeAiTweak : PrivacyTweakBase
{
    private static readonly (string Name, int Value)[] EdgePolicies =
    [
        ("CopilotCDPPageContext", 0),
        ("CopilotPageContext", 0),
        ("HubsSidebarEnabled", 0),
        ("Microsoft365CopilotChatIconEnabled", 0),
        ("EdgeEntraCopilotPageContext", 0),
        ("EdgeHistoryAISearchEnabled", 0),
        ("ComposeInlineEnabled", 0),
        ("GenAILocalFoundationalModelSettings", 1),
        ("NewTabPageBingChatEnabled", 0),
        ("AIGenThemesEnabled", 0)
    ];

    public override string Key => "privacy.disable-edge-ai";
    public override string Name => "Disable Microsoft Edge AI Features";
    public override string ShortDescription => "Turns off Copilot, Compose, AI history search, and AI themes through Edge policy.";
    public override string Details =>
        string.Join("\n", EdgePolicies.Select(p => $@"HKLM\SOFTWARE\Policies\Microsoft\Edge\{p.Name} = {p.Value} (DWORD)"));
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Privacy", "AI", "Browser"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        const string path = @"SOFTWARE\Policies\Microsoft\Edge";
        foreach (var (name, value) in EdgePolicies)
        {
            await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, path, name, value, ct).ConfigureAwait(false);
        }
    }
}

public sealed class DisablePaintAiTweak : PrivacyTweakBase
{
    private static readonly string[] PaintPolicies =
    [
        "DisableCocreator",
        "DisableGenerativeFill",
        "DisableImageCreator",
        "DisableGenerativeErase",
        "DisableRemoveBackground"
    ];

    public override string Key => "privacy.disable-paint-ai";
    public override string Name => "Disable Paint AI Features";
    public override string ShortDescription => "Turns off Cocreator, Image Creator, generative fill, erase, and background removal in Paint.";
    public override string Details =>
        string.Join("\n", PaintPolicies.Select(name => $@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint\{name} = 1 (DWORD)"));
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Privacy", "AI", "Windows11"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        const string path = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint";
        foreach (var name in PaintPolicies)
        {
            await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, path, name, 1, ct).ConfigureAwait(false);
        }
    }
}

public sealed class DisableNotepadAiTweak : PrivacyTweakBase
{
    public override string Key => "privacy.disable-notepad-ai";
    public override string Name => "Disable Notepad AI Features";
    public override string ShortDescription => "Turns off AI writing features in Windows Notepad.";
    public override string Details => @"HKLM\SOFTWARE\Policies\WindowsNotepad\DisableAIFeatures = 1 (DWORD)";
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Privacy", "AI", "Windows11"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, @"SOFTWARE\Policies\WindowsNotepad", "DisableAIFeatures", 1, ct).ConfigureAwait(false);
    }
}
