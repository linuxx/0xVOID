using System.Globalization;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Avalonia.Styling;

namespace _0xVOID;

public sealed class App : Application
{
    internal static string PlayerVersion => typeof(App).Assembly.GetName().Version!.ToString();

    private const string Usage = """
        0xVOID [--station N | -s N | N]
        0xVOID --list
        0xVOID --help

        N is the playlist number, starting at 1. With no arguments the player opens idle.
        """;

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(uint processId);

    internal static int ParseStation(string[] args, int count)
    {
        if (args.Length == 0) return 0;
        var token = args switch
        {
            [string n] => n,
            ["--station" or "-s", string n] => n,
            _ => null
        };
        return int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out int number)
            && number >= 1 && number <= count ? number : -1;
    }

    private static AppSettings settings = null!;
    private static int station;

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length > 0 && OperatingSystem.IsWindows()) AttachConsole(uint.MaxValue);
        if (args is ["--help" or "-h" or "/?"]) { Console.WriteLine(Usage); return 0; }
        settings = StationStore.Load();
        if (args is ["--list" or "-l"])
        {
            for (int i = 0; i < settings.Stations.Count; i++)
                Console.WriteLine($"{i + 1:00}  {settings.Stations[i].Name}  ({settings.Stations[i].Genre})");
            return 0;
        }
        station = ParseStation(args, settings.Stations.Count);
        if (station < 0)
        {
            Console.Error.WriteLine($"Expected a station number from 1 to {settings.Stations.Count}. Use --list to see stations.\n\n{Usage}");
            return 2;
        }
        return AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont()
            .StartWithClassicDesktopLifetime(args);
    }

    public override void Initialize()
    {
        RequestedThemeVariant = ThemeVariant.Dark;
        Styles.Add(new FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow(settings, station);
        base.OnFrameworkInitializationCompleted();
    }
}

