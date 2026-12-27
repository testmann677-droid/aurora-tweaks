using System.Text.Json;

namespace AuroraTweaks.Core.Providers;

public sealed record NetworkAdapterInfo(
    string Name,
    string InterfaceDescription,
    string Status,
    int InterfaceIndex,
    string? MacAddress = null,
    string? IpAddress = null);

/// <summary>One editable adapter advanced property (for example Jumbo Packet, Flow Control, Interrupt Moderation).</summary>
public sealed record NetworkAdvancedPropertyInfo(
    string DisplayName,
    string RegistryKeyword,
    string RegistryValue,
    string DisplayValue,
    IReadOnlyList<string> AllowedDisplayValues);

/// <summary>Network adapter inventory and live property editing through PowerShell NetTCPIP cmdlets.</summary>
public class NetworkService
{
    private readonly ShellService _shell;

    public NetworkService(ShellService? shell = null) => _shell = shell ?? new ShellService();

    public virtual async Task<IReadOnlyList<NetworkAdapterInfo>> GetAdaptersAsync(CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return [];
        const string script =
            "$a = Get-NetAdapter | Select-Object Name, InterfaceDescription, Status, InterfaceIndex, MacAddress; " +
            "if ($null -eq $a) { '[]' } else { $a | ConvertTo-Json -Compress -Depth 3 }";
        var result = await _shell.RunAsync(script, 45, ct).ConfigureAwait(false);
        if (!result.Success || string.IsNullOrWhiteSpace(result.StdOut)) return [];
        var list = new List<NetworkAdapterInfo>();
        try
        {
            using var doc = JsonDocument.Parse(result.StdOut);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in doc.RootElement.EnumerateArray())
                {
                    var name = GetString(item, "Name") ?? "";
                    if (name.Length == 0) continue;
                    list.Add(new NetworkAdapterInfo(
                        name,
                        GetString(item, "InterfaceDescription") ?? name,
                        GetString(item, "Status") ?? "Unknown",
                        GetInt(item, "InterfaceIndex"),
                        GetString(item, "MacAddress")));
                }
            }
        }
        catch (JsonException)
        {
            // Return an empty list when PowerShell output is unexpected.
        }
        return list;
    }

    /// <summary>List advanced properties for one adapter, including current and allowed values.</summary>
    public virtual async Task<IReadOnlyList<NetworkAdvancedPropertyInfo>> GetAdvancedPropertiesAsync(string adapterName, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows() || string.IsNullOrWhiteSpace(adapterName)) return [];
        var script =
            $"$p = @(Get-NetAdapterAdvancedProperty -Name '{Escape(adapterName)}' -ErrorAction Stop | " +
            "Select-Object DisplayName, RegistryKeyword, RegistryValue, DisplayValue, ValidDisplayValues); " +
            "if ($p.Count -eq 0) { '[]' } else { ConvertTo-Json -InputObject @($p) -Compress -Depth 4 }";
        var result = await _shell.RunAsync(script, 45, ct).ConfigureAwait(false);
        if (!result.Success || string.IsNullOrWhiteSpace(result.StdOut)) return [];
        var list = new List<NetworkAdvancedPropertyInfo>();
        try
        {
            using var doc = JsonDocument.Parse(result.StdOut);
            foreach (var item in EnumerateObjects(doc.RootElement))
            {
                var keyword = GetString(item, "RegistryKeyword") ?? "";
                if (keyword.Length == 0) continue;
                var displayName = GetString(item, "DisplayName") ?? keyword;
                var displayValue = GetString(item, "DisplayValue") ?? "";
                var registryValue = GetComponentString(item, "RegistryValue");
                var allowed = GetStringArray(item, "ValidDisplayValues");
                list.Add(new NetworkAdvancedPropertyInfo(displayName, keyword, registryValue, displayValue, allowed));
            }
        }
        catch (JsonException)
        {
            // Malformed PowerShell output yields an empty list.
        }
        return list.OrderBy(p => p.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public virtual async Task<bool> SetAdvancedPropertyAsync(string adapterName, string propertyName, string value, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var script =
            $"Set-NetAdapterAdvancedProperty -Name '{Escape(adapterName)}' -RegistryKeyword '{Escape(propertyName)}' " +
            $"-RegistryValue '{Escape(value)}' -NoRestart -ErrorAction Stop; exit 0";
        var result = await _shell.RunAsync(script, 45, ct).ConfigureAwait(false);
        return result.Success;
    }

    public virtual async Task<string?> GetAdvancedPropertyAsync(string adapterName, string propertyName, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return null;
        var script =
            $"(Get-NetAdapterAdvancedProperty -Name '{Escape(adapterName)}' -RegistryKeyword '{Escape(propertyName)}' -ErrorAction SilentlyContinue | " +
            "Select-Object -First 1 -ExpandProperty RegistryValue)";
        var result = await _shell.RunAsync(script, 45, ct).ConfigureAwait(false);
        return result.Success && !string.IsNullOrWhiteSpace(result.StdOut) ? result.StdOut.Trim() : null;
    }

    public virtual async Task<bool> SetDnsAsync(string adapterName, IReadOnlyList<string> servers, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var list = string.Join(",", servers.Select(s => $"'{Escape(s)}'"));
        var script =
            $"$s = @({list}); if ($s.Count -gt 0) {{ Set-DnsClientServerAddress -InterfaceAlias '{Escape(adapterName)}' -ServerAddresses $s -ErrorAction Stop }} " +
            $"else {{ Set-DnsClientServerAddress -InterfaceAlias '{Escape(adapterName)}' -ResetServerAddresses -ErrorAction Stop }}; exit 0";
        var result = await _shell.RunAsync(script, 45, ct).ConfigureAwait(false);
        return result.Success;
    }

    /// <summary>Default IPv4 gateway, used as the first Ping Wall target.</summary>
    public virtual async Task<string?> GetDefaultGatewayAsync(CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return null;
        var result = await _shell.RunAsync(
            "(Get-NetRoute -DestinationPrefix '0.0.0.0/0' -ErrorAction SilentlyContinue | Sort-Object RouteMetric | Select-Object -First 1 -ExpandProperty NextHop)", 30, ct).ConfigureAwait(false);
        var text = result.Success ? result.StdOut.Trim().Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() : null;
        return System.Net.IPAddress.TryParse(text, out _) ? text : null;
    }

    private static string? GetString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) ? value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null
        } : null;

    private static int GetInt(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.TryGetInt32(out var parsed) ? parsed : 0;

    private static IEnumerable<JsonElement> EnumerateObjects(JsonElement root)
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

    private static string GetComponentString(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out var value)) return "";
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? "",
            JsonValueKind.Number => value.GetRawText(),
            JsonValueKind.True => "1",
            JsonValueKind.False => "0",
            JsonValueKind.Array => string.Join(",", value.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetRawText())),
            _ => ""
        };
    }

    private static IReadOnlyList<string> GetStringArray(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out var value)) return [];
        if (value.ValueKind == JsonValueKind.Array)
            return value.EnumerateArray()
                .Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : v.GetRawText())
                .Where(v => v.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()))
            return [value.GetString()!];
        return [];
    }

    private static string Escape(string text) => text.Replace("'", "''");
}
