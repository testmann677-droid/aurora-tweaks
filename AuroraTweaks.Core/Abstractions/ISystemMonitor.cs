using AuroraTweaks.Core.Models;

namespace AuroraTweaks.Core.Abstractions;

public sealed record SystemSnapshot(
    DateTimeOffset TimestampUtc,
    double CpuPercent,
    double RamPercent,
    double GpuPercent,
    double DiskPercent,
    double NetworkInKbps,
    double NetworkOutKbps,
    double? PingMs,
    string PowerPlanName,
    bool RebootPending)
{
    public static SystemSnapshot Empty(string powerPlan = "Unknown") =>
        new(DateTimeOffset.UtcNow, 0, 0, 0, 0, 0, 0, null, powerPlan, false);
}

/// <summary>Live host sampler for the Dashboard. All values are percentages 0-100 except network rates.</summary>
public interface ISystemMonitor
{
    Task<SystemSnapshot> SampleAsync(bool isAdmin, CancellationToken ct = default);
    Task<string> GetActivePowerPlanNameAsync(CancellationToken ct = default);
    Task<bool> IsRebootPendingAsync(CancellationToken ct = default);
    Task<double?> MeasurePingAsync(string host = "1.1.1.1", CancellationToken ct = default);
}
