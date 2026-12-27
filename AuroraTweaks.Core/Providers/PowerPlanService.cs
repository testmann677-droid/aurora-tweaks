using System.Text.RegularExpressions;

namespace AuroraTweaks.Core.Providers;

public sealed record PowerPlanInfo(Guid Id, string Name, bool IsActive = false);

/// <summary>Well-known power setting GUIDs used by the Aurora PowerPlan.</summary>
public static class PowerSettingGuids
{
    public static readonly Guid UltimatePerformance = new("e9a42b02-d5df-448d-aa00-03f14749eb61");
    public static readonly Guid HighPerformance = new("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
    public static readonly Guid Balanced = new("381b4222-f694-41f0-9685-ff5bb260df2e");
    public static readonly Guid PowerSaver = new("a1841308-3541-4fab-bc81-f71556f20b4a");

    public static readonly Guid ProcessorSubgroup = new("54533251-82be-4824-96c1-47b60b740d00");
    public static readonly Guid ProcessorMinState = new("893dee8e-2bef-41e0-89c6-b55d0929964c");
    public static readonly Guid ProcessorMaxState = new("bc5038f7-23e0-4960-96da-33abaf5935ec");
    public static readonly Guid CoreParkingMin = new("0cc5b647-c1df-4637-891a-dec35c318583");
    public static readonly Guid CoreParkingMax = new("ea062031-0e34-4ff1-9b6d-eb1059334028");

    public static readonly Guid UsbSubgroup = new("2a737441-1930-4402-8d77-b2bebba308a3");
    public static readonly Guid UsbSelectiveSuspend = new("48e6b7a6-50f5-4782-a5d4-53bb8f07e226");

    public static readonly Guid DiskSubgroup = new("0012ee47-9041-4b5d-9b77-535fba8b1442");
    public static readonly Guid DiskSleep = new("6738e2c4-e8a5-4a42-b16a-e040e769756e");

    public static readonly Guid PcieSubgroup = new("501a4d13-42af-4429-9fd1-a8218c268e20");
    public static readonly Guid PcieAspm = new("ee12f906-d277-404b-b6da-e5fa1a576df5");

    public static readonly Guid SleepSubgroup = new("238c9fa8-0aad-41ed-83f4-97be242c8f20");
    public static readonly Guid WakeTimers = new("bd3b718a-0680-4d9d-8ab2-e1d2b4ac806d");
    public static readonly Guid HibernateIdle = new("9d7815a6-7ee4-497e-8888-515a05f02364");

    public static readonly Guid InterruptSteeringSubgroup = new("48672f38-7a9a-4bb2-8bf8-3d85be19de4e");
    public static readonly Guid InterruptSteeringPolicy = new("2bfc24f9-5ea2-4801-8213-3dbae01aa392");
}

/// <summary>Wraps powercfg.exe for plan discovery, import, activation, and AC/DC tuning.</summary>
public class PowerPlanService
{
    private readonly ShellService _shell;

    public PowerPlanService(ShellService? shell = null) => _shell = shell ?? new ShellService();

    public virtual async Task<IReadOnlyList<PowerPlanInfo>> ListAsync(CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return [];
        var result = await _shell.RunAsync("powercfg.exe /list", 30, ct).ConfigureAwait(false);
        if (!result.Success) return [];
        var active = await GetActiveAsync(ct).ConfigureAwait(false);
        var list = new List<PowerPlanInfo>();
        foreach (var line in result.StdOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var match = Regex.Match(line, @"([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\s*(?:\(([^)]*)\))?");
            if (!match.Success) continue;
            var id = Guid.Parse(match.Groups[1].Value);
            var name = match.Groups[2].Success ? match.Groups[2].Value.Trim() : id.ToString();
            if (list.All(p => p.Id != id))
                list.Add(new PowerPlanInfo(id, name, active?.Id == id || line.TrimEnd().EndsWith('*')));
        }
        return list;
    }

    public virtual async Task<PowerPlanInfo?> GetActiveAsync(CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return null;
        var result = await _shell.RunAsync("powercfg.exe /getactivescheme", 30, ct).ConfigureAwait(false);
        if (!result.Success) return null;
        var match = Regex.Match(result.StdOut, @"([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\s*(?:\(([^)]*)\))?");
        if (!match.Success) return null;
        var name = match.Groups[2].Success ? match.Groups[2].Value.Trim() : match.Groups[1].Value;
        return new PowerPlanInfo(Guid.Parse(match.Groups[1].Value), name, true);
    }

    /// <summary>Duplicate a scheme. Returns the new GUID, or null on failure.</summary>
    public virtual async Task<Guid?> DuplicateAsync(Guid sourceScheme, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return null;
        var result = await _shell.RunAsync($"powercfg.exe -duplicatescheme {sourceScheme:D}", 30, ct).ConfigureAwait(false);
        var match = Regex.Match(result.Combined, @"([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})");
        return match.Success ? Guid.Parse(match.Groups[1].Value) : null;
    }

    public virtual async Task<bool> RenameAsync(Guid scheme, string name, string? description = null, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var desc = (description ?? name).Replace("\"", "'");
        var result = await _shell.RunAsync($"powercfg.exe -changename {scheme:D} \"{name.Replace("\"", "'")}\" \"{desc}\"", 30, ct).ConfigureAwait(false);
        return result.Success;
    }

    public virtual async Task<bool> SetActiveAsync(Guid scheme, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var result = await _shell.RunAsync($"powercfg.exe -setactive {scheme:D}", 30, ct).ConfigureAwait(false);
        return result.Success;
    }

    /// <summary>Delete a scheme. Windows refuses to delete the active scheme, so switch first.</summary>
    public virtual async Task<bool> DeleteAsync(Guid scheme, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var result = await _shell.RunAsync($"powercfg.exe -delete {scheme:D}", 30, ct).ConfigureAwait(false);
        return result.Success;
    }

    public virtual async Task<bool> SetAcDcValueAsync(Guid scheme, Guid subgroup, Guid setting, int acValue, int dcValue, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var command =
            $"powercfg.exe -setacvalueindex {scheme:D} {subgroup:D} {setting:D} {acValue}; " +
            $"if ($LASTEXITCODE -eq 0) {{ powercfg.exe -setdcvalueindex {scheme:D} {subgroup:D} {setting:D} {dcValue} }}";
        var result = await _shell.RunAsync(command, 30, ct).ConfigureAwait(false);
        return result.Success;
    }

    public virtual async Task<bool> SetActiveValueAsync(Guid subgroup, Guid setting, int acValue, int dcValue, CancellationToken ct = default)
    {
        var active = await GetActiveAsync(ct).ConfigureAwait(false);
        if (active is null) return false;
        return await SetAcDcValueAsync(active.Id, subgroup, setting, acValue, dcValue, ct).ConfigureAwait(false);
    }

    public virtual async Task<int?> QueryValueAsync(Guid scheme, Guid subgroup, Guid setting, bool dc = false, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return null;
        var flag = dc ? "-querydcvalueindex" : "-queryacvalueindex";
        var result = await _shell.RunAsync($"powercfg.exe {flag} {scheme:D} {subgroup:D} {setting:D}", 30, ct).ConfigureAwait(false);
        if (!result.Success) return null;
        var hex = Regex.Match(result.StdOut, @"0x([0-9a-fA-F]+)");
        if (hex.Success) return Convert.ToInt32(hex.Groups[1].Value, 16);
        var dec = Regex.Match(result.StdOut, @"\b(\d+)\b");
        return dec.Success ? int.Parse(dec.Groups[1].Value) : null;
    }
}
