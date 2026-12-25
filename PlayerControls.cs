using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace _0xVOID;

internal sealed partial class MainWindow
{
    private void BuildSettings()
    {
        options.Spacing = 2;
        options.Children.Add(Row("*,25", Label("SETTINGS"), Btn("×", "Close settings", HideSettings)));
        void Option(string label, int min, int max, int value, string suffix, Action<int> change)
        {
            var readout = Label(value + suffix);
            options.Children.Add(Row("*,Auto", Label(label), readout));
            var slider = Range(min, max, value, n => { readout.Text = n + suffix; change(n); }, label);
            slider.Opacity = .01;
            var strip = new ScaleStrip { IsHitTestVisible = false, Height = 20, Position = (value - min) / (double)(max - min) };
            slider.ValueChanged += (_, e) => { strip.Position = (e.NewValue - min) / (max - min); strip.InvalidateVisual(); };
            recolor.Add(() => { strip.Ink = accent; strip.Off = line; strip.InvalidateVisual(); });
            options.Children.Add(new Grid { Height = 22, Children = { strip, slider } });
        }
        Option("Opacity when inactive", 20, 100, settings.InactiveOpacity, "%", n => settings.InactiveOpacity = n);
        Option("Bass boost", 0, 12, settings.BassBoost, " dB", n => { settings.BassBoost = n; if (radio != null) radio.BassBoost = n; });
        options.Children.Add(Row("*,Auto", Label("Palette"), paletteLabel));
        foreach (var p in Palettes)
            swatches.Add(Btn(new Border { Background = Brush.Parse(p.Hex), Width = 32, Height = 10 }, p.Name,
                () => { settings.Theme = p.Name; ApplyTheme(); Save(); }));
        options.Children.Add(Row("*,*,*,*,*,*", swatches.ToArray()));
        foreach (string view in Views)
            modes.Add(Btn(view, view, () => { settings.Visualization = view; UpdateMode(); Save(); }));
        options.Children.Add(Row("64*,82*,68*,56*,33*,37*", modes.ToArray()));
    }

    private void ApplyTheme()
    {
        int active = Math.Max(0, Array.FindIndex(Palettes, p => p.Name == settings.Theme));
        var palette = Palettes[active];
        paletteLabel.Text = settings.Theme = palette.Name;
        var color = Color.Parse(palette.Hex);
        IBrush Tint(double scale, byte baseValue = 0) => new SolidColorBrush(Color.FromRgb(
            (byte)(color.R * scale + baseValue), (byte)(color.G * scale + baseValue), (byte)(color.B * scale + baseValue)));
        accent = Tint(1); screen = Tint(.04); line = Tint(.22); panel = Tint(.11);
        Background = Tint(.075); muted = Tint(.21, 117); Foreground = Tint(.12, 190);
        display.SetColor(color);
        foreach (var paint in recolor) paint();
        for (int i = 0; i < swatches.Count; i++) swatches[i].BorderBrush = i == active ? accent : line;
        status.Foreground = status.Text == "PLAYING" ? accent : muted; play.Foreground = paletteLabel.Foreground = accent;
        UpdatePin(); UpdateMode(); BuildRows(); UpdateStation(); UpdatePlaylist();
    }

    private void UpdateMode()
    {
        if (!Views.Contains(settings.Visualization)) settings.Visualization = "Spectrum";
        display.Mode = settings.Visualization; display.IsVisible = display.Mode != "None";
        if (radio != null) radio.Visualize = display.IsVisible;
        if (display.IsVisible && status.Text == "PLAYING") timer.Start(); else timer.Stop();
        display.Reset();
        foreach (var b in modes)
        {
            bool selected = b.Content as string == display.Mode;
            b.FontSize = 10;
            b.Foreground = selected ? accent : Foreground;
            b.BorderBrush = selected ? accent : line;
        }
    }

    private void BuildRows()
    {
        rows.Clear(); stationRows.Children.Clear();
        for (int i = 0; i < settings.Stations.Count; i++)
        {
            var item = settings.Stations[i]; int n = i;
            var genre = Label(item.Genre, 10); genre.Foreground = muted;
            var b = new Button
            {
                Height = 28,
                MinHeight = 0,
                Padding = new Thickness(8, 0, 18, 0),
                BorderThickness = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Content = Row("25,*,105,16", Label($"{i + 1:00}", 10), Label(item.Name), genre, Label(item.FavoriteGlyph))
            };
            ToolTip.SetTip(b, item.Name);
            b.Click += (_, _) => Select(n);
            b.DoubleTapped += (_, _) => Select(n, true);
            rows.Add(b); stationRows.Children.Add(b);
        }
    }

    private void Favorite() { Current.Favorite = !Current.Favorite; BuildRows(); UpdateStation(); Save(); }
    private void TogglePin() { settings.AlwaysOnTop = Topmost = !Topmost; UpdatePin(); Save(); }
    private void UpdatePin() { pin.Foreground = Topmost ? screen : Foreground; pin.Background = Topmost ? accent : panel; }
    private void HideSettings() { if (flyout.IsVisible) { flyout.IsVisible = false; Save(); } }
    private void ToggleOptions() { if (flyout.IsVisible) HideSettings(); else flyout.IsVisible = true; }
    private void UpdatePlaylist()
    {
        var arrow = Label(drawer.IsVisible ? "▾" : "▴"); arrow.Foreground = accent;
        playlist.Content = Row("*,18", Label($"  PLAYLIST   {rows.Count}", 10), arrow);
    }

    private void ToggleDrawer()
    {
        HideSettings(); drawer.IsVisible = !drawer.IsVisible;
        UpdatePlaylist();
        if (drawer.IsVisible) Dispatcher.UIThread.Post(() => { rows[index].Focus(); rows[index].BringIntoView(); });
    }
    private void ShowAdd()
    {
        HideSettings();
        if (!drawer.IsVisible) ToggleDrawer();
        add.IsVisible = true; warning.Text = "";
        Dispatcher.UIThread.Post(() => nameBox.Focus());
    }
    private void SaveStation()
    {
        string name = nameBox.Text?.Trim() ?? "", url = urlBox.Text?.Trim() ?? "";
        if (name.Length == 0 || !StationStore.IsValidUrl(url)) { warning.Text = "Enter name and HTTP(S) URL"; return; }
        Stop();
        settings.Stations.Add(new Station { Name = name, Genre = "Custom", Url = url });
        index = settings.Stations.Count - 1;
        add.IsVisible = false; nameBox.Text = urlBox.Text = "";
        ApplyTheme(); Save(); Dispatcher.UIThread.Post(() => rows[index].BringIntoView());
    }

    private void Shortcut(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (flyout.IsVisible) HideSettings();
            else if (add.IsVisible) add.IsVisible = false;
            else if (drawer.IsVisible) ToggleDrawer();
            e.Handled = true; return;
        }
        if (nameBox.IsKeyboardFocusWithin || urlBox.IsKeyboardFocusWithin) return;
        if (e.KeyModifiers == KeyModifiers.None)
        {
            if (e.Key == Key.Space && e.Source is not Button) TogglePlay();
            else if (drawer.IsVisible && stationRows.IsKeyboardFocusWithin)
            {
                int focused = rows.FindIndex(b => b.IsFocused);
                if (focused < 0) return;
                if (e.Key == Key.Enter) Select(focused, true);
                else if (e.Key is Key.Up or Key.Down)
                {
                    Select(focused + (e.Key == Key.Up ? -1 : 1)); rows[index].Focus();
                }
                else return;
            }
            else return;
        }
        else if (e.KeyModifiers == KeyModifiers.Control || (OperatingSystem.IsMacOS() && e.KeyModifiers == KeyModifiers.Meta))
        {
            switch (e.Key)
            {
                case Key.Space: TogglePlay(); break;
                case Key.S: Stop(); break;
                case Key.Left: Select(index - 1); break;
                case Key.Right: Select(index + 1); break;
                case Key.Up: volume.Value = Math.Min(100, volume.Value + 5); break;
                case Key.Down: volume.Value = Math.Max(0, volume.Value - 5); break;
                case Key.F: Favorite(); break;
                case Key.P: TogglePin(); break;
                case Key.L: ToggleDrawer(); break;
                case Key.N: ShowAdd(); break;
                case Key.OemComma: ToggleOptions(); break;
                case Key.V: settings.Visualization = Views[(Array.IndexOf(Views, display.Mode) + 1) % Views.Length]; UpdateMode(); Save(); break;
                default: return;
            }
        }
        else return;
        e.Handled = true;
    }
}

