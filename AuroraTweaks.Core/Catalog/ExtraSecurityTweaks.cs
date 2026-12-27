using System.Text.Json;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;

namespace AuroraTweaks.Core.Catalog;

/// <summary>
/// Adds Defender exclusions for the Fortnite user-data folders. Existing exclusions are read
/// first; revert removes only the folders this tweak added.
/// </summary>
public sealed class DefenderFortniteExclusionsTweak : BaseOptimization
{
    public override string Key => "perf.defender-exclude-fortnite-folders";
    public override string Name => "Exclude Fortnite Folders from Defender Scanning";
    public override string ShortDescription => "Adds Microsoft Defender folder exclusions for Fortnite and Epic Games Launcher user data to reduce scan I/O during play.";
    public override string Details =>
        "PowerShell: Add-MpPreference -ExclusionPath \"%LOCALAPPDATA%\\FortniteGame\", \"%LOCALAPPDATA%\\EpicGamesLauncher\"" + "\n" +
        "Revert runs: Remove-MpPreference -ExclusionPath <only the folders this tweak added>";
    public override TweakCategory Category => TweakCategory.Performance;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Security", "Defender", "Fortnite"];
    public override string? RiskNote =>
        "Files in these two folders are no longer scanned in real time. Only the Fortnite and Epic Games Launcher user-data folders are excluded, not downloads or game binaries. Existing exclusions are preserved and revert removes only what Aurora added.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        var roots = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FortniteGame"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EpicGamesLauncher")
        };

        var query = await ctx.Shell.RunAsync(
            "$p = @((Get-MpPreference -ErrorAction Stop).ExclusionPath); if ($null -eq $p -or $p.Count -eq 0) { '[]' } else { ConvertTo-Json -InputObject @($p) -Compress }",
            30, ct).ConfigureAwait(false);
        if (!query.Success)
            throw new InvalidOperationException("Could not read Defender exclusions: " + FirstLine(query.Combined));

        var existing = ParseStringArray(query.StdOut);
        var missing = roots
            .Where(root => !existing.Any(e => string.Equals(e.TrimEnd('\\'), root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
            .ToList();
        if (missing.Count == 0)
            throw new InvalidOperationException("The Fortnite folders are already excluded from Defender scanning.");

        var list = string.Join(",", missing.Select(PsQuote));
        var apply = $"$paths = @({list}); foreach ($p in $paths) {{ Add-MpPreference -ExclusionPath $p -ErrorAction Stop }}; exit 0";
        var undo = $"$paths = @({list}); foreach ($p in $paths) {{ Remove-MpPreference -ExclusionPath $p -ErrorAction SilentlyContinue }}; exit 0";
        await ctx.RunShellWithUndoAsync(apply, undo, 45, ct).ConfigureAwait(false);
    }

    private static List<string> ParseStringArray(string json)
    {
        var list = new List<string>();
        if (string.IsNullOrWhiteSpace(json)) return list;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in doc.RootElement.EnumerateArray())
                    if (item.ValueKind == JsonValueKind.String) list.Add(item.GetString() ?? "");
            }
            else if (doc.RootElement.ValueKind == JsonValueKind.String)
            {
                list.Add(doc.RootElement.GetString() ?? "");
            }
        }
        catch (JsonException)
        {
            // Unexpected output is treated as "no known exclusions"; the add command still runs and reports real errors.
        }
        return list.Where(s => s.Length > 0).ToList();
    }

    private static string PsQuote(string value) => "'" + value.Replace("'", "''") + "'";

    private static string FirstLine(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "unknown error";
        var line = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? text;
        return line.Length > 220 ? line[..220] + "…" : line.Trim();
    }
}

/// <summary>Risky: turns off Microsoft Defender real-time monitoring through Set-MpPreference.</summary>
public sealed class DefenderRealtimeOffTweak : BaseOptimization
{
    public override string Key => "perf.defender-realtime-off";
    public override string Name => "Disable Microsoft Defender Real-Time Protection";
    public override string ShortDescription => "Turns off Defender real-time scanning with Set-MpPreference while you game, then restores it on revert.";
    public override string Details =>
        "PowerShell: Set-MpPreference -DisableRealtimeMonitoring $true" + "\n" +
        "Revert runs: Set-MpPreference -DisableRealtimeMonitoring $false";
    public override TweakCategory Category => TweakCategory.Performance;
    public override RiskLevel Risk => RiskLevel.Risky;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Security", "Defender", "Risky"];
    public override string? RiskNote =>
        "Real-time protection is turned OFF. Malware, ransomware and malicious downloads are not scanned while this tweak is active. Windows Tamper Protection may reject the change or re-enable protection after a short time. Apply this only if you understand the risk; keep the exclusion tweak as the safer choice.";
    public override bool RequiresReboot => false;

    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        ctx.RunShellWithUndoAsync(
            "Set-MpPreference -DisableRealtimeMonitoring $true -ErrorAction Stop; exit 0",
            "Set-MpPreference -DisableRealtimeMonitoring $false -ErrorAction SilentlyContinue; exit 0",
            30, ct);
}
