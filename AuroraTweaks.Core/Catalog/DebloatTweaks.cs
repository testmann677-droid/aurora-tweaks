using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;

namespace AuroraTweaks.Core.Catalog;

/// <summary>
/// Base for AppX removal tweaks. Capture install manifests into revert JSON before removal, remove the
/// package for installed copies (or the provisioned copy), and re-register the app on revert when files remain.
/// </summary>
public abstract class AppxRemovalTweak : BaseOptimization
{
    private readonly string _key;
    private readonly string _name;
    private readonly string _description;
    private readonly string[] _packages;
    private readonly RiskLevel _risk;
    private readonly string[] _tags;
    private readonly string? _riskNote;
    private readonly bool _provisioned;

    protected AppxRemovalTweak(
        string key,
        string name,
        string description,
        string[] packages,
        RiskLevel risk,
        string[] tags,
        string? riskNote = null,
        bool provisioned = false)
    {
        if (packages.Length == 0) throw new ArgumentException("At least one package name is required.", nameof(packages));
        _key = key;
        _name = name;
        _description = description;
        _packages = packages;
        _risk = risk;
        _tags = tags;
        _riskNote = riskNote;
        _provisioned = provisioned;
    }

    public sealed override string Key => _key;
    public sealed override string Name => _name;
    public sealed override string ShortDescription => _description;
    public sealed override TweakCategory Category => TweakCategory.Debloat;
    public sealed override RiskLevel Risk => _risk;
    public sealed override IReadOnlyList<string> Tags => _tags;
    public sealed override string? RiskNote => _riskNote ?? (_provisioned
        ? "Removes the provisioned copy so it no longer installs for new users. Revert re-registers the app for the current user only when package files remain."
        : null);

    public sealed override string Details => _provisioned
        ? string.Join("\n", _packages.Select(p => $"Get-AppxProvisionedPackage -Online | Where-Object DisplayName -eq '{p}' | Remove-AppxProvisionedPackage -Online")) +
          "\nRevert: re-register the captured package manifest with Add-AppxPackage -Register when the package files remain."
        : string.Join("\n", _packages.Select(p => $"Get-AppxPackage -Name '{p}' | Remove-AppxPackage  (and Remove-AppxPackage -AllUsers when elevated)")) +
          "\nRevert: Add-AppxPackage -DisableDevelopmentMode -Register <captured InstallLocation>\\AppxManifest.xml";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        // Capture manifests BEFORE removal and persist them in revert JSON. This also makes the record non-empty.
        var manifests = await ctx.Appx.CaptureManifestsAsync(_packages, ct).ConfigureAwait(false);
        await ctx.SetDataAsync("manifests", string.IsNullOrWhiteSpace(manifests) ? "{}" : manifests, ct).ConfigureAwait(false);

        var removed = _provisioned
            ? await ctx.Appx.RemoveProvisionedAsync(_packages, ct).ConfigureAwait(false)
            : await ctx.Appx.RemoveInstalledAsync(_packages, ct).ConfigureAwait(false);

        if (!removed)
            throw new InvalidOperationException("Windows did not confirm the AppX package removal.");
    }

    protected override async Task RevertCoreAsync(ApplyContext ctx, RevertRecord record, CancellationToken ct)
    {
        if (!record.Data.TryGetValue("manifests", out var manifests) || string.IsNullOrWhiteSpace(manifests)) return;
        var map = AppxService.ParseStringMap(manifests);
        if (map.Count == 0) return; // The package was not present when applied, so there is nothing to re-register.

        if (!await ctx.Appx.RestoreFromManifestsAsync(manifests, ct).ConfigureAwait(false))
            throw new InvalidOperationException("Could not re-register the removed package. The app files may no longer be on disk; reinstall it from the Microsoft Store.");
    }
}

// ---------------------------------------------------------------- installed AppX packages

public sealed class RemoveXboxAppTweak : AppxRemovalTweak
{
    public RemoveXboxAppTweak() : base("debloat.xbox-app", "Remove Xbox (legacy console companion)",
        "Removes the old Xbox Console Companion app. The modern Xbox app is a separate tweak.",
        ["Microsoft.XboxApp"], RiskLevel.Safe, ["Debloat", "AppX", "Xbox"]) { }
}

public sealed class RemoveXboxGameBarTweak : AppxRemovalTweak
{
    public RemoveXboxGameBarTweak() : base("debloat.xbox-game-bar", "Remove Xbox Game Bar",
        "Removes the Game Bar overlay, its widgets, and its background capture hooks.",
        ["Microsoft.XboxGamingOverlay"], RiskLevel.Moderate, ["Debloat", "AppX", "Xbox", "Captures"],
        riskNote: "Game Bar recording, performance overlay, and its Xbox-button shortcut stop working.") { }
}

public sealed class RemoveXboxGameOverlayTweak : AppxRemovalTweak
{
    public RemoveXboxGameOverlayTweak() : base("debloat.xbox-game-overlay", "Remove Xbox Game Overlay",
        "Removes the in-game Xbox overlay panel used for achievements and party chat.",
        ["Microsoft.XboxGameOverlay"], RiskLevel.Moderate, ["Debloat", "AppX", "Xbox", "Captures"],
        riskNote: "The in-game Xbox overlay and its widgets stop working.") { }
}

public sealed class RemoveXboxIdentityProviderTweak : AppxRemovalTweak
{
    public RemoveXboxIdentityProviderTweak() : base("debloat.xbox-identity-provider", "Remove Xbox Identity Provider",
        "Removes the sign-in helper used by Xbox apps and some Microsoft Store games.",
        ["Microsoft.XboxIdentityProvider"], RiskLevel.Moderate, ["Debloat", "AppX", "Xbox", "SignIn"],
        riskNote: "Games and apps that use Xbox sign-in may fail to start or sign in. Keep this if you play Microsoft Store games.") { }
}

public sealed class RemoveXboxSpeechOverlayTweak : AppxRemovalTweak
{
    public RemoveXboxSpeechOverlayTweak() : base("debloat.xbox-speech-overlay", "Remove Xbox Speech-to-Text Overlay",
        "Removes the voice-to-text overlay used for party chat transcription.",
        ["Microsoft.XboxSpeechToTextOverlay"], RiskLevel.Safe, ["Debloat", "AppX", "Xbox"]) { }
}

public sealed class RemoveXboxWidgetTweak : AppxRemovalTweak
{
    public RemoveXboxWidgetTweak() : base("debloat.xbox-widget", "Remove Xbox widget",
        "Removes the Xbox widget used on the Widgets board and Game Bar.",
        ["Microsoft.Xbox.Widget"], RiskLevel.Safe, ["Debloat", "AppX", "Xbox", "Widgets"]) { }
}

public sealed class RemoveXboxGamingAppTweak : AppxRemovalTweak
{
    public RemoveXboxGamingAppTweak() : base("debloat.xbox-gaming-app", "Remove Xbox app (modern)",
        "Removes the modern Xbox app used for Game Pass, cloud gaming, and game installations.",
        ["Microsoft.GamingApp"], RiskLevel.Moderate, ["Debloat", "AppX", "Xbox"],
        riskNote: "You lose the Xbox app, Game Pass browsing, and its game install management. Reinstall it from the Microsoft Store if needed.") { }
}

public sealed class RemoveSolitaireTweak : AppxRemovalTweak
{
    public RemoveSolitaireTweak() : base("debloat.solitaire", "Remove Microsoft Solitaire Collection",
        "Removes the ad-supported Solitaire Collection that is pinned to Start on new installs.",
        ["Microsoft.MicrosoftSolitaireCollection"], RiskLevel.Safe, ["Debloat", "AppX", "Games"]) { }
}

public sealed class RemoveBingNewsTweak : AppxRemovalTweak
{
    public RemoveBingNewsTweak() : base("debloat.bing-news", "Remove Microsoft News",
        "Removes the Bing News app and its background feed updates.",
        ["Microsoft.BingNews"], RiskLevel.Moderate, ["Debloat", "AppX", "News"],
        riskNote: "The News app and its Start tile and news feed integration stop working.") { }
}

public sealed class RemoveBingWeatherTweak : AppxRemovalTweak
{
    public RemoveBingWeatherTweak() : base("debloat.bing-weather", "Remove MSN Weather",
        "Removes the Bing Weather app and its background updates.",
        ["Microsoft.BingWeather"], RiskLevel.Moderate, ["Debloat", "AppX", "Weather"],
        riskNote: "The Weather app and its taskbar or Start weather tile stop working.") { }
}

public sealed class RemoveBingSearchTweak : AppxRemovalTweak
{
    public RemoveBingSearchTweak() : base("debloat.bing-search", "Remove Bing Search app",
        "Removes the package behind web suggestions and Bing results in Windows search.",
        ["Microsoft.BingSearch"], RiskLevel.Moderate, ["Debloat", "AppX", "Search"],
        riskNote: "Web suggestions in Start and taskbar search stop working. Local file and app search is not affected.") { }
}

public sealed class RemoveMediaPlayerTweak : AppxRemovalTweak
{
    public RemoveMediaPlayerTweak() : base("debloat.media-player", "Remove Media Player (Zune Music)",
        "Removes the built-in Media Player app previously called Groove Music.",
        ["Microsoft.ZuneMusic"], RiskLevel.Moderate, ["Debloat", "AppX", "Media"],
        riskNote: "Local music and video playback needs another player, such as VLC or Movies & TV.") { }
}

public sealed class RemoveMoviesAndTvTweak : AppxRemovalTweak
{
    public RemoveMoviesAndTvTweak() : base("debloat.movies-tv", "Remove Movies & TV (Zune Video)",
        "Removes the Movies & TV player app and its Store video playback integration.",
        ["Microsoft.ZuneVideo"], RiskLevel.Moderate, ["Debloat", "AppX", "Media"],
        riskNote: "Video files open with another player, and Store movie or TV playback stops working.") { }
}

public sealed class RemoveSkypeTweak : AppxRemovalTweak
{
    public RemoveSkypeTweak() : base("debloat.skype", "Remove Skype",
        "Removes the preinstalled Skype app.",
        ["Microsoft.SkypeApp"], RiskLevel.Moderate, ["Debloat", "AppX", "Communication"],
        riskNote: "Skype calls and notifications stop until you install Skype again.") { }
}

public sealed class RemovePhoneLinkTweak : AppxRemovalTweak
{
    public RemovePhoneLinkTweak() : base("debloat.phone-link", "Remove Phone Link",
        "Removes the Your Phone / Phone Link app for calls, texts, photos, and cross-device features.",
        ["Microsoft.YourPhone"], RiskLevel.Moderate, ["Debloat", "AppX", "Phone"],
        riskNote: "Phone Link and cross-device features stop working. The phone itself is not changed.") { }
}

public sealed class RemovePeopleTweak : AppxRemovalTweak
{
    public RemovePeopleTweak() : base("debloat.people", "Remove People",
        "Removes the People app that groups contacts from mail and social accounts.",
        ["Microsoft.People"], RiskLevel.Moderate, ["Debloat", "AppX", "Contacts"],
        riskNote: "The People app and its contact flyout stop working.") { }
}

public sealed class RemoveFeedbackHubTweak : AppxRemovalTweak
{
    public RemoveFeedbackHubTweak() : base("debloat.feedback-hub", "Remove Feedback Hub",
        "Removes the Windows Feedback Hub used to send feedback and problem reports to Microsoft.",
        ["Microsoft.WindowsFeedbackHub"], RiskLevel.Safe, ["Debloat", "AppX", "Feedback"]) { }
}

public sealed class RemoveGetHelpTweak : AppxRemovalTweak
{
    public RemoveGetHelpTweak() : base("debloat.get-help", "Remove Get Help",
        "Removes the Get Help app that opens Microsoft support chat and troubleshooting wizards.",
        ["Microsoft.GetHelp"], RiskLevel.Safe, ["Debloat", "AppX", "Support"]) { }
}

public sealed class RemoveGetStartedTweak : AppxRemovalTweak
{
    public RemoveGetStartedTweak() : base("debloat.get-started", "Remove Get Started (Tips)",
        "Removes the Get Started tips app that suggests Windows features after setup.",
        ["Microsoft.Getstarted"], RiskLevel.Safe, ["Debloat", "AppX", "Tips"]) { }
}

public sealed class RemoveCortanaTweak : AppxRemovalTweak
{
    public RemoveCortanaTweak() : base("debloat.cortana", "Remove Cortana",
        "Removes the legacy Cortana app on builds where it is still installed.",
        ["Microsoft.549981C3F5F10"], RiskLevel.Moderate, ["Debloat", "AppX", "Assistant"],
        riskNote: "Cortana voice and search features stop working. Windows Search is not affected.") { }
}

public sealed class RemoveMixedRealityTweak : AppxRemovalTweak
{
    public RemoveMixedRealityTweak() : base("debloat.mixed-reality", "Remove Mixed Reality Portal",
        "Removes the Windows Mixed Reality Portal app left over on older Windows 10 and 11 installs.",
        ["Microsoft.MixedReality.Portal"], RiskLevel.Safe, ["Debloat", "AppX", "MixedReality"]) { }
}

public sealed class Remove3DViewerTweak : AppxRemovalTweak
{
    public Remove3DViewerTweak() : base("debloat.3d-viewer", "Remove 3D Viewer",
        "Removes the 3D Viewer app used to open .glb and .fbx models.",
        ["Microsoft.Microsoft3DViewer"], RiskLevel.Safe, ["Debloat", "AppX", "3D"]) { }
}

public sealed class RemovePaint3DTweak : AppxRemovalTweak
{
    public RemovePaint3DTweak() : base("debloat.paint-3d", "Remove Paint 3D",
        "Removes Paint 3D. Classic Paint is not affected.",
        ["Microsoft.MSPaint"], RiskLevel.Safe, ["Debloat", "AppX", "3D"]) { }
}

public sealed class RemoveClipchampTweak : AppxRemovalTweak
{
    public RemoveClipchampTweak() : base("debloat.clipchamp", "Remove Clipchamp",
        "Removes the Clipchamp video editor that comes preinstalled on Windows 11.",
        ["Clipchamp.Clipchamp"], RiskLevel.Moderate, ["Debloat", "AppX", "Video"],
        riskNote: "Clipchamp projects cannot be edited in the app until it is reinstalled from the Store.") { }
}

public sealed class RemoveTeamsPersonalTweak : AppxRemovalTweak
{
    public RemoveTeamsPersonalTweak() : base("debloat.teams-personal", "Remove Microsoft Teams (personal)",
        "Removes the consumer Teams app that starts with Windows. Work or school Teams is not affected.",
        ["MicrosoftTeams", "MSTeams"], RiskLevel.Moderate, ["Debloat", "AppX", "Communication"],
        riskNote: "Personal Teams chats and calls stop until the app is reinstalled. The new work Teams client may also use the MSTeams package name.") { }
}

public sealed class RemoveTodoTweak : AppxRemovalTweak
{
    public RemoveTodoTweak() : base("debloat.todo", "Remove Microsoft To Do",
        "Removes the Microsoft To Do task app and its background sync.",
        ["Microsoft.Todos"], RiskLevel.Moderate, ["Debloat", "AppX", "Productivity"],
        riskNote: "Local To Do tasks are hidden until the app is reinstalled. Tasks stored in your Microsoft account are not deleted.") { }
}

public sealed class RemovePowerAutomateTweak : AppxRemovalTweak
{
    public RemovePowerAutomateTweak() : base("debloat.power-automate", "Remove Power Automate",
        "Removes the Power Automate Desktop flow app that is preinstalled on Windows 11.",
        ["Microsoft.PowerAutomateDesktop"], RiskLevel.Safe, ["Debloat", "AppX", "Productivity"]) { }
}

public sealed class RemoveAlarmsClockTweak : AppxRemovalTweak
{
    public RemoveAlarmsClockTweak() : base("debloat.alarms-clock", "Remove Alarms & Clock",
        "Removes the Alarms & Clock app, including timers, stopwatch, and world clock.",
        ["Microsoft.WindowsAlarms"], RiskLevel.Moderate, ["Debloat", "AppX", "Utilities"],
        riskNote: "Existing alarms and timers stop ringing until the app is reinstalled.") { }
}

public sealed class RemoveSoundRecorderTweak : AppxRemovalTweak
{
    public RemoveSoundRecorderTweak() : base("debloat.sound-recorder", "Remove Sound Recorder",
        "Removes the Windows Voice Recorder / Sound Recorder app.",
        ["Microsoft.WindowsSoundRecorder"], RiskLevel.Moderate, ["Debloat", "AppX", "Media"],
        riskNote: "Recordings can still be played, but the built-in recording app is gone.") { }
}

public sealed class RemoveCameraTweak : AppxRemovalTweak
{
    public RemoveCameraTweak() : base("debloat.camera", "Remove Camera",
        "Removes the Windows Camera app. Desktop apps can still use a webcam when installed separately.",
        ["Microsoft.WindowsCamera"], RiskLevel.Moderate, ["Debloat", "AppX", "Media"],
        riskNote: "The built-in Camera app is gone. Video calls in browsers and desktop apps are not affected.") { }
}

public sealed class RemoveCopilotTweak : AppxRemovalTweak
{
    public RemoveCopilotTweak() : base("debloat.copilot", "Remove Copilot",
        "Removes the Copilot app and its Windows AI provider package.",
        ["Microsoft.Copilot", "Microsoft.Windows.Ai.Copilot.Provider"], RiskLevel.Moderate, ["Debloat", "AppX", "AI", "Copilot"],
        riskNote: "Copilot and Windows AI features that use the provider stop working. Reinstall Copilot from the Microsoft Store to bring it back.") { }
}

public sealed class RemoveWidgetsTweak : AppxRemovalTweak
{
    public RemoveWidgetsTweak() : base("debloat.widgets", "Remove Widgets board",
        "Removes the Windows Web Experience package that drives the Widgets board and its feed.",
        ["MicrosoftWindows.Client.WebExperience"], RiskLevel.Moderate, ["Debloat", "AppX", "Widgets"],
        riskNote: "The Widgets board and taskbar Widgets button stop working. Some news and weather integrations also disappear.") { }
}

public sealed class RemoveDevHomeTweak : AppxRemovalTweak
{
    public RemoveDevHomeTweak() : base("debloat.dev-home", "Remove Dev Home / Windows Advanced Settings",
        "Removes the Dev Home package. On Windows 11 25H2 and later this package also provides Windows Advanced Settings.",
        ["Microsoft.Windows.DevHome"], RiskLevel.Moderate, ["Debloat", "AppX", "Developer"],
        riskNote: "On Windows 11 25H2 and later, the System > Advanced Settings page may disappear. Keep this app if you use that page.") { }
}

public sealed class RemoveQuickAssistTweak : AppxRemovalTweak
{
    public RemoveQuickAssistTweak() : base("debloat.quick-assist", "Remove Quick Assist",
        "Removes Microsoft Quick Assist, the remote-help app. Remote Desktop is not affected.",
        ["MicrosoftCorporationII.QuickAssist"], RiskLevel.Moderate, ["Debloat", "AppX", "Remote"],
        riskNote: "Microsoft support and family members cannot use Quick Assist to view or control this PC until it is reinstalled.") { }
}

public sealed class RemoveFamilySafetyTweak : AppxRemovalTweak
{
    public RemoveFamilySafetyTweak() : base("debloat.family-safety", "Remove Microsoft Family",
        "Removes the Microsoft Family Safety app used for parental controls and family screen-time reports.",
        ["MicrosoftCorporationII.MicrosoftFamily"], RiskLevel.Moderate, ["Debloat", "AppX", "Family"],
        riskNote: "Family setup, screen-time limits, and activity reports managed from this PC stop working.") { }
}

public sealed class RemoveMapsTweak : AppxRemovalTweak
{
    public RemoveMapsTweak() : base("debloat.maps", "Remove Microsoft Maps",
        "Removes the Windows Maps app and its offline map storage.",
        ["Microsoft.WindowsMaps"], RiskLevel.Moderate, ["Debloat", "AppX", "Maps"],
        riskNote: "Offline maps and directions in the Maps app stop working. Web maps are not affected.") { }
}

public sealed class RemoveOfficeHubTweak : AppxRemovalTweak
{
    public RemoveOfficeHubTweak() : base("debloat.office-hub", "Remove Microsoft 365 hub",
        "Removes the Microsoft 365 hub app that advertises Office subscriptions. Desktop Office is not touched.",
        ["Microsoft.MicrosoftOfficeHub"], RiskLevel.Safe, ["Debloat", "AppX", "Office"]) { }
}

public sealed class RemoveOneNoteUwpTweak : AppxRemovalTweak
{
    public RemoveOneNoteUwpTweak() : base("debloat.onenote-uwp", "Remove OneNote (UWP)",
        "Removes the UWP OneNote app. Desktop OneNote from Microsoft 365 is not touched.",
        ["Microsoft.Office.OneNote"], RiskLevel.Moderate, ["Debloat", "AppX", "Office"],
        riskNote: "OneNote notebooks stored on this PC open in the desktop app or web version only.") { }
}

public sealed class RemoveStickyNotesTweak : AppxRemovalTweak
{
    public RemoveStickyNotesTweak() : base("debloat.sticky-notes", "Remove Sticky Notes",
        "Removes the Sticky Notes app. Notes stored in your Microsoft account are not deleted.",
        ["Microsoft.MicrosoftStickyNotes"], RiskLevel.Moderate, ["Debloat", "AppX", "Notes"],
        riskNote: "Local sticky notes are hidden until the app is reinstalled.") { }
}

public sealed class RemoveNewOutlookTweak : AppxRemovalTweak
{
    public RemoveNewOutlookTweak() : base("debloat.outlook-new", "Remove new Outlook for Windows",
        "Removes the new Outlook app. Classic Outlook and mail stored on the server are not changed.",
        ["Microsoft.OutlookForWindows"], RiskLevel.Moderate, ["Debloat", "AppX", "Mail"],
        riskNote: "Mailto links and the new Outlook app stop working. Classic Outlook for Microsoft 365 is not affected.") { }
}

// ---------------------------------------------------------------- provisioned packages (new users)

public sealed class RemoveProvisionedCopilotTweak : AppxRemovalTweak
{
    public RemoveProvisionedCopilotTweak() : base("debloat.provisioned-copilot", "Remove provisioned Copilot",
        "Stops Copilot from being installed automatically for new user accounts on this PC.",
        ["Microsoft.Copilot"], RiskLevel.Moderate, ["Debloat", "AppX", "AI", "Provisioned", "Copilot"], provisioned: true) { }
}

public sealed class RemoveProvisionedXboxAppTweak : AppxRemovalTweak
{
    public RemoveProvisionedXboxAppTweak() : base("debloat.provisioned-xbox-app", "Remove provisioned Xbox (legacy)",
        "Stops the legacy Xbox Console Companion from being installed for new user accounts.",
        ["Microsoft.XboxApp"], RiskLevel.Safe, ["Debloat", "AppX", "Xbox", "Provisioned"], provisioned: true) { }
}

public sealed class RemoveProvisionedXboxGameBarTweak : AppxRemovalTweak
{
    public RemoveProvisionedXboxGameBarTweak() : base("debloat.provisioned-xbox-game-bar", "Remove provisioned Xbox Game Bar",
        "Stops Xbox Game Bar from being installed for new user accounts.",
        ["Microsoft.XboxGamingOverlay"], RiskLevel.Moderate, ["Debloat", "AppX", "Xbox", "Provisioned"], provisioned: true) { }
}

public sealed class RemoveProvisionedSolitaireTweak : AppxRemovalTweak
{
    public RemoveProvisionedSolitaireTweak() : base("debloat.provisioned-solitaire", "Remove provisioned Solitaire",
        "Stops Microsoft Solitaire Collection from being installed for new user accounts.",
        ["Microsoft.MicrosoftSolitaireCollection"], RiskLevel.Safe, ["Debloat", "AppX", "Games", "Provisioned"], provisioned: true) { }
}

public sealed class RemoveProvisionedBingNewsTweak : AppxRemovalTweak
{
    public RemoveProvisionedBingNewsTweak() : base("debloat.provisioned-bing-news", "Remove provisioned Microsoft News",
        "Stops the Bing News app from being installed for new user accounts.",
        ["Microsoft.BingNews"], RiskLevel.Safe, ["Debloat", "AppX", "News", "Provisioned"], provisioned: true) { }
}

public sealed class RemoveProvisionedBingWeatherTweak : AppxRemovalTweak
{
    public RemoveProvisionedBingWeatherTweak() : base("debloat.provisioned-bing-weather", "Remove provisioned MSN Weather",
        "Stops the Bing Weather app from being installed for new user accounts.",
        ["Microsoft.BingWeather"], RiskLevel.Safe, ["Debloat", "AppX", "Weather", "Provisioned"], provisioned: true) { }
}

public sealed class RemoveProvisionedClipchampTweak : AppxRemovalTweak
{
    public RemoveProvisionedClipchampTweak() : base("debloat.provisioned-clipchamp", "Remove provisioned Clipchamp",
        "Stops Clipchamp from being installed for new user accounts.",
        ["Clipchamp.Clipchamp"], RiskLevel.Moderate, ["Debloat", "AppX", "Video", "Provisioned"], provisioned: true) { }
}

public sealed class RemoveProvisionedTeamsTweak : AppxRemovalTweak
{
    public RemoveProvisionedTeamsTweak() : base("debloat.provisioned-teams", "Remove provisioned Microsoft Teams (personal)",
        "Stops the consumer Teams app from being installed for new user accounts.",
        ["MicrosoftTeams"], RiskLevel.Safe, ["Debloat", "AppX", "Communication", "Provisioned"], provisioned: true) { }
}

public sealed class RemoveProvisionedPhoneLinkTweak : AppxRemovalTweak
{
    public RemoveProvisionedPhoneLinkTweak() : base("debloat.provisioned-phone-link", "Remove provisioned Phone Link",
        "Stops Phone Link from being installed for new user accounts.",
        ["Microsoft.YourPhone"], RiskLevel.Moderate, ["Debloat", "AppX", "Phone", "Provisioned"], provisioned: true) { }
}

public sealed class RemoveProvisionedWidgetsTweak : AppxRemovalTweak
{
    public RemoveProvisionedWidgetsTweak() : base("debloat.provisioned-widgets", "Remove provisioned Widgets board",
        "Stops the Windows Web Experience package (Widgets) from being installed for new user accounts.",
        ["MicrosoftWindows.Client.WebExperience"], RiskLevel.Moderate, ["Debloat", "AppX", "Widgets", "Provisioned"],
        riskNote: "New user accounts on this PC will not get the Widgets board. The current user's Widgets package is removed by the separate Widgets tweak. Revert re-registers the app for the current user only when package files remain.",
        provisioned: true) { }
}

public sealed class RemoveProvisionedTodoTweak : AppxRemovalTweak
{
    public RemoveProvisionedTodoTweak() : base("debloat.provisioned-todo", "Remove provisioned Microsoft To Do",
        "Stops Microsoft To Do from being installed for new user accounts.",
        ["Microsoft.Todos"], RiskLevel.Safe, ["Debloat", "AppX", "Productivity", "Provisioned"], provisioned: true) { }
}

public sealed class RemoveProvisionedPowerAutomateTweak : AppxRemovalTweak
{
    public RemoveProvisionedPowerAutomateTweak() : base("debloat.provisioned-power-automate", "Remove provisioned Power Automate",
        "Stops Power Automate Desktop from being installed for new user accounts.",
        ["Microsoft.PowerAutomateDesktop"], RiskLevel.Safe, ["Debloat", "AppX", "Productivity", "Provisioned"], provisioned: true) { }
}

// ---------------------------------------------------------------- optional feature

/// <summary>Disables the Recall optional feature. Re-enabling is queued as the undo step.</summary>
public sealed class DisableRecallFeatureTweak : BaseOptimization
{
    public override string Key => "debloat.recall-feature";
    public override string Name => "Disable Recall (optional feature)";
    public override string ShortDescription => "Turns off the Recall optional feature that stores screenshots of your activity for AI search on Copilot+ PCs.";
    public override string Details =>
        "Optional feature: Recall (Get-WindowsOptionalFeature -Online -FeatureName Recall)\n" +
        "Disable-WindowsOptionalFeature -Online -FeatureName Recall -NoRestart\n" +
        "Revert: Enable-WindowsOptionalFeature -Online -FeatureName Recall -NoRestart -All";
    public override TweakCategory Category => TweakCategory.Debloat;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Debloat", "AI", "Recall", "OptionalFeature", "Privacy"];
    public override bool RequiresReboot => true;
    public override string? RiskNote => "Requires a restart to finish. Recall snapshots stop and the feature no longer starts with Windows. This tweak does nothing on PCs without the feature.";

    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        ctx.RunShellWithUndoAsync(
            "$f = Get-WindowsOptionalFeature -Online -FeatureName Recall -ErrorAction SilentlyContinue; " +
            "if ($f -and $f.State -eq 'Enabled') { Disable-WindowsOptionalFeature -Online -FeatureName Recall -NoRestart -ErrorAction Stop | Out-Null }; exit 0",
            "try { $f = Get-WindowsOptionalFeature -Online -FeatureName Recall -ErrorAction SilentlyContinue; " +
            "if ($f -and $f.State -ne 'Enabled') { Enable-WindowsOptionalFeature -Online -FeatureName Recall -NoRestart -All -ErrorAction Stop | Out-Null } } catch {}; exit 0",
            180, ct);
}
