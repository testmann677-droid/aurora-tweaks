using System.Windows;
using System.Windows.Media;

namespace AuroraTweaks.Controls;

/// <summary>Lightweight scrolling line graph. Negative values create a gap (used for ping timeouts).</summary>
public sealed class Sparkline : FrameworkElement
{
    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
        nameof(Values), typeof(IEnumerable<double>), typeof(Sparkline),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(Sparkline),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(Sparkline),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum), typeof(double), typeof(Sparkline),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty CapacityProperty = DependencyProperty.Register(
        nameof(Capacity), typeof(int), typeof(Sparkline),
        new FrameworkPropertyMetadata(60, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowBaselineProperty = DependencyProperty.Register(
        nameof(ShowBaseline), typeof(bool), typeof(Sparkline),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public IEnumerable<double>? Values
    {
        get => (IEnumerable<double>?)GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public Brush Stroke
    {
        get => (Brush)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public Brush? Fill
    {
        get => (Brush?)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>Fixed y-axis maximum. Zero means auto-scale to the largest value.</summary>
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public int Capacity
    {
        get => (int)GetValue(CapacityProperty);
        set => SetValue(CapacityProperty, value);
    }

    public bool ShowBaseline
    {
        get => (bool)GetValue(ShowBaselineProperty);
        set => SetValue(ShowBaselineProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 160 : availableSize.Width;
        var height = double.IsInfinity(availableSize.Height) ? 48 : availableSize.Height;
        return new Size(Math.Max(0, width), Math.Max(0, height));
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 2 || height <= 2) return;

        var baselinePen = new Pen(new SolidColorBrush(Color.FromRgb(0x2A, 0x2A, 0x2A)), 1);
        baselinePen.Freeze();
        if (ShowBaseline)
        {
            dc.DrawLine(baselinePen, new Point(0, height - 0.5), new Point(width, height - 0.5));
            dc.DrawLine(baselinePen, new Point(0, height / 2), new Point(width, height / 2));
        }

        var values = Values?.ToList();
        if (values is null || values.Count < 2) return;
        var capacity = Math.Max(2, Capacity);
        var max = Maximum;
        if (max <= 0)
        {
            var known = values.Where(v => v >= 0).ToList();
            max = known.Count > 0 ? Math.Max(1, known.Max()) : 1;
            max *= 1.15;
        }

        var stroke = Stroke ?? Brushes.White;
        var pen = new Pen(stroke, 1.6) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        pen.Freeze();

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            var start = Math.Max(0, capacity - values.Count);
            var stepX = width / (capacity - 1);
            var drawing = false;
            for (var i = 0; i < values.Count; i++)
            {
                var value = values[i];
                if (value < 0)
                {
                    drawing = false;
                    continue;
                }
                var x = (start + i) * stepX;
                var clamped = Math.Clamp(value, 0, max);
                var y = height - 1 - (clamped / max) * (height - 3);
                var point = new Point(x, y);
                if (!drawing)
                {
                    ctx.BeginFigure(point, isFilled: false, isClosed: false);
                    drawing = true;
                }
                else
                {
                    ctx.LineTo(point, isStroked: true, isSmoothJoin: false);
                }
            }
        }
        geometry.Freeze();
        dc.DrawGeometry(null, pen, geometry);
    }
}
