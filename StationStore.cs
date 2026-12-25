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

    // These are the user's existing M3U station URLs, stored as metadata.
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
        new() { Name = "SomaFM Space Station", Genre = "Ambient", Url = "https://ice.somafm.com/spacestation-128-mp3" }
    };
}





