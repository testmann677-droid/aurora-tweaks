using System.Collections.ObjectModel;
using System.Windows;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Infrastructure;

namespace AuroraTweaks.ViewModels;

public sealed class NavItem : ObservableObject
{
    private bool _isSelected;

    public NavItem(string title, string glyph, string pageKey)
    {
        Title = title;
        Glyph = glyph;
        PageKey = pageKey;
    }

    public string Title { get; }
    public string Glyph { get; }
    public string PageKey { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

public sealed class MainViewModel : ObservableObject
{
    private readonly DashboardViewModel _dashboard;
    private readonly OptimizeViewModel _optimize;
    private readonly GamingViewModel _gaming;
    private readonly NetworkViewModel _network;
    private readonly PowerViewModel _power;
    private readonly DebloatViewModel _debloat;
    private readonly ToolsViewModel _tools;
    private readonly SettingsViewModel _settings;
    private readonly AppStatusService _status;
    private readonly SettingsService _settingsService;
    private readonly TweakEngine _engine;
    private readonly ToastService _toast;
    private readonly SemaphoreSlim _navigationGate = new(1, 1);
    private IPageViewModel? _currentPage;
    private bool _initialized;
    private bool _isSidebarCollapsed;
    private string _windowTitle = "Aurora Tweaks";
    private string _restorePointStatus = "Restore point: no";
    private string _adminStatus = "Admin: no";
    private string _pendingStatus = "Pending changes: 0";

    public MainViewModel(
        DashboardViewModel dashboard,
        OptimizeViewModel optimize,
        GamingViewModel gaming,
        NetworkViewModel network,
        PowerViewModel power,
        DebloatViewModel debloat,
        ToolsViewModel tools,
        SettingsViewModel settings,
        AppStatusService status,
        SettingsService settingsService,
        TweakEngine engine,
        ToastService toast)
    {
        _dashboard = dashboard;
        _optimize = optimize;
        _gaming = gaming;
        _network = network;
        _power = power;
        _debloat = debloat;
        _tools = tools;
        _settings = settings;
        _status = status;
        _settingsService = settingsService;
        _engine = engine;
        _toast = toast;

        NavItems =
        [
            new NavItem("Dashboard", "◈", "Dashboard"),
            new NavItem("Optimize", "✦", "Optimize"),
            new NavItem("Gaming", "▶", "Gaming"),
            new NavItem("Network", "◎", "Network"),
            new NavItem("Power", "⏻", "Power"),
            new NavItem("Debloat", "▤", "Debloat"),
            new NavItem("Tools", "⚒", "Tools"),
            new NavItem("Settings", "⚙", "Settings")
        ];

        NavigateCommand = new AsyncRelayCommand(NavigateAsync);
        ToggleSidebarCommand = new RelayCommand(() => IsSidebarCollapsed = !IsSidebarCollapsed);

        _status.Changed += OnStatusChanged;
        _dashboard.NavigateRequested = key => NavigateCommand.Execute(key);
        UpdateStatus();
    }

    public ObservableCollection<NavItem> NavItems { get; }
    public AsyncRelayCommand NavigateCommand { get; }
    public RelayCommand ToggleSidebarCommand { get; }

    public string CatalogCountText => $"{_engine.Tweaks.Count} tweaks";
    public string VersionText => "v1.0.0";
    public string Tagline => "Tune. Debloat. Dominate.";
    public string SidebarToggleGlyph => IsSidebarCollapsed ? "»" : "«";
    public string SidebarToggleTooltip => IsSidebarCollapsed ? "Expand sidebar" : "Collapse sidebar";

    public IPageViewModel? CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    public bool IsSidebarCollapsed
    {
        get => _isSidebarCollapsed;
        private set
        {
            if (SetProperty(ref _isSidebarCollapsed, value))
            {
                OnPropertyChanged(nameof(SidebarToggleGlyph));
                OnPropertyChanged(nameof(SidebarToggleTooltip));
            }
        }
    }

    public string WindowTitle { get => _windowTitle; private set => SetProperty(ref _windowTitle, value); }
    public string RestorePointStatus { get => _restorePointStatus; private set => SetProperty(ref _restorePointStatus, value); }
    public string AdminStatus { get => _adminStatus; private set => SetProperty(ref _adminStatus, value); }
    public string PendingStatus { get => _pendingStatus; private set => SetProperty(ref _pendingStatus, value); }

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        _initialized = true;

        UpdateStatus();
        await NavigateAsync("Dashboard");
        await RunFirstRunAsync();
    }

    public async Task ShutdownAsync()
    {
        _status.Changed -= OnStatusChanged;
        if (CurrentPage is not null)
        {
            try { await CurrentPage.OnNavigatedFromAsync(); }
            catch { /* closing */ }
        }
    }

    private async Task NavigateAsync(object? parameter)
    {
        var key = parameter switch
        {
            string text => text,
            NavItem item => item.PageKey,
            _ => "Dashboard"
        };

        await _navigationGate.WaitAsync();
        try
        {
            var (page, title) = ResolvePage(key);
            var previous = CurrentPage;
            if (previous is not null && !ReferenceEquals(previous, page))
                await previous.OnNavigatedFromAsync();

            foreach (var item in NavItems) item.IsSelected = item.PageKey == key;
            CurrentPage = page;
            WindowTitle = $"Aurora Tweaks — {title}";
            await page.OnNavigatedToAsync();
        }
        catch (Exception ex)
        {
            _toast.Show("Could not open page: " + ex.Message);
        }
        finally
        {
            _navigationGate.Release();
        }
    }

    private (IPageViewModel Page, string Title) ResolvePage(string key) => key switch
    {
        "Optimize" => (_optimize, _optimize.Title),
        "Gaming" => (_gaming, _gaming.Title),
        "Network" => (_network, _network.Title),
        "Power" => (_power, _power.Title),
        "Debloat" => (_debloat, _debloat.Title),
        "Tools" => (_tools, _tools.Title),
        "Settings" => (_settings, _settings.Title),
        _ => (_dashboard, _dashboard.Title)
    };

    private void OnStatusChanged()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(UpdateStatus);
            return;
        }
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        RestorePointStatus = $"Restore point: {_status.RestorePointText}";
        AdminStatus = $"Admin: {_status.AdminText}";
        PendingStatus = $"Pending changes: {_status.AppliedCount}";
    }

    /// <summary>First-run flow: admin check, restore point offer, Aurora PowerPlan offer. Runs once.</summary>
    private async Task RunFirstRunAsync()
    {
        if (_settingsService.Settings.FirstRunCompleted) return;

        if (!_status.IsAdmin)
        {
            var continueAnyway = DialogService.Confirm(
                "Administrator rights are not active",
                "Aurora Tweaks could not confirm elevation. You can browse the catalog, but tweaks that change machine-wide settings, services, scheduled tasks or AppX packages will fail.\n\nClose Aurora Tweaks and start it again from an elevated shortcut before applying tweaks.",
                "Continue anyway",
                "Close app");
            if (!continueAnyway)
            {
                Application.Current?.Shutdown();
                return;
            }
        }

        var createRestorePoint = DialogService.Confirm(
            "Welcome to Aurora Tweaks",
            "Tune. Debloat. Dominate.\n\nBefore the first tweak, Aurora Tweaks creates one System Restore checkpoint per session. Windows allows one checkpoint per day. After that, changed registry keys are exported to .reg backups instead.\n\nCreate a restore point now?",
            "Create restore point",
            "Skip for now");
        if (createRestorePoint) await _status.CreateRestorePointNowAsync();

        var powerTweak = _engine.Tweaks.FirstOrDefault(t => t.Key.Equals("power.aurora-powerplan", StringComparison.OrdinalIgnoreCase));
        if (powerTweak is not null)
        {
            var alreadyApplied = await _engine.Runtime.Reverts.ExistsAsync(powerTweak.Id);
            if (!alreadyApplied)
            {
                var note = powerTweak.ShortDescription + "\n\n" + (powerTweak.RiskNote ?? "You can revert it at any time from the Power page.");
                var install = DialogService.Confirm(
                    "Install Aurora PowerPlan?",
                    note + "\n\nInstall and activate Aurora PowerPlan now?",
                    "Install and activate",
                    "Not now");

                if (install)
                {
                    var confirmed = true;
                    if (powerTweak.Risk == RiskLevel.Risky)
                    {
                        confirmed = DialogService.Confirm(
                            "Risky tweak: Aurora PowerPlan",
                            (powerTweak.RiskNote ?? "This tweak can reduce security or system stability.") + "\n\nApply this tweak anyway?",
                            "Apply anyway",
                            "Cancel");
                    }

                    if (confirmed)
                    {
                        var result = await _engine.ApplyAsync(powerTweak, confirmRisky: powerTweak.Risk == RiskLevel.Risky);
                        _toast.Show(result.Message);
                        await _status.RefreshAsync();
                    }
                }
            }
        }

        _settingsService.Settings.FirstRunCompleted = true;
        _settingsService.Settings.LastRunUtc = DateTimeOffset.UtcNow;
        await _settingsService.SaveAsync();
    }
}
