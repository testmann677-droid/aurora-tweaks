using System.Net;
using System.Net.Http;
using AuroraTweaks.Core.Catalog;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Services;

namespace AuroraTweaks.Tests;

/// <summary>Regression tests for issues found during the safety/audit pass.</summary>
public sealed class RegressionTests
{
    [Fact]
    public async Task RevertAll_RehydratesChecklistAppxRemovalRecord()
    {
        using var host = new TestHost();
        var tweak = new AppxChecklistRemovalTweak(
            AppxChecklistRemovalTweak.KeyPrefix + "test-removal",
            "Remove 2 selected AppX package(s)",
            ["Microsoft.XboxApp", "Microsoft.BingNews"],
            includeProvisioned: false);
        // Dynamic checklist tweaks are intentionally not discovered.
        Assert.DoesNotContain(TweakDiscovery.DiscoverAll(), t => t.Key == tweak.Key);

        var apply = await host.Engine.ApplyAsync(tweak);

        Assert.True(apply.Success, apply.Message);
        Assert.Contains("Microsoft.XboxApp", host.Appx.RemovedInstalled);
        Assert.Contains("Microsoft.BingNews", host.Appx.RemovedInstalled);
        Assert.True(await host.Runtime.Reverts.ExistsAsync(tweak.Id));
        var record = await host.Runtime.Reverts.GetAsync(tweak.Id);
        Assert.NotNull(record);
        Assert.True(record!.Data.ContainsKey("manifests"));

        // The engine's catalog does not contain this ad-hoc tweak. Revert All must still restore it.
        var revertAll = await host.Engine.RevertAllAsync();

        Assert.Equal(1, revertAll.Attempted);
        Assert.Equal(1, revertAll.Reverted);
        Assert.Equal(0, revertAll.Failed);
        Assert.NotEmpty(host.Appx.RestoreCalls);
        Assert.False(await host.Runtime.Reverts.ExistsAsync(tweak.Id));
    }

    [Fact]
    public async Task ServiceAlreadyDisabled_IsNotMarkedAppliedButApplyThenRevertWorks()
    {
        using var host = new TestHost();
        var tweak = new DisableDiagTrackServiceTweak();
        host.Services.Startups["DiagTrack"] = ServiceStartupType.Disabled;

        var before = await tweak.GetStateAsync();

        Assert.False(before.IsApplied);
        Assert.Contains("already set", before.StatusText, StringComparison.OrdinalIgnoreCase);

        var apply = await host.Engine.ApplyAsync(tweak);
        Assert.True(apply.Success, apply.Message);
        var after = await tweak.GetStateAsync();
        Assert.True(after.IsApplied);
        Assert.Contains("verified live", after.StatusText, StringComparison.OrdinalIgnoreCase);

        var revert = await host.Engine.RevertAsync(tweak);
        Assert.True(revert.Success, revert.Message);
        Assert.Equal(ServiceStartupType.Disabled, host.Services.Startups["DiagTrack"]);
        Assert.False((await tweak.GetStateAsync()).IsApplied);
    }

    [Fact]
    public async Task Bufferbloat_RestartsShortDownloadsSoTheLoadWindowStaysLoaded()
    {
        var probes = 0;
        var downloads = 0;

        Task<PingSample> Prober(PingTarget target, int timeoutMs, CancellationToken ct)
        {
            var index = Interlocked.Increment(ref probes) - 1;
            return Task.FromResult(Sample(target, index < 8 ? 10 : 40));
        }

        Task<HttpResponseMessage> DownloadStarter(CancellationToken ct)
        {
            Interlocked.Increment(ref downloads);
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(new SlowFiniteStream())
            };
            return Task.FromResult(response);
        }

        using var service = new PingWallService(new FakeNetworkService(), prober: Prober, downloadStarter: DownloadStarter);
        var result = await service.RunBufferbloatAsync(new PingTarget("Cloudflare", "1.1.1.1"), durationSeconds: 2);

        Assert.Equal("C", result.Grade);
        Assert.True(downloads > 1, $"A short download must be restarted during the load window; starts={downloads}");
        Assert.True(result.DownloadMbps > 0);
        Assert.True(result.SampleCount > 0);
    }

    private static PingSample Sample(PingTarget target, int? rtt, bool success = true) =>
        new(target.Name, target.Host, DateTimeOffset.UtcNow, rtt, success, success ? null : "timeout");

    /// <summary>Returns a few small chunks with a short delay, then ends well before the load window does.</summary>
    private sealed class SlowFiniteStream : Stream
    {
        private int _reads;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(20, cancellationToken);
            if (_reads++ >= 3) return 0;
            var count = Math.Min(buffer.Length, 4096);
            buffer.Span[..count].Fill(1);
            return count;
        }

        public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();
    }
}
