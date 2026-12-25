using System.Windows;
using System.Windows.Media;

namespace _0xVOID.Controls;

/// <summary>
/// Renders an ascending 15-segment LED volume control. Its interactive native
/// Slider is overlaid in MainWindow, so it supports click, drag, and keyboard.
/// </summary>
public sealed class LedVolumeMeter : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(LedVolumeMeter),
        new FrameworkPropertyMetadata(68.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var On = (Brush)FindResource("Ink73F78E");
        var High = (Brush)FindResource("InkBCFF80");
        var Off = (Brush)FindResource("Ink23432A");
        var w = ActualWidth;
        var h = ActualHeight;
        if (w <= 0 || h <= 0) return;
        const int count = 15;
        const double gap = 2;
        var bw = Math.Max(1, (w - gap * (count - 1)) / count);
        var active = Math.Clamp((int)Math.Round(Value * count / 100.0), 0, count);

        for (var i = 0; i < count; i++)
        {
            var bh = Math.Max(2, h * (0.30 + .70 * i / (count - 1)));
            var brush = i < active ? (i >= count - 2 ? High : On) : Off;
            drawingContext.DrawRectangle(brush, null, new Rect(i * (bw + gap), h - bh, bw, bh));
        }
    }

}
