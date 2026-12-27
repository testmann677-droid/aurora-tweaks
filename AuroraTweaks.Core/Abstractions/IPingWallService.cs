using AuroraTweaks.Core.Models;

namespace AuroraTweaks.Core.Abstractions;

/// <summary>ICMP probing, statistics, and bufferbloat measurement used by the Ping Wall.</summary>
public interface IPingWallService
{
    /// <summary>Default targets: router gateway (when found), 1.1.1.1, and 8.8.8.8.</summary>
    Task<IReadOnlyList<PingTarget>> GetDefaultTargetsAsync(CancellationToken ct = default);

    /// <summary>Send one ICMP echo. Never throws for timeouts or unreachable hosts.</summary>
    Task<PingSample> ProbeAsync(PingTarget target, int timeoutMs = 1000, CancellationToken ct = default);

    /// <summary>Compute loss, min/max/avg, jitter, and p95 from a sample window.</summary>
    PingTargetStats ComputeStats(PingTarget target, IEnumerable<PingSample> samples);

    /// <summary>Measure idle and loaded p95 while saturating the link with a background download.</summary>
    Task<BufferbloatResult> RunBufferbloatAsync(
        PingTarget target,
        int durationSeconds = 10,
        IProgress<BufferbloatProgress>? progress = null,
        CancellationToken ct = default);

    /// <summary>A: added &lt; 5 ms, B: &lt; 20 ms, C: &lt; 60 ms, D: 60 ms or more.</summary>
    static string GradeLatency(double idleP95Ms, double loadedP95Ms)
    {
        var added = Math.Max(0, loadedP95Ms - idleP95Ms);
        return added < 5 ? "A" : added < 20 ? "B" : added < 60 ? "C" : "D";
    }
}
