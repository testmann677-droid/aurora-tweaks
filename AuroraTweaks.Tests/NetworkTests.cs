using System.Net;
using System.Net.Http;
using AuroraTweaks.Core.Catalog;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;
using AuroraTweaks.Core.Services;
using Microsoft.Win32;

namespace AuroraTweaks.Tests;

public sealed class NetworkTests
{
    private static readonly PingTarget Cloudflare = new("Cloudflare", "1.1.1.1");

    private static PingSample Sample(PingTarget target, int? rtt, bool success = true)
    {
        var now = DateTimeOffset.UtcNow;
        return success
            ? new PingSample(target.Name, target.Host, now, rtt, true)
            : new PingSample(target.Name, target.Host, now, null, false, "TimedOut");
    }

    [Fact]
    public void ComputeStats_SyntheticWindow_ReportsLossJitterAndP95()
    {
        using var service = new PingWallService(new FakeNetworkService());
        var samples = Enumerable.Range(1, 10).Select(i => Sample(Cloudflare, i * 10))
            .Append(Sample(Cloudflare, null, success: false));

        var stats = service.ComputeStats(Cloudflare, samples);

        Assert.Equal(11, stats.Sent);
        Assert.Equal(10, stats.Received);
        Assert.Equal(100d / 11d, stats.LossPercent, 6);
        Assert.Equal(10, stats.MinMs);
        Assert.Equal(100, stats.MaxMs);
        Assert.Equal(55, stats.AvgMs, 6);
        Assert.Equal(100, stats.LastMs);
        Assert.Equal(10, stats.JitterMs, 6);
        Assert.Equal(100, stats.P95Ms);
    }

    [Fact]
    public void ComputeStats_NoSamples_AndAllFailed_AreHandled()
    {
        using var service = new PingWallService(new FakeNetworkService());

        var empty = service.ComputeStats(Cloudflare, []);
        Assert.Equal(0, empty.Sent);
        Assert.Equal(0, empty.P95Ms);

        var allFailed = service.ComputeStats(Cloudflare, [Sample(Cloudflare, null, false), Sample(Cloudflare, null, false)]);
        Assert.Equal(2, allFailed.Sent);
        Assert.Equal(0, allFailed.Received);
        Assert.Equal(100, allFailed.LossPercent);
    }

    [Fact]
    public async Task GetDefaultTargets_IncludesGatewayAndResolvers()
    {
        var network = new FakeNetworkService { Gateway = "192.168.1.1" };
        using var service = new PingWallService(network);

        var targets = await service.GetDefaultTargetsAsync();

        Assert.Collection(targets,
            t => { Assert.Equal("Router", t.Name); Assert.Equal("192.168.1.1", t.Host); },
            t => Assert.Equal("1.1.1.1", t.Host),
            t => Assert.Equal("8.8.8.8", t.Host));
    }

    [Fact]
    public async Task GetDefaultTargets_WithoutGateway_ReturnsTwoResolvers()
    {
        using var service = new PingWallService(new FakeNetworkService());

        var targets = await service.GetDefaultTargetsAsync();

        Assert.Equal(2, targets.Count);
        Assert.Equal(["1.1.1.1", "8.8.8.8"], targets.Select(t => t.Host));
    }

    [Fact]
    public async Task ProbeAsync_Loopback_NeverThrows()
    {
        using var service = new PingWallService(new FakeNetworkService());

        var sample = await service.ProbeAsync(new PingTarget("Loopback", "127.0.0.1"), 500);

        if (sample.Success) Assert.NotNull(sample.RoundTripMs);
        else Assert.False(string.IsNullOrWhiteSpace(sample.Error));
    }

    [Fact]
    public async Task RunBufferbloatAsync_InjectedProberAndDownload_GradesAddedLatency()
    {
        var probes = 0;
        var progressReports = new List<BufferbloatProgress>();
        var downloadStarted = false;

        Task<PingSample> Prober(PingTarget target, int timeoutMs, CancellationToken ct)
        {
            var index = Interlocked.Increment(ref probes) - 1;
            return Task.FromResult(Sample(target, index < 8 ? 10 : 40));
        }

        Task<HttpResponseMessage> DownloadStarter(CancellationToken ct)
        {
            downloadStarted = true;
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(new EndlessStream())
            };
            return Task.FromResult(response);
        }

        using var service = new PingWallService(new FakeNetworkService(), prober: Prober, downloadStarter: DownloadStarter);
        var progress = new Progress<BufferbloatProgress>(p => { lock (progressReports) progressReports.Add(p); });

        var result = await service.RunBufferbloatAsync(Cloudflare, durationSeconds: 2, progress);

        Assert.True(downloadStarted);
        Assert.Equal("C", result.Grade); // +30 ms falls in the C band (20-60 ms added)
        Assert.Equal(10, result.IdleP95Ms, 3);
        Assert.Equal(40, result.LoadedP95Ms, 3);
        Assert.Equal(30, result.AddedLatencyMs, 3);
        Assert.True(result.DownloadMbps > 0, $"Expected download throughput, got {result.DownloadMbps}");
        Assert.True(result.SampleCount > 0);
        Assert.Contains("Grade C", result.Summary);
        await Task.Delay(50);
        lock (progressReports) Assert.NotEmpty(progressReports);
    }

    [Fact]
    public async Task RunBufferbloatAsync_UnreachableTarget_ReturnsNotGraded()
    {
        var downloadStarted = false;
        Task<PingSample> Prober(PingTarget target, int timeoutMs, CancellationToken ct) =>
            Task.FromResult(Sample(target, null, success: false));
        Task<HttpResponseMessage> DownloadStarter(CancellationToken ct)
        {
            downloadStarted = true;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new EndlessStream()) });
        }

        using var service = new PingWallService(new FakeNetworkService(), prober: Prober, downloadStarter: DownloadStarter);

        var result = await service.RunBufferbloatAsync(Cloudflare, durationSeconds: 2);

        Assert.Equal("N/A", result.Grade);
        Assert.False(downloadStarted);
        Assert.Contains("No ICMP replies", result.Summary);
    }

    [Fact]
    public async Task DisableTcpTimestamps_ApplyAndRevert_RestoresOriginalValue()
    {
        using var host = new TestHost();
        const string path = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
        host.RegistryBackend.SetValue(RegistryHive.LocalMachine, path, "Tcp1323Opts", 3, RegistryValueKind.DWord);
        var tweak = new DisableTcpTimestampsTweak();

        var apply = await host.Engine.ApplyAsync(tweak);

        Assert.True(apply.Success, apply.Message);
        Assert.Equal(1, host.RegistryBackend.GetValue(RegistryHive.LocalMachine, path, "Tcp1323Opts").Value);
        Assert.True(File.Exists(Path.Combine(host.Paths.Reverts, tweak.Id + ".json")));
        // The first apply in a session always attempts a restore point. On non-Windows it uses the backup fallback.
        Assert.NotNull(host.Runtime.RestorePoints.SessionOutcome);

        var revert = await host.Engine.RevertAsync(tweak);

        Assert.True(revert.Success, revert.Message);
        Assert.Equal(3, host.RegistryBackend.GetValue(RegistryHive.LocalMachine, path, "Tcp1323Opts").Value);
        Assert.False(File.Exists(Path.Combine(host.Paths.Reverts, tweak.Id + ".json")));
    }

    [Fact]
    public async Task DisableTcpTimestamps_RevertOnNewValue_RemovesValue()
    {
        using var host = new TestHost();
        const string path = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
        var tweak = new DisableTcpTimestampsTweak();

        var apply = await host.Engine.ApplyAsync(tweak);
        Assert.True(apply.Success, apply.Message);
        Assert.True(host.RegistryBackend.GetValue(RegistryHive.LocalMachine, path, "Tcp1323Opts").Exists);

        var revert = await host.Engine.RevertAsync(tweak);
        Assert.True(revert.Success, revert.Message);
        Assert.False(host.RegistryBackend.GetValue(RegistryHive.LocalMachine, path, "Tcp1323Opts").Exists);
    }

    [Fact]
    public async Task DisableNagle_ApplyAndRevert_CapturesPerInterfaceValues()
    {
        using var host = new TestHost();
        const string captureJson =
            "[{\"Name\":\"{11111111-1111-1111-1111-111111111111}\",\"Ack\":2,\"NoDelay\":null,\"Ticks\":0}]";
        host.Shell.Handler = command =>
            command.Contains("ConvertTo-Json", StringComparison.OrdinalIgnoreCase) && command.Contains("TcpAckFrequency", StringComparison.OrdinalIgnoreCase)
                ? new ShellResult(0, captureJson, "")
                : new ShellResult(0, "", "");

        var tweak = new DisableNagleTweak();
        var apply = await host.Engine.ApplyAsync(tweak);

        Assert.True(apply.Success, apply.Message);
        Assert.Contains(host.Shell.Commands, c => c.Contains("New-ItemProperty", StringComparison.OrdinalIgnoreCase)
                                                 && c.Contains("TCPNoDelay", StringComparison.OrdinalIgnoreCase)
                                                 && c.Contains("TcpDelAckTicks", StringComparison.OrdinalIgnoreCase));

        var revert = await host.Engine.RevertAsync(tweak);

        Assert.True(revert.Success, revert.Message);
        var undo = host.Shell.Commands.Last();
        Assert.Contains("Remove-ItemProperty", undo, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("TCPNoDelay", undo, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("TcpAckFrequency' -Value 2", undo, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("TcpDelAckTicks' -Value 0", undo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CloudflareDns_ApplyAndRevert_RestoresCapturedServers()
    {
        using var host = new TestHost();
        const string captureJson =
            "[{\"Name\":\"Ethernet\",\"Servers\":[\"192.168.1.1\",\"8.8.8.8\"]},{\"Name\":\"Wi-Fi\",\"Servers\":[]}]";
        host.Shell.Handler = command =>
            command.Contains("ConvertTo-Json", StringComparison.OrdinalIgnoreCase) && command.Contains("Get-DnsClientServerAddress", StringComparison.OrdinalIgnoreCase)
                ? new ShellResult(0, captureJson, "")
                : new ShellResult(0, "", "");

        var tweak = new CloudflareDnsTweak();
        var apply = await host.Engine.ApplyAsync(tweak);

        Assert.True(apply.Success, apply.Message);
        Assert.Contains(host.Shell.Commands, c => c.Contains("ServerAddresses @('1.1.1.1','1.0.0.1')", StringComparison.Ordinal));

        var revert = await host.Engine.RevertAsync(tweak);

        Assert.True(revert.Success, revert.Message);
        var undo = host.Shell.Commands.Last();
        Assert.Contains("InterfaceAlias 'Ethernet' -ServerAddresses @('192.168.1.1','8.8.8.8')", undo, StringComparison.Ordinal);
        Assert.Contains("InterfaceAlias 'Wi-Fi' -ResetServerAddresses", undo, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Bbr2_ApplyAndRevert_UsesCapturedCongestionProvider()
    {
        using var host = new TestHost();
        host.Shell.Handler = command =>
            command.Contains("CongestionProvider", StringComparison.OrdinalIgnoreCase)
                ? new ShellResult(0, "CUBIC\r\n", "")
                : new ShellResult(0, "", "");

        var tweak = new UseBbr2CongestionProviderTweak();
        var apply = await host.Engine.ApplyAsync(tweak);

        Assert.True(apply.Success, apply.Message);
        Assert.Contains(host.Shell.Commands, c => c.Contains("congestionprovider=bbr2", StringComparison.Ordinal));

        var revert = await host.Engine.RevertAsync(tweak);

        Assert.True(revert.Success, revert.Message);
        Assert.Contains("congestionprovider=cubic", host.Shell.Commands.Last(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FortniteQos_ApplyAndRevert_UsesPersistentPolicy()
    {
        using var host = new TestHost();
        var tweak = new FortniteDscp46QosTweak();

        var apply = await host.Engine.ApplyAsync(tweak);

        Assert.True(apply.Success, apply.Message);
        Assert.Contains(host.Shell.Commands, c => c.Contains("New-NetQosPolicy", StringComparison.Ordinal)
                                                 && c.Contains("FortniteClient-Win64-Shipping.exe", StringComparison.Ordinal)
                                                 && c.Contains("DSCPAction 46", StringComparison.Ordinal)
                                                 && c.Contains("PersistentStore", StringComparison.Ordinal));

        var revert = await host.Engine.RevertAsync(tweak);

        Assert.True(revert.Success, revert.Message);
        Assert.Contains("Remove-NetQosPolicy", host.Shell.Commands.Last(), StringComparison.Ordinal);
        Assert.Contains("Aurora-DSCP46-Fortnite", host.Shell.Commands.Last(), StringComparison.Ordinal);
    }

    [Fact]
    public void NetworkCatalog_AllNetworkTweaksAreWellFormed()
    {
        var tweaks = TweakDiscovery.DiscoverAll()
            .Where(t => t.Key.StartsWith("net.", StringComparison.Ordinal))
            .ToList();

        Assert.True(tweaks.Count >= 26, $"Expected at least 26 network tweaks, found {tweaks.Count}.");
        Assert.All(tweaks, t =>
        {
            Assert.Equal(TweakCategory.Network, t.Category);
            Assert.False(string.IsNullOrWhiteSpace(t.Details));
            Assert.NotEmpty(t.Tags);
            Assert.True(Guid.TryParse(t.Id, out _));
            if (t.Risk == RiskLevel.Risky) Assert.False(string.IsNullOrWhiteSpace(t.RiskNote));
        });
        Assert.Equal(tweaks.Count, tweaks.Select(t => t.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(tweaks.Count, tweaks.Select(t => t.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    /// <summary>An endless download stream with a small delay per read.</summary>
    private sealed class EndlessStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => 0; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            await Task.Delay(5, cancellationToken).ConfigureAwait(false);
            var amount = Math.Min(count, 8192);
            Array.Fill(buffer, (byte)1, offset, amount);
            return amount;
        }
    }
}
