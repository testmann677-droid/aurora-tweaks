using System.Windows;
using System.Windows.Controls;

namespace AuroraTweaks.Views;

public partial class TweakCatalogView : UserControl
{
    public static readonly DependencyProperty ShowHeaderProperty = DependencyProperty.Register(
        nameof(ShowHeader), typeof(bool), typeof(TweakCatalogView), new PropertyMetadata(true));

    public TweakCatalogView()
    {
        InitializeComponent();
    }

    /// <summary>Hosts that draw their own header (Network, Debloat) set this to false.</summary>
    public bool ShowHeader
    {
        get => (bool)GetValue(ShowHeaderProperty);
        set => SetValue(ShowHeaderProperty, value);
    }
}
