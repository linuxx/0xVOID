# 0xVOID

A compact internet radio player for Windows, Linux and macOS with live track information, six color palettes and audio-reactive visuals. Tune in by station number, pin the player above other windows, or hide the visualizer for a compact player.

<p>
  <img src="screenshots/spectrum.png" width="390" alt="Phosphor spectrum with 32 frequency bands and peak markers">
  <img src="screenshots/neo.png" width="390" alt="Neo mode with falling mirrored characters">
</p>

[Install](#install-and-run) · [Command line](#command-line) · [Shortcuts](#keyboard-shortcuts) · [Screenshots](#screenshots) · [Build](#build-a-windows-release)

## Install and run

**0.2.1 · build 3952** uses one .NET 10 project for all three platforms. Avalonia draws the interface, NLayer decodes MP3, NAudio.Core processes the signal and SDL2 drives audio output. The self-contained builds include .NET. Source builds require the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10) and a network connection for the first NuGet restore.

### Windows

Choose `0xVOID-0.2.1.3952-win-x64.msi` for Intel or AMD processors, or `0xVOID-0.2.1.3952-win-arm64.msi` for Windows on Arm. Open the MSI to install for your account. Launch from the desktop or Start menu. For a [quiet installation](#windows-installer) use `/q`.

To run from source, open the folder containing `0xVOID.csproj` and double-click `Launch.cmd` or run `dotnet run -c Release` in PowerShell.

### Linux

Use a glibc desktop with X11 or XWayland and working audio. Choose `linux-x64` for x86_64 or `linux-arm64` for aarch64. On Ubuntu/Debian, install the desktop libraries if missing:

```bash
sudo apt update
sudo apt install libx11-6 libxext6 libxrandr2 libxrender1 libxcursor1 libxi6 libice6 libsm6 libfontconfig1 libpulse0 libicu-dev fonts-dejavu-core
```

For Debian, Ubuntu or Linux Mint, run `sudo apt install ./0xVOID-0.2.1.3952-linux-amd64.deb` from the download folder. Substitute `arm64` for `amd64` on Arm. Launch 0xVOID from the application menu.

For the portable archive, run the following from the download folder:

```bash
case "$(uname -m)" in
  x86_64) arch=x64 ;;
  aarch64) arch=arm64 ;;
esac
mkdir -p "$HOME/.local/opt"
tar -xzf "0xVOID-0.2.1.3952-linux-$arch.tar.gz" -C "$HOME/.local/opt"
"$HOME/.local/opt/0xVOID/0xVOID"
```

To run from source, install the [.NET SDK for Linux](https://learn.microsoft.com/en-us/dotnet/core/install/linux) and run `dotnet run -c Release` from the project folder. To create a portable folder for the current machine, run `sh installer/build-unix.sh`. The script prints the path to the launcher. Keep its adjacent files together.

For troubleshooting, check `echo "$DISPLAY"` in a desktop terminal, confirm PulseAudio or PipeWire Pulse is running and review the [Avalonia Linux requirements](https://docs.avaloniaui.net/docs/deployment/linux).

### macOS

Install the [.NET 10 SDK for macOS](https://learn.microsoft.com/en-us/dotnet/core/install/macos) for Apple silicon (Arm64) or Intel (x64). To start the player from source, open Terminal in the folder containing `0xVOID.csproj` and run:

```bash
dotnet run -c Release
```

To make a double-clickable application, quit the player and run:

```bash
sh installer/build-unix.sh
```

The script detects the processor, creates `0xVOID.app` in `bin/packages/osx-arm64/` or `bin/packages/osx-x64/` and prints an `open` command. Drag the app to Applications to keep it.

For a prebuilt archive, extract the `osx-arm64` (Apple silicon) or `osx-x64` (Intel) download in Finder and open `0xVOID.app`. These preview bundles have not been tested on Mac hardware or notarized. If macOS blocks a download, use the local source build above. See [Avalonia macOS deployment](https://docs.avaloniaui.net/docs/deployment/macos) for distribution signing requirements.
## Command line

Station numbers match the playlist on this computer. They start at **1**. A fresh install has 40 presets. Upgrades append missing presets after your existing entries and preserve favorites and custom stations. Run the list command to check the numbers before creating a shortcut.

```powershell
# Windows launcher
.\Launch.cmd --list
.\Launch.cmd --station 2
# From source on any supported OS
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

Shortcuts apply while 0xVOID has focus. macOS also accepts Command in place of Ctrl when the combination is available. Text fields keep their standard editing keys.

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

Oscilloscope keeps the live waveform sharp and fades up to twelve earlier traces behind it in the active palette. Switching modes or stopping playback clears the echoes.

The screenshots use a local test stream called Signal Lab to drive the visualizers. It is not a bundled station. Neo uses custom mirrored strokes so it works without Japanese fonts.

## Listening and customization

- Double-click a station to play it. Drag the title bar or visualizer to move the window.
- Choose **+ Add Stream** and paste a direct HTTP or HTTPS MP3 stream URL. AAC, HLS, playlist files and station web pages are unsupported.
- When available, ICY metadata appears below the station name. Hover for the full text. Pause disconnects and Play returns to the live feed.
- The gear opens Settings. Choose a palette, set inactive opacity from 20% to 100%, or boost bass by up to 12 dB. **None** hides the visualizer and skips FFT analysis.
- Stations, favorites and preferences live in `0xVOID/settings.json` under local application data. Windows uses `%LOCALAPPDATA%`, Linux typically uses `~/.local/share` and macOS uses `~/Library/Application Support`. Close the app before backing up or restoring this file. Keep it private if stream URLs contain tokens.
- If a connection stalls, the player retries after 2, 4, 8, 16 and 32 seconds. Press Play to try again after the last failure. If a station returns an error or an access announcement, check the broadcaster’s current external-player links.

## Build a Windows release

From PowerShell in the project folder:

```powershell
dotnet build -c Release
dotnet publish 0xVOID.csproj -c Release -r win-x64 --self-contained true
```

Distribute the contents of `bin\Release\net10.0\win-x64\publish\` together. The source repository includes the icon and screenshots. Generated `bin` and `obj` folders are ignored.



### Windows installer

Each self-contained Windows MSI installs for the current user, creates Start menu and desktop shortcuts, and leaves radio settings intact on uninstall. Double-click the installer or run the command for your processor in PowerShell.

```powershell
# Intel or AMD
msiexec.exe /i ".\0xVOID-0.2.1.3952-win-x64.msi" /q /norestart

# Windows on Arm
msiexec.exe /i ".\0xVOID-0.2.1.3952-win-arm64.msi" /q /norestart
```

To build the installer from source, use PowerShell 7 on Windows with the .NET SDK and WiX 4. Run these commands from the repository root:

```powershell
dotnet tool install wix --tool-path .\obj\tools --version 4.0.6 --allow-roll-forward
$wix = (Resolve-Path .\obj\tools\wix.exe).Path
.\installer\Build.ps1 -Arch x64 -Wix $wix
.\installer\Build.ps1 -Arch arm64 -Wix $wix
```

Both packages are in `bin\installer`. To advance the build number for both architectures, pass `-NextBuild` on the first invocation only. Windows Installer compares only the first three fields for upgrades, so install builds of the same release in ascending order.


