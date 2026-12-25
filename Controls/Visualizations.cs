using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace _0xVOID.Controls;

public sealed partial class SpectrumAnalyzer
{
    private string mode = "Spectrum";
    internal string Mode
    {
        get => mode;
        set
        {
            if (mode == value) return;
            bool wasHidden = mode == "None";
            ClearScope();
            mode = value;
            if (mode == "None")
            {
                _timer.Stop();
                ResetHistory();
                Array.Clear(_levels);
                Array.Clear(_targets);
                Array.Clear(_peaks);
                Visibility = Visibility.Collapsed;
            }
            else
            {
                Visibility = Visibility.Visible;
                if (wasHidden && _playing) SetPlaying(true);
            }
            InvalidateVisual();
        }
    }
    private const int Columns = 256, Rows = 96;
    private readonly byte[] history = new byte[Columns * Rows];
    private readonly int[] pixels = new int[Columns * Rows];
    private readonly int[] ramp = new int[256];
    private readonly WriteableBitmap bitmap = new(Columns, Rows, 96, 96, PixelFormats.Bgra32, null);
    private AudioFrame? frame;
    private bool dirty = true;
    private Color lastAccent;

    private void ResetHistory()
    {
        ClearScope();
        frame = null;
        Array.Clear(history);
        dirty = true;
        InvalidateVisual();
    }

    private void CaptureFrame()
    {
        var next = ReadFrame?.Invoke();
        if (next == null || ReferenceEquals(next, frame)) return;
        frame = next;
        next.Bands.CopyTo(_targets, 0);
        Buffer.BlockCopy(history, 0, history, Columns, history.Length - Columns);
        next.Frequencies.CopyTo(history, 0);
        dirty = true;
    }

    private readonly Queue<(StreamGeometry Trace, double Time)> echoes = new();
    private readonly DrawingVisual glow = new()
    {
        Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 3.5 }
    };
    private AudioFrame? scopeFrame;
    private StreamGeometry? currentTrace;
    private Size scopeSize;

    private void ClearScope()
    {
        echoes.Clear();
        currentTrace = null;
        scopeFrame = null;
        using var clear = glow.RenderOpen();
    }

    private void DrawScope(DrawingContext dc, double w, double h, Brush ink, Pen grid)
    {
        for (int i = 1; i < 10; i++)
            dc.DrawLine(grid, new Point(i * w / 10, 0), new Point(i * w / 10, h));
        var size = new Size(w, h);
        if (scopeSize != size) { ClearScope(); scopeSize = size; }
        double now = _clock.Elapsed.TotalMilliseconds;
        if (currentTrace == null || scopeFrame != frame)
        {
            if (scopeFrame != null && currentTrace != null) echoes.Enqueue((currentTrace, now));
            currentTrace = BuildTrace(w, h);
            scopeFrame = frame;
        }
        while (echoes.Count > 5 || (echoes.Count > 0 && now - echoes.Peek().Time >= 300))
            echoes.Dequeue();

        // Blur only the history layer. The live trace and grid stay in focus.
        if (echoes.Count > 0)
        {
            var pen = new Pen(ink, 2.2) { LineJoin = PenLineJoin.Round };
            using (var layer = glow.RenderOpen())
            {
                foreach (var echo in echoes)
                {
                    layer.PushOpacity(.48 * Math.Exp(-(now - echo.Time) / 105));
                    layer.DrawGeometry(null, pen, echo.Trace);
                    layer.Pop();
                }
            }
            var area = new Rect(0, 0, w, h);
            var trail = new VisualBrush(glow) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = area };
            dc.DrawRectangle(trail, null, area);
        }
        dc.PushOpacity(.16);
        dc.DrawGeometry(null, new Pen(ink, 4), currentTrace);
        dc.Pop();
        dc.DrawGeometry(null, new Pen(ink, 1.3), currentTrace);
    }

    private StreamGeometry BuildTrace(double w, double h)
    {
        var trace = new StreamGeometry();
        using (var path = trace.Open())
        {
            if (frame == null)
            {
                path.BeginFigure(new Point(0, h / 2), false, false);
                path.LineTo(new Point(w, h / 2), true, false);
            }
            else
            {
                var data = frame.Samples;
                // Trigger on a rising zero crossing to stabilize periodic signals.
                int start = 1;
                while (start < 512 && !(data[start - 1] <= 0 && data[start] > 0)) start++;
                const int length = 768;
                float peak = .3f;
                for (int i = 0; i < length; i++) peak = Math.Max(peak, Math.Abs(data[start + i]));
                for (int i = 0; i < length; i++)
                {
                    var p = new Point(w * i / (length - 1), h * (.5 - .45 * data[start + i] / peak));
                    if (i == 0) path.BeginFigure(p, false, false);
                    else path.LineTo(p, true, false);
                }
            }
        }
        trace.Freeze();
        return trace;
    }

    private void DrawWaterfall(DrawingContext dc, double w, double h)
    {
        Color ColorOf(string key) => ((SolidColorBrush)FindResource(key)).Color;
        var accent = ColorOf("Ink6EEB82");
        var dark = ColorOf("Ink061009");
        var peak = ColorOf("InkCFFFD8");
        if (Mode == "Terrain")
        {
            DrawTerrain(dc, w, h, accent, dark, peak);
            return;
        }
        if (lastAccent != accent)
        {
            lastAccent = accent;
            var mid = Color.FromRgb((byte)(accent.R * .28), (byte)(accent.G * .32), (byte)(accent.B * .59));
            for (int i = 0; i < ramp.Length; i++)
            {
                Color a = i < 90 ? dark : i < 185 ? mid : accent;
                Color b = i < 90 ? mid : i < 185 ? accent : peak;
                double t = i < 90 ? i / 90.0 : i < 185 ? (i - 90) / 95.0 : (i - 185) / 70.0;
                int Blend(byte lo, byte hi) => (int)(lo + (hi - lo) * t);
                ramp[i] = (255 << 24) | (Blend(a.R, b.R) << 16) | (Blend(a.G, b.G) << 8) | Blend(a.B, b.B);
            }
            dirty = true;
        }
        if (dirty)
        {
            // Emphasize new transients and quieter high frequencies, then fade older rows.
            for (int i = 0; i < history.Length; i++)
            {
                int x = i % Columns, y = i / Columns;
                double v = history[i];
                if (v > 0) v += x * .16 + Math.Max(0, v - history[Math.Min(Rows - 1, y + 1) * Columns + x]) * .45;
                v = Math.Max(0, v - 49) * 1.52 * (1 - .44 * y / Rows);
                pixels[i] = ramp[(int)Math.Clamp(v, 0, 255)];
            }
            bitmap.WritePixels(new Int32Rect(0, 0, Columns, Rows), pixels, Columns * 4, 0);
            dirty = false;
        }
        dc.DrawImage(bitmap, new Rect(0, 0, w, h));
    }

    private void DrawTerrain(DrawingContext dc, double w, double h, Color accent, Color dark, Color peak)
    {
        // Render back to front so each newer ridge hides older ones behind it.
        for (int line = 17; line >= 0; line--)
        {
            int row = line * 5;
            double z = line / 17.0;
            var path = new StreamGeometry();
            using (var p = path.Open())
            {
                p.BeginFigure(new Point(0, h + 2), true, true);
                double prev = 0;
                for (int x = 0; x < Columns; x++)
                {
                    double e = 0;
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        int k = row * Columns + Math.Clamp(x + dx, 0, Columns - 1);
                        e += (4 - Math.Abs(dx)) * (history[k] + history[k + Columns]) / 32.0;
                    }
                    e = Math.Clamp((e + 26.0 * x / Columns - 65) / 155, 0, 1);
                    prev = prev * .48 + e * .52;
                    double y = h - 2 - z * 72 - 27 * prev * prev;
                    p.LineTo(new Point(x * w / (Columns - 1), y), true, true);
                }
                p.LineTo(new Point(w, h + 2), false, false);
            }
            path.Freeze();
            var fill = new LinearGradientBrush(Color.FromRgb((byte)(accent.R * .17), (byte)(accent.G * .17), (byte)(accent.B * .17)), dark, 90);
            var edge = new SolidColorBrush(line == 0 ? peak : accent) { Opacity = .98 - .78 * z };
            dc.DrawGeometry(fill, new Pen(edge, line == 0 ? 1.5 : .9), path);
        }
    }
}
