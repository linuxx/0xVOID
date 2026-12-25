using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;

namespace _0xVOID;

public partial class App : Application
{
    private const string Usage = """
        0xVOID [--station N | -s N | N]
        0xVOID --list
        0xVOID --help

        N is the playlist number, starting at 1. With no arguments the player opens idle.
        """;

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(uint processId);

    private void Report(string text, int code = 0)
    {
        // A WinExe does not allocate a console when launched from Explorer.
        bool attached = AttachConsole(uint.MaxValue);
        if (attached || Console.IsOutputRedirected)
        {
            Console.WriteLine(text);
        }
        else MessageBox.Show(text, "0xVOID");
        Shutdown(code);
    }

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

    private void StartPlayer(object sender, StartupEventArgs e)
    {
        if (e.Args is ["--help" or "-h" or "/?"]) { Report(Usage); return; }
        var settings = StationStore.Load();
        if (e.Args is ["--list" or "-l"])
        {
            Report(string.Join(Environment.NewLine, settings.Stations.Select((station, i) =>
                $"{i+1:00}  {station.Name}  ({station.Genre})")));
            return;
        }
        int number = ParseStation(e.Args, settings.Stations.Count);
        if (number < 0)
        {
            Report($"Expected a station number from 1 to {settings.Stations.Count}. Use --list to see stations.\n\n{Usage}", 2);
            return;
        }
        new MainWindow(settings, number).Show();
    }
}
