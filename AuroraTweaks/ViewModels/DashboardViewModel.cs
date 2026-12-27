using System.Collections.ObjectModel;
using System.Windows.Threading;
using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Infrastructure;

namespace AuroraTweaks.ViewModels;

public sealed record ChecklistItem(string Text, string Detail, bool IsDone)
{
    public string Marker => IsDone ? "✓" : "○";
}

public sealed record RecentChangeItem(string TimeText, string Title, string Action, string Message, bool IsSuccess)
{
    public string Marker => IsSuccess ? "●" : "○";
}

public sealed class DashboardViewModel : PageViewModelBase
{
    private const int HistoryPoints = 60;
    private readonly TweakEngine _engine;
    private readonly TweakRuntime _runtime;
    private readonly ISystemMonitor _monitor;
    private readonly ToastService _toast;
    private readonly OnboardingService _onboarding;
    private readonly DispatcherTimer _timer;
    private readonly List<double> _cpu = [];
    private readonly List<double> _ram = [];
    private readonly List<double> _gpu = [];
    private readonly List<double> _disk = [];
    private readonly List<double> _net = [];
    private bool _sampling;

    private string _cpuText = "—";
    private string _ramText = "—";
    private string _gpuText = "—";
    private string _diskText = "—";
    private string _netText = "—";
    private string _pingText = "—";
    private string _powerPlanText = "Unknown";
    private string _rebootText = "No reboot pending";
    private bool _isRebootPending;
    private bool _isSampling;
    private IReadOnlyList<double> _cpuHistory = [];
    private IReadOnlyList<double> _ramHistory = [];
    private IReadOnlyList<double> _gpuHistory = [];
    private IReadOnlyList<double> _diskHistory = [];
    private IReadOnlyList<double> _netHistory = [];

    public DashboardViewModel(
        TweakEngine engine,
        TweakRuntime runtime,
        ISystemMonitor monitor,
        AppStatusService status,
        ToastService toast,
        OnboardingService onboarding)
        : base(status)
    {
        _engine = engine;
        _runtime = runtime;
        _monitor = monitor;
        _toast = toast;
        _onboarding = onboarding;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += async (_, _) => await TickAsync();

        RevertAllCommand = new AsyncRelayCommand(_ => RevertAllAsync());
        OpenOptimizeCommand = new RelayCommand(() => NavigateRequested?.Invoke("Optimize"));
        OpenPowerCommand = new RelayCommand(() => NavigateRequested?.Invoke("Power"));
        OpenToolsCommand = new RelayCommand(() => NavigateRequested?.Invoke("Tools"));
        Status.Changed += OnStatusChanged;
    }

    public override string Title => "Dashboard";
    public override string Subtitle => "Live system health, applied tweaks and the next useful step.";

    /// <summary>Set by MainViewModel so quick actions can switch pages.</summary>
    public Action<string>? NavigateRequested { get; set; }

    public ObservableCollection<ChecklistItem> Checklist { get; } = [];
    public ObservableCollection<RecentChangeItem> RecentChanges { get; } = [];
    public bool HasNoRecentChanges => RecentChanges.Count == 0;

    public AsyncRelayCommand RevertAllCommand { get; }
    public RelayCommand OpenOptimizeCommand { get; }
    public RelayCommand OpenPowerCommand { get; }
    public RelayCommand OpenToolsCommand { get; }

    public string CpuText { get => _cpuText; private set => SetProperty(ref _cpuText, value); }
    public string RamText { get => _ramText; private set => SetProperty(ref _ramText, value); }
    public string GpuText { get => _gpuText; private set => SetProperty(ref _gpuText, value); }
    public string DiskText { get => _diskText; private set => SetProperty(ref _diskText, value); }
    public string NetText { get => _netText; private set => SetProperty(ref _netText, value); }
    public string PingText { get => _pingText; private set => SetProperty(ref _pingText, value); }
    public string PowerPlanText { get => _powerPlanText; private set => SetProperty(ref _powerPlanText, value); }
    public string AppliedCountText => Status.AppliedCount.ToString();
    public string RebootText { get => _rebootText; private set => SetProperty(ref _rebootText, value); }
    public bool IsRebootPending { get => _isRebootPending; private set => SetProperty(ref _isRebootPending, value); }
    public bool IsSampling { get => _isSampling; private set => SetProperty(ref _isSampling, value); }
    public string AdminText => Status.IsAdmin ? "Elevated" : "Not elevated";

    public IReadOnlyList<double> CpuHistory { get => _cpuHistory; private set => SetProperty(ref _cpuHistory, value); }
    public IReadOnlyList<double> RamHistory { get => _ramHistory; private set => SetProperty(ref _ramHistory, value); }
    public IReadOnlyList<double> GpuHistory { get => _gpuHistory; private set => SetProperty(ref _gpuHistory, value); }
    public IReadOnlyList<double> DiskHistory { get => _diskHistory; private set => SetProperty(ref _diskHistory, value); }
    public IReadOnlyList<double> NetHistory { get => _netHistory; private set => SetProperty(ref _netHistory, value); }

    public override async Task OnNavigatedToAsync()
    {
        await RefreshMetadataAsync();
        if (!_timer.IsEnabled) _timer.Start();
        await TickAsync();
    }

    public override Task OnNavigatedFromAsync()
    {
        _timer.Stop();
        return Task.CompletedTask;
    }

    private async Task TickAsync()
    {
        if (_sampling) return;
        _sampling = true;
        IsSampling = true;
        try
        {
            var snapshot = await _monitor.SampleAsync(Status.IsAdmin);
            ApplySnapshot(snapshot);
        }
        catch (Exception ex)
        {
            PingText = "unavailable";
            _ = ex;
        }
        finally
        {
            _sampling = false;
            IsSampling = false;
        }
    }

    private void ApplySnapshot(SystemSnapshot snapshot)
    {
        CpuText = $"{snapshot.CpuPercent:0}%";
        RamText = $"{snapshot.RamPercent:0}%";
        GpuText = $"{snapshot.GpuPercent:0}%";
        DiskText = $"{snapshot.DiskPercent:0}%";
        NetText = FormatRate(snapshot.NetworkInKbps + snapshot.NetworkOutKbps);
        PingText = snapshot.PingMs is double ping ? $"{ping:0} ms" : "timeout";
        PowerPlanText = string.IsNullOrWhiteSpace(snapshot.PowerPlanName) ? "Unknown" : snapshot.PowerPlanName;
        IsRebootPending = snapshot.RebootPending;
        RebootText = snapshot.RebootPending ? "Pending reboot" : "No reboot pending";

        Push(_cpu, snapshot.CpuPercent);
        Push(_ram, snapshot.RamPercent);
        Push(_gpu, snapshot.GpuPercent);
        Push(_disk, snapshot.DiskPercent);
        Push(_net, snapshot.NetworkInKbps + snapshot.NetworkOutKbps);
        CpuHistory = _cpu.ToList();
        RamHistory = _ram.ToList();
        GpuHistory = _gpu.ToList();
        DiskHistory = _disk.ToList();
        NetHistory = _net.ToList();
    }

    /// <summary>Refresh onboarding and the recent list after any status change (for example a restore point or Revert All).</summary>
    private void OnStatusChanged()
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        if (dispatcher.CheckAccess())
            _ = RefreshMetadataSafelyAsync();
        else
            _ = dispatcher.InvokeAsync(RefreshMetadataSafelyAsync);
    }

    private async Task RefreshMetadataSafelyAsync()
    {
        try
        {
            await RefreshMetadataAsync();
        }
        catch
        {
            // The Dashboard must stay usable if metadata cannot be refreshed.
        }
    }

    private static void Push(List<double> list, double value)
    {
        list.Add(Math.Max(0, value));
        while (list.Count > HistoryPoints) list.RemoveAt(0);
    }

    private static string FormatRate(double kbps)
    {
        if (kbps >= 1000) return $"{kbps / 1000:0.0} Mbps";
        return $"{kbps:0} Kbps";
    }

    public async Task RefreshMetadataAsync()
    {
        IReadOnlyList<RevertRecord> records;
        try
        {
            records = await _runtime.Reverts.GetAllAsync();
        }
        catch
        {
            records = [];
        }

        var applied = records.Count;
        var hasPowerPlan = records.Any(r => r.Key.Equals("power.aurora-powerplan", StringComparison.OrdinalIgnoreCase));
        var restoreDone = Status.RestorePointText == "yes" || _onboarding.State.RestorePointCreatedUtc is not null;
        var firstTweakDone = applied > 0 || _onboarding.State.FirstTweakAppliedUtc is not null;
        var powerDone = hasPowerPlan || string.Equals(Status.PowerPlanName, "Aurora PowerPlan", StringComparison.OrdinalIgnoreCase);

        Checklist.Clear();
        Checklist.Add(new ChecklistItem("Run Aurora Tweaks as administrator", "The app requests elevation through its manifest.", Status.IsAdmin));
        Checklist.Add(new ChecklistItem("Create a restore point", "One checkpoint per day. Registry backups cover the rest of the day.", restoreDone));
        Checklist.Add(new ChecklistItem("Review and apply your first tweak", "Open Optimize and read the Details panel before applying.", firstTweakDone));
        Checklist.Add(new ChecklistItem("Install and activate Aurora PowerPlan", "A balanced, latency-first plan built by Aurora Tweaks.", powerDone));

        var changed = false;
        if (restoreDone && _onboarding.State.RestorePointCreatedUtc is null)
        {
            _onboarding.State.RestorePointCreatedUtc = DateTimeOffset.UtcNow;
            changed = true;
        }
        if (firstTweakDone && _onboarding.State.FirstTweakAppliedUtc is null)
        {
            _onboarding.State.FirstTweakAppliedUtc = DateTimeOffset.UtcNow;
            changed = true;
        }
        if (powerDone && _onboarding.State.PowerPlanInstalledUtc is null)
        {
            _onboarding.State.PowerPlanInstalledUtc = DateTimeOffset.UtcNow;
            changed = true;
        }
        if (changed) await _onboarding.SaveAsync();

        try
        {
            var changes = await _engine.GetRecentChangesAsync(12);
            RecentChanges.Clear();
            foreach (var entry in changes)
            {
                RecentChanges.Add(new RecentChangeItem(
                    entry.TimestampUtc.ToLocalTime().ToString("HH:mm"),
                    entry.TweakName,
                    ActionLabel(entry.Action),
                    entry.Message,
                    entry.Success));
            }
        }
        catch
        {
            // Leave the previous recent list in place when the log cannot be read.
        }

        OnPropertyChanged(nameof(HasNoRecentChanges));
        OnPropertyChanged(nameof(AppliedCountText));
        OnPropertyChanged(nameof(AdminText));
    }

    private static string ActionLabel(string action) => action switch
    {
        "Applied" => "Applied",
        "Reverted" => "Reverted",
        "ApplyFailed" => "Apply failed",
        "RevertFailed" => "Revert failed",
        "RestorePoint" => "Restore point",
        _ => action
    };

    private async Task RevertAllAsync()
    {
        if (Status.AppliedCount == 0 && (await _runtime.Reverts.GetAllAsync()).Count == 0)
        {
            _toast.Show("No applied tweaks to revert.");
            return;
        }

        if (!DialogService.Confirm(
                "Revert all applied tweaks?",
                "Every applied tweak is restored in reverse order. Failed items are reported and stay in the list.",
                "Revert all"))
            return;

        await Status.RevertAllAsync();
        await RefreshMetadataAsync();
    }
}
