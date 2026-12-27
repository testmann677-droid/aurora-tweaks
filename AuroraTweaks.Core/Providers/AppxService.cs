using System.Text.Json;

namespace AuroraTweaks.Core.Providers;

public sealed record AppxPackageInfo(
    string Name,
    string PackageFullName,
    string PackageFamilyName,
    string? Version = null,
    string? InstallLocation = null,
    bool IsProvisioned = false);

/// <summary>AppX package inventory and removal through PowerShell. Revert re-registers packages when files remain.</summary>
public class AppxService
{
    private readonly ShellService _shell;

    public AppxService(ShellService? shell = null) => _shell = shell ?? new ShellService();

    public virtual async Task<IReadOnlyList<AppxPackageInfo>> ListInstalledAsync(CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return [];
        const string script =
            "$p = Get-AppxPackage -AllUsers | Select-Object Name, PackageFullName, PackageFamilyName, Version, InstallLocation; " +
            "if ($null -eq $p) { '[]' } else { $p | ConvertTo-Json -Compress -Depth 3 }";
        var result = await _shell.RunAsync(script, 90, ct).ConfigureAwait(false);
        if (!result.Success) return [];
        return ParseList(result.StdOut);
    }

    public virtual async Task<IReadOnlyList<AppxPackageInfo>> ListProvisionedAsync(CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return [];
        const string script =
            "$p = Get-AppxProvisionedPackage -Online | Select-Object DisplayName, PackageName; " +
            "if ($null -eq $p) { '[]' } else { $p | ConvertTo-Json -Compress -Depth 3 }";
        var result = await _shell.RunAsync(script, 90, ct).ConfigureAwait(false);
        if (!result.Success) return [];
        var list = new List<AppxPackageInfo>();
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(result.StdOut) ? "[]" : result.StdOut);
            foreach (var item in EnumerateItems(doc.RootElement))
            {
                var display = GetString(item, "DisplayName") ?? GetString(item, "PackageName") ?? "";
                if (string.IsNullOrWhiteSpace(display)) continue;
                list.Add(new AppxPackageInfo(display, GetString(item, "PackageName") ?? display, display, IsProvisioned: true));
            }
        }
        catch (JsonException)
        {
            // Malformed or localized output: return what was parsed.
        }
        return list;
    }

    /// <summary>Remove installed packages matching the given Name values. Returns true when the shell command succeeded.</summary>
    public virtual async Task<bool> RemoveInstalledAsync(IEnumerable<string> packageNames, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var names = packageNames.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (names.Count == 0) return true;
        var quoted = string.Join(",", names.Select(n => $"'{Escape(n)}'"));
        var script =
            $"$names = @({quoted}); foreach ($n in $names) {{ " +
            "Get-AppxPackage -Name $n -ErrorAction SilentlyContinue | Remove-AppxPackage -ErrorAction SilentlyContinue; " +
            "Get-AppxPackage -AllUsers -Name $n -ErrorAction SilentlyContinue | Remove-AppxPackage -AllUsers -ErrorAction SilentlyContinue -ErrorAction SilentlyContinue }; $global:LASTEXITCODE = 0";
        // Remove-AppxPackage -AllUsers has no -ErrorAction in some builds; keep the command compatible by running it separately.
        script =
            $"$names = @({quoted}); foreach ($n in $names) {{ " +
            "Get-AppxPackage -Name $n -ErrorAction SilentlyContinue | Remove-AppxPackage -ErrorAction SilentlyContinue }; " +
            "foreach ($n in $names) { try { Get-AppxPackage -AllUsers -Name $n -ErrorAction SilentlyContinue | Remove-AppxPackage -AllUsers -ErrorAction SilentlyContinue } catch {} }; exit 0";
        var result = await _shell.RunAsync(script, 180, ct).ConfigureAwait(false);
        return result.Success;
    }

    /// <summary>Remove provisioned packages so they do not return for new users.</summary>
    public virtual async Task<bool> RemoveProvisionedAsync(IEnumerable<string> packageNames, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var names = packageNames.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (names.Count == 0) return true;
        var quoted = string.Join(",", names.Select(n => $"'{Escape(n)}'"));
        var script =
            $"$names = @({quoted}); foreach ($n in $names) {{ " +
            "Get-AppxProvisionedPackage -Online | Where-Object { $_.DisplayName -eq $n } | " +
            "Remove-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue | Out-Null }; exit 0";
        var result = await _shell.RunAsync(script, 180, ct).ConfigureAwait(false);
        return result.Success;
    }

    /// <summary>Capture install locations for a set of packages as JSON so Revert can re-register them.</summary>
    public virtual async Task<string> CaptureManifestsAsync(IEnumerable<string> packageNames, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return "{}";
        var names = packageNames.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var quoted = string.Join(",", names.Select(n => $"'{Escape(n)}'"));
        var script =
            $"$names = @({quoted}); $r = @{{}}; foreach ($n in $names) {{ " +
            "$p = Get-AppxPackage -Name $n -ErrorAction SilentlyContinue | Select-Object -First 1; " +
            "if ($p -and $p.InstallLocation) { $r[$n] = $p.InstallLocation } }; $r | ConvertTo-Json -Compress";
        var result = await _shell.RunAsync(script, 90, ct).ConfigureAwait(false);
        return result.Success && !string.IsNullOrWhiteSpace(result.StdOut) ? result.StdOut.Trim() : "{}";
    }

    /// <summary>Re-register packages from a JSON map of package name to install location.</summary>
    public virtual async Task<bool> RestoreFromManifestsAsync(string manifestsJson, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var locations = ParseStringMap(manifestsJson);
        if (locations.Count == 0) return false;
        var pairs = string.Join(",", locations.Select(kv => $"@{{ Name = '{Escape(kv.Key)}'; Path = '{Escape(kv.Value)}' }}"));
        var script =
            $"$items = @({pairs}); foreach ($i in $items) {{ $m = Join-Path $i.Path 'AppxManifest.xml'; " +
            "if (Test-Path -LiteralPath $m) { try { Add-AppxPackage -DisableDevelopmentMode -Register $m -ErrorAction SilentlyContinue } catch {} } }; exit 0";
        var result = await _shell.RunAsync(script, 180, ct).ConfigureAwait(false);
        return result.Success;
    }

    public static Dictionary<string, string> ParseStringMap(string? json)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json)) return map;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return map;
            foreach (var prop in doc.RootElement.EnumerateObject())
                if (prop.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(prop.Value.GetString()))
                    map[prop.Name] = prop.Value.GetString()!;
        }
        catch (JsonException)
        {
            // Invalid JSON yields an empty map.
        }
        return map;
    }

    private static List<AppxPackageInfo> ParseList(string stdout)
    {
        var list = new List<AppxPackageInfo>();
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(stdout) ? "[]" : stdout);
            foreach (var item in EnumerateItems(doc.RootElement))
            {
                var name = GetString(item, "Name") ?? "";
                if (string.IsNullOrWhiteSpace(name)) continue;
                list.Add(new AppxPackageInfo(
                    name,
                    GetString(item, "PackageFullName") ?? name,
                    GetString(item, "PackageFamilyName") ?? name,
                    GetString(item, "Version"),
                    GetString(item, "InstallLocation")));
            }
        }
        catch (JsonException)
        {
            // Ignore malformed output.
        }
        return list;
    }

    private static IEnumerable<JsonElement> EnumerateItems(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in root.EnumerateArray())
                if (item.ValueKind == JsonValueKind.Object) yield return item;
        }
        else if (root.ValueKind == JsonValueKind.Object)
        {
            yield return root;
        }
    }

    private static string? GetString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string Escape(string text) => text.Replace("'", "''");
}
