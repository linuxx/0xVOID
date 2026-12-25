using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace _0xVOID;

internal sealed partial class MainWindow : Window
{
    private readonly AppSettings settings;
    private readonly StackPanel body = new(), drawer = new(), stationRows = new(), add = new(), options = new();
    private readonly Border flyout = new();
    private readonly ScrollViewer scroll = new();
    private readonly TextBox nameBox = new() { Watermark = "Station name" };
    private readonly TextBox urlBox = new() { Watermark = "Direct MP3 stream URL" };
    private readonly TextBlock station = Label("", 12), track = Label(""), status = Label("READY", 10),
        version = Label("v" + App.PlayerVersion, 10), percent = Label("", 10), warning = Label(""), paletteLabel = Label("");
    private readonly Visualizer display = new();
    private readonly Button play, star, pin, gear, playlist;
    private readonly Slider volume;
    private readonly List<Button> modes = new(), swatches = new();
    private readonly List<Action> recolor = new();
    private readonly List<Button> rows = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private Radio? radio;
    private CancellationTokenSource? session;
    private int index;
    private Station Current => settings.Stations[index];
    private bool Playing => session != null;
    private static readonly string[] Views = ["Spectrum", "Oscilloscope", "Waterfall", "Terrain", "Neo", "None"];
    private static readonly (string Name, string Hex)[] Palettes = [
        ("Phosphor","#83FF94"),("Cryo Drift","#58B5D6"),("Ultraviolet","#AD87EE"),
        ("Rose Circuit","#E46A9C"),("Solar Flare","#EB934C"),("Lunar Dust","#B8C3D0")];
    private IBrush accent = Brushes.White, muted = Brushes.Gray, panel = Brushes.Black, screen = Brushes.Black, line = Brushes.Gray;
    private static TextBlock Label(string text, double size = 11) => new()
    {
        Text = text,
        FontSize = size,
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis
    };

    private static Grid Row(string widths, params Control[] children)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(widths) };
        for (int i = 0; i < children.Length; i++) { Grid.SetColumn(children[i], i); grid.Children.Add(children[i]); }
        return grid;
    }

    private Button Btn(object text, string hint, Action action, double width = 0, bool flat = false)
    {
        var b = new Button
        {
            Content = text,
            Height = 24,
            MinHeight = 0,
            MinWidth = 0,
            Padding = new Thickness(2, 0),
            FontSize = 11,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Margin = new Thickness(1, 0),
            CornerRadius = new CornerRadius(2),
            BorderThickness = new Thickness(flat ? 0 : 1),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        if (width > 0) b.Width = width;
        ToolTip.SetTip(b, hint);
        Avalonia.Automation.AutomationProperties.SetName(b, hint);
        b.Click += (_, _) => action();
        void Paint() { b.Background = flat ? Brushes.Transparent : panel; b.Foreground = Foreground; b.BorderBrush = line; }
        recolor.Add(Paint);
        return b;
    }

    private static Slider Range(double min, double max, double value, Action<int> change, string label)
    {
        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            Value = value,
            Height = 24,
            MinHeight = 0,
            SmallChange = 1,
            LargeChange = 5,
            TickFrequency = 1,
            IsSnapToTickEnabled = true
        };
        Avalonia.Automation.AutomationProperties.SetName(slider, label);
        slider.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (e.GetCurrentPoint(slider).Properties.IsLeftButtonPressed)
                slider.Value = Math.Round(min + (max - min) * Math.Clamp((e.GetPosition(slider).X - 6) / Math.Max(1, slider.Bounds.Width - 12), 0, 1));
        }, RoutingStrategies.Tunnel);
        slider.ValueChanged += (_, e) => change((int)Math.Round(e.NewValue));
        return slider;
    }

    public MainWindow(AppSettings config, int number)
    {
        settings = config;
        settings.Volume = Math.Clamp(settings.Volume, 0, 100);
        settings.InactiveOpacity = Math.Clamp(settings.InactiveOpacity, 20, 100);
        settings.BassBoost = Math.Clamp(settings.BassBoost, 0, 12);
        index = Math.Clamp(number > 0 ? number - 1 : settings.SelectedIndex, 0, settings.Stations.Count - 1);
        Title = "0xVOID v" + App.PlayerVersion;
        using (var icon = typeof(App).Assembly.GetManifestResourceStream("player.png")!) Icon = new WindowIcon(icon);
        Width = 390; SizeToContent = SizeToContent.Height; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        SystemDecorations = SystemDecorations.None;
        FontFamily = new FontFamily("Consolas, Menlo, DejaVu Sans Mono, monospace");
        FontSize = 11; Topmost = settings.AlwaysOnTop;
        void Drag(Control c) => c.PointerPressed += (_, e) => { if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e); };
        var title = Label("0xVOID / RADIO", 11); title.Margin = new Thickness(9, 0, 0, 0);
        version.HorizontalAlignment = HorizontalAlignment.Center; version.IsHitTestVisible = false;
        var drag = new Border { Background = Brushes.Transparent, Child = title };
        Drag(drag);
        var gearIcon = new PathIcon
        {
            Width = 13, Height = 13,
            Data = Geometry.Parse("F0 M 9,1 L 11,1 12,3 14,4 16,3 17,4 16,6 17,8 19,9 19,11 17,12 16,14 17,16 16,17 14,16 12,17 11,19 9,19 8,17 6,16 4,17 3,16 4,14 3,12 1,11 1,9 3,8 4,6 3,4 4,3 6,4 8,3 Z M 10,5 A 5,5 0 1 0 10,15 A 5,5 0 1 0 10,5 Z")
        };
        gear = Btn(gearIcon, "Settings", ToggleOptions, 26, true);
        gear.Template = new Avalonia.Controls.Templates.FuncControlTemplate<Button>((button, _) =>
            new Border { Background = Brushes.Transparent, Child = gearIcon });
        gear.PointerEntered += (_, _) => gearIcon.Foreground = accent;
        gear.PointerExited += (_, _) => gearIcon.ClearValue(ForegroundProperty);
        pin = Btn(new PathIcon { Data = Geometry.Parse("M 10,1 L 16,7 L 14,8 L 13,7 L 9,11 L 9,14 L 8,15 L 5,12 L 1,16 L 0,16 L 0,15 L 4,11 L 1,8 L 2,7 L 5,7 L 9,3 L 8,2 Z"), Width = 12, Height = 12 }, "Always on top", TogglePin, 24);
        var minimize = Btn("−", "Minimize", () => WindowState = WindowState.Minimized, 24);
        var close = Btn("×", "Close", Close, 24);
        var header = Row("*,Auto,Auto,Auto,Auto", drag, gear, pin, minimize, close);
        header.Children.Add(version); Grid.SetColumnSpan(version, 5);
        header.Height = 29; header.Margin = new Thickness(3, 0, 3, 0);
        body.Children.Add(header);
        var receiver = new StackPanel { Spacing = 2 };
        status.Margin = new Thickness(5, 0, 0, 0);
        receiver.Children.Add(Row("*,Auto", station, status));
        receiver.Children.Add(track);
        receiver.Children.Add(display);
        var bezel = new Border { Child = receiver, Padding = new Thickness(7, 5), Margin = new Thickness(7, 2, 7, 0), BorderThickness = new Thickness(1) };
        Drag(bezel); body.Children.Add(bezel);
        play = Btn("▶", "Play or pause", TogglePlay, 31);
        star = Btn("☆", "Favorite", Favorite, 26);
        volume = Range(0, 100, settings.Volume, SetVolume, "Volume");
        var meter = new LevelMeter { Height = 16, IsHitTestVisible = false };
        volume.Opacity = .01;
        var level = new Grid { Children = { meter, volume }, Margin = new Thickness(13, 0, 7, 0) };
        volume.ValueChanged += (_, _) => { meter.Value = volume.Value; meter.InvalidateVisual(); };
        meter.Value = volume.Value;
        var controls = Row("Auto,Auto,Auto,Auto,Auto,*,34", Btn("◀◀", "Previous", () => Select(index - 1), 26),
            play, Btn("■", "Stop", () => Stop(), 26), Btn("▶▶", "Next", () => Select(index + 1), 26), star, level, percent);
        controls.Margin = new Thickness(6, 4);
        body.Children.Add(controls);
        drawer.IsVisible = false;
        scroll.Content = stationRows; scroll.MaxHeight = 252;
        scroll.HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled;
        drawer.Children.Add(scroll);
        var count = Label("");
        var bar = Row("*,118", count, Btn("+ ADD STREAM", "Add stream", ShowAdd));
        bar.Margin = new Thickness(9, 4); drawer.Children.Add(bar);
        add.Margin = new Thickness(8, 2, 8, 6); add.Spacing = 3; add.IsVisible = false;
        add.Children.Add(nameBox); add.Children.Add(urlBox);
        warning.Foreground = Brushes.Salmon;
        add.Children.Add(Row("*,78,64", warning, Btn("CANCEL", "Cancel", () => add.IsVisible = false), Btn("SAVE", "Save", SaveStation)));
        urlBox.KeyDown += (_, e) => { if (e.Key == Key.Enter) SaveStation(); };
        drawer.Children.Add(add); body.Children.Add(drawer);
        playlist = Btn("", "Playlist", ToggleDrawer);
        playlist.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        body.Children.Add(playlist);
        BuildSettings();
        flyout.Child = options; flyout.HorizontalAlignment = HorizontalAlignment.Center;
        flyout.VerticalAlignment = VerticalAlignment.Top; flyout.Margin = new Thickness(0, 29, 0, 5);
        flyout.Width = 368; flyout.Padding = new Thickness(9, 6); flyout.BorderThickness = new Thickness(1);
        flyout.IsVisible = false;
        var root = new Border { Child = new Grid { Children = { body, flyout } }, BorderThickness = new Thickness(1) };
        Content = root;
        recolor.Add(() =>
        {
            root.BorderBrush = bezel.BorderBrush = flyout.BorderBrush = line;
            bezel.Background = drawer.Background = screen; flyout.Background = panel;
            version.Foreground = title.Foreground = track.Foreground = percent.Foreground = count.Foreground = muted;
            meter.Ink = accent; meter.Off = line; meter.InvalidateVisual();
            count.Text = $"{settings.Stations.Count} streams";
        });
        ApplyTheme(); SetVolume((int)volume.Value);
        timer.Tick += (_, _) => display.Tick(radio?.Frame);
        Activated += (_, _) => Opacity = 1;
        Deactivated += (_, _) => { HideSettings(); Opacity = settings.InactiveOpacity / 100.0; };
        AddHandler(PointerPressedEvent, (_, _) => { if (!flyout.IsPointerOver && !gear.IsPointerOver) HideSettings(); }, RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, Shortcut, RoutingStrategies.Tunnel);
        Opened += (_, _) => { if (number > 0) Start(); };
        Closing += (_, _) => { Stop(); Save(); };
    }

    private void Save() { settings.SelectedIndex = index; StationStore.Save(settings); }
    private void SetVolume(int value)
    {
        settings.Volume = value; percent.Text = $"{value}%";
        if (radio != null) radio.Volume = value / 100f;
    }

    private void Select(int target, bool start = false)
    {
        target = (target + settings.Stations.Count) % settings.Stations.Count;
        if (index == target) { if (start && !Playing) Start(); return; }
        bool resume = Playing || start;
        Stop(); index = target; UpdateStation();
        if (resume) Start();
        if (drawer.IsVisible) rows[index].BringIntoView();
    }

    private void UpdateStation()
    {
        station.Text = Current.Name; ToolTip.SetTip(station, Current.Name);
        if (!Playing) SetTrack(Current.Genre);
        star.Content = Current.Favorite ? "★" : "☆";
        star.Foreground = Current.Favorite ? accent : Foreground;
        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].Background = i == index ? panel : screen;
            rows[i].Foreground = i == index ? accent : Foreground;
        }
    }

    private void SetTrack(string value) { track.Text = value; ToolTip.SetTip(track, value); }
    private void TogglePlay() { if (Playing) Stop("PAUSED"); else Start(); }
    private void Stop(string message = "READY")
    {
        session?.Cancel(); session = null; radio = null;
        timer.Stop(); display.Reset(); play.Content = "▶"; status.Text = message;
        status.Foreground = muted; SetTrack(Current.Genre);
    }

    private void Start()
    {
        Stop("CONNECTING");
        var source = session = new CancellationTokenSource();
        var url = Current.Url;
        play.Content = "Ⅱ";
        void Ui(Action action) => Dispatcher.UIThread.Post(() => { if (session == source) action(); });
        var instance = radio = new Radio
        {
            Volume = settings.Volume / 100f,
            BassBoost = settings.BassBoost,
            Visualize = settings.Visualization != "None",
            Track = title => Ui(() => SetTrack(string.IsNullOrWhiteSpace(title) ? Current.Genre : title)),
            Status = (state, error) => Ui(() =>
            {
                if (state.StartsWith("ERROR")) Stop(state);
                status.Text = state; status.Foreground = state == "PLAYING" ? accent : muted;
                if (state == "PLAYING" && display.IsVisible) timer.Start();
                else { timer.Stop(); display.Reset(); }
                if (error != null) SetTrack(error);
                else if (state == "CONNECTING") SetTrack(Current.Genre);
            })
        };
        _ = Task.Run(() => instance.Run(url, source.Token));
    }
}




