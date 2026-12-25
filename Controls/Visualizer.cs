using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using System.Globalization;
using System.Runtime.InteropServices;

namespace _0xVOID;

internal sealed class LevelMeter : Control
{
    internal double Value;
    internal IBrush Ink = Brushes.White, Off = Brushes.Gray;
    public override void Render(DrawingContext dc)
    {
        double step = Bounds.Width / 15;
        for (int i = 0; i < 15; i++)
        {
            double h = Bounds.Height * (.3 + .7 * i / 14);
            dc.FillRectangle(i < Math.Round(Value * .15) ? Ink : Off, new Rect(i * step, Bounds.Height - h, Math.Max(0, step - 2), h));
        }
    }
}

internal sealed partial class Visualizer : Control
{
    internal string Mode = "Spectrum";
    private const int Columns = 256, Rows = 96;
    private readonly byte[] history = new byte[Columns * Rows];
    private readonly int[] ramp = new int[256], pixels = new int[Columns * Rows];
    private readonly double[] levels = new double[32], peaks = new double[32];
    private readonly int[] holds = new int[32];
    private readonly Queue<StreamGeometry> traces = new();
    private AudioFrame? frame;
    private readonly WriteableBitmap bitmap = new(new PixelSize(Columns, Rows), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
    private bool dirty = true;
    private Color accent, dark, peak, lastAccent;
    private IBrush ink = Brushes.White, bright = Brushes.White;
    private Pen grid = new(Brushes.Gray);
    internal Visualizer() { Height = 96; ClipToBounds = true; }

    internal void SetColor(Color c)
    {
        accent = c;
        dark = Color.FromRgb((byte)(c.R * .04), (byte)(c.G * .04), (byte)(c.B * .04));
        peak = Color.FromRgb((byte)(180 + c.R * .29), (byte)(180 + c.G * .29), (byte)(180 + c.B * .29));
        ink = new SolidColorBrush(c); bright = new SolidColorBrush(peak); grid = new Pen(new SolidColorBrush(c, .15));
        dirty = true; InvalidateVisual();
    }
    internal void Reset()
    {
        Array.Clear(levels); Array.Clear(peaks); Array.Clear(holds); Array.Clear(history); Array.Clear(lights);
        traces.Clear(); frame = null; dirty = true; InvalidateVisual();
    }
    internal void Tick(AudioFrame? current)
    {
        if (current == null) return;
        if (current != frame)
        {
            frame = current;
            if (Mode == "Oscilloscope")
            {
                traces.Enqueue(Trace(current.Samples));
                if (traces.Count > 13) traces.Dequeue();
            }
            if (Mode is "Waterfall" or "Terrain")
            {
                Buffer.BlockCopy(history, 0, history, Columns, history.Length - Columns);
                current.Frequencies.CopyTo(history, 0); dirty = true;
            }
        }
        for (int i = 0; i < 32; i++)
        {
            levels[i] += (current.Bands[i] - levels[i]) * (current.Bands[i] > levels[i] ? .78 : .38);
            if (levels[i] >= peaks[i]) { peaks[i] = levels[i]; holds[i] = 12; }
            else if (--holds[i] <= 0) peaks[i] = Math.Max(levels[i], peaks[i] - 1.3);
        }
        if (Mode == "Neo") AdvanceRain();
        InvalidateVisual();
    }
    public override void Render(DrawingContext dc)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 0 || h <= 0) return;
        if (Mode == "Terrain") { DrawTerrain(dc, w, h, accent, dark, peak); return; }
        if (Mode == "Waterfall") { DrawWaterfall(dc, w, h); return; }
        if (Mode == "Neo") { Rain(dc, w, h); return; }
        for (int i = 1; i <= 4; i++) dc.DrawLine(grid, new(0, i * h / 4), new(w, i * h / 4));
        if (Mode == "Oscilloscope")
        {
            for (int i = 1; i < 10; i++) dc.DrawLine(grid, new(i * w / 10, 0), new(i * w / 10, h));
            if (traces.Count == 0) dc.DrawLine(new Pen(ink), new(0, h / 2), new(w, h / 2));
            int age = traces.Count;
            foreach (var trace in traces)
            {
                age--;
                foreach (var width in new[] { 6.0, 3.0, 1.25 })
                {
                    using var fade = dc.PushOpacity((width > 5 ? .075 : width > 2 ? .19 : 1) * (age == 0 ? 1 : .40 * Math.Exp(-age * .21)));
                    dc.DrawGeometry(null, new Pen(age == 0 && width < 2 ? bright : ink, width), trace);
                }
            }
            return;
        }
        double step = w / 32;
        for (int i = 0; i < 32; i++)
        {
            double x = step * i;
            dc.FillRectangle(grid.Brush!, new Rect(x, h - 3, step - 2, 2));
            for (double y = h - 3; y >= h - levels[i] * h / 100; y -= 4) dc.FillRectangle(ink, new Rect(x, y, step - 2, 2.8));
            if (peaks[i] > 1) dc.FillRectangle(bright, new Rect(x, Math.Max(0, h - peaks[i] * h / 100 - 2), step - 2, 2));
        }
    }
    private StreamGeometry Trace(float[] samples)
    {
        int start = 1;
        while (start < 512 && !(samples[start - 1] <= 0 && samples[start] > 0)) start++;
        float max = .3f;
        for (int i = 0; i < 768; i++) max = Math.Max(max, Math.Abs(samples[start + i]));
        var geometry = new StreamGeometry();
        using var p = geometry.Open();
        for (int i = 0; i < 768; i++)
        {
            var pt = new Point(Bounds.Width * i / 767, Bounds.Height * (.5 - .45 * samples[i + start] / max));
            if (i == 0) p.BeginFigure(pt, false); else p.LineTo(pt);
        }
        p.EndFigure(false); return geometry;
    }
    private void DrawWaterfall(DrawingContext dc, double w, double h)
    {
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
            using var locked = bitmap.Lock();
            for (int y = 0; y < Rows; y++) Marshal.Copy(pixels, y * Columns, locked.Address + y * locked.RowBytes, Columns);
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
                p.BeginFigure(new Point(0, h + 2), true);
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
                    p.LineTo(new Point(x * w / (Columns - 1), y));
                }
                p.LineTo(new Point(w, h + 2));
                p.EndFigure(true);
            }

            var fill = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative), GradientStops = new GradientStops { new GradientStop(Color.FromRgb((byte)(accent.R * .17), (byte)(accent.G * .17), (byte)(accent.B * .17)), 0), new GradientStop(dark, 1) } };
            var edge = new SolidColorBrush(line == 0 ? peak : accent) { Opacity = .98 - .78 * z };
            dc.DrawGeometry(fill, new Pen(edge, line == 0 ? 1.5 : .9), path);
        }
    }
}



internal sealed class ScaleStrip : Control
{
    internal double Position;
    internal IBrush Ink = Brushes.White, Off = Brushes.Gray;
    public override void Render(DrawingContext dc)
    {
        double y = Bounds.Height * .5, x = 6 + Position * Math.Max(0, Bounds.Width - 12);
        dc.FillRectangle(Off, new Rect(4, y - 1.5, Bounds.Width - 8, 3));
        dc.FillRectangle(Ink, new Rect(4, y - 1.5, x - 4, 3));
        dc.FillRectangle(Ink, new Rect(x - 4, y - 7, 8, 14), 2);
    }
}
