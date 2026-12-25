using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;

namespace _0xVOID;

public partial class MainWindow
{
    private static readonly (string Name, string Color)[] Themes =
    [
        ("Phosphor", "#83FF94"), ("Cryo Drift", "#58B5D6"),
        ("Ultraviolet", "#AD87EE"), ("Rose Circuit", "#E46A9C"),
        ("Solar Flare", "#EB934C"), ("Lunar Dust", "#B8C3D0")
    ];
    private const string ColorsUsed = "061009 08120B 09160C 0B150E 101B14 112018 14251A 152219 16241B 17251C 1E3625 29452D 2C4032 304D37 344B39 36533D 395642 3A5141 405C45 426047 48614B 4A7B54 527958 53785B 69CC7A 83FF94 8DA794 91A793 91AA96 94AA99 9EB1A1 A0B3A5 A6BFA9 B3FFC0 B4D0B7 BDDAC2 E2ECE3 FF9B9B 7C967F ADE1B5 6EEB82 CFFFD8 1B3421 73F78E BCFF80 23432A";

    private void BuildPalettes()
    {
        foreach (var theme in Themes)
        {
            var swatch = new Button
            {
                Content = new Border { Background = new SolidColorBrush(Parse(theme.Color)), Height = 11, Width = 24, CornerRadius = new CornerRadius(1) },
                ToolTip = theme.Name, Padding = new Thickness(1), Margin = new Thickness(1), MinHeight = 21
            };
            AutomationProperties.SetName(swatch, theme.Name);
            swatch.Click += (_, _) => ApplyTheme(theme.Name);
            Swatches.Children.Add(swatch);
        }
        ApplyTheme(_settings.Theme);
    }

    private static Color Parse(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    private Brush Ink(string hex) => (Brush)Resources["Ink" + hex];

    private void ApplyTheme(string name)
    {
        int index = Math.Max(0, Array.FindIndex(Themes, t => t.Name == name));
        ThemeLabel.Text = _settings.Theme = Themes[index].Name;
        var accent = Parse(Themes[index].Color);
        foreach (string key in ColorsUsed.Split(' '))
        {
            var original = Parse("#" + key);
            Color color = original;
            if (index != 0 && key != "FF9B9B")
            {
                // Preserve the dark-to-light scale while replacing the phosphor tint.
                double tone = (original.G - original.R) / 124.0;
                double shade = original.G switch { <= 40 => .50, <= 80 => .65, <= 125 => .82, _ => 1 };
                byte Channel(byte value) => (byte)Math.Clamp(Math.Round(shade * (original.G + tone * (value - 255))), 0, 255);
                color = Color.FromRgb(Channel(accent.R), Channel(accent.G), Channel(accent.B));
            }
            Resources["Ink" + key] = new SolidColorBrush(color);
        }
        for (int i = 0; i < Themes.Length; i++)
            ((Button)Swatches.Children[i]).BorderBrush = i == index ? Accent : Brushes.Transparent;
        ApplyVisualization();
        VolumeMeter.InvalidateVisual();
        if (!_ready) return;
        UpdatePin();
        RefreshStation();
        PlayButton.Background = PlayIdle;
        PlayButton.Foreground = _playing ? PlayActiveText : Accent;
        StatusLed.Fill = StatusText.Text == "PLAYING" ? Accent : NormalLed;
        VolumeFrame.BorderBrush = Ink("395642");
        Persist();
    }
}


