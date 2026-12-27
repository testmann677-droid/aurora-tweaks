using System.Globalization;
using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Models;
using Microsoft.Win32;

namespace AuroraTweaks.Core.Providers;

/// <summary>Read and write registry values (64-bit view). Serialization helpers live here too.</summary>
public class RegistryService
{
    private readonly IRegistryBackend _backend;

    public RegistryService(IRegistryBackend? backend = null)
    {
        _backend = backend ?? new WindowsRegistryBackend();
    }

    public virtual RegistryValueSnapshot GetValue(RegistryHive hive, string subKeyPath, string valueName) =>
        _backend.GetValue(hive, subKeyPath, valueName);

    public virtual void SetValue(RegistryHive hive, string subKeyPath, string valueName, object value, RegistryValueKind kind) =>
        _backend.SetValue(hive, subKeyPath, valueName, value, kind);

    public virtual void DeleteValue(RegistryHive hive, string subKeyPath, string valueName) =>
        _backend.DeleteValue(hive, subKeyPath, valueName);

    public virtual bool KeyExists(RegistryHive hive, string subKeyPath) => _backend.KeyExists(hive, subKeyPath);

    public int? GetDword(RegistryHive hive, string subKeyPath, string valueName) =>
        TryGetInt(GetValue(hive, subKeyPath, valueName));

    public long? GetQword(RegistryHive hive, string subKeyPath, string valueName) =>
        TryGetLong(GetValue(hive, subKeyPath, valueName));

    public string? GetString(RegistryHive hive, string subKeyPath, string valueName, bool expand = false)
    {
        var snapshot = GetValue(hive, subKeyPath, valueName);
        if (!snapshot.Exists || snapshot.Value is null) return null;
        var text = Convert.ToString(snapshot.Value, CultureInfo.InvariantCulture);
        if (expand && !string.IsNullOrEmpty(text)) text = Environment.ExpandEnvironmentVariables(text);
        return text;
    }

    public bool ValueExists(RegistryHive hive, string subKeyPath, string valueName) =>
        GetValue(hive, subKeyPath, valueName).Exists;

    public static int? TryGetInt(RegistryValueSnapshot snapshot)
    {
        if (!snapshot.Exists || snapshot.Value is null) return null;
        try
        {
            return snapshot.Value switch
            {
                int i => i,
                uint ui => unchecked((int)ui),
                long l => unchecked((int)l),
                short s => s,
                byte[] bytes when bytes.Length >= 4 => BitConverter.ToInt32(bytes, 0),
                string text when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) => parsed,
                _ => Convert.ToInt32(snapshot.Value, CultureInfo.InvariantCulture)
            };
        }
        catch
        {
            return null;
        }
    }

    public static long? TryGetLong(RegistryValueSnapshot snapshot)
    {
        if (!snapshot.Exists || snapshot.Value is null) return null;
        try
        {
            return snapshot.Value switch
            {
                long l => l,
                int i => i,
                uint ui => ui,
                string text when long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) => parsed,
                _ => Convert.ToInt64(snapshot.Value, CultureInfo.InvariantCulture)
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Serialize a registry value to text that can be stored in a revert JSON step.</summary>
    public static string SerializeValue(object? value, RegistryValueKind kind)
    {
        if (value is null) return "";
        return kind switch
        {
            RegistryValueKind.DWord => Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
            RegistryValueKind.QWord => Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
            RegistryValueKind.Binary => Convert.ToBase64String((byte[])value),
            RegistryValueKind.MultiString => JsonSerializer.Serialize((string[])value),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? ""
        };
    }

    /// <summary>Rebuild a typed registry value from a revert step.</summary>
    public static (object Value, RegistryValueKind Kind) DeserializeValue(string? text, string? kindText)
    {
        var kind = Enum.TryParse<RegistryValueKind>(kindText, true, out var parsedKind) ? parsedKind : RegistryValueKind.String;
        text ??= "";
        return kind switch
        {
            RegistryValueKind.DWord => (int.Parse(text, CultureInfo.InvariantCulture), kind),
            RegistryValueKind.QWord => (long.Parse(text, CultureInfo.InvariantCulture), kind),
            RegistryValueKind.Binary => (Convert.FromBase64String(text), kind),
            RegistryValueKind.MultiString => (JsonSerializer.Deserialize<string[]>(text) ?? [], kind),
            _ => (text, kind)
        };
    }

    public static object ConvertStringValue(string value, RegistryValueKind kind) => kind switch
    {
        RegistryValueKind.DWord => int.Parse(value, CultureInfo.InvariantCulture),
        RegistryValueKind.QWord => long.Parse(value, CultureInfo.InvariantCulture),
        RegistryValueKind.Binary => Convert.FromBase64String(value),
        _ => value
    };
}

/// <summary>Real registry backend. Uses the 64-bit registry view on 64-bit Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsRegistryBackend : IRegistryBackend
{
    private const string UserPrefix = @"HKEY_USERS\";

    public RegistryValueSnapshot GetValue(RegistryHive hive, string subKeyPath, string valueName)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(Normalize(subKeyPath), writable: false);
            if (key is null) return new RegistryValueSnapshot(false, null, RegistryValueKind.Unknown);
            var names = key.GetValueNames();
            var match = names.FirstOrDefault(n => string.Equals(n, valueName, StringComparison.OrdinalIgnoreCase));
            if (match is null && valueName.Length > 0) return new RegistryValueSnapshot(false, null, RegistryValueKind.Unknown);
            var name = valueName.Length == 0 ? "" : match ?? valueName;
            var value = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (value is null && !names.Contains(name, StringComparer.OrdinalIgnoreCase))
                return new RegistryValueSnapshot(false, null, RegistryValueKind.Unknown);
            return new RegistryValueSnapshot(true, value, key.GetValueKind(name));
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return new RegistryValueSnapshot(false, null, RegistryValueKind.Unknown);
        }
    }

    public void SetValue(RegistryHive hive, string subKeyPath, string valueName, object value, RegistryValueKind kind)
    {
        using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        using var key = baseKey.CreateSubKey(Normalize(subKeyPath), writable: true)
            ?? throw new InvalidOperationException($"Could not open or create registry key {hive}\\{subKeyPath}.");
        key.SetValue(valueName, value, kind);
    }

    public void DeleteValue(RegistryHive hive, string subKeyPath, string valueName)
    {
        using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        using var key = baseKey.OpenSubKey(Normalize(subKeyPath), writable: true);
        key?.DeleteValue(valueName, throwOnMissingValue: false);
    }

    public bool KeyExists(RegistryHive hive, string subKeyPath)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(Normalize(subKeyPath), writable: false);
            return key is not null;
        }
        catch
        {
            return false;
        }
    }

    private static string Normalize(string subKeyPath) => subKeyPath.Trim().TrimStart('\\');
}
