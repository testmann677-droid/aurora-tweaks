using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using Microsoft.Win32;

namespace AuroraTweaks.Core.Catalog;

public sealed class DisableWindowAnimationsTweak : BaseOptimization
{
    public override string Key => "ux.disable-window-animations";
    public override string Name => "Disable Window Animations";
    public override string ShortDescription => "Turns off minimize and maximize animations so windows appear instantly.";
    public override string Details => @"HKCU\Control Panel\Desktop\WindowMetrics\MinAnimate = 0 (String)";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Visuals", "Gaming"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryStringAsync(RegistryHive.CurrentUser, @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0", ct).ConfigureAwait(false);
    }
}

public sealed class DisableTaskbarAnimationsTweak : BaseOptimization
{
    public override string Key => "ux.disable-taskbar-animations";
    public override string Name => "Disable Taskbar Animations";
    public override string ShortDescription => "Stops taskbar buttons and previews from fading and sliding.";
    public override string Details => @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarAnimations = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Visuals", "Gaming"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAnimations", 0, ct).ConfigureAwait(false);
    }
}

public sealed class DisableSnapAssistTweak : BaseOptimization
{
    public override string Key => "ux.disable-snap-assist";
    public override string Name => "Disable Snap Assist Suggestions";
    public override string ShortDescription => "Stops Windows from offering other windows to fill the screen after you snap one.";
    public override string Details => @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\SnapAssist = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Multitasking", "Windows11"];
    public override TweakCondition? Condition => TweakCondition.WindowsBuildAtLeast(22000, "Snap Assist layout options apply to Windows 11 (build 22000) and newer.");

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "SnapAssist", 0, ct).ConfigureAwait(false);
    }
}

public sealed class DisableRecentDocumentsTweak : BaseOptimization
{
    public override string Key => "ux.disable-recent-documents";
    public override string Name => "Disable Recent Documents";
    public override string ShortDescription => "Stops Explorer from tracking recent files and showing them in Quick Access.";
    public override string Details => @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Start_TrackDocs = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Explorer", "Privacy"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer", "Start_TrackDocs", 0, ct).ConfigureAwait(false);
    }
}

public sealed class DisableStartRecommendationsTweak : BaseOptimization
{
    public override string Key => "ux.disable-start-recommendations";
    public override string Name => "Disable Start Menu Recommendations";
    public override string ShortDescription => "Hides the Recommended section on the Windows 11 Start menu.";
    public override string Details =>
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\Explorer\HideRecommendedSection = 1 (DWORD)" + "\n" +
        @"HKCU\SOFTWARE\Policies\Microsoft\Windows\Explorer\HideRecommendedSection = 1 (DWORD)";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Start", "Windows11"];
    public override TweakCondition? Condition => TweakCondition.WindowsBuildAtLeast(22621, "Start recommendations policy applies to Windows 11 22H2 (build 22621) and newer.");

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", "HideRecommendedSection", 1, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", "HideRecommendedSection", 1, ct).ConfigureAwait(false);
    }
}

public sealed class ShowFileExtensionsTweak : BaseOptimization
{
    public override string Key => "ux.show-file-extensions";
    public override string Name => "Show File Extensions";
    public override string ShortDescription => "Shows .exe, .txt, and other extensions in File Explorer.";
    public override string Details => @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\HideFileExt = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Explorer"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", 0, ct).ConfigureAwait(false);
    }
}

public sealed class ShowHiddenFilesTweak : BaseOptimization
{
    public override string Key => "ux.show-hidden-files";
    public override string Name => "Show Hidden Files";
    public override string ShortDescription => "Shows files and folders with the hidden attribute in File Explorer.";
    public override string Details => @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Hidden = 1 (DWORD)";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["UX", "Explorer"];
    public override string? RiskNote => "Hidden files and folders become visible. Delete only files you recognize.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", 1, ct).ConfigureAwait(false);
    }
}

public sealed class DisableStartWebSearchTweak : BaseOptimization
{
    public override string Key => "ux.disable-start-web-search";
    public override string Name => "Disable Web Results in Start Search";
    public override string ShortDescription => "Keeps Start menu search on local apps and files instead of sending queries to Bing.";
    public override string Details =>
        @"HKCU\Software\Microsoft\Windows\CurrentVersion\SearchSettings\IsGlobalWebSearchProviderToggleEnabled = 0 (DWORD)" + "\n" +
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search\ConnectedSearchUseWeb = 0 (DWORD)" + "\n" +
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search\DisableWebSearch = 1 (DWORD)" + "\n" +
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search\AllowCloudSearch = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Search", "Privacy", "Windows11"];
    public override TweakCondition? Condition => TweakCondition.WindowsBuildAtLeast(22000, "The Start web search toggle applies to Windows 11 (build 22000) and newer.");

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\SearchSettings", "IsGlobalWebSearchProviderToggleEnabled", 0, ct).ConfigureAwait(false);
        const string policy = @"SOFTWARE\Policies\Microsoft\Windows\Windows Search";
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, policy, "ConnectedSearchUseWeb", 0, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, policy, "DisableWebSearch", 1, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, policy, "AllowCloudSearch", 0, ct).ConfigureAwait(false);
    }
}

public sealed class DisableExplorerSearchHistoryTweak : BaseOptimization
{
    public override string Key => "ux.disable-explorer-search-history";
    public override string Name => "Disable File Explorer Search History";
    public override string ShortDescription => "Stops File Explorer from showing previous search terms and suggestions in the search box.";
    public override string Details => @"HKCU\Software\Policies\Microsoft\Windows\Explorer\DisableSearchBoxSuggestions = 1 (DWORD)";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Explorer", "Privacy"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1, ct).ConfigureAwait(false);
    }
}

public sealed class UseClassicContextMenuTweak : BaseOptimization
{
    private const string ClsidKey = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
    private const string ApplyCommand =
        "$key = 'HKCU:\\Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\\InprocServer32'; " +
        "New-Item -Path $key -Force | Out-Null; Set-ItemProperty -Path $key -Name '(default)' -Value '' -Type String -ErrorAction Stop; " +
        "Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue; exit 0";
    private const string UndoCommand =
        "Remove-Item -Path 'HKCU:\\Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}' -Recurse -Force -ErrorAction SilentlyContinue; " +
        "Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue; exit 0";

    public override string Key => "ux.classic-context-menu";
    public override string Name => "Use Classic Context Menu";
    public override string ShortDescription => "Brings back the full Windows 10 right-click menu without the extra Show more options click.";
    public override string Details =>
        "PowerShell: create HKCU\\Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\\InprocServer32 with an empty default value, then restart explorer.exe." + "\n" +
        "Undo: remove that CLSID key and restart explorer.exe.";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["UX", "Explorer", "Windows11"];
    public override string? RiskNote => "Restarts Windows Explorer, so open File Explorer windows close. Windows 11 apps that only provide the new menu entries may lose those entries in the classic menu.";
    public override TweakCondition? Condition => TweakCondition.WindowsBuildAtLeast(22000, "The classic context menu tweak applies to Windows 11 (build 22000) and newer.");

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.RunShellWithUndoAsync(ApplyCommand, UndoCommand, 45, ct).ConfigureAwait(false);
    }
}

public sealed class ForceDarkModeTweak : BaseOptimization
{
    public override string Key => "ux.force-dark-mode";
    public override string Name => "Force Dark Mode for Apps and Windows";
    public override string ShortDescription => "Sets both the Windows shell and app theme to dark.";
    public override string Details =>
        @"HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme = 0 (DWORD)" + "\n" +
        @"HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\SystemUsesLightTheme = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Theme", "Visuals"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        const string path = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, path, "AppsUseLightTheme", 0, ct).ConfigureAwait(false);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, path, "SystemUsesLightTheme", 0, ct).ConfigureAwait(false);
    }
}

public sealed class DisableLockScreenCameraTweak : BaseOptimization
{
    public override string Key => "ux.disable-lock-screen-camera";
    public override string Name => "Disable Lock Screen Camera";
    public override string ShortDescription => "Stops the lock screen from activating the camera when you swipe from the edge.";
    public override string Details => @"HKLM\SOFTWARE\Policies\Microsoft\Windows\Personalization\NoLockScreenCamera = 1 (DWORD)";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Privacy", "LockScreen"];

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Personalization", "NoLockScreenCamera", 1, ct).ConfigureAwait(false);
    }
}

public sealed class DisableTaskbarWidgetsButtonTweak : BaseOptimization
{
    public override string Key => "ux.disable-taskbar-widgets-button";
    public override string Name => "Hide Taskbar Widgets Button";
    public override string ShortDescription => "Removes the Widgets button from the Windows 11 taskbar.";
    public override string Details => @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDa = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["UX", "Taskbar", "Windows11"];
    public override TweakCondition? Condition => TweakCondition.WindowsBuildAtLeast(22000, "The taskbar Widgets button setting applies to Windows 11 (build 22000) and newer.");

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", 0, ct).ConfigureAwait(false);
    }
}
