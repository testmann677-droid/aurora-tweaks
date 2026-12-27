using System.Windows;
using AuroraTweaks.Infrastructure;
using AuroraTweaks.ViewModels;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace AuroraTweaks;

public partial class MainWindow : FluentWindow
{
    private readonly MainViewModel _viewModel;
    private readonly ToastService _toast;
    private readonly SnackbarService _snackbarService = new();

    public MainWindow(MainViewModel viewModel, ToastService toast)
    {
        _viewModel = viewModel;
        _toast = toast;
        DataContext = viewModel;
        InitializeComponent();

        _toast.ToastRequested += OnToastRequested;
        _snackbarService.SetSnackbarPresenter(SnackbarPresenter);

        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await _viewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            _toast.Show("Startup failed: " + ex.Message);
        }
    }

    private async void OnClosed(object? sender, EventArgs e)
    {
        _toast.ToastRequested -= OnToastRequested;
        try { await _viewModel.ShutdownAsync(); }
        catch { /* window is closing */ }
    }

    private void OnToastRequested(string message)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => ShowSnackbar(message));
            return;
        }
        ShowSnackbar(message);
    }

    private void ShowSnackbar(string message)
    {
        try
        {
            _snackbarService.Show(
                "Aurora Tweaks",
                message,
                ControlAppearance.Secondary,
                new SymbolIcon(SymbolRegular.CheckmarkCircle24),
                TimeSpan.FromSeconds(6));
        }
        catch
        {
            // A snackbar failure must not break the action that produced the message.
        }
    }
}
