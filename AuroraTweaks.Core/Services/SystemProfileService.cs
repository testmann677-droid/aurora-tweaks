using System.Management;
using System.Security.Principal;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;

namespace AuroraTweaks.Core.Services;

/// <summary>Collects host facts once and evaluates optional tweak conditions. Every evaluation fails open.</summary>
public class SystemProfileService
{
    private readonly RegistryService _registry;
    private readonly ShellService _shell;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private SystemProfile? _cached;

    public SystemProfileService(RegistryService registry, ShellService shell)
    {
        _registry = registry;
        _shell = shell;
    }

    public virtual async Task<SystemProfile> GetProfileAsync(CancellationToken ct = default)
    {
        if (_cached is not null) return _cached;
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            _cached ??= await Task.Run(Probe, ct).ConfigureAwait(false);
            return _cached;
        }
        finally
        {
            _gate.Release();
        }
    }

    public virtual async Task<ConditionEvaluation> EvaluateAsync(TweakCondition? condition, CancellationToken ct = default)
    {
        if (condition is null) return ConditionEvaluation.Supported;
        try
        {
            var profile = await GetProfileAsync(ct).ConfigureAwait(false);
            return condition.Predicate(profile)
                ? ConditionEvaluation.Supported
                : ConditionEvaluation.Unsupported(condition.Description);
        }
        catch
        {
            // Fail open: a broken condition must never hide a tweak.
            return ConditionEvaluation.Supported;
        }
    }

    private SystemProfile Probe()
    {
        if (!OperatingSystem.IsWindows()) return SystemProfile.Unknown;

        int? build = null;
        int? ramGb = null;
        bool? laptop = null;
        bool? x3d = null;
        bool? admin = null;
        string? cpu = null;
        string? gpu = null;

        try { build = Environment.OSVersion.Version.Build; } catch { /* unknown */ }
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            admin = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch { /* unknown */ }

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory, PCSystemType FROM Win32_ComputerSystem");
            foreach (var item in searcher.Get())
            {
                using var obj = (ManagementObject)item;
                if (ulong.TryParse(Convert.ToString(obj["TotalPhysicalMemory"]), out var bytes) && bytes > 0)
                    ramGb = (int)Math.Round(bytes / 1024d / 1024d / 1024d);
                if (int.TryParse(Convert.ToString(obj["PCSystemType"]), out var type))
                    laptop = type == 2;
                break;
            }
            if (laptop is null)
            {
                using var battery = new ManagementObjectSearcher("SELECT Name FROM Win32_Battery");
                laptop = battery.Get().Count > 0;
            }
        }
        catch { /* unknown; conditions fail open */ }

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor");
            foreach (var item in searcher.Get())
            {
                using var obj = (ManagementObject)item;
                cpu = Convert.ToString(obj["Name"])?.Trim();
                break;
            }
            if (!string.IsNullOrEmpty(cpu))
                x3d = cpu.Contains("X3D", StringComparison.OrdinalIgnoreCase) || cpu.Contains("3D V-Cache", StringComparison.OrdinalIgnoreCase);
        }
        catch { /* unknown */ }

        try
        {
            var vendors = new List<string>();
            using var searcher = new ManagementObjectSearcher("SELECT Name, AdapterCompatibility FROM Win32_VideoController");
            foreach (var item in searcher.Get())
            {
                using var obj = (ManagementObject)item;
                var name = Convert.ToString(obj["Name"]) ?? "";
                var compat = Convert.ToString(obj["AdapterCompatibility"]) ?? "";
                var combined = compat + " " + name;
                if (combined.Contains("Microsoft Basic", StringComparison.OrdinalIgnoreCase)) continue;
                var vendor = combined.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ? "NVIDIA"
                    : combined.Contains("Advanced Micro Devices", StringComparison.OrdinalIgnoreCase) || combined.Contains("AMD", StringComparison.OrdinalIgnoreCase) || combined.Contains("Radeon", StringComparison.OrdinalIgnoreCase) ? "AMD"
                    : combined.Contains("Intel", StringComparison.OrdinalIgnoreCase) ? "Intel"
                    : compatibleOrNull(compat);
                if (vendor is not null && !vendors.Contains(vendor, StringComparer.OrdinalIgnoreCase)) vendors.Add(vendor);
            }
            gpu = vendors.Count > 0 ? string.Join("; ", vendors) : null;
        }
        catch { /* unknown */ }

        return new SystemProfile(build, gpu, ramGb, laptop, x3d, cpu, admin);
    }

    private static string? compatibleOrNull(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
