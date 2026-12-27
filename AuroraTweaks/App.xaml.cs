using System.Windows;
using System.Windows.Threading;
using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;
using AuroraTweaks.Core.Services;
using AuroraTweaks.Infrastructure;
using AuroraTweaks.Services;
using AuroraTweaks.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace AuroraTweaks;

public partial class App : Application
{
    private ServiceProvider? _provider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        try
        {
            _provider = BuildServices();
            var window = _provider.GetRequiredService<MainWindow>();
            MainWindow = window;
            window.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Aurora Tweaks could not start.\n\n" + ex.Message,
                "Aurora Tweaks",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _provider?.Dispose();
        base.OnExit(e);
    }

    private static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        var paths = AppPaths.Default;

        var shell = new ShellService();
        var registry = new RegistryService();
        var power = new PowerPlanService(shell);
        var network = new NetworkService(shell);
        var runtime = new TweakRuntime(
            paths,
            registry,
            shell,
            new ServiceProcessService(shell),
            new ScheduledTaskService(shell),
            power,
            new AppxService(shell),
            network);

        TweakRuntime.Current = runtime;

        services.AddSingleton(runtime);
        services.AddSingleton(registry);
        services.AddSingleton(shell);
        services.AddSingleton(power);
        services.AddSingleton(network);
        services.AddSingleton(runtime.Backups);
        services.AddSingleton(runtime.Appx);
        services.AddSingleton(runtime.Reverts);

        services.AddSingleton<IPingWallService, PingWallService>();
        services.AddSingleton<ISystemMonitor, AuroraTweaks.Services.SystemMonitorService>();
        services.AddSingleton<TweakEngine>(_ => new TweakEngine(runtime));

        services.AddSingleton<ToastService>();
        services.AddSingleton<AppStatusService>();
        services.AddSingleton<SettingsService>();
        services.AddSingleton<OnboardingService>();

        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<OptimizeViewModel>();
        services.AddSingleton<GamingViewModel>();
        services.AddSingleton<NetworkTweaksViewModel>();
        services.AddSingleton<PowerViewModel>();
        services.AddSingleton<NetworkViewModel>();
        services.AddSingleton<DebloatTweaksViewModel>();
        services.AddSingleton<DebloatViewModel>();
        services.AddSingleton<ToolsViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        return services.BuildServiceProvider();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            "An unexpected error occurred in Aurora Tweaks.\n\n" + e.Exception.Message +
            "\n\nThe app will try to keep running. Applied tweaks can be reverted from Tools.",
            "Aurora Tweaks",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        e.Handled = true;
    }
}
