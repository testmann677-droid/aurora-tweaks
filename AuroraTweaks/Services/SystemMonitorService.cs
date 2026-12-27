using System.Diagnostics;
using System.IO;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;

namespace AuroraTweaks.Services;

/// <summary>
/// WPF-side live sampler for the dashboard. CPU and memory use kernel APIs, GPU uses the Windows
/// GPU Engine performance class, network uses interface byte counters, and ping uses ICMP.
/// Every probe is isolated: one failure leaves only that tile at zero.
/// </summary>
public sealed class SystemMonitorService : ISystemMonitor
{
    private readonly RegistryService _registry;
    private readonly PowerPlanService _power;
    private readonly object _sync = new();
    private bool _cpuBaselineSet;
    private ulong _lastIdle;
    private ulong _lastKernel;
    private ulong _lastUser;
    private long _lastReceived;
    private long _lastSent;
    private DateTime _lastNetworkSample = DateTime.MinValue;
    private DateTime _lastGpuSample = DateTime.MinValue;
    private double _cachedGpu;

    public SystemMonitorService(RegistryService registry, PowerPlanService power, ShellService? shell = null)
    {
        _registry = registry;
        _power = power;
        _ = shell;
    }

    public async Task<SystemSnapshot> SampleAsync(bool isAdmin, CancellationToken ct = default)
    {
        var planTask = GetActivePowerPlanNameAsync(ct);
        var rebootTask = IsRebootPendingAsync(ct);
        var pingTask = MeasurePingAsync("1.1.1.1", ct);
        var counters = await Task.Run(ReadCounters, ct).ConfigureAwait(false);
        var plan = await Safe(planTask, "Unknown").ConfigureAwait(false);
        var reboot = await Safe(rebootTask, false).ConfigureAwait(false);
        var ping = await Safe(pingTask, (double?)null).ConfigureAwait(false);

        return new SystemSnapshot(
            DateTimeOffset.UtcNow,
            counters.Cpu,
            counters.Ram,
            counters.Gpu,
            counters.Disk,
            counters.InKbps,
            counters.OutKbps,
            ping,
            plan,
            reboot);
    }

    public async Task<string> GetActivePowerPlanNameAsync(CancellationToken ct = default)
    {
        try
        {
            var active = await _power.GetActiveAsync(ct).ConfigureAwait(false);
            return active?.Name ?? "Unknown";
        }
        catch
        {
            return "Unknown";
        }
    }

    public Task<bool> IsRebootPendingAsync(CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return Task.FromResult(false);
        try
        {
            var pending = _registry.KeyExists(Microsoft.Win32.RegistryHive.LocalMachine,
                              @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending") ||
                          _registry.KeyExists(Microsoft.Win32.RegistryHive.LocalMachine,
                              @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired") ||
                          _registry.KeyExists(Microsoft.Win32.RegistryHive.CurrentUser,
                              @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired") ||
                          _registry.GetValue(Microsoft.Win32.RegistryHive.LocalMachine,
                              @"SYSTEM\CurrentControlSet\Control\Session Manager", "PendingFileRenameOperations").Exists;
            return Task.FromResult(pending);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    public async Task<double?> MeasurePingAsync(string host = "1.1.1.1", CancellationToken ct = default)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(host, 900).WaitAsync(ct).ConfigureAwait(false);
            return reply.Status == IPStatus.Success ? reply.RoundtripTime : null;
        }
        catch
        {
            return null;
        }
    }

    private CounterSample ReadCounters()
    {
        var cpu = ReadCpu();
        var ram = ReadRam();
        var gpu = ReadGpu();
        var disk = ReadDiskUsage();
        var (inKbps, outKbps) = ReadNetworkRates();
        return new CounterSample(cpu, ram, gpu, disk, inKbps, outKbps);
    }

    private double ReadCpu()
    {
        if (!OperatingSystem.IsWindows()) return 0;
        try
        {
            if (!GetSystemTimes(out var idle, out var kernel, out var user)) return 0;
            var idleTicks = idle.ToUInt64();
            var kernelTicks = kernel.ToUInt64();
            var userTicks = user.ToUInt64();
            lock (_sync)
            {
                if (!_cpuBaselineSet)
                {
                    // The first call establishes a baseline. Reporting the since-boot average here would be misleading.
                    _lastIdle = idleTicks;
                    _lastKernel = kernelTicks;
                    _lastUser = userTicks;
                    _cpuBaselineSet = true;
                    return 0;
                }

                var idleDelta = idleTicks - _lastIdle;
                var totalDelta = (kernelTicks - _lastKernel) + (userTicks - _lastUser);
                _lastIdle = idleTicks;
                _lastKernel = kernelTicks;
                _lastUser = userTicks;
                if (totalDelta == 0) return 0;
                return Math.Clamp((1.0 - (double)idleDelta / totalDelta) * 100.0, 0, 100);
            }
        }
        catch
        {
            return 0;
        }
    }

    private static double ReadRam()
    {
        if (!OperatingSystem.IsWindows()) return 0;
        try
        {
            var memory = new MemoryStatusEx();
            if (!GlobalMemoryStatusEx(memory)) return 0;
            return Math.Clamp(memory.dwMemoryLoad, 0, 100);
        }
        catch
        {
            return 0;
        }
    }

    private double ReadGpu()
    {
        if (!OperatingSystem.IsWindows()) return 0;
        lock (_sync)
        {
            if ((DateTime.UtcNow - _lastGpuSample).TotalSeconds < 3) return _cachedGpu;
        }

        var value = 0.0;
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine");
            foreach (var item in searcher.Get())
            {
                using var obj = (ManagementObject)item;
                if (double.TryParse(Convert.ToString(obj["UtilizationPercentage"]), out var usage)) value += usage;
            }
        }
        catch
        {
            value = 0;
        }

        value = Math.Clamp(value, 0, 100);
        lock (_sync)
        {
            _cachedGpu = value;
            _lastGpuSample = DateTime.UtcNow;
        }
        return value;
    }

    private static double ReadDiskUsage()
    {
        try
        {
            var root = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
            var drive = DriveInfo.GetDrives().FirstOrDefault(d => d.RootDirectory.FullName.Equals(root, StringComparison.OrdinalIgnoreCase) && d.IsReady)
                        ?? DriveInfo.GetDrives().FirstOrDefault(d => d.IsReady);
            if (drive is null || drive.TotalSize == 0) return 0;
            return Math.Clamp((drive.TotalSize - drive.AvailableFreeSpace) * 100.0 / drive.TotalSize, 0, 100);
        }
        catch
        {
            return 0;
        }
    }

    private (double InKbps, double OutKbps) ReadNetworkRates()
    {
        try
        {
            long received = 0;
            long sent = 0;
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up) continue;
                if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                try
                {
                    var stats = nic.GetIPv4Statistics();
                    received += stats.BytesReceived;
                    sent += stats.BytesSent;
                }
                catch
                {
                    // Some virtual adapters throw while their state changes.
                }
            }

            var now = DateTime.UtcNow;
            lock (_sync)
            {
                if (_lastNetworkSample == DateTime.MinValue)
                {
                    _lastNetworkSample = now;
                    _lastReceived = received;
                    _lastSent = sent;
                    return (0, 0);
                }

                var seconds = Math.Max(0.25, (now - _lastNetworkSample).TotalSeconds);
                var inKbps = Math.Max(0, (received - _lastReceived) * 8.0 / 1000.0 / seconds);
                var outKbps = Math.Max(0, (sent - _lastSent) * 8.0 / 1000.0 / seconds);
                _lastNetworkSample = now;
                _lastReceived = received;
                _lastSent = sent;
                return (inKbps, outKbps);
            }
        }
        catch
        {
            return (0, 0);
        }
    }

    private static async Task<T> Safe<T>(Task<T> task, T fallback)
    {
        try { return await task.ConfigureAwait(false); }
        catch { return fallback; }
    }

    private readonly record struct CounterSample(double Cpu, double Ram, double Gpu, double Disk, double InKbps, double OutKbps);

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint Low;
        public uint High;
        public readonly ulong ToUInt64() => ((ulong)High << 32) | Low;
    }

    [StructLayout(LayoutKind.Sequential)]
    private sealed class MemoryStatusEx
    {
        public uint dwLength = (uint)Marshal.SizeOf<MemoryStatusEx>();
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out FileTime idleTime, out FileTime kernelTime, out FileTime userTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx([In, Out] MemoryStatusEx buffer);
}
