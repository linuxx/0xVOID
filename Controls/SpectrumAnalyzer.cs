using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace _0xVOID.Controls;

public sealed partial class SpectrumAnalyzer : FrameworkElement
{
    private const int Count = 32;
    private const double HoldMs = 420;
    private const double FallPerMs = 0.036;
    private readonly double[] _levels = new double[Count];
    private readonly double[] _targets = new double[Count];
    private readonly double[] _peaks = new double[Count];
    private readonly double[] _holdUntil = new double[Count];
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    internal Func<AudioFrame?>? ReadFrame { get; set; }
    private double _last, _settleUntil;
    private bool _playing;

    public SpectrumAnalyzer()
    {
        _timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(31) };
        _timer.Tick += Tick;
        Unloaded += (_, _) => StopAnimation();
    }

    public void SetPlaying(bool playing)
    {
        _playing = playing;
        if (Mode == "None") return;
        var now = _clock.Elapsed.TotalMilliseconds;
        _last = now;
        ResetHistory();
        if (!playing)
        {
            Array.Clear(_targets);
            _settleUntil = now + 3300;
        }
        if (SystemParameters.ClientAreaAnimation)
            _timer.Start();
        else
        {
            if (!playing)
            {
                Array.Clear(_levels);
                Array.Clear(_peaks);
            }
            InvalidateVisual();
        }
    }

    public void StopAnimation()
    {
        _playing = false;
        _timer.Stop();
    }

    private void Tick(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed.TotalMilliseconds;
        var dt = Math.Clamp(now - _last, 0, 70);
        _last = now;

        if (_playing) CaptureFrame();

        for (var i = 0; i < Count; i++)
        {
            var rate = _targets[i] > _levels[i] ? .042 : .016;
            _levels[i] += (_targets[i] - _levels[i]) * (1 - Math.Exp(-dt * rate));
            if (_levels[i] >= _peaks[i])
            {
                _peaks[i] = _levels[i];
                _holdUntil[i] = now + HoldMs;
            }
            else if (now > _holdUntil[i])
            {
                _peaks[i] = Math.Max(_levels[i], _peaks[i] - FallPerMs * dt);
            }
        }

        if (Mode == "Neo") AdvanceRain(dt);

        if (!_playing && now >= _settleUntil)
        {
            Array.Clear(_levels);
            Array.Clear(_peaks);
            _timer.Stop();
        }
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var LevelBrush = (Brush)FindResource("Ink6EEB82");
        var PeakBrush = (Brush)FindResource("InkCFFFD8");
        var GridPen = new Pen((Brush)FindResource("Ink1B3421"), 1);
        var w = ActualWidth;
        var h = ActualHeight;
        if (w <= 0 || h <= 0) return;
        drawingContext.PushClip(new RectangleGeometry(new Rect(0, 0, w, h)));
        if (Mode == "Neo")
        {
            DrawRain(drawingContext, w, h);
            drawingContext.Pop();
            return;
        }
        if (Mode is "Waterfall" or "Terrain")
        {
            DrawWaterfall(drawingContext, w, h);
            drawingContext.Pop();
            return;
        }
        for (var line = 1; line <= 4; line++)
        {
            var y = h * line / 4;
            drawingContext.DrawLine(GridPen, new Point(0, y), new Point(w, y));
        }
        if (Mode == "Oscilloscope")
        {
            DrawScope(drawingContext, w, h, LevelBrush, GridPen);
            drawingContext.Pop();
            return;
        }
        const double gap = 2;
        var bw = Math.Max(1, (w - gap * (Count - 1)) / Count);
        for (var i = 0; i < Count; i++)
        {
            var x = i * (bw + gap);
            drawingContext.DrawRectangle(GridPen.Brush, null, new Rect(x, h - 3, bw, 2));
            var raised = h * Math.Clamp(_levels[i], 0, 100) / 100;
            for (double y = h - 3; y >= h - raised; y -= 4)
                drawingContext.DrawRectangle(LevelBrush, null, new Rect(x, y, bw, 2.8));
            if (_peaks[i] > .6)
            {
                var peakY = Math.Clamp(h - h * _peaks[i] / 100 - 1.5, 0, Math.Max(0, h - 2));
                drawingContext.DrawRectangle(PeakBrush, null, new Rect(x, peakY, bw, 2));
            }
        }
        drawingContext.Pop();
    }

}




