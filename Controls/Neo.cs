using Avalonia;
using Avalonia.Media;

namespace _0xVOID;

internal sealed partial class Visualizer
{
    // Each pair is an x/y point in a 6 by 8 cell. A space lifts the pen.
    // Original stroke lettering keeps the rain independent of platform font coverage.
    private static readonly string[] Strokes = [
        // ア イ ウ エ オ カ キ ク ケ コ
        "016143 324528", "602403 3438", "3032 0402624618", "1151 3137 0767",
        "0262 404838 4206", "02625747 302508", "123252 05254565 2048",
        "2003 1252442718", "2004 1262 424517", "01515707 0757",
        // サ シ ス セ ソ タ チ ツ テ ト
        "0262 1015 505628", "0112 0415 086642", "01512407 3467",
        "045343 101757", "0013 604508", "3004 2252441708 1335", "5011 0464 313518",
        "0214 2234 625518", "1151 0363 332618", "1018 1355",
        // ナ ニ ヌ ネ ノ ハ ヒ フ ヘ ホ
        "0363 403608", "1252 0767", "01512407 1357", "2031 125204 3438 4456",
        "604317", "2207 4267", "111757 1352", "0161542808", "042168",
        "0363 3038 1507 4567",
        // マ ミ ム メ モ ヤ ユ ヨ ラ リ
        "016135 2358", "1052 1455 0758", "300757 4568", "601608 1257",
        "1151 0464 212757", "035244 1038", "124247 0767", "01515707 1454",
        "1151 0363542808", "1014 505528",
        // ル レ ロ ワ ン
        "111507 303865", "111765", "0161670701", "0401615428", "0113 085562",
        // Digits and punctuation
        "105061675818070110 0761","132028 0848","011050616314070868","005061634456675808 2444",
        "506505406048 0565","60000454675808","51100407185867551404","006138",
        "105061635414030110 1454675818070314","581865610110031454",
        "0363 3037","0363 0666","1157 1551","1157 1551 3038","0151 0656 2028 4048",
        "1323 1626","6008","401448","105418","612052365708 3038"
    ];
    private static readonly StreamGeometry[] Marks = Strokes.Select(BuildMark).ToArray();
    private static StreamGeometry BuildMark(string strokes)
    {
        var shape = new StreamGeometry();
        using var path = shape.Open();
        foreach (var stroke in strokes.Split(' '))
        {
            for (int i = 0; i < stroke.Length; i += 2)
            {
                var p = new Point(6 - (stroke[i] - '0'), stroke[i + 1] - '0');
                if (i == 0) path.BeginFigure(p, false); else path.LineTo(p);
            }
            path.EndFigure(false);
        }
        return shape;
    }

    private const int Streams = 40;
    private readonly int[] letters = Enumerable.Range(0, Streams * 8).Select(_ => Random.Shared.Next(Marks.Length)).ToArray();
    private readonly double[] heads = Enumerable.Range(0, Streams).Select(_ => Random.Shared.NextDouble() * 12).ToArray();
    private readonly double[] lights = new double[Streams * 8];
    private void AdvanceRain()
    {
        for (int x = 0; x < Streams; x++)
        {
            int band = x * 13 % 32;
            double power = Math.Clamp((levels[band] - 5) / 62, 0, 1);
            int old = (int)heads[x];
            heads[x] = (heads[x] + (.085 + (x * 7 % 19) * .009) * (1 + .65 * power)) % 12;
            for (int y = 0; y < 8; y++)
            {
                int i = x * 8 + y;
                bool lead = y == (int)heads[x];
                if (lead && old != y) letters[i] = Random.Shared.Next(Marks.Length);
                double detail = Math.Clamp((levels[(band + y * 7) % 32] - 10) / 65, 0, 1);
                double energy = power * .75 + detail * .25;
                double distance = (heads[x] - y + 12) % 12;
                double lit = lead ? Math.Min(1, energy * 1.65) : energy * Math.Exp(-distance * .40);
                lights[i] = Math.Max(lights[i] * .90, lit);
            }
        }
    }
    private void Rain(DrawingContext dc, double w, double h)
    {
        if (frame == null) return;
        var normal = new Pen(ink, 1.04, lineJoin: PenLineJoin.Round);
        var lead = new Pen(bright, 1.18, lineJoin: PenLineJoin.Round);
        var glow = new Pen(ink, 2.7, lineJoin: PenLineJoin.Round);
        for (int i = 0; i < letters.Length; i++)
        {
            double intensity = lights[i];
            using var position = dc.PushTransform(Matrix.CreateTranslation(
                Math.Floor((i / 8 + .5) * w / Streams) - 2.5, Math.Floor((i % 8 + .5) * h / 8) - 3.5));
            var glyph = Marks[letters[i]];
            if (intensity > .8)
            {
                using var haze = dc.PushOpacity(.20);
                dc.DrawGeometry(null, glow, glyph);
            }
            using var alpha = dc.PushOpacity(.055 + .945 * intensity);
            dc.DrawGeometry(null, intensity > .78 ? lead : normal, glyph);
        }
    }
}

