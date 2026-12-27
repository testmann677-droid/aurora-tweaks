using System.Text.RegularExpressions;
using AuroraTweaks.Core.Models;

namespace AuroraTweaks.Core.Providers;

/// <summary>Service startup type read/write through sc.exe. Records the original in revert steps.</summary>
public class ServiceProcessService
{
    private readonly ShellService _shell;

    public ServiceProcessService(ShellService? shell = null) => _shell = shell ?? new ShellService();

    protected ShellService Shell => _shell;

    /// <summary>Returns null when the service does not exist.</summary>
    public virtual async Task<ServiceStartupType?> GetStartupTypeAsync(string serviceName, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return null;
        var result = await _shell.RunAsync($"sc.exe qc \"{serviceName}\"", 30, ct).ConfigureAwait(false);
        if (!result.Success) return null;
        var match = Regex.Match(result.StdOut, @"START_TYPE\s*:\s*(\d+)\s+(\S+)", RegexOptions.IgnoreCase);
        if (!match.Success) return null;
        return match.Groups[2].Value.ToUpperInvariant() switch
        {
            "BOOT_START" => ServiceStartupType.Boot,
            "SYSTEM_START" => ServiceStartupType.System,
            "AUTO_START" => ServiceStartupType.Automatic,
            "DEMAND_START" => ServiceStartupType.Manual,
            "DISABLED" => ServiceStartupType.Disabled,
            _ => null
        };
    }

    public virtual async Task<bool> SetStartupTypeAsync(string serviceName, ServiceStartupType startupType, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var result = await _shell.RunAsync($"sc.exe config \"{serviceName}\" start= {startupType.ToScStartValue()}", 30, ct).ConfigureAwait(false);
        return result.Success;
    }

    public virtual async Task<bool> StartServiceAsync(string serviceName, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var result = await _shell.RunAsync($"sc.exe start \"{serviceName}\"", 30, ct).ConfigureAwait(false);
        return result.Success;
    }

    public virtual async Task<bool> StopServiceAsync(string serviceName, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var result = await _shell.RunAsync($"sc.exe stop \"{serviceName}\"", 30, ct).ConfigureAwait(false);
        return result.Success;
    }
}
