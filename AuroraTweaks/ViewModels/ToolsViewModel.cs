using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Infrastructure;

namespace AuroraTweaks.ViewModels;

public sealed record BackupItem(string Name, string TimestampText, string SizeText, string Path, bool IsDirectory)
{
    public string KindText => IsDirectory ? "Backup folder" : "Registry file";
}

/// <summary>Tools page: restore point, registry backups, revert all, report export, benchmark and ping test.</summary>
public sealed class ToolsViewModel : PageViewModelBase
{
    private readonly TweakEngine _engine;
    private readonly TweakRuntime _runtime;
    private readonly ToastService _toast;
    private readonly IPingWallService _ping;
    private readonly ISystemMonitor _monitor;
    private bool _isBusy;
    private bool _isBenchmarkRunning;
    private bool _isPinging;
    private string _benchmarkText = "Not run yet. The benchmark measures integer/square-root throughput and memory copy speed.";
    private string _pingTestText = "Not run yet.";
    private string _reportPath = "";

    public ToolsViewModel(
        TweakEngine engine,
        TweakRuntime runtime,
        AppStatusService status,
        ToastService toast,
        IPingWallService ping,
        ISystemMonitor monitor)
        : base(status)
    {
        _engine = engine;
        _runtime = runtime;
        _toast = toast;
        _ping = ping;
        _monitor = monitor;

        RefreshCommand = new AsyncRelayCommand(_ => RefreshAsync());
        RevertAllCommand = new AsyncRelayCommand(_ => RevertAllAsync());
        RestoreBackupCommand = new AsyncRelayCommand(RestoreBackupAsync);
        ExportReportCommand = new AsyncRelayCommand(_ => ExportReportAsync());
        BenchmarkCommand = new AsyncRelayCommand(_ => RunBenchmarkAsync(), _ => !IsBenchmarkRunning);
        PingTestCommand = new AsyncRelayCommand(_ => RunPingTestAsync(), _ => !IsPinging);
    }

    public override string Title => "Tools";
    public override string Subtitle => "Restore points, registry backups, revert all, system reports, a quick benchmark and a ping test.";

    public ObservableCollection<BackupItem> Backups { get; } = [];
    public ObservableCollection<RecentChangeItem> RecentChanges { get; } = [];

    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand RevertAllCommand { get; }
    public AsyncRelayCommand RestoreBackupCommand { get; }
    public AsyncRelayCommand ExportReportCommand { get; }
    public AsyncRelayCommand BenchmarkCommand { get; }
    public AsyncRelayCommand PingTestCommand { get; }

    public bool HasBackups => Backups.Count > 0;
    public bool HasNoRecentChanges => RecentChanges.Count == 0;
    public string BackupCountText => Backups.Count == 0 ? "No registry backups yet." : $"{Backups.Count} backup item(s)";

    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }

    public bool IsBenchmarkRunning
    {
        get => _isBenchmarkRunning;
        private set
        {
            if (SetProperty(ref _isBenchmarkRunning, value))
            {
                OnPropertyChanged(nameof(BenchmarkButtonLabel));
                BenchmarkCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string BenchmarkButtonLabel => IsBenchmarkRunning ? "Running…" : "Run benchmark";

    public bool IsPinging
    {
        get => _isPinging;
        private set
        {
            if (SetProperty(ref _isPinging, value))
            {
                OnPropertyChanged(nameof(PingButtonLabel));
                PingTestCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string PingButtonLabel => IsPinging ? "Testing…" : "Ping 1.1.1.1";

    public string BenchmarkText { get => _benchmarkText; private set => SetProperty(ref _benchmarkText, value); }
    public string PingTestText { get => _pingTestText; private set => SetProperty(ref _pingTestText, value); }
    public string ReportPath { get => _reportPath; private set => SetProperty(ref _reportPath, value); }

    public override async Task OnNavigatedToAsync()
    {
        await RefreshAsync();
        await Status.RefreshAsync();
    }

    public async Task RefreshAsync()
    {
        try
        {
            var backups = await _runtime.Backups.ListAsync();
            Backups.Clear();
            foreach (var backup in backups) Backups.Add(ToItem(backup));
            OnPropertyChanged(nameof(HasBackups));
            OnPropertyChanged(nameof(BackupCountText));
        }
        catch (Exception ex)
        {
            _toast.Show("Could not list backups: " + ex.Message);
        }

        try
        {
            var changes = await _engine.GetRecentChangesAsync(20);
            RecentChanges.Clear();
            foreach (var entry in changes)
            {
                RecentChanges.Add(new RecentChangeItem(
                    entry.TimestampUtc.ToLocalTime().ToString("MM-dd HH:mm"),
                    entry.TweakName,
                    entry.Action,
                    entry.Message,
                    entry.Success));
            }
        }
        catch
        {
            // Keep the previous recent list.
        }
        OnPropertyChanged(nameof(HasNoRecentChanges));
    }

    private static BackupItem ToItem(BackupInfo info) => new(
        info.Name,
        info.Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
        info.IsDirectory ? "Folder" : FormatBytes(info.SizeBytes),
        info.Path,
        info.IsDirectory);

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.0} KB";
        return $"{bytes / 1024.0 / 1024.0:0.0} MB";
    }

    private async Task RestoreBackupAsync(object? parameter)
    {
        if (parameter is not BackupItem item) return;
        if (!DialogService.Confirm(
                "Restore this registry backup?",
                $"{item.Name}\n{item.TimestampText}\n\nEvery .reg file in this backup is imported. Registry values not in the backup are not changed, and revert records stay as they are.",
                "Restore backup"))
            return;

        IsBusy = true;
        try
        {
            var result = await _runtime.Backups.RestoreBackupAsync(item.Path);
            _toast.Show(result.Success ? $"Backup imported: {item.Name}" : "Backup import failed: " + FirstLine(result.Combined));
        }
        catch (Exception ex)
        {
            _toast.Show("Backup import failed: " + ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RevertAllAsync()
    {
        var records = await _runtime.Reverts.GetAllAsync();
        if (records.Count == 0)
        {
            _toast.Show("No applied tweaks to revert.");
            return;
        }
        if (!DialogService.Confirm(
                "Revert all applied tweaks?",
                $"{records.Count} applied tweak(s) will be restored in reverse order. Failed items are reported and kept.",
                "Revert all"))
            return;

        await Status.RevertAllAsync();
        await RefreshAsync();
    }

    private async Task ExportReportAsync()
    {
        IsBusy = true;
        try
        {
            var records = await _runtime.Reverts.GetAllAsync();
            var changes = await _engine.GetRecentChangesAsync(50);
            SystemSnapshot snapshot;
            try { snapshot = await _monitor.SampleAsync(Status.IsAdmin); }
            catch { snapshot = SystemSnapshot.Empty(); }

            var report = new
            {
                Application = "Aurora Tweaks",
                Version = "1.0.0",
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Machine = Environment.MachineName,
                User = Environment.UserName,
                OS = RuntimeInformation.OSDescription,
                Architecture = RuntimeInformation.OSArchitecture.ToString(),
                ProcessorCount = Environment.ProcessorCount,
                IsAdministrator = Status.IsAdmin,
                Status = new
                {
                    AppliedTweaks = records.Count,
                    RestorePoint = Status.RestorePointText,
                    ActivePowerPlan = snapshot.PowerPlanName,
                    RebootPending = snapshot.RebootPending
                },
                Snapshot = snapshot,
                AppliedTweaks = records.Select(r => new
                {
                    r.Key,
                    r.Name,
                    r.Category,
                    r.Risk,
                    r.AppliedAtUtc,
                    Steps = r.Steps.Select(s => s.Describe()).ToList()
                }).ToList(),
                RecentChanges = changes
            };

            var dir = Path.Combine(_runtime.Paths.Backups, "reports");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, $"AuroraReport-{DateTime.Now:yyyyMMdd-HHmmss-fff}.json");
            var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(path, json);
            ReportPath = path;
            _toast.Show("System report saved: " + path);
        }
        catch (Exception ex)
        {
            _toast.Show("Report export failed: " + ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RunBenchmarkAsync()
    {
        if (IsBenchmarkRunning) return;
        IsBenchmarkRunning = true;
        BenchmarkText = "Running CPU and memory tests. This takes a few seconds…";
        try
        {
            var result = await Task.Run(() =>
            {
                const int iterations = 6_000_000;
                var sw = Stopwatch.StartNew();
                double sum = 0;
                for (var i = 1; i <= iterations; i++) sum += Math.Sqrt(i) * 1.0000001;
                sw.Stop();
                var opsPerSecond = iterations / Math.Max(0.0001, sw.Elapsed.TotalSeconds);

                const int sizeMb = 32;
                const int rounds = 12;
                var source = new byte[sizeMb * 1024 * 1024];
                var destination = new byte[sizeMb * 1024 * 1024];
                new Random(42).NextBytes(source);
                sw.Restart();
                for (var i = 0; i < rounds; i++) Buffer.BlockCopy(source, 0, destination, 0, source.Length);
                sw.Stop();
                var memoryMbPerSecond = sizeMb * rounds / Math.Max(0.0001, sw.Elapsed.TotalSeconds);

                return $"CPU score: {opsPerSecond / 1_000_000:0.00} M ops/s · Memory: {memoryMbPerSecond:0} MB/s\n" +
                       $"Synthetic single-thread math ({iterations:N0} sqrt ops) and {sizeMb} MB memory copy × {rounds}. Keep this window focused for stable scores. Checksum: {sum:0} / {destination[0]}";
            });
            BenchmarkText = result;
        }
        catch (Exception ex)
        {
            BenchmarkText = "Benchmark failed: " + ex.Message;
        }
        finally
        {
            IsBenchmarkRunning = false;
        }
    }

    private async Task RunPingTestAsync()
    {
        if (IsPinging) return;
        IsPinging = true;
        PingTestText = "Sending ICMP echo requests to 1.1.1.1…";
        try
        {
            var target = new PingTarget("Cloudflare", "1.1.1.1");
            var samples = new List<PingSample>();
            for (var i = 0; i < 4; i++)
            {
                samples.Add(await _ping.ProbeAsync(target, 1500));
                if (i < 3) await Task.Delay(200);
            }
            var stats = _ping.ComputeStats(target, samples);
            PingTestText = stats.Received == 0
                ? "1.1.1.1 did not reply. Check the connection, firewall, or whether ICMP is blocked."
                : $"1.1.1.1 · last {stats.LastMs:0} ms · avg {stats.AvgMs:0.0} ms · jitter {stats.JitterMs:0.0} ms · p95 {stats.P95Ms:0.0} ms · loss {stats.LossPercent:0}%";
        }
        catch (Exception ex)
        {
            PingTestText = "Ping test failed: " + ex.Message;
        }
        finally
        {
            IsPinging = false;
        }
    }

    private static string FirstLine(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "no output";
        return text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? "no output";
    }
}
