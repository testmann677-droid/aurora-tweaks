using System.IO;
using System.Collections.ObjectModel;
using System.Diagnostics;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Infrastructure;

namespace AuroraTweaks.ViewModels;

public sealed class SettingsViewModel : PageViewModelBase
{
    private readonly SettingsService _settings;
    private readonly TweakRuntime _runtime;
    private readonly ToastService _toast;
    private string _selectedLanguage;

    public SettingsViewModel(
        SettingsService settings,
        TweakRuntime runtime,
        TweakEngine engine,
        AppStatusService status,
        ToastService toast)
        : base(status)
    {
        _settings = settings;
        _runtime = runtime;
        _toast = toast;
        _selectedLanguage = settings.Settings.Language;
        TweakCount = engine.Tweaks.Count;

        LanguageOptions = new ObservableCollection<string> { "English (United States)" };
        ThemeOptions = new ObservableCollection<string> { "Dark" };

        OpenBackupFolderCommand = new RelayCommand(_ => OpenFolder(BackupFolder));
        OpenSettingsFolderCommand = new RelayCommand(_ => OpenFolder(SettingsFolder));
        ResetDefaultsCommand = new AsyncRelayCommand(_ => ResetAsync());
    }

    public override string Title => "Settings";
    public override string Subtitle => "Appearance, language, backup location and defaults.";

    public ObservableCollection<string> LanguageOptions { get; }
    public ObservableCollection<string> ThemeOptions { get; }
    public RelayCommand OpenBackupFolderCommand { get; }
    public RelayCommand OpenSettingsFolderCommand { get; }
    public AsyncRelayCommand ResetDefaultsCommand { get; }

    public int TweakCount { get; }
    public string Version => "1.0.0";
    public string Tagline => "Tune. Debloat. Dominate.";
    public string BackupFolder => _runtime.Paths.Backups;
    public string SettingsFolder => _runtime.Paths.Root;
    public string RevertFolder => _runtime.Paths.Reverts;
    public string SettingsFile => _settings.SettingsPath;
    public string AdminText => Status.IsAdmin ? "Administrator (elevated)" : "Standard user (not elevated)";
    public string LanguageNote => "The interface currently ships in English. Your choice is saved in settings.json and is kept across updates.";
    public string ThemeNote => "Aurora Tweaks uses a strict black, dark-gray and white palette. Light theme is intentionally not offered.";

    public string SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            if (SetProperty(ref _selectedLanguage, value))
            {
                _settings.Settings.Language = value;
                _ = _settings.SaveAsync();
            }
        }
    }

    public string SelectedTheme => "Dark";
    public string FirstRunText => _settings.Settings.FirstRunCompleted ? "Completed" : "Not completed";

    public override async Task OnNavigatedToAsync()
    {
        await Status.RefreshAsync();
        OnPropertyChanged(nameof(AdminText));
        OnPropertyChanged(nameof(FirstRunText));
    }

    private async Task ResetAsync()
    {
        if (!DialogService.Confirm(
                "Reset settings to defaults?",
                "Language, theme and first-run state return to defaults. Applied tweaks, revert records and registry backups are not changed.",
                "Reset settings"))
            return;

        await _settings.ResetAsync();
        _selectedLanguage = _settings.Settings.Language;
        OnPropertyChanged(nameof(SelectedLanguage));
        OnPropertyChanged(nameof(FirstRunText));
        _toast.Show("Settings reset to defaults.");
    }

    private void OpenFolder(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            if (OperatingSystem.IsWindows())
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
            else
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _toast.Show("Could not open folder: " + ex.Message);
        }
    }
}
