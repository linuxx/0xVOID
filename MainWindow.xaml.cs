using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace _0xVOID;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<Station> _stations = new();
    private AppSettings _settings = new();
    private bool _ready;
    private bool _playing;

    private Brush Accent => Ink("83FF94");
    private Brush NormalText => Ink("E2ECE3");
    private Brush NormalLed => Ink("7C967F");
    private Brush PlayIdle => Ink("29452D");
    private Brush PlayActiveText => Ink("ADE1B5");

    private readonly bool _autoPlay;

    internal MainWindow(AppSettings settings, int stationNumber)
    {
        InitializeComponent();
        _settings = settings;
        _autoPlay = stationNumber > 0;
        if (_autoPlay) _settings.SelectedIndex = stationNumber - 1;
        BuildPalettes();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {

        foreach (var station in _settings.Stations)
            _stations.Add(station);

        NumberStations();
        StationList.ItemsSource = _stations;
        StationList.SelectedIndex = Math.Clamp(_settings.SelectedIndex, 0, _stations.Count - 1);
        VolumeSlider.Value = Math.Clamp(_settings.Volume, 0, 100);
        SetPlaylistExpanded(false);
        Topmost = _settings.AlwaysOnTop;
        UpdatePin();
        InactiveSlider.Value = _settings.InactiveOpacity;
        BassSlider.Value = _settings.BassBoost;
        InactiveSlider.ValueChanged += (_, _) => UpdateEffects();
        BassSlider.ValueChanged += (_, _) => UpdateEffects();
        Activated += (_, _) => Opacity = 1;
        Deactivated += (_, _) =>
        {
            CloseSettings();
            Opacity = _settings.InactiveOpacity / 100.0;
        };
        PreviewMouseDown += (_, _) =>
        {
            if (!SettingsPanel.IsMouseOver && !SettingsButton.IsMouseOver) CloseSettings();
        };
        PreviewKeyDown += HandleShortcut;
        _ready = true;
        UpdateEffects();
        UpdateVolume();
        RefreshStation();
        SetPlaying(_autoPlay, animate: false);
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        _session?.Cancel();
        Spectrum.StopAnimation();
        Persist();
    }

    private void Persist()
    {
        if (!_ready) return;
        _settings.Stations = _stations.ToList();
        _settings.SelectedIndex = Math.Max(0, StationList.SelectedIndex);
        _settings.Volume = (int)Math.Round(VolumeSlider.Value);

        _settings.AlwaysOnTop = Topmost;
        StationStore.Save(_settings);
    }

    private Station? CurrentStation => StationList.SelectedItem as Station;

    private void NumberStations()
    {
        for (var i = 0; i < _stations.Count; i++)
            _stations[i].Position = i + 1;
    }

    private void RefreshStation()
    {
        if (CurrentStation is { } station)
        {
            StationTitle.Text = station.Name;
            if (!_playing) StationGenre.Text = station.Genre;
            FavButton.Content = station.Favorite ? "★" : "☆";
            FavButton.Foreground = station.Favorite ? Accent : NormalText;
        }
        PlaylistCount.Text = _stations.Count.ToString();
        StreamCount.Text = $"{_stations.Count} streams";
    }

    private void StationList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready) return;
        RefreshStation();
        SetPlaying(_playing);
    }

    private void StationList_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || e.OriginalSource is not DependencyObject source ||
            ItemsControl.ContainerFromElement(StationList, source) is not ListBoxItem { Content: Station station })
            return;

        StationList.SelectedItem = station;
        if (!_playing) SetPlaying(true);
        e.Handled = true;
    }

    private void SelectRelative(int offset)
    {
        if (_stations.Count == 0) return;
        var next = (StationList.SelectedIndex + offset + _stations.Count) % _stations.Count;
        StationList.SelectedIndex = next;
        StationList.ScrollIntoView(StationList.SelectedItem);
        RefreshStation();
    }

    private void Previous_Click(object sender, RoutedEventArgs e) => SelectRelative(-1);
    private void Next_Click(object sender, RoutedEventArgs e) => SelectRelative(1);
    private void Play_Click(object sender, RoutedEventArgs e) => SetPlaying(!_playing, paused: _playing);
    private void Stop_Click(object sender, RoutedEventArgs e) => SetPlaying(false);

    private CancellationTokenSource? _session;
    private Radio? _radio;

    private void SetPlaying(bool playing, bool animate = true, bool paused = false)
    {
        _session?.Cancel();
        _session = null;
        _radio = null;
        Spectrum.ReadFrame = null;
        playing &= CurrentStation != null;
        _playing = playing;
        StationGenre.Text = CurrentStation?.Genre ?? "";
        StatusText.ToolTip = null;
        StatusText.Text = playing ? "CONNECTING" : paused ? "PAUSED" : "READY";
        StatusLed.Fill = NormalLed;
        PlayButton.Content = playing ? "Ⅱ" : "▶";
        PlayButton.Background = PlayIdle;
        PlayButton.Foreground = playing ? PlayActiveText : Accent;
        string label = playing ? "Pause live stream" : "Play live stream";
        PlayButton.ToolTip = label;
        AutomationProperties.SetName(PlayButton, label);
        if (animate) Spectrum.SetPlaying(false);
        if (!playing || CurrentStation is not { } station) return;

        var session = _session = new CancellationTokenSource();
        void Post(Action update) => Dispatcher.InvokeAsync(() =>
        {
            if (_session == session && !session.IsCancellationRequested) update();
        });
        var radio = _radio = new Radio
        {
            Visualize = Spectrum.Mode != "None",
            BassBoost = _settings.BassBoost,
            Volume = (float)VolumeSlider.Value / 100,
            Track = title => Post(() => StationGenre.Text = string.IsNullOrWhiteSpace(title) ? station.Genre : title),
            Status = (state, error) => Post(() =>
            {
                if (state.StartsWith("ERROR")) SetPlaying(false);
                bool live = state == "PLAYING";
                StatusText.Text = state;
                StatusText.ToolTip = error;
                StatusLed.Fill = live ? Accent : NormalLed;
                Spectrum.SetPlaying(live);
                if (error != null) StationGenre.Text = error;
                else if (state == "CONNECTING") StationGenre.Text = station.Genre;
            })
        };
        Spectrum.ReadFrame = () => radio.Frame;
        _ = Task.Run(() => radio.Run(station.Url, session.Token));
    }
    private void Favorite_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentStation is not { } station) return;
        station.Favorite = !station.Favorite;
        RefreshStation();
        Persist();
    }

    private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_ready) UpdateVolume();
    }

    private void UpdateVolume()
    {
        VolumeReadout.Text = $"{(int)Math.Round(VolumeSlider.Value)}%";
        if (_radio != null) _radio.Volume = (float)VolumeSlider.Value / 100;
    }

    private void VolumeSlider_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        VolumeFrame.BorderBrush = Accent;
    }

    private void VolumeSlider_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        VolumeFrame.BorderBrush = Ink("395642");
    }

    private void PlaylistToggle_Click(object sender, RoutedEventArgs e)
    {
        SetPlaylistExpanded(PlaylistDrawer.Visibility != Visibility.Visible);
    }

    private void SetPlaylistExpanded(bool expanded)
    {
        PlaylistDrawer.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        PlaylistChevron.Text = expanded ? "▾" : "▴";
        AutomationProperties.SetName(PlaylistToggle, expanded ? "Collapse playlist" : "Expand playlist");
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        AddPanel.Visibility = Visibility.Visible;
        AddError.Visibility = Visibility.Collapsed;
        NewName.Focus();
    }

    private void CancelAdd_Click(object sender, RoutedEventArgs e)
    {
        AddPanel.Visibility = Visibility.Collapsed;
        AddError.Visibility = Visibility.Collapsed;
    }

    private void SaveStation_Click(object sender, RoutedEventArgs e)
    {
        var name = NewName.Text.Trim();
        var url = NewUrl.Text.Trim();
        if (name.Length == 0)
        {
            ShowAddError("Enter a station name.");
            NewName.Focus();
            return;
        }
        if (!StationStore.IsValidUrl(url))
        {
            ShowAddError("Enter a valid HTTP or HTTPS stream URL.");
            NewUrl.Focus();
            return;
        }
        SetPlaying(false);
        _stations.Add(new Station { Name = name, Genre = "Custom", Url = url });
        NumberStations();
        StationList.SelectedIndex = _stations.Count - 1;
        StationList.ScrollIntoView(StationList.SelectedItem);
        NewName.Clear();
        NewUrl.Clear();
        AddPanel.Visibility = Visibility.Collapsed;
        AddError.Visibility = Visibility.Collapsed;
        RefreshStation();
        Persist();
    }

    private void ShowAddError(string message)
    {
        AddError.Text = message;
        AddError.Visibility = Visibility.Visible;
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed && e.ClickCount == 1)
            DragMove();
    }

    private void Mode_Click(object sender, RoutedEventArgs e)
    {
        _settings.Visualization = (string)((Button)sender).Content;
        ApplyVisualization();
        Persist();
    }

    private void ApplyVisualization()
    {
        if (_settings.Visualization is not ("Oscilloscope" or "Waterfall" or "Terrain" or "Neo" or "None"))
            _settings.Visualization = "Spectrum";
        Spectrum.Mode = _settings.Visualization;
        if (_radio != null) _radio.Visualize = Spectrum.Mode != "None";
        AutomationProperties.SetName(Spectrum, Spectrum.Mode);
        foreach (Button button in Modes.Children)
        {
            bool selected = (string)button.Content == Spectrum.Mode;
            button.Background = selected ? PlayIdle : Ink("17251C");
            button.BorderBrush = selected ? Accent : Ink("2C4032");
            button.Foreground = selected ? Accent : NormalText;
            AutomationProperties.SetItemStatus(button, selected ? "Selected" : "");
        }
        Spectrum.InvalidateVisual();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        if (SettingsPanel.IsVisible) CloseSettings();
        else
        {
            SettingsPanel.Visibility = Visibility.Visible;
            InactiveSlider.Focus();
        }
    }

    private void CloseSettings()
    {
        if (SettingsPanel.Visibility != Visibility.Visible) return;
        SettingsPanel.Visibility = Visibility.Collapsed;
        SettingsButton.Focus();
        Persist();
    }

    private void UpdateEffects()
    {
        _settings.InactiveOpacity = (int)Math.Round(InactiveSlider.Value);
        _settings.BassBoost = (int)Math.Round(BassSlider.Value);
        OpacityLabel.Text = $"{_settings.InactiveOpacity}%";
        BassLabel.Text = _settings.BassBoost == 0 ? "Off" : $"+{_settings.BassBoost} dB";
        if (_radio != null) _radio.BassBoost = _settings.BassBoost;
        Opacity = IsActive ? 1 : _settings.InactiveOpacity / 100.0;
    }
    private void Pin_Click(object sender, RoutedEventArgs e)
    {
        Topmost = !Topmost;
        UpdatePin();
        Persist();
    }

    private void UpdatePin()
    {
        PinButton.Content = "\uE718";
        PinButton.Foreground = Topmost ? Brushes.Black : NormalText;
        if (Topmost)
        {
            PinButton.Background = Accent;
            PinButton.BorderBrush = Accent;
        }
        else
        {
            PinButton.ClearValue(Control.BackgroundProperty);
            PinButton.ClearValue(Control.BorderBrushProperty);
        }
        PinButton.ToolTip = Topmost ? "Always on top: on" : "Always on top: off";
        AutomationProperties.SetName(PinButton, Topmost ? "Turn off always on top" : "Turn on always on top");
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}












