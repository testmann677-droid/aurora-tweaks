using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AuroraTweaks.Infrastructure;

/// <summary>Monochrome modal confirmation dialog. No MessageBox styling leaks into the app.</summary>
public static class DialogService
{
    public static bool Confirm(string title, string message, string confirmText = "Confirm", string cancelText = "Cancel")
    {
        var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? Application.Current.MainWindow;
        var dialog = new Window
        {
            Title = "Aurora Tweaks",
            Owner = owner,
            WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            SizeToContent = SizeToContent.Height,
            Width = 500,
            Background = Brush("BgPanel", "#141414"),
            BorderBrush = Brush("StrokeBrush", "#2A2A2A"),
            BorderThickness = new Thickness(1),
            AllowsTransparency = false
        };

        var root = new Grid { Margin = new Thickness(24) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var heading = new TextBlock
        {
            Text = title,
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brush("TextPrimary", "#FFFFFF"),
            TextWrapping = TextWrapping.Wrap
        };
        Grid.SetRow(heading, 0);
        root.Children.Add(heading);

        var body = new TextBlock
        {
            Text = message,
            FontSize = 13,
            LineHeight = 20,
            Foreground = Brush("TextSecondary", "#A0A0A0"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 12, 0, 22)
        };
        Grid.SetRow(body, 1);
        root.Children.Add(body);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        Grid.SetRow(buttons, 3);

        var cancel = new Button
        {
            Content = cancelText,
            IsCancel = true,
            MinWidth = 96,
            Margin = new Thickness(0, 0, 10, 0),
            Style = Style("GhostButtonStyle")
        };
        cancel.Click += (_, _) => { dialog.DialogResult = false; };

        var confirm = new Button
        {
            Content = confirmText,
            IsDefault = true,
            MinWidth = 110,
            Style = Style("PrimaryButtonStyle")
        };
        confirm.Click += (_, _) => { dialog.DialogResult = true; };

        buttons.Children.Add(cancel);
        buttons.Children.Add(confirm);
        root.Children.Add(buttons);

        dialog.Content = root;
        dialog.Loaded += (_, _) => confirm.Focus();
        return dialog.ShowDialog() == true;
    }

    private static Brush Brush(string key, string fallback)
    {
        if (Application.Current?.TryFindResource(key) is Brush brush) return brush;
        return (Brush)new BrushConverter().ConvertFromString(fallback)!;
    }

    private static Style? Style(string key) => Application.Current?.TryFindResource(key) as Style;
}
