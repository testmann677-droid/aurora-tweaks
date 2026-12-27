using System.Text;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using Microsoft.Win32;

namespace AuroraTweaks.Core.Catalog;

/// <summary>Small INI merger that preserves unrelated lines and sections.</summary>
internal static class FortniteIniEditor
{
    public static string Merge(string? existing, IReadOnlyList<(string Section, string Key, string Value)> values)
    {
        var text = (existing ?? "").TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = text.Length == 0 ? new List<string>() : text.Split('\n').ToList();
        if (lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);

        foreach (var (section, key, value) in values)
            SetValue(lines, section, key, value);

        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }

    private static void SetValue(List<string> lines, string section, string key, string value)
    {
        var header = "[" + section + "]";
        var headerIndex = lines.FindIndex(l => string.Equals(l.Trim(), header, StringComparison.OrdinalIgnoreCase));
        if (headerIndex < 0)
        {
            if (lines.Count > 0 && lines[^1].Trim().Length != 0) lines.Add("");
            lines.Add(header);
            lines.Add($"{key}={value}");
            return;
        }

        var nextHeader = lines.FindIndex(headerIndex + 1, l => l.TrimStart().StartsWith('[') && l.TrimEnd().EndsWith(']'));
        var end = nextHeader < 0 ? lines.Count : nextHeader;

        for (var i = headerIndex + 1; i < end; i++)
        {
            var trimmed = lines[i].TrimStart();
            if (trimmed.StartsWith(';') || trimmed.StartsWith('#')) continue;
            var eq = trimmed.IndexOf('=');
            if (eq <= 0) continue;
            if (string.Equals(trimmed[..eq].Trim(), key, StringComparison.OrdinalIgnoreCase))
            {
                lines[i] = $"{key}={value}";
                return;
            }
        }

        var insertAt = end;
        while (insertAt - 1 > headerIndex && lines[insertAt - 1].Trim().Length == 0) insertAt--;
        lines.Insert(insertAt, $"{key}={value}");
    }
}

/// <summary>Base for Fortnite INI tweaks. Backs up the original file, then writes a merged copy.</summary>
public abstract class FortniteIniTweakBase : BaseOptimization
{
    public override TweakCategory Category => TweakCategory.Fortnite;
    public override IReadOnlyList<string> Tags => ["Fortnite", "Gaming"];

    protected abstract string ConfigFileName { get; }
    protected abstract string BackupLabel { get; }
    protected abstract IReadOnlyList<(string Section, string Key, string Value)> Settings { get; }

    protected string TargetExpression => "Join-Path $env:LOCALAPPDATA 'FortniteGame\\Saved\\Config\\WindowsClient\\" + ConfigFileName + "'";

    protected string BuildDetails()
    {
        var groups = Settings.GroupBy(s => s.Section);
        var lines = new List<string> { @"%LOCALAPPDATA%\FortniteGame\Saved\Config\WindowsClient\" + ConfigFileName };
        foreach (var group in groups)
        {
            lines.Add("[" + group.Key + "]");
            lines.AddRange(group.Select(s => $"{s.Key}={s.Value}"));
        }
        return string.Join("\n", lines);
    }

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var target = TargetExpression;
        var read = await ctx.Shell.RunAsync(
            $"$target = {target}; if (Test-Path -LiteralPath $target) {{ [Console]::Out.Write((Get-Content -LiteralPath $target -Raw -ErrorAction Stop)) }}",
            30, ct).ConfigureAwait(false);
        if (!read.Success)
            throw new InvalidOperationException("Could not read the Fortnite config file: " + FirstLine(read.Combined));

        var merged = FortniteIniEditor.Merge(read.StdOut, Settings);
        var safeLabel = string.Concat(BackupLabel.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-'));
        var backupPath = Path.Combine(ctx.Runtime.Paths.Backups,
            $"fortnite-{safeLabel}-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.ini");
        var backup = PsQuote(backupPath);
        var payload = Convert.ToBase64String(Encoding.UTF8.GetBytes(merged));

        // The marker records that the file did not exist before this tweak. Without it, a failed
        // apply (for example a failed backup copy) must not delete a pre-existing original on undo.
        var apply =
            $"$target = {target}; $backup = {backup}; $marker = {PsQuote(backupPath + ".absent")}; " +
            "New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null; " +
            "New-Item -ItemType Directory -Force -Path (Split-Path -Parent $backup) | Out-Null; " +
            "if (Test-Path -LiteralPath $target) { Copy-Item -LiteralPath $target -Destination $backup -Force -ErrorAction Stop } " +
            "else { Set-Content -LiteralPath $marker -Value 'absent' -Encoding ASCII -ErrorAction Stop }; " +
            $"$text = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('{payload}')); " +
            "Set-Content -LiteralPath $target -Value $text -Encoding UTF8 -ErrorAction Stop; exit 0";

        var undo =
            $"$target = {target}; $backup = {backup}; $marker = {PsQuote(backupPath + ".absent")}; " +
            "if (Test-Path -LiteralPath $backup) { Copy-Item -LiteralPath $backup -Destination $target -Force -ErrorAction Stop; Remove-Item -LiteralPath $backup -Force -ErrorAction SilentlyContinue } " +
            "elseif (Test-Path -LiteralPath $marker) { Remove-Item -LiteralPath $target -Force -ErrorAction SilentlyContinue; Remove-Item -LiteralPath $marker -Force -ErrorAction SilentlyContinue }; exit 0";

        await ctx.RunShellWithUndoAsync(apply, undo, 60, ct).ConfigureAwait(false);
    }

    internal static string PsQuote(string value) => "'" + value.Replace("'", "''") + "'";

    private static string FirstLine(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "no output";
        return text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? "no output";
    }
}

public sealed class FortnitePerformanceSettingsTweak : FortniteIniTweakBase
{
    private static readonly (string Section, string Key, string Value)[] Values =
    [
        ("ScalabilityGroups", "sg.ResolutionQuality", "100"),
        ("ScalabilityGroups", "sg.ViewDistanceQuality", "0"),
        ("ScalabilityGroups", "sg.AntiAliasingQuality", "0"),
        ("ScalabilityGroups", "sg.ShadowQuality", "0"),
        ("ScalabilityGroups", "sg.PostProcessQuality", "0"),
        ("ScalabilityGroups", "sg.TextureQuality", "0"),
        ("ScalabilityGroups", "sg.EffectsQuality", "0"),
        ("ScalabilityGroups", "sg.FoliageQuality", "0"),
        ("ScalabilityGroups", "sg.ShadingQuality", "0"),
        ("Main", "bUseVSync", "False"),
        ("Main", "FrameRateLimit", "240"),
        ("Main", "PreferredFullscreenMode", "0"),
        ("Main", "FullscreenMode", "0"),
        ("Main", "LastConfirmedFullscreenMode", "0")
    ];

    public override string Key => "fortnite.performance-game-user-settings";
    public override string Name => "Fortnite: Competitive GameUserSettings";
    public override string ShortDescription => "Writes a low-effects, fullscreen, uncapped-frame-rate GameUserSettings.ini for Fortnite.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override string? RiskNote => "Sets all scalability groups to low except resolution at 100%. The game's custom video settings are replaced. The original file is backed up and restored on revert.";
    protected override string ConfigFileName => "GameUserSettings.ini";
    protected override string BackupLabel => "GameUserSettings";
    protected override IReadOnlyList<(string Section, string Key, string Value)> Settings => Values;
}

public sealed class FortniteDisableTextureStreamingTweak : FortniteIniTweakBase
{
    public override string Key => "fortnite.disable-texture-streaming";
    public override string Name => "Fortnite: Disable Texture Streaming";
    public override string ShortDescription => "Loads full-resolution textures instead of streaming them during play.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override string? RiskNote => "Uses more video memory and can increase stutter on cards with 6 GB VRAM or less. Other Engine.ini settings are preserved.";
    protected override string ConfigFileName => "Engine.ini";
    protected override string BackupLabel => "Engine-NoTextureStreaming";
    protected override IReadOnlyList<(string Section, string Key, string Value)> Settings => [("SystemSettings", "r.TextureStreaming", "0")];
}

public sealed class FortniteDisableMotionBlurTweak : FortniteIniTweakBase
{
    public override string Key => "fortnite.disable-motion-blur";
    public override string Name => "Fortnite: Disable Motion Blur";
    public override string ShortDescription => "Turns off camera and object motion blur for a clearer image.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Safe;
    protected override string ConfigFileName => "Engine.ini";
    protected override string BackupLabel => "Engine-NoMotionBlur";
    protected override IReadOnlyList<(string Section, string Key, string Value)> Settings => [("SystemSettings", "r.MotionBlurQuality", "0")];
}

public sealed class FortniteDisableVsyncEngineTweak : FortniteIniTweakBase
{
    public override string Key => "fortnite.disable-vsync-engine";
    public override string Name => "Fortnite: Disable Engine VSync";
    public override string ShortDescription => "Turns off Unreal Engine VSync so Fortnite can present frames without waiting for the display refresh.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Safe;
    public override string? RiskNote => "Screen tearing can appear when the frame rate is above or below the refresh rate. A monitor-level VRR or VSync setting still applies.";
    protected override string ConfigFileName => "Engine.ini";
    protected override string BackupLabel => "Engine-NoVSync";
    protected override IReadOnlyList<(string Section, string Key, string Value)> Settings => [("SystemSettings", "r.VSync", "0")];
}

public sealed class FortniteReduceFrameLagTweak : FortniteIniTweakBase
{
    public override string Key => "fortnite.reduce-frame-thread-lag";
    public override string Name => "Fortnite: Reduce One-Frame Thread Lag";
    public override string ShortDescription => "Lets the render thread run without waiting an extra frame, which can lower input latency.";
    public override string Details => BuildDetails();
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override string? RiskNote => "Can lower FPS on CPU-limited systems and is not officially supported by Epic. Revert if frame pacing gets worse.";
    protected override string ConfigFileName => "Engine.ini";
    protected override string BackupLabel => "Engine-LowLag";
    protected override IReadOnlyList<(string Section, string Key, string Value)> Settings => [("SystemSettings", "r.OneFrameThreadLag", "0")];
}

public sealed class FortniteShippingPriorityTweak : BaseOptimization
{
    public override string Key => "fortnite.ifeo-shipping-priority";
    public override string Name => "Fortnite: Safe IFEO Priority for Game Process";
    public override string ShortDescription => "Sets the Fortnite shipping process to Below Normal priority through IFEO.";
    public override string Details =>
        @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\FortniteClient-Win64-Shipping.exe\PerfOptions\CpuPriorityClass = 5 (DWORD, Below Normal)";
    public override TweakCategory Category => TweakCategory.Fortnite;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Fortnite", "Gaming", "Priority", "AntiCheat"];
    public override string? RiskNote => "Uses Below Normal (5) only. High and Realtime priority are never written, which keeps this safe with anti-cheat.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\FortniteClient-Win64-Shipping.exe\PerfOptions",
            "CpuPriorityClass", 5, ct).ConfigureAwait(false);
    }
}

public sealed class FortniteLauncherPriorityTweak : BaseOptimization
{
    public override string Key => "fortnite.ifeo-launcher-priority";
    public override string Name => "Fortnite: Safe IFEO Priority for Launcher";
    public override string ShortDescription => "Keeps the Fortnite launcher at Below Normal priority so it yields CPU time to the game.";
    public override string Details =>
        @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\FortniteLauncher.exe\PerfOptions\CpuPriorityClass = 5 (DWORD, Below Normal)";
    public override TweakCategory Category => TweakCategory.Fortnite;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Fortnite", "Gaming", "Priority", "AntiCheat"];
    public override string? RiskNote => "Uses Below Normal (5) only. High and Realtime priority are never written.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.LocalMachine,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\FortniteLauncher.exe\PerfOptions",
            "CpuPriorityClass", 5, ct).ConfigureAwait(false);
    }
}

public sealed class FortniteDisableFullscreenOptimizationsTweak : BaseOptimization
{
    private static string ShippingExe => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FortniteGame", "Binaries", "Win64", "FortniteClient-Win64-Shipping.exe");

    public override string Key => "fortnite.disable-fullscreen-optimizations";
    public override string Name => "Fortnite: Disable Fullscreen Optimizations";
    public override string ShortDescription => "Tells Windows to run the Fortnite shipping executable in true exclusive fullscreen mode.";
    public override string Details =>
        @"HKCU\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers\<%LOCALAPPDATA%\FortniteGame\Binaries\Win64\FortniteClient-Win64-Shipping.exe> = ""~ DISABLEDXMAXIMIZEDWINDOWEDMODE"" (String)";
    public override TweakCategory Category => TweakCategory.Fortnite;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Fortnite", "Gaming", "Fullscreen", "Latency"];
    public override string? RiskNote => "Alt-Tab can become slower and overlays may behave differently. If Fortnite is installed in a non-default folder, the entry will not match the game executable.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryStringAsync(RegistryHive.CurrentUser,
            @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers",
            ShippingExe, "~ DISABLEDXMAXIMIZEDWINDOWEDMODE", ct).ConfigureAwait(false);
    }
}

public sealed class FortniteHighPerformanceGpuTweak : BaseOptimization
{
    private static string ShippingExe => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FortniteGame", "Binaries", "Win64", "FortniteClient-Win64-Shipping.exe");

    public override string Key => "fortnite.high-performance-gpu";
    public override string Name => "Fortnite: Prefer High-Performance GPU";
    public override string ShortDescription => "Asks Windows to run Fortnite on the discrete GPU instead of integrated graphics.";
    public override string Details =>
        @"HKCU\Software\Microsoft\DirectX\UserGpuPreferences\<%LOCALAPPDATA%\FortniteGame\Binaries\Win64\FortniteClient-Win64-Shipping.exe> = ""GpuPreference=2;"" (String)";
    public override TweakCategory Category => TweakCategory.Fortnite;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Fortnite", "Gaming", "GPU"];
    public override string? RiskNote => "On laptops this uses more battery. If Fortnite is installed in a non-default folder, the entry will not match the game executable.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryStringAsync(RegistryHive.CurrentUser,
            @"Software\Microsoft\DirectX\UserGpuPreferences",
            ShippingExe, "GpuPreference=2;", ct).ConfigureAwait(false);
    }
}
