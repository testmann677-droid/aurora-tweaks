namespace AuroraTweaks.Core.Models;

public sealed record PingTarget(string Name, string Host, bool IsUserDefined = false);

/// <summary>One ICMP echo result. RoundTripMs is null when the echo failed or timed out.</summary>
public sealed record PingSample(
    string TargetName,
    string Host,
    DateTimeOffset TimestampUtc,
    int? RoundTripMs,
    bool Success,
    string? Error = null);

public sealed record PingTargetStats(
    string Name,
    string Host,
    int Sent,
    int Received,
    double LossPercent,
    double LastMs,
    double MinMs,
    double MaxMs,
    double AvgMs,
    double JitterMs,
    double P95Ms)
{
    public static PingTargetStats Empty(PingTarget target) => new(target.Name, target.Host, 0, 0, 0, 0, 0, 0, 0, 0, 0);
}

public sealed record BufferbloatProgress(int SecondsElapsed, int DurationSeconds, double LoadedP95Ms, double DownloadMbps);

/// <summary>Result of measuring idle versus loaded latency while the link is saturated.</summary>
public sealed record BufferbloatResult(
    double IdleP95Ms,
    double LoadedP95Ms,
    double AddedLatencyMs,
    double DownloadMbps,
    string Grade,
    int SampleCount,
    string Summary);

public sealed record PingWallSnapshot(
    DateTimeOffset TimestampUtc,
    IReadOnlyList<PingTarget> Targets,
    IReadOnlyList<PingSample> LatestSamples,
    IReadOnlyList<PingTargetStats> Stats);
