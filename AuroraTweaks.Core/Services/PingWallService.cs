using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;

namespace AuroraTweaks.Core.Services;

/// <summary>
/// ICMP ping wall and bufferbloat measurement. The service never throws for an unreachable
/// target; it returns failed samples so the UI can show loss. Cancellation is propagated.
/// </summary>
public sealed class PingWallService : IPingWallService, IDisposable
{
    private static readonly string[] DefaultDownloadUrls =
    [
        "https://speed.cloudflare.com/__down?bytes=100000000",
        "https://proof.ovh.net/files/100Mb.dat",
        "https://ash-speed.hetzner.com/100MB.bin"
    ];

    private readonly NetworkService _network;
    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly Func<PingTarget, int, CancellationToken, Task<PingSample>>? _prober;
    private readonly Func<CancellationToken, Task<HttpResponseMessage>>? _downloadStarter;
    private readonly string[] _downloadUrls;

    /// <summary>
    /// Production constructor plus test seams. Optional arguments let the app resolve this type
    /// directly while tests inject a synthetic prober or download handler.
    /// </summary>
    public PingWallService(
        NetworkService? network = null,
        HttpClient? httpClient = null,
        Func<PingTarget, int, CancellationToken, Task<PingSample>>? prober = null,
        Func<CancellationToken, Task<HttpResponseMessage>>? downloadStarter = null,
        IEnumerable<string>? downloadUrls = null)
    {
        _network = network ?? new NetworkService();
        _ownsHttpClient = httpClient is null;
        _httpClient = httpClient ?? new HttpClient(new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All
        })
        {
            Timeout = Timeout.InfiniteTimeSpan
        };
        _prober = prober;
        _downloadStarter = downloadStarter;
        _downloadUrls = downloadUrls?.Where(u => !string.IsNullOrWhiteSpace(u)).ToArray() ?? DefaultDownloadUrls;
        if (_downloadUrls.Length == 0) _downloadUrls = DefaultDownloadUrls;
    }

    public async Task<IReadOnlyList<PingTarget>> GetDefaultTargetsAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var targets = new List<PingTarget>();
        try
        {
            var gateway = await _network.GetDefaultGatewayAsync(ct).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(gateway) && IPAddress.TryParse(gateway.Trim(), out _))
                targets.Add(new PingTarget("Router", gateway.Trim()));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // The gateway is optional; the public resolvers still give a useful wall.
        }

        targets.Add(new PingTarget("Cloudflare", "1.1.1.1"));
        targets.Add(new PingTarget("Google", "8.8.8.8"));
        return targets;
    }

    public async Task<PingSample> ProbeAsync(PingTarget target, int timeoutMs = 1000, CancellationToken ct = default)
    {
        if (_prober is not null)
            return await _prober(target, timeoutMs, ct).ConfigureAwait(false);

        var timestamp = DateTimeOffset.UtcNow;
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(target.Host, Math.Clamp(timeoutMs, 50, 10000))
                .WaitAsync(ct)
                .ConfigureAwait(false);

            if (reply.Status == IPStatus.Success)
                return new PingSample(target.Name, target.Host, timestamp, (int)reply.RoundtripTime, true);

            return new PingSample(target.Name, target.Host, timestamp, null, false, reply.Status.ToString());
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new PingSample(target.Name, target.Host, timestamp, null, false, ex.Message);
        }
    }

    public PingTargetStats ComputeStats(PingTarget target, IEnumerable<PingSample> samples)
    {
        var all = samples.ToList();
        var sent = all.Count;
        var valid = all.Where(s => s.Success && s.RoundTripMs.HasValue)
            .Select(s => s.RoundTripMs!.Value)
            .ToList();

        if (sent == 0) return PingTargetStats.Empty(target);
        if (valid.Count == 0)
            return new PingTargetStats(target.Name, target.Host, sent, 0, 100, 0, 0, 0, 0, 0, 0);

        var received = valid.Count;
        var loss = (sent - received) * 100d / sent;
        var min = valid.Min();
        var max = valid.Max();
        var avg = valid.Average();
        var last = valid[^1];

        var jitter = 0d;
        if (valid.Count > 1)
        {
            var total = 0d;
            for (var i = 1; i < valid.Count; i++)
                total += Math.Abs(valid[i] - valid[i - 1]);
            jitter = total / (valid.Count - 1);
        }

        var sorted = valid.OrderBy(v => v).ToList();
        var rank = (int)Math.Ceiling(0.95 * sorted.Count) - 1;
        rank = Math.Clamp(rank, 0, sorted.Count - 1);

        return new PingTargetStats(target.Name, target.Host, sent, received, loss, last, min, max, avg, jitter, sorted[rank]);
    }

    public async Task<BufferbloatResult> RunBufferbloatAsync(
        PingTarget target,
        int durationSeconds = 10,
        IProgress<BufferbloatProgress>? progress = null,
        CancellationToken ct = default)
    {
        var duration = Math.Clamp(durationSeconds, 2, 60);

        // Idle latency first. If the target never replies, do not pretend a grade exists.
        var idleSamples = new List<PingSample>();
        for (var i = 0; i < 8; i++)
        {
            ct.ThrowIfCancellationRequested();
            idleSamples.Add(await ProbeAsync(target, 1000, ct).ConfigureAwait(false));
            await Task.Delay(50, ct).ConfigureAwait(false);
        }

        var idleStats = ComputeStats(target, idleSamples);
        if (idleStats.Received == 0)
        {
            return new BufferbloatResult(0, 0, 0, 0, "N/A", 0,
                $"No ICMP replies from {target.Host}. Check the target and the network connection.");
        }

        var tracker = new DownloadTracker();
        using var downloadCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var downloadTask = RunDownloadAsync(downloadCts.Token, tracker);
        var loadedSamples = new List<PingSample>();
        DownloadOutcome outcome = new(0, TimeSpan.Zero, null);

        try
        {
            // Let the download ramp up before recording loaded latency.
            await Task.Delay(400, ct).ConfigureAwait(false);
            var stopwatch = Stopwatch.StartNew();
            while (stopwatch.Elapsed.TotalSeconds < duration)
            {
                ct.ThrowIfCancellationRequested();
                loadedSamples.Add(await ProbeAsync(target, 1000, ct).ConfigureAwait(false));

                var elapsed = (int)Math.Min(duration, Math.Floor(stopwatch.Elapsed.TotalSeconds));
                var loadedStats = ComputeStats(target, loadedSamples);
                var mbps = tracker.Bytes > 0 && stopwatch.Elapsed.TotalSeconds > 0
                    ? tracker.Bytes * 8d / stopwatch.Elapsed.TotalSeconds / 1_000_000d
                    : 0;
                progress?.Report(new BufferbloatProgress(elapsed, duration, loadedStats.P95Ms, mbps));

                await Task.Delay(100, ct).ConfigureAwait(false);
            }
        }
        finally
        {
            downloadCts.Cancel();
            try
            {
                outcome = await downloadTask.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                outcome = new DownloadOutcome(tracker.Bytes, TimeSpan.Zero, ex.Message);
            }
        }

        ct.ThrowIfCancellationRequested();

        var loaded = ComputeStats(target, loadedSamples);
        var loadedP95 = loaded.P95Ms;
        var idleP95 = idleStats.P95Ms;
        var added = Math.Max(0, loadedP95 - idleP95);
        var downloadMbps = outcome.Elapsed.TotalSeconds > 0
            ? outcome.Bytes * 8d / outcome.Elapsed.TotalSeconds / 1_000_000d
            : 0;

        var loadFailed = outcome.Bytes == 0 && outcome.Error is not null;
        var grade = loadFailed || loaded.Received == 0
            ? "N/A"
            : IPingWallService.GradeLatency(idleP95, loadedP95);

        var summary = grade == "N/A"
            ? $"Latency was not graded. {outcome.Error ?? "No replies arrived while the link was loaded."}"
            : $"Grade {grade}: loaded p95 {loadedP95:F1} ms vs idle p95 {idleP95:F1} ms (+{added:F1} ms) at {downloadMbps:F1} Mbps.";
        if (outcome.Error is not null && outcome.Bytes > 0)
            summary += " One later download request failed while another kept the link loaded: " + outcome.Error;

        return new BufferbloatResult(idleP95, loadedP95, added, downloadMbps, grade, loadedSamples.Count, summary);
    }

    private async Task<DownloadOutcome> RunDownloadAsync(CancellationToken ct, DownloadTracker tracker)
    {
        var stopwatch = Stopwatch.StartNew();
        Exception? lastError = null;
        var consecutiveFailedCycles = 0;

        // Keep transferring for the whole sampling window. A single 100 MB transfer can finish
        // before the window ends on a fast link; without another request the "loaded" samples
        // would really be idle and the bufferbloat grade would be wrong.
        while (!ct.IsCancellationRequested)
        {
            var succeeded = false;

            if (_downloadStarter is not null)
            {
                try
                {
                    using var response = await _downloadStarter(ct).ConfigureAwait(false);
                    response.EnsureSuccessStatusCode();
                    await DrainAsync(response.Content, ct, tracker).ConfigureAwait(false);
                    succeeded = true;
                    lastError = null;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    lastError = ex;
                }
            }
            else
            {
                foreach (var url in _downloadUrls)
                {
                    if (ct.IsCancellationRequested) break;
                    try
                    {
                        using var request = new HttpRequestMessage(HttpMethod.Get, url);
                        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                        response.EnsureSuccessStatusCode();
                        await DrainAsync(response.Content, ct, tracker).ConfigureAwait(false);
                        succeeded = true;
                        lastError = null;
                        break;
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        lastError = ex;
                    }
                }
            }

            if (ct.IsCancellationRequested) break;

            if (succeeded)
            {
                consecutiveFailedCycles = 0;
                continue;
            }

            consecutiveFailedCycles++;
            if (consecutiveFailedCycles >= 2) break;
            try
            {
                await Task.Delay(200, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        return new DownloadOutcome(tracker.Bytes, stopwatch.Elapsed, lastError?.Message);
    }

    private static async Task DrainAsync(HttpContent content, CancellationToken ct, DownloadTracker tracker)
    {
        await using var stream = await content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        var buffer = new byte[81920];
        while (true)
        {
            var read = await stream.ReadAsync(buffer, ct).ConfigureAwait(false);
            if (read <= 0) break;
            tracker.Add(read);
        }
    }

    public void Dispose()
    {
        if (_ownsHttpClient) _httpClient.Dispose();
    }

    private sealed class DownloadTracker
    {
        private long _bytes;
        public long Bytes => Interlocked.Read(ref _bytes);
        public void Add(long count) => Interlocked.Add(ref _bytes, count);
    }

    private sealed record DownloadOutcome(long Bytes, TimeSpan Elapsed, string? Error);
}
