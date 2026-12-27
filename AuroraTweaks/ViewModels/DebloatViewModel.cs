using System.Collections.ObjectModel;
using AuroraTweaks.Core.Catalog;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;
using AuroraTweaks.Infrastructure;

namespace AuroraTweaks.ViewModels;

/// <summary>One installed AppX package row. Protected system packages cannot be selected.</summary>
public sealed class AppxPackageItem : ObservableObject
{
    private bool _isSelected;

    public AppxPackageItem(AppxPackageInfo package)
    {
        Name = package.Name;
        FamilyName = package.PackageFamilyName;
        Version = package.Version ?? "";
        IsProtected = IsProtectedPackage(package.Name);
        RiskText = IsProtected ? "Protected" : "Removable";
    }

    public string Name { get; }
    public string FamilyName { get; }
    public string Version { get; }
    public bool IsProtected { get; }
    public bool IsRemovable => !IsProtected;
    public string RiskText { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (IsProtected && value) return;
            SetProperty(ref _isSelected, value && !IsProtected);
        }
    }

    /// <summary>Store, servicing, runtime and shell components are never offered for removal.</summary>
    public static bool IsProtectedPackage(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return true;
        string[] exact =
        [
            "Microsoft.WindowsStore", "Microsoft.StorePurchaseApp", "Microsoft.DesktopAppInstaller",
            "Microsoft.WindowsNotepad", "Microsoft.WindowsCalculator", "Microsoft.WindowsTerminal",
            "Microsoft.Windows.ShellExperienceHost", "Microsoft.Windows.StartMenuExperienceHost",
            "Microsoft.Windows.Search", "Microsoft.Windows.Cortana", "Microsoft.AAD.BrokerPlugin",
            "Microsoft.AccountsControl", "Microsoft.LockApp", "Microsoft.Windows.SecureAssessmentBrowser",
            "Microsoft.Windows.CredentialDialogHost", "Microsoft.BioEnrollment", "Microsoft.ECApp",
            "Microsoft.CBSPreview", "Microsoft.WindowsAppRuntime", "Microsoft.Winget.Source_8wekyb3d8bbwe",
            "Microsoft.Services.Store.Engagement", "Microsoft.Windows.SecHealthUI", "Microsoft.Windows.ParentalControls"
        ];
        if (exact.Any(e => e.Equals(name, StringComparison.OrdinalIgnoreCase))) return true;

        string[] prefixes =
        [
            "Microsoft.VCLibs", "Microsoft.UI.Xaml", "Microsoft.NET.Native", "Microsoft.WindowsAppRuntime",
            "Microsoft.Services.Store", "Microsoft.WindowsStore", "Microsoft.StorePurchaseApp",
            "Microsoft.DesktopAppInstaller", "Microsoft.Windows.ShellExperienceHost",
            "Microsoft.Windows.StartMenuExperienceHost", "Microsoft.Windows.Search", "Microsoft.AAD.BrokerPlugin",
            "Microsoft.AccountsControl", "Microsoft.LockApp", "Microsoft.BioEnrollment", "Microsoft.ECApp",
            "Microsoft.CBSPreview", "Microsoft.Windows.SecHealthUI", "Microsoft.Windows.Cortana"
        ];
        return prefixes.Any(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>Debloat page: tweak cards (Debloat, Services, Scheduled Tasks) and an AppX package checklist.</summary>
public sealed class DebloatViewModel : PageViewModelBase
{
    private readonly TweakRuntime _runtime;
    private readonly TweakEngine _engine;
    private readonly ToastService _toast;
    private bool _isTweaksSection = true;
    private bool _isPackagesLoaded;
    private bool _isBusy;
    private bool _isLoadingPackages;
    private string _packageStatus = "Open the AppX packages tab to scan installed apps.";

    public DebloatViewModel(DebloatTweaksViewModel tweaks, TweakRuntime runtime, TweakEngine engine, AppStatusService status, ToastService toast)
        : base(status)
    {
        Tweaks = tweaks;
        _runtime = runtime;
        _engine = engine;
        _toast = toast;

        ShowTweaksCommand = new RelayCommand(() => IsTweaksSection = true);
        ShowPackagesCommand = new AsyncRelayCommand(_ => ShowPackagesAsync());
        RefreshPackagesCommand = new AsyncRelayCommand(_ => LoadPackagesAsync(force: true));
        RemoveSelectedCommand = new AsyncRelayCommand(_ => RemoveSelectedAsync(includeProvisioned: false), _ => !IsBusy);
        RemoveSelectedAndProvisionedCommand = new AsyncRelayCommand(_ => RemoveSelectedAsync(includeProvisioned: true), _ => !IsBusy);
    }

    public override string Title => "Debloat";
    public override string Subtitle => "Remove apps, disable services and turn off scheduled tasks. Microsoft Store and system components stay protected.";

    public DebloatTweaksViewModel Tweaks { get; }
    public ObservableCollection<AppxPackageItem> AppxPackages { get; } = [];

    public RelayCommand ShowTweaksCommand { get; }
    public AsyncRelayCommand ShowPackagesCommand { get; }
    public AsyncRelayCommand RefreshPackagesCommand { get; }
    public AsyncRelayCommand RemoveSelectedCommand { get; }
    public AsyncRelayCommand RemoveSelectedAndProvisionedCommand { get; }

    public bool IsTweaksSection
    {
        get => _isTweaksSection;
        private set
        {
            if (SetProperty(ref _isTweaksSection, value))
            {
                OnPropertyChanged(nameof(IsPackagesSection));
                OnPropertyChanged(nameof(TweaksTabLabel));
                OnPropertyChanged(nameof(PackagesTabLabel));
            }
        }
    }

    public bool IsPackagesSection => !IsTweaksSection;
    public bool HasNoPackages => AppxPackages.Count == 0;
    public string TweaksTabLabel => IsTweaksSection ? "Tweaks  ✓" : "Tweaks";
    public string PackagesTabLabel => IsPackagesSection ? "AppX packages  ✓" : "AppX packages";

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RemoveSelectedCommand.RaiseCanExecuteChanged();
                RemoveSelectedAndProvisionedCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsLoadingPackages
    {
        get => _isLoadingPackages;
        private set => SetProperty(ref _isLoadingPackages, value);
    }

    public string PackageStatus
    {
        get => _packageStatus;
        private set => SetProperty(ref _packageStatus, value);
    }

    public override async Task OnNavigatedToAsync()
    {
        await Tweaks.OnNavigatedToAsync();
        await Status.RefreshAsync();
    }

    public override async Task OnNavigatedFromAsync()
    {
        await Tweaks.OnNavigatedFromAsync();
    }

    private async Task ShowPackagesAsync()
    {
        IsTweaksSection = false;
        if (!_isPackagesLoaded) await LoadPackagesAsync(force: false);
    }

    public async Task LoadPackagesAsync(bool force)
    {
        if (IsLoadingPackages) return;
        if (_isPackagesLoaded && !force) return;
        IsLoadingPackages = true;
        PackageStatus = "Scanning installed AppX packages…";
        try
        {
            var installed = await _runtime.Appx.ListInstalledAsync();
            var selected = AppxPackages.Where(p => p.IsSelected && p.IsRemovable).Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var unique = installed
                .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.OrderByDescending(p => p.Version, StringComparer.OrdinalIgnoreCase).First())
                .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .Select(p => new AppxPackageItem(p) { IsSelected = selected.Contains(p.Name) })
                .ToList();

            AppxPackages.Clear();
            foreach (var package in unique) AppxPackages.Add(package);
            OnPropertyChanged(nameof(HasNoPackages));
            _isPackagesLoaded = true;
            var removable = unique.Count(p => p.IsRemovable);
            var protectedCount = unique.Count - removable;
            PackageStatus = unique.Count == 0
                ? "No AppX packages were returned. Run Aurora Tweaks on Windows as administrator."
                : $"{unique.Count} packages · {removable} removable · {protectedCount} protected";
        }
        catch (Exception ex)
        {
            PackageStatus = "Package scan failed: " + ex.Message;
        }
        finally
        {
            IsLoadingPackages = false;
        }
    }

    private async Task RemoveSelectedAsync(bool includeProvisioned)
    {
        var selected = AppxPackages.Where(p => p.IsSelected && p.IsRemovable).Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (selected.Count == 0)
        {
            _toast.Show("Select at least one removable package first.");
            return;
        }

        var message = $"Remove {selected.Count} selected package(s) for all users?\n\n" +
                      "Microsoft Store, WinGet, runtime libraries and shell components are protected and were not selectable.\n" +
                      "This removal is tracked as a revert record. Revert All, or the revert file in the Reverts folder, restores packages for the current user while their files remain. Some apps can be installed again from Microsoft Store.";
        if (includeProvisioned)
            message += "\n\nProvisioned copies will also be removed so new user accounts do not get these apps. Provisioned copies cannot always be restored offline.";
        if (!DialogService.Confirm(includeProvisioned ? "Remove selected packages and provisioned copies?" : "Remove selected packages?", message, "Remove")) return;

        IsBusy = true;
        PackageStatus = $"Removing {selected.Count} package(s)…";
        try
        {
            var name = $"Remove {selected.Count} selected AppX package(s)";
            var tweak = new AppxChecklistRemovalTweak(
                AppxChecklistRemovalTweak.KeyPrefix + Guid.NewGuid().ToString("N"),
                name,
                selected,
                includeProvisioned);

            // Route through the engine so the removal gets a revert record, a change-log entry,
            // rollback on failure, and coverage by Revert All.
            var result = await _engine.ApplyAsync(tweak);
            if (!result.Success)
            {
                PackageStatus = result.Message;
                _toast.Show(result.Message);
                return;
            }

            _toast.Show($"{name}. Tracked for Revert All. " + (includeProvisioned ? "Provisioned copies were included." : ""));
            await LoadPackagesAsync(force: true);
            await Status.RefreshAsync();
        }
        catch (Exception ex)
        {
            PackageStatus = "Removal failed: " + ex.Message;
            _toast.Show("Package removal failed: " + ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
