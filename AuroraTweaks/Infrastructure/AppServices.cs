using System.IO;
using System.Security.Principal;
using System.Text.Json;
using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;

namespace AuroraTweaks.Infrastructure;

/// <summary>Single place for transient messages. MainWindow listens and shows a WPF-UI Snackbar.</summary>
public sealed class ToastService
{
    public event Action<string>? ToastRequested;

    public void Show(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        ToastRequested?.Invoke(message.Trim());
    }
}

/// <summary>Shared status-bar and quick-action service. Pages call RefreshAsync after any mutation.</summary>
public sealed class AppStatusService
{
    private readonly TweakEngine _engine;
    private readonly TweakRuntime _runtime;
    private readonly ISystemMonitor _monitor;
    private readonly ToastService _toast;

    public AppStatusService(TweakEngine engine, TweakRuntime runtime, ISystemMonitor monitor, ToastService toast)
    {
        _engine = engine;
        _runtime = runtime;
        _monitor = monitor;
        _toast = toast;
        IsAdmin = CheckAdmin();
    }

    public bool IsAdmin { get; }
    public int AppliedCount { get; private set; }
    public string PowerPlanName { get; private set; } = "Unknown";
    public bool RebootPending { get; private set; }

    public string RestorePointText => _runtime.RestorePoints.SessionOutcome?.Success == true ? "yes" : "no";
    public string AdminText => IsAdmin ? "yes" : "no";
    public string AppliedCountText => AppliedCount.ToString();

    public event Action? Changed;

    public async Task RefreshAsync(CancellationToken ct = default)
    {
        try { AppliedCount = await _engine.GetAppliedCountAsync(ct).ConfigureAwait(true); }
        catch { /* keep the previous count if a record is locked */ }

        try { PowerPlanName = await _monitor.GetActivePowerPlanNameAsync(ct).ConfigureAwait(true); }
        catch { /* keep previous plan name */ }

        try { RebootPending = await _monitor.IsRebootPendingAsync(ct).ConfigureAwait(true); }
        catch { /* keep previous flag */ }

        Changed?.Invoke();
    }

    public async Task<RestorePointResult> CreateRestorePointNowAsync(CancellationToken ct = default)
    {
        RestorePointResult result;
        try
        {
            result = await _engine.CreateRestorePointNowAsync(ct).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            result = new RestorePointResult(false, true, "Restore point failed: " + ex.Message);
        }

        _toast.Show(result.Message);
        Changed?.Invoke();
        return result;
    }

    public async Task<RevertAllResult?> RevertAllAsync()
    {
        try
        {
            var result = await _engine.RevertAllAsync().ConfigureAwait(true);
            _toast.Show(result.Attempted == 0
                ? "No applied tweaks to revert."
                : $"Revert all finished: {result.Reverted} reverted, {result.Failed} failed.");
            await RefreshAsync().ConfigureAwait(true);
            return result;
        }
        catch (Exception ex)
        {
            _toast.Show("Revert all failed: " + ex.Message);
            return null;
        }
    }

    public void NotifyChanged() => Changed?.Invoke();

    public static bool CheckAdmin()
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }
}

public sealed class AppSettings
{
    public string Language { get; set; } = "English (United States)";
    public string Theme { get; set; } = "Dark";
    public bool FirstRunCompleted { get; set; }
    public DateTimeOffset? LastRunUtc { get; set; }
}

/// <summary>Loads and saves %localappdata%\AuroraTweaks\settings.json.</summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    private readonly string _file;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public SettingsService(TweakRuntime runtime)
    {
        _file = runtime.Paths.SettingsFile;
        Settings = Load();
    }

    public AppSettings Settings { get; private set; }
    public string SettingsPath => _file;

    public async Task SaveAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(true);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file) ?? ".");
            await File.WriteAllTextAsync(_file, JsonSerializer.Serialize(Settings, JsonOptions)).ConfigureAwait(true);
        }
        catch
        {
            // A settings write failure must not crash the app.
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ResetAsync()
    {
        Settings = new AppSettings();
        await SaveAsync().ConfigureAwait(true);
    }

    private AppSettings Load()
    {
        try
        {
            if (!File.Exists(_file)) return new AppSettings();
            var json = File.ReadAllText(_file);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }
}

public sealed class OnboardingState
{
    public DateTimeOffset? RestorePointCreatedUtc { get; set; }
    public DateTimeOffset? FirstTweakAppliedUtc { get; set; }
    public DateTimeOffset? PowerPlanInstalledUtc { get; set; }
    public bool Dismissed { get; set; }
    public DateTimeOffset? LastUpdatedUtc { get; set; }
}

/// <summary>Persists onboarding progress under %localappdata%\AuroraTweaks\onboarding.json.</summary>
public sealed class OnboardingService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    private readonly string _file;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public OnboardingService(TweakRuntime runtime)
    {
        _file = runtime.Paths.OnboardingFile;
        State = Load();
    }

    public OnboardingState State { get; private set; }
    public string FilePath => _file;

    public async Task SaveAsync()
    {
        State.LastUpdatedUtc = DateTimeOffset.UtcNow;
        await _gate.WaitAsync().ConfigureAwait(true);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file) ?? ".");
            await File.WriteAllTextAsync(_file, JsonSerializer.Serialize(State, JsonOptions)).ConfigureAwait(true);
        }
        catch
        {
            // Progress persistence is best effort.
        }
        finally
        {
            _gate.Release();
        }
    }

    private OnboardingState Load()
    {
        try
        {
            if (!File.Exists(_file)) return new OnboardingState();
            var json = File.ReadAllText(_file);
            return JsonSerializer.Deserialize<OnboardingState>(json, JsonOptions) ?? new OnboardingState();
        }
        catch
        {
            return new OnboardingState();
        }
    }
}
