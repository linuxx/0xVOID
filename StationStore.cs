using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace _0xVOID;

public sealed class Station : INotifyPropertyChanged
{
    private bool _favorite;
    private int _position;
    public string Name { get; set; } = "";
    public string Genre { get; set; } = "";
    public string Url { get; set; } = "";

    public bool Favorite
    {
        get => _favorite;
        set
        {
            if (_favorite == value) return;
            _favorite = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FavoriteGlyph));
        }
    }

    [JsonIgnore]
    public string FavoriteGlyph => Favorite ? "★" : "";

    [JsonIgnore]
    public int Position
    {
        get => _position;
        set
        {
            if (_position == value) return;
            _position = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(PositionText));
        }
    }

    [JsonIgnore]
    public string PositionText => Position.ToString("00");

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class AppSettings
{
    public List<Station> Stations { get; set; } = new();
    public int Volume { get; set; } = 68;
    public int SelectedIndex { get; set; }

    public string Visualization { get; set; } = "Spectrum";
    public string Theme { get; set; } = "Phosphor";
    public int InactiveOpacity { get; set; } = 100;
    public int BassBoost { get; set; }
    public bool AlwaysOnTop { get; set; }
}

public static class StationStore
{
    private static readonly string DirectoryPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "0xVOID");
    private static readonly string FilePath = Path.Combine(DirectoryPath, "settings.json");
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static bool IsValidUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && !string.IsNullOrWhiteSpace(uri.Host);

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Options);
                if (settings?.Stations is { Count: > 0 })
                {
                    settings.Stations = settings.Stations
                        .Where(s => s is not null && !string.IsNullOrWhiteSpace(s.Name) && IsValidUrl(s.Url))
                        .ToList();
                    if (settings.Stations.Count > 0)
                    {
                        var replacements = Presets()
                            .Where(p => p.Url.EndsWith("-128-mp3", StringComparison.Ordinal))
                            .ToDictionary(p => p.Url[..^8], p => p.Url);
                        foreach (var station in settings.Stations)
                        {
                            if (station.Url == "https://streaming.hotmixradio.com/hotmix-lofi-en-mp3?provider=radiobrowser")
                            {
                                station.Url = "https://stream.laut.fm/lofi";
                                if (station.Name == "Hotmix Lo-Fi") station.Name = "laut.fm Lofi";
                            }
                            if (replacements.TryGetValue(station.Url, out var url))
                                station.Url = url;
                        }
                        // Append missing presets so existing numbers and favorites survive upgrades.
                        var known = settings.Stations.Select(s => s.Url).ToHashSet(StringComparer.Ordinal);
                        foreach (var preset in Presets())
                        {
                            if (known.Add(preset.Url))
                                settings.Stations.Add(preset);
                        }
                        return settings;
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Recover to the starter library if preferences cannot be read.
        }
        return new AppSettings { Stations = Presets() };
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
            File.Move(temp, FilePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Playback remains usable even if preferences cannot be written.
        }
    }

    // Keep the original station numbering stable across platforms.
    private static List<Station> Presets() => new()
    {
        new() { Name = "SomaFM DEF CON Radio", Genre = "Underground electronic", Url = "https://ice.somafm.com/defcon-128-mp3" },
        new() { Name = "SomaFM Groove Salad", Genre = "Chillout", Url = "https://ice.somafm.com/groovesalad-128-mp3" },
        new() { Name = "laut.fm Lofi", Genre = "Lo-fi beats", Url = "https://stream.laut.fm/lofi" },
        new() { Name = "SomaFM Beat Blender", Genre = "Downtempo", Url = "https://ice.somafm.com/beatblender-128-mp3" },
        new() { Name = "SomaFM Fluid", Genre = "Electronic beats", Url = "https://ice.somafm.com/fluid-128-mp3" },
        new() { Name = "FreeCodeCamp Radio", Genre = "Focus music", Url = "https://coderadio-admin-v2.freecodecamp.org/listen/coderadio/radio.mp3" },
        new() { Name = "SomaFM Vaporwaves", Genre = "Vaporwave", Url = "https://ice.somafm.com/vaporwaves-128-mp3" },
        new() { Name = "SomaFM The Trip", Genre = "Progressive", Url = "https://ice.somafm.com/thetrip-128-mp3" },
        new() { Name = "SomaFM Space Station", Genre = "Ambient", Url = "https://ice.somafm.com/spacestation-128-mp3" },
        new() { Name = "SomaFM Groove Salad Classic", Genre = "Classic chillout", Url = "https://ice.somafm.com/gsclassic-128-mp3" },
        new() { Name = "SomaFM Groove Salad 2", Genre = "Chillout", Url = "https://ice.somafm.com/groovesalad2-256-mp3" },
        new() { Name = "SomaFM Lush", Genre = "Vocal electronica", Url = "https://ice.somafm.com/lush-128-mp3" },
        new() { Name = "SomaFM cliqhop idm", Genre = "IDM", Url = "https://ice.somafm.com/cliqhop-256-mp3" },
        new() { Name = "SomaFM Dub Step Beyond", Genre = "Dubstep", Url = "https://ice.somafm.com/dubstep-256-mp3" },
        new() { Name = "SomaFM Digitalis", Genre = "Electronic rock", Url = "https://ice.somafm.com/digitalis-256-mp3" },
        new() { Name = "SomaFM Deep Space One", Genre = "Space ambient", Url = "https://ice.somafm.com/deepspaceone-128-mp3" },
        new() { Name = "SomaFM The Dark Zone", Genre = "Dark ambient", Url = "https://ice.somafm.com/darkzone-256-mp3" },
        new() { Name = "SomaFM Drone Zone", Genre = "Ambient drone", Url = "https://ice.somafm.com/dronezone-256-mp3" },
        new() { Name = "SomaFM Synphaera Radio", Genre = "Space music", Url = "https://ice.somafm.com/synphaera-256-mp3" },
        new() { Name = "SomaFM Mission Control", Genre = "Ambient and NASA", Url = "https://ice.somafm.com/missioncontrol-128-mp3" },
        new() { Name = "SomaFM Underground 80s", Genre = "Synthpop", Url = "https://ice.somafm.com/u80s-256-mp3" },
        new() { Name = "SomaFM PopTron", Genre = "Electropop", Url = "https://ice.somafm.com/poptron-128-mp3" },
        new() { Name = "SomaFM Secret Agent", Genre = "Spy lounge", Url = "https://ice.somafm.com/secretagent-128-mp3" },
        new() { Name = "SomaFM Sonic Universe", Genre = "Nu jazz", Url = "https://ice.somafm.com/sonicuniverse-256-mp3" },
        new() { Name = "SomaFM Suburbs of Goa", Genre = "Asian fusion", Url = "https://ice.somafm.com/suburbsofgoa-128-mp3" },
        new() { Name = "SomaFM Indie Pop Rocks!", Genre = "Indie rock", Url = "https://ice.somafm.com/indiepop-128-mp3" },
        new() { Name = "SomaFM Metal Detector", Genre = "Metal", Url = "https://ice.somafm.com/metal-128-mp3" },
        new() { Name = "SomaFM Heavyweight Reggae", Genre = "Reggae", Url = "https://ice.somafm.com/reggae-256-mp3" },
        new() { Name = "SomaFM Seven Inch Soul", Genre = "Vintage soul", Url = "https://ice.somafm.com/7soul-128-mp3" },
        new() { Name = "Liberty Lo-fi Beats", Genre = "Lo-fi", Url = "http://65.108.98.93:8341/stream" },
        new() { Name = "Radio Psybr Lo Fi", Genre = "Lo-fi", Url = "http://psybrazil.com.br:8000/lofi" },
        new() { Name = "Sitio Lounge", Genre = "Lounge", Url = "http://a12.asurahosting.com:7800/radio.mp3" },
        new() { Name = "Ambient Sleeping Pill", Genre = "Ambient", Url = "https://radio.stereoscenic.com:443/asp-s" },
        new() { Name = "Psyndora Chillout", Genre = "Chillout", Url = "http://cast.magicstreams.gr:9125/stream" },
        new() { Name = "psyradio * fm - chillout", Genre = "Chillout", Url = "http://65.109.32.21:8020/stream" },
        new() { Name = "1Mix Radio Trance Stream", Genre = "Trance", Url = "http://51.15.177.152:8000/320b" },
        new() { Name = "TRANCE - EDM - AH.FM", Genre = "Trance", Url = "http://nl.ah.fm:8000/live" },
        new() { Name = "Psyndora Psytrance", Genre = "Psytrance", Url = "http://cast.magicstreams.gr:9111/stream" },
        new() { Name = "DnBRadio.com", Genre = "Drum and bass", Url = "http://144.76.61.16:8000/dnbradio_main.mp3" },
        new() { Name = "Energy1058", Genre = "Drum and bass", Url = "http://176.9.104.253:8590/stream" },
    };
}





