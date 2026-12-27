using System.Collections.ObjectModel;
using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Infrastructure;

namespace AuroraTweaks.ViewModels;

/// <summary>Card view-model for one tweak. Holds the live state and UI flags.</summary>
public sealed class TweakCardViewModel : ObservableObject
{
    private bool _isApplied;
    private bool _isSupported = true;
    private bool _isBusy;
    private bool _isDetailsOpen;
    private string _statusText = "Not applied";
    private string? _supportNote;

    public TweakCardViewModel(IOptimization tweak)
    {
        Tweak = tweak;
        Info = tweak.GetInfo();
        ToggleDetailsCommand = new RelayCommand(() => IsDetailsOpen = !IsDetailsOpen);
    }

    public IOptimization Tweak { get; }
    public TweakInfo Info { get; }

    public string Id => Info.Id;
    public string Key => Info.Key;
    public string Name => Info.Name;
    public string ShortDescription => Info.ShortDescription;
    public string Details => Info.Details;
    public string CategoryName => Info.CategoryName;
    public RiskLevel Risk => Info.Risk;
    public string RiskLabel => Info.RiskLabel;
    public IReadOnlyList<string> Tags => Info.Tags;
    public string TagsInline => string.Join("  ·  ", Info.Tags);
    public string? RiskNote => Info.RiskNote;
    public bool RequiresReboot => Info.RequiresReboot;
    public string? ConditionDescription => Info.ConditionDescription;

    public RelayCommand ToggleDetailsCommand { get; }

    public bool IsSafe => Risk == RiskLevel.Safe;
    public bool IsModerate => Risk == RiskLevel.Moderate;
    public bool IsRisky => Risk == RiskLevel.Risky;
    public bool HasRiskNote => !string.IsNullOrWhiteSpace(RiskNote);
    public bool HasTags => Tags.Count > 0;
    public bool HasNoRiskNote => !HasRiskNote;

    public bool IsApplied
    {
        get => _isApplied;
        private set
        {
            if (SetProperty(ref _isApplied, value))
            {
                OnPropertyChanged(nameof(ActionLabel));
                OnPropertyChanged(nameof(NotApplied));
                OnPropertyChanged(nameof(AppliedMarker));
            }
        }
    }

    public bool NotApplied => !IsApplied;
    public string AppliedMarker => IsApplied ? "●" : "○";

    public bool IsSupported
    {
        get => _isSupported;
        private set
        {
            if (SetProperty(ref _isSupported, value)) OnPropertyChanged(nameof(CanToggle));
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(CanToggle));
                OnPropertyChanged(nameof(ActionLabel));
            }
        }
    }

    public bool CanToggle => !IsBusy && IsSupported;
    public string ActionLabel => IsBusy ? "Working…" : IsApplied ? "Revert" : "Apply";

    public bool IsDetailsOpen
    {
        get => _isDetailsOpen;
        set
        {
            if (SetProperty(ref _isDetailsOpen, value)) OnPropertyChanged(nameof(DetailsLabel));
        }
    }

    public string DetailsLabel => IsDetailsOpen ? "Hide details" : "Details";

    public string StatusText
    {
        get => _statusText;
        private set
        {
            if (SetProperty(ref _statusText, value)) OnPropertyChanged(nameof(StatusLine));
        }
    }

    public string? SupportNote
    {
        get => _supportNote;
        private set
        {
            if (SetProperty(ref _supportNote, value)) OnPropertyChanged(nameof(HasSupportNote));
        }
    }

    public bool HasSupportNote => !string.IsNullOrWhiteSpace(SupportNote);
    public string StatusLine => string.IsNullOrWhiteSpace(SupportNote) ? StatusText : $"{StatusText} — {SupportNote}";

    public void ApplyState(TweakState state)
    {
        var wasApplied = IsApplied;
        var wasSupported = IsSupported;
        _isApplied = state.IsApplied;
        _isSupported = state.IsSupported;
        _supportNote = state.SupportNote;
        _statusText = string.IsNullOrWhiteSpace(state.StatusText)
            ? (state.IsSupported ? (state.IsApplied ? "Applied" : "Not applied") : "Not applicable")
            : state.StatusText;
        if (wasApplied != _isApplied)
        {
            OnPropertyChanged(nameof(IsApplied));
            OnPropertyChanged(nameof(NotApplied));
            OnPropertyChanged(nameof(ActionLabel));
            OnPropertyChanged(nameof(AppliedMarker));
        }
        if (wasSupported != _isSupported) OnPropertyChanged(nameof(IsSupported));
        OnPropertyChanged(nameof(CanToggle));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(SupportNote));
        OnPropertyChanged(nameof(HasSupportNote));
        OnPropertyChanged(nameof(StatusLine));
    }
}

/// <summary>Shared catalog page logic: search, category/risk/tag filters, live states, apply/revert.</summary>
public class TweakCatalogViewModel : PageViewModelBase
{
    private readonly TweakEngine _engine;
    private readonly TweakRuntime _runtime;
    private readonly ToastService _toast;
    private readonly IReadOnlySet<TweakCategory>? _allowedCategories;
    private readonly string? _permanentTag;
    private readonly bool _allowTagFilter;
    private string _searchText = "";
    private string _selectedCategory = "All";
    private string _selectedRisk = "All";
    private string _selectedTag = "All";
    private bool _isRefreshing;
    private bool _hasBanner;
    private string _bannerText = "";

    protected TweakCatalogViewModel(
        TweakEngine engine,
        TweakRuntime runtime,
        AppStatusService status,
        ToastService toast,
        string title,
        string subtitle,
        IReadOnlyCollection<TweakCategory>? categories,
        string? permanentTag,
        bool allowCategoryFilter,
        bool allowTagFilter)
        : base(status)
    {
        _engine = engine;
        _runtime = runtime;
        _toast = toast;
        Title = title;
        Subtitle = subtitle;
        _allowedCategories = categories is null ? null : new HashSet<TweakCategory>(categories);
        _permanentTag = permanentTag;
        HasCategoryFilter = allowCategoryFilter;
        _allowTagFilter = allowTagFilter;

        AllCards = engine.Tweaks
            .Where(t => _allowedCategories is null || _allowedCategories.Contains(t.Category))
            .Where(t => string.IsNullOrEmpty(_permanentTag) || t.Tags.Any(x => x.Equals(_permanentTag, StringComparison.OrdinalIgnoreCase)))
            .Select(t => new TweakCardViewModel(t))
            .ToList();

        CategoryOptions = new ObservableCollection<FilterOption>();
        RiskOptions = new ObservableCollection<FilterOption>
        {
            new("All risks", "All", true), new("Safe", "Safe"), new("Moderate", "Moderate"), new("Risky", "Risky")
        };
        TagOptions = new ObservableCollection<FilterOption>();

        BuildFilterOptions();

        SelectCategoryCommand = new RelayCommand(SelectCategory);
        SelectRiskCommand = new RelayCommand(SelectRisk);
        SelectTagCommand = new RelayCommand(SelectTag);
        RefreshCommand = new AsyncRelayCommand(_ => RefreshAsync());
        ToggleTweakCommand = new AsyncRelayCommand(ToggleTweakAsync);

        Cards = [];
        ApplyFilter();
    }

    public override string Title { get; }
    public override string Subtitle { get; }

    public IReadOnlyList<TweakCardViewModel> AllCards { get; }
    public ObservableCollection<TweakCardViewModel> Cards { get; }
    public ObservableCollection<FilterOption> CategoryOptions { get; }
    public ObservableCollection<FilterOption> RiskOptions { get; }
    public ObservableCollection<FilterOption> TagOptions { get; }
    public bool HasCategoryFilter { get; }
    public bool HasTagFilter => _allowTagFilter;

    public RelayCommand SelectCategoryCommand { get; }
    public RelayCommand SelectRiskCommand { get; }
    public RelayCommand SelectTagCommand { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand ToggleTweakCommand { get; }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? "")) ApplyFilter();
        }
    }

    public bool IsRefreshing
    {
        get => _isRefreshing;
        private set
        {
            if (SetProperty(ref _isRefreshing, value)) OnPropertyChanged(nameof(RefreshLabel));
        }
    }

    public string RefreshLabel => IsRefreshing ? "Refreshing…" : "Refresh";

    public bool HasBanner
    {
        get => _hasBanner;
        private set => SetProperty(ref _hasBanner, value);
    }

    public string BannerText
    {
        get => _bannerText;
        private set => SetProperty(ref _bannerText, value);
    }

    public bool IsEmpty => Cards.Count == 0;
    public string EmptyText => AllCards.Count == 0
        ? "No tweaks in this catalog yet."
        : "No tweaks match these filters.";
    public string CountText => IsRefreshing ? "Reading live states…" : $"{Cards.Count} of {AllCards.Count} tweaks";

    protected TweakRuntime Runtime => _runtime;

    public override async Task OnNavigatedToAsync()
    {
        await RefreshAsync();
        await Status.RefreshAsync();
    }

    public async Task RefreshAsync()
    {
        if (IsRefreshing) return;
        IsRefreshing = true;
        try
        {
            var states = await _engine.GetAllStatesAsync();
            var byId = states.ToDictionary(s => s.Id, StringComparer.OrdinalIgnoreCase);
            foreach (var card in AllCards)
            {
                if (byId.TryGetValue(card.Id, out var state))
                    card.ApplyState(state);
            }

            var banner = await GetBannerTextAsync();
            BannerText = banner ?? "";
            HasBanner = !string.IsNullOrWhiteSpace(BannerText);
        }
        catch (Exception ex)
        {
            _toast.Show("Could not refresh tweak states: " + ex.Message);
        }
        finally
        {
            IsRefreshing = false;
            ApplyFilter();
        }
    }

    protected virtual Task<string?> GetBannerTextAsync() => Task.FromResult<string?>(null);

    private async Task ToggleTweakAsync(object? parameter)
    {
        if (parameter is not TweakCardViewModel card || card.IsBusy || !card.IsSupported) return;
        card.IsBusy = true;
        try
        {
            if (card.IsApplied)
            {
                var result = await _engine.RevertAsync(card.Tweak);
                _toast.Show(result.Message);
            }
            else
            {
                var risky = card.Risk == RiskLevel.Risky;
                if (risky)
                {
                    var note = string.IsNullOrWhiteSpace(card.RiskNote)
                        ? "This tweak can reduce security or system stability."
                        : card.RiskNote!;
                    var confirmed = DialogService.Confirm(
                        $"Apply risky tweak: {card.Name}?",
                        note + "\n\nApply this tweak anyway?",
                        "Apply anyway",
                        "Cancel");
                    if (!confirmed) return;
                }

                var result = await _engine.ApplyAsync(card.Tweak, confirmRisky: risky);
                _toast.Show(result.Message);
            }

            try
            {
                card.ApplyState(await _engine.GetStateAsync(card.Tweak));
            }
            catch
            {
                // Keep the previous card state; status service refresh below still updates counts.
            }

            await Status.RefreshAsync();
        }
        catch (Exception ex)
        {
            _toast.Show($"Action failed: {ex.Message}");
        }
        finally
        {
            card.IsBusy = false;
        }
    }

    private void BuildFilterOptions()
    {
        CategoryOptions.Clear();
        if (HasCategoryFilter)
        {
            CategoryOptions.Add(new FilterOption("All categories", "All", true));
            foreach (var category in AllCards.Select(c => c.Tweak.Category).Distinct().OrderBy(c => c))
                CategoryOptions.Add(new FilterOption(category.DisplayName(), category.ToString()));
        }

        TagOptions.Clear();
        if (_allowTagFilter)
        {
            TagOptions.Add(new FilterOption("All tags", "All", true));
            foreach (var tag in AllCards.SelectMany(c => c.Tags).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(t => t, StringComparer.OrdinalIgnoreCase))
                TagOptions.Add(new FilterOption(tag, tag));
        }
    }

    private void SelectCategory(object? parameter)
    {
        if (parameter is not FilterOption option) return;
        _selectedCategory = option.Value;
        foreach (var item in CategoryOptions) item.IsSelected = item.Value == option.Value;
        ApplyFilter();
    }

    private void SelectRisk(object? parameter)
    {
        if (parameter is not FilterOption option) return;
        _selectedRisk = option.Value;
        foreach (var item in RiskOptions) item.IsSelected = item.Value == option.Value;
        ApplyFilter();
    }

    private void SelectTag(object? parameter)
    {
        if (parameter is not FilterOption option) return;
        _selectedTag = option.Value;
        foreach (var item in TagOptions) item.IsSelected = item.Value == option.Value;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        IEnumerable<TweakCardViewModel> query = AllCards;

        if (HasCategoryFilter && _selectedCategory != "All" &&
            Enum.TryParse<TweakCategory>(_selectedCategory, out var category))
            query = query.Where(c => c.Tweak.Category == category);

        if (_selectedRisk != "All" && Enum.TryParse<RiskLevel>(_selectedRisk, out var risk))
            query = query.Where(c => c.Risk == risk);

        if (_allowTagFilter && _selectedTag != "All")
            query = query.Where(c => c.Tags.Any(t => t.Equals(_selectedTag, StringComparison.OrdinalIgnoreCase)));

        if (!string.IsNullOrWhiteSpace(_searchText))
        {
            var term = _searchText.Trim();
            query = query.Where(c =>
                c.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.ShortDescription.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.Details.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.CategoryName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.Key.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.Tags.Any(t => t.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        Cards.Clear();
        foreach (var card in query) Cards.Add(card);
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(CountText));
    }
}

public sealed class OptimizeViewModel : TweakCatalogViewModel
{
    public OptimizeViewModel(TweakEngine engine, TweakRuntime runtime, AppStatusService status, ToastService toast)
        : base(engine, runtime, status, toast,
            "Optimize",
            "Every tweak in the catalog. Search, filter by risk or tag, and read the exact change before you apply it.",
            categories: null, permanentTag: null, allowCategoryFilter: true, allowTagFilter: true)
    {
    }
}

public sealed class GamingViewModel : TweakCatalogViewModel
{
    public GamingViewModel(TweakEngine engine, TweakRuntime runtime, AppStatusService status, ToastService toast)
        : base(engine, runtime, status, toast,
            "Gaming",
            "FPS, latency, scheduling and input tweaks. These use safe process priority levels only.",
            categories: null, permanentTag: "Gaming", allowCategoryFilter: false, allowTagFilter: true)
    {
    }
}

public sealed class NetworkTweaksViewModel : TweakCatalogViewModel
{
    public NetworkTweaksViewModel(TweakEngine engine, TweakRuntime runtime, AppStatusService status, ToastService toast)
        : base(engine, runtime, status, toast,
            "Network",
            "TCP/IP, DNS, adapter and QoS tweaks. Use the Ping Wall above to measure the result.",
            categories: [TweakCategory.Network], permanentTag: null, allowCategoryFilter: false, allowTagFilter: false)
    {
    }
}

public sealed class PowerViewModel : TweakCatalogViewModel
{
    private readonly ISystemMonitor _monitor;

    public PowerViewModel(TweakEngine engine, TweakRuntime runtime, AppStatusService status, ToastService toast, ISystemMonitor monitor)
        : base(engine, runtime, status, toast,
            "Power",
            "Aurora PowerPlan plus hibernation, sleep, USB, PCIe and processor power settings.",
            categories: [TweakCategory.Power], permanentTag: null, allowCategoryFilter: false, allowTagFilter: false)
    {
        _monitor = monitor;
    }

    protected override async Task<string?> GetBannerTextAsync()
    {
        try
        {
            var plan = await _monitor.GetActivePowerPlanNameAsync();
            return $"Active power plan: {plan}";
        }
        catch
        {
            return "Active power plan: unavailable";
        }
    }
}

public sealed class DebloatTweaksViewModel : TweakCatalogViewModel
{
    public DebloatTweaksViewModel(TweakEngine engine, TweakRuntime runtime, AppStatusService status, ToastService toast)
        : base(engine, runtime, status, toast,
            "Debloat",
            "Remove apps, disable services and turn off scheduled tasks.",
            categories: [TweakCategory.Debloat, TweakCategory.Services, TweakCategory.ScheduledTasks],
            permanentTag: null, allowCategoryFilter: true, allowTagFilter: false)
    {
    }
}
