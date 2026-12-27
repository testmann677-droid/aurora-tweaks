using System.Collections.ObjectModel;
using System.Windows.Threading;
using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;
using AuroraTweaks.Infrastructure;

namespace AuroraTweaks.ViewModels;

/// <summary>One target row on the Ping Wall, with its own scrolling graph and rolling stats.</summary>
public sealed class PingTargetItem : ObservableObject
{
    private IReadOnlyList<double> _history = [];
    private string _rttText = "—";
    private string _statsText = "Waiting for samples";
    private string _p95Text = "—";
    private string _lossText = "—";

    public PingTargetItem(PingTarget target) => Target = target;

    public PingTarget Target { get; }
    public string Name => Target.Name;
    public string Host => Target.Host;
    public bool IsUserDefined => Target.IsUserDefined;
    public bool IsRemovable => IsUserDefined;

    public IReadOnlyList<double> History { get => _history; private set => SetProperty(ref _history, value); }
    public string RttText { get => _rttText; private set => SetProperty(ref _rttText, value); }
    public string StatsText { get => _statsText; private set => SetProperty(ref _statsText, value); }
    public string P95Text { get => _p95Text; private set => SetProperty(ref _p95Text, value); }
    public string LossText { get => _lossText; private set => SetProperty(ref _lossText, value); }

    public void Update(PingTargetStats stats, IReadOnlyList<double> history)
    {
        History = history;
        RttText = stats.Sent == 0
            ? "—"
            : stats.Received == 0
                ? "timeout"
                : stats.LastMs > 0 ? $"{stats.LastMs:0} ms" : "timeout";
        StatsText = stats.Received == 0 && stats.Sent > 0
            ? $"no replies · loss {stats.LossPercent:0}%"
            : $"avg {stats.AvgMs:0.0} · jitter {stats.JitterMs:0.0} · p95 {stats.P95Ms:0.0} ms";
        P95Text = stats.Received == 0 ? "—" : $"{stats.P95Ms:0.0} ms";
        LossText = stats.Sent == 0 ? "—" : $"{stats.LossPercent:0.0}%";
    }
}

/// <summary>Ping Wall: live RTT/jitter/p95/loss for several targets plus a bufferbloat-under-load test.</summary>
public sealed class PingWallViewModel : ObservableObject, IDisposable
{
    private const int WindowSize = 60;
    private readonly IPingWallService _service;
    private readonly ToastService _toast;
    private readonly DispatcherTimer _timer;
    private readonly Dictionary<string, Queue<PingSample>> _samples = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<double>> _history = new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource? _pageCts;
    private bool _isRunning;
    private bool _isProbing;
    private bool _isBufferbloatRunning;
    private bool _hasBufferbloat;
    private string _userHost = "";
    private string _statusText = "Idle";
    private string _bufferbloatText = "Not run yet. The test measures idle p95, saturates the link with a download, then measures loaded p95.";
    private string _bufferbloatGrade = "";

    public PingWallViewModel(IPingWallService service, ToastService toast)
    {
        _service = service;
        _toast = toast;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += async (_, _) => await ProbeTickAsync();

        TogglePollingCommand = new AsyncRelayCommand(_ => TogglePollingAsync());
        AddTargetCommand = new RelayCommand(_ => AddTarget());
        RemoveTargetCommand = new RelayCommand(RemoveTarget);
        BufferbloatCommand = new AsyncRelayCommand(_ => RunBufferbloatAsync(), _ => Targets.Count > 0 && !IsBufferbloatRunning);
    }

    public ObservableCollection<PingTargetItem> Targets { get; } = [];

    public AsyncRelayCommand TogglePollingCommand { get; }
    public RelayCommand AddTargetCommand { get; }
    public RelayCommand RemoveTargetCommand { get; }
    public AsyncRelayCommand BufferbloatCommand { get; }

    public string UserHost
    {
        get => _userHost;
        set => SetProperty(ref _userHost, value ?? "");
    }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
            {
                OnPropertyChanged(nameof(PollButtonLabel));
                BufferbloatCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string PollButtonLabel => IsRunning ? "Stop" : "Start";

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public bool IsBufferbloatRunning
    {
        get => _isBufferbloatRunning;
        private set
        {
            if (SetProperty(ref _isBufferbloatRunning, value))
            {
                OnPropertyChanged(nameof(BufferbloatButtonLabel));
                BufferbloatCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string BufferbloatButtonLabel => IsBufferbloatRunning ? "Testing…" : "Bufferbloat test";

    public string BufferbloatText
    {
        get => _bufferbloatText;
        private set => SetProperty(ref _bufferbloatText, value);
    }

    public string BufferbloatGrade
    {
        get => _bufferbloatGrade;
        private set
        {
            if (SetProperty(ref _bufferbloatGrade, value)) OnPropertyChanged(nameof(HasBufferbloatGrade));
        }
    }

    public bool HasBufferbloatGrade => !string.IsNullOrWhiteSpace(BufferbloatGrade);
    public bool HasBufferbloat { get => _hasBufferbloat; private set => SetProperty(ref _hasBufferbloat, value); }

    public async Task OnNavigatedToAsync()
    {
        _pageCts?.Dispose();
        _pageCts = new CancellationTokenSource();
        if (Targets.Count == 0)
        {
            IReadOnlyList<PingTarget> defaults;
            try
            {
                defaults = await _service.GetDefaultTargetsAsync(_pageCts.Token);
            }
            catch
            {
                defaults = [];
            }
            if (defaults.Count == 0)
                defaults = [new PingTarget("Cloudflare", "1.1.1.1"), new PingTarget("Google", "8.8.8.8")];

            foreach (var target in defaults) AddTargetItem(target);
        }

        await StartPollingAsync();
    }

    public Task OnNavigatedFromAsync()
    {
        _timer.Stop();
        IsRunning = false;
        _pageCts?.Cancel();
        StatusText = "Stopped";
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _timer.Stop();
        _pageCts?.Cancel();
        _pageCts?.Dispose();
    }

    private async Task TogglePollingAsync()
    {
        if (IsRunning)
        {
            _timer.Stop();
            IsRunning = false;
            StatusText = "Paused";
        }
        else
        {
            if (_pageCts is null || _pageCts.IsCancellationRequested)
            {
                _pageCts?.Dispose();
                _pageCts = new CancellationTokenSource();
            }
            await StartPollingAsync();
        }
    }

    private async Task StartPollingAsync()
    {
        if (IsRunning || Targets.Count == 0) return;
        IsRunning = true;
        StatusText = "Probing every second";
        _timer.Start();
        await ProbeTickAsync();
    }

    private async Task ProbeTickAsync()
    {
        if (_isProbing || !IsRunning) return;
        _isProbing = true;
        try
        {
            var token = _pageCts?.Token ?? CancellationToken.None;
            var snapshot = Targets.Select(t => t.Target).ToList();
            var samples = await Task.WhenAll(snapshot.Select(t => _service.ProbeAsync(t, 1000, token)));
            for (var i = 0; i < snapshot.Count; i++)
            {
                var target = snapshot[i];
                var sample = samples[i];
                if (!_samples.TryGetValue(target.Host, out var queue))
                {
                    queue = new Queue<PingSample>();
                    _samples[target.Host] = queue;
                }
                queue.Enqueue(sample);
                while (queue.Count > WindowSize) queue.Dequeue();

                if (!_history.TryGetValue(target.Host, out var values))
                {
                    values = [];
                    _history[target.Host] = values;
                }
                values.Add(sample.Success && sample.RoundTripMs.HasValue ? sample.RoundTripMs.Value : -1);
                while (values.Count > WindowSize) values.RemoveAt(0);

                var item = Targets.FirstOrDefault(t => ReferenceEquals(t.Target, target) || t.Target.Host == target.Host);
                item?.Update(_service.ComputeStats(target, queue), values.ToList());
            }
            StatusText = $"Probing every second · last update {DateTime.Now:HH:mm:ss}";
        }
        catch (OperationCanceledException)
        {
            // Leaving the page or stopping.
        }
        catch (Exception ex)
        {
            StatusText = "Ping error: " + ex.Message;
        }
        finally
        {
            _isProbing = false;
        }
    }

    private void AddTarget()
    {
        var host = UserHost.Trim();
        if (host.Length == 0)
        {
            _toast.Show("Enter a host name or IP address first.");
            return;
        }
        if (Uri.CheckHostName(host) == UriHostNameType.Unknown)
        {
            _toast.Show("That host is not valid. Use a name like example.com or an IP like 9.9.9.9.");
            return;
        }
        if (Targets.Any(t => t.Host.Equals(host, StringComparison.OrdinalIgnoreCase)))
        {
            _toast.Show("That target is already on the wall.");
            return;
        }
        if (Targets.Count >= 6)
        {
            _toast.Show("The Ping Wall shows up to 6 targets. Remove one before adding another.");
            return;
        }

        AddTargetItem(new PingTarget(host, host, IsUserDefined: true));
        UserHost = "";
        if (!IsRunning) _ = StartPollingAsync();
    }

    private void RemoveTarget(object? parameter)
    {
        if (parameter is not PingTargetItem item || !item.IsRemovable) return;
        Targets.Remove(item);
        _samples.Remove(item.Host);
        _history.Remove(item.Host);
        BufferbloatCommand.RaiseCanExecuteChanged();
        if (Targets.Count == 0 && IsRunning)
        {
            _timer.Stop();
            IsRunning = false;
            StatusText = "Add a target to start probing";
        }
    }

    private void AddTargetItem(PingTarget target)
    {
        if (Targets.Any(t => t.Host.Equals(target.Host, StringComparison.OrdinalIgnoreCase))) return;
        Targets.Add(new PingTargetItem(target));
        _samples[target.Host] = new Queue<PingSample>();
        _history[target.Host] = [];
        BufferbloatCommand.RaiseCanExecuteChanged();
    }

    private async Task RunBufferbloatAsync()
    {
        if (IsBufferbloatRunning || Targets.Count == 0) return;
        var target = Targets.FirstOrDefault(t => t.Host == "1.1.1.1")?.Target ?? Targets[0].Target;
        IsBufferbloatRunning = true;
        HasBufferbloat = true;
        BufferbloatGrade = "";
        BufferbloatText = $"Measuring idle latency to {target.Host}, then loading the link for 10 seconds…";

        var progress = new Progress<BufferbloatProgress>(p =>
        {
            BufferbloatText = $"Saturating the link… loaded p95 {p.LoadedP95Ms:0.0} ms at {p.DownloadMbps:0.0} Mbps ({p.SecondsElapsed}/{p.DurationSeconds}s)";
        });

        try
        {
            var token = _pageCts?.Token ?? CancellationToken.None;
            var result = await _service.RunBufferbloatAsync(target, 10, progress, token);
            BufferbloatGrade = result.Grade;
            BufferbloatText =
                $"Idle p95 {result.IdleP95Ms:0.0} ms → loaded p95 {result.LoadedP95Ms:0.0} ms (+{result.AddedLatencyMs:0.0} ms) · " +
                $"download {result.DownloadMbps:0.0} Mbps · {result.SampleCount} loaded samples. {result.Summary}";
            _toast.Show($"Bufferbloat grade {result.Grade}: +{result.AddedLatencyMs:0.0} ms under load.");
        }
        catch (OperationCanceledException)
        {
            BufferbloatText = "Bufferbloat test cancelled.";
        }
        catch (Exception ex)
        {
            BufferbloatText = "Bufferbloat test failed: " + ex.Message;
        }
        finally
        {
            IsBufferbloatRunning = false;
        }
    }
}

/// <summary>Network page: Ping Wall on top, Network tweak cards below.</summary>
public sealed class NetworkViewModel : PageViewModelBase
{
    public NetworkViewModel(NetworkTweaksViewModel tweaks, IPingWallService service, ToastService toast, AppStatusService status, NetworkService network)
        : base(status)
    {
        Tweaks = tweaks;
        Ping = new PingWallViewModel(service, toast);
        AdapterEditor = new NetworkAdapterEditorViewModel(network, toast);
    }

    public override string Title => "Network";
    public override string Subtitle => "Measure latency first, then tune TCP/IP, DNS, adapters and QoS.";

    public NetworkTweaksViewModel Tweaks { get; }
    public PingWallViewModel Ping { get; }
    public NetworkAdapterEditorViewModel AdapterEditor { get; }

    public override async Task OnNavigatedToAsync()
    {
        await Ping.OnNavigatedToAsync();
        await Tweaks.OnNavigatedToAsync();
    }

    public override async Task OnNavigatedFromAsync()
    {
        await Ping.OnNavigatedFromAsync();
        await Tweaks.OnNavigatedFromAsync();
    }
}
