using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace _0xVOID.Controls;

public sealed partial class SpectrumAnalyzer
{
    private const string Alphabet = "ｱｲｳｴｵｶｷｸｹｺｻｼｽｾｿﾀﾁﾂﾃﾄﾅﾆﾇﾈﾉﾊﾋﾌﾍﾎﾏﾐﾑﾒﾓﾔﾕﾖﾗﾘﾙﾚﾛﾜｦﾝｯｬｭｮ01234567890123456789:<>+=*#%$";
    private const int Streams = 40, Cells = 8;
    private readonly Random rainRandom = new();
    private readonly int[,] letters = new int[Streams, Cells];
    private readonly double[,] light = new double[Streams, Cells];
    private readonly double[] heads = new double[Streams];
    private readonly double[] speeds = new double[Streams];
    private Geometry[]? glyphs;

    private void PrepareRain()
    {
        if (glyphs != null) return;
        var font = new Typeface("MS Gothic");
        glyphs = new Geometry[Alphabet.Length];
        for (int i = 0; i < Alphabet.Length; i++)
        {
            var text = new FormattedText(Alphabet[i].ToString(), CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, font, 12, Brushes.White, 1);
            var shape = text.BuildGeometry(new Point());
            var box = shape.Bounds;
            // Mirror each glyph around its own center, leaving column order intact.
            shape.Transform = new MatrixTransform(-1, 0, 0, 1, box.X + box.Width/2, -box.Y - box.Height/2);
            shape.Freeze();
            glyphs[i] = shape;
        }
        for (int x = 0; x < Streams; x++)
        {
            heads[x] = rainRandom.NextDouble() * 12;
            speeds[x] = 3 + rainRandom.NextDouble() * 6;
            for (int y = 0; y < Cells; y++) letters[x,y] = rainRandom.Next(Alphabet.Length);
        }
    }

    private void AdvanceRain(double dt)
    {
        PrepareRain();
        double decay = Math.Exp(-dt / 390);
        for (int x = 0; x < Streams; x++)
        {
            // Interleave bass, mids and highs across the width of the display.
            int band = (x * 13) % Count;
            double energy = Math.Clamp((_levels[band] - 8) / 65, 0, 1);
            int old = (int)heads[x];
            if (_playing) heads[x] = (heads[x] + speeds[x] * (1 + energy*.65) * dt/1000) % 12;
            int head = (int)heads[x];
            for (int y = 0; y < Cells; y++)
            {
                light[x,y] *= decay;
                if (!_playing) continue;
                if (head == y && head != old) letters[x,y] = rainRandom.Next(Alphabet.Length);
                double local = Math.Clamp((_levels[(band + y*7) % Count] - 16) / 70, 0, 1);
                double intensity = head == y ? Math.Min(1, energy*1.25 + local*.35) : local*local*.46;
                light[x,y] = Math.Max(light[x,y], intensity);
            }
        }
    }

    private void DrawRain(DrawingContext dc, double w, double h)
    {
        PrepareRain();
        var ink = (Brush)FindResource("Ink83FF94");
        var bright = (Brush)FindResource("InkCFFFD8");
        for (int x = 0; x < Streams; x++)
        for (int y = 0; y < Cells; y++)
        {
            double strength = light[x,y];
            if (!_playing && strength < .02) continue;
            var glyph = glyphs![letters[x,y]];
            dc.PushTransform(new TranslateTransform((x+.5)*w/Streams, (y+.5)*h/Cells));
            dc.PushOpacity(.085 + .915*strength);
            dc.DrawGeometry(strength > .87 ? bright : ink, null, glyph);
            dc.Pop();
            dc.Pop();
        }
    }
}
