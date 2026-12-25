# 0xVOID

A compact Windows internet radio player with live track information, six color palettes and audio-reactive visuals. Tune in by station number, pin the player above other windows, or hide the visualizer for a 390 × 130 player.

<p>
  <img src="screenshots/spectrum.png" width="390" alt="Phosphor spectrum with 32 frequency bands and peak markers">
  <img src="screenshots/neo.png" width="390" alt="Neo mode with falling mirrored characters">
</p>

[Install](#install-and-run) · [Command line](#command-line) · [Shortcuts](#keyboard-shortcuts) · [Screenshots](#screenshots) · [Build](#build-a-windows-release)

## Install and run

0xVOID uses [WPF](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/) and the Windows ACM MP3 decoder. **The player runs on Windows.** Linux and macOS can build a Windows package or run it inside a Windows virtual machine.

### Windows

1. Download the project ZIP and extract it, or clone the repository.
2. Install the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10) for Windows. With WinGet, run `winget install Microsoft.DotNet.SDK.10` and open a new terminal.
3. Open the folder containing `0xVOID.csproj`. Double-click `Launch.cmd` or run the following in PowerShell.

```powershell
dotnet run
```

The first build restores NAudio from NuGet. If you already have a self-contained Windows build, extract the whole publish folder and run `0xVOID.exe` directly. No SDK is needed for that build.

### Linux

To play radio, open a Windows VM with audio output and networking enabled. Copy the project into the guest and follow the Windows steps. To build a Windows x64 package from the Linux host, install the [.NET 10 SDK for Linux](https://learn.microsoft.com/en-us/dotnet/core/install/linux), open a terminal in the project folder and run:

```bash
dotnet publish 0xVOID.csproj -c Release -r win-x64 --self-contained true -p:EnableWindowsTargeting=true
```

Copy the entire `bin/Release/net10.0-windows/win-x64/publish/` directory to Windows and launch `0xVOID.exe` there.

### macOS

Use a Windows VM with sound and networking enabled for playback. On Apple silicon, use a Windows 11 Arm guest. Follow the Windows steps inside the guest, or install the [.NET 10 SDK for macOS](https://learn.microsoft.com/en-us/dotnet/core/install/macos) on the host and build for the guest from Terminal:

```bash
dotnet publish 0xVOID.csproj -c Release -r win-arm64 --self-contained true -p:EnableWindowsTargeting=true
```

Copy `bin/Release/net10.0-windows/win-arm64/publish/` to the guest and run `0xVOID.exe`. For an Intel Windows guest replace `win-arm64` with `win-x64` in both places. [Windows targeting](https://learn.microsoft.com/en-us/dotnet/core/tools/sdk-errors/netsdk1100) enables cross-compilation only. Native Linux and macOS playback is unavailable.

## Command line

Station numbers match the playlist on this computer. They start at **1**. A fresh install has nine presets. Custom stations follow in the order you add them. Run the list command to check the numbers before creating a shortcut.

```powershell
# From the source folder
.\Launch.cmd --list
.\Launch.cmd --station 2
dotnet run -- -s 03

# From a published folder
.\0xVOID.exe --list
.\0xVOID.exe --station 2
.\0xVOID.exe 2
```

| Option | Result |
| --- | --- |
| No arguments | Open the last selected station without playing. |
| `--station N`, `-s N` or `N` | Select station N and start streaming at the saved volume. Leading zeros are accepted. |
| `--list` or `-l` | Print the numbered stations and genres, then exit. |
| `--help`, `-h` or `/?` | Show usage and exit. |

For a Windows shortcut, set **Target** to a command such as `"C:\Apps\0xVOID\0xVOID.exe" --station 2`, using the actual path to the published executable. A launch opens a new player. Close the existing player first to avoid overlapping audio. Invalid arguments or out-of-range numbers exit with code 2 without tuning in.

## Keyboard shortcuts

Shortcuts apply while 0xVOID has focus. Text fields keep their standard editing keys.

| Keys | Action |
| --- | --- |
| Ctrl + Space | Play or pause. Space alone also works unless a button has focus. |
| Ctrl + S | Stop playback and cancel reconnection. |
| Ctrl + ← / → | Select the previous or next station. While playing, tune immediately. |
| Ctrl + ↑ / ↓ | Raise or lower volume by 5 percentage points. |
| Ctrl + L | Open or close the playlist. |
| ↑ / ↓, then Enter | Select a station in the focused playlist and start it. |
| Ctrl + F | Toggle the selected station’s favorite star. |
| Ctrl + N | Open the add-stream form. |
| Ctrl + P | Toggle always on top. |
| Ctrl + , | Open or close Settings. |
| Ctrl + V | Cycle Spectrum → Oscilloscope → Waterfall → Terrain → Neo → None. |
| Esc | Close Settings, the add-stream form or the playlist, one at a time. |

## Screenshots

| Oscilloscope · Cryo Drift | Waterfall · Cryo Drift |
| --- | --- |
| ![Live waveform with fading blurred echoes](screenshots/oscilloscope.png) | ![Frequency history with the newest row at the top](screenshots/waterfall.png) |
| **Compact · Solar Flare** | **Playlist · Cryo Drift** |
| ![Compact player without a visualizer](screenshots/compact.png) | ![Numbered station drawer](screenshots/playlist.png) |

<img src="screenshots/settings.png" width="390" alt="Settings with opacity, bass boost, six color swatches and six display modes">

<img src="screenshots/terrain.png" width="390" alt="Terrain with stacked frequency ridges">

Waterfall highlights transients and fades older rows. Terrain stacks 18 frequency profiles with the newest ridge in front.

Oscilloscope keeps the live waveform sharp and fades up to five blurred traces behind it in the active palette. Switching modes or stopping playback clears the echoes.

The screenshots use a local test stream called Signal Lab to drive the visualizers. It is not a bundled station.

## Listening and customization

- Double-click a station to play it. Drag the title bar or visualizer to move the window.
- Choose **+ Add Stream** and paste a direct HTTP or HTTPS MP3 stream URL. AAC, HLS, playlist files and station web pages are unsupported.
- When available, ICY metadata appears below the station name. Hover for the full text. Pause disconnects and Play returns to the live feed.
- The gear opens Settings. Choose a palette, set inactive opacity from 20% to 100%, or boost bass by up to 12 dB. **None** hides the visualizer and skips FFT analysis.
- Stations, favorites and preferences are saved in `%LOCALAPPDATA%\0xVOID\settings.json`. Close the app before backing up or restoring this file. Keep it private if stream URLs contain tokens.
- If a connection stalls, the player retries after 2, 4, 8, 16 and 32 seconds. Press Play to try again after the last failure. If a station returns an error or an access announcement, check the broadcaster’s current external-player links.

## Build a Windows release

From PowerShell in the project folder:

```powershell
dotnet build -c Release
dotnet publish 0xVOID.csproj -c Release -r win-x64 --self-contained true
```

Distribute the contents of `bin\Release\net10.0-windows\win-x64\publish\` together. The source repository includes the icon and screenshots. Generated `bin` and `obj` folders are ignored.


