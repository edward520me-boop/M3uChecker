# M3U Checker

English | [中文](Readme.md)

A WPF-based M3U/M3U8/IPTV playlist checker that concurrently validates IPTV channel availability and provides real-time video stream preview.

---

## Screenshots

### Main Window (Initial State)
![Main Window](docs/screenshot-main.png)

### Playlist Loaded
![Channels Loaded](docs/screenshot-loaded.png)

### Check Results
![Check Results](docs/screenshot-checking.png)

---

## Features

- **Multiple Sources**: Load playlists from local files (`.m3u` / `.m3u8`) or remote URLs
- **Concurrent Validation**: Validates channels using HTTP GET + TCP fallback with configurable concurrency (default 20 threads)
- **Real-time Status**: Instantly updates each channel's status (Online / Offline / Timeout / Unreachable) as checks complete
- **Progress Display**: Live progress bar and status bar showing check progress and statistics (Total / Online / Offline)
- **Advanced Filtering**: Filter by status (All / Online / Offline / Unchecked) and keyword search by channel name
- **Configurable Parameters**: Customize timeout (seconds), retry count, and max concurrent threads
- **Interruptible Check**: Stop an ongoing check at any time
- **Video Preview**: Built-in LibVLC player — preview selected channel streams directly in the right panel
- **Drag-and-Drop Sorting**: Reorder channels manually by dragging rows; restore original order with one click
- **Batch Selection**: Select All / Deselect All, or run checks only on selected channels
- **Export Online Channels**: Save all online channels to a new M3U file with one click
- **Chinese / English UI**: Automatically matches the system language on startup; switch at any time via the sidebar button
- **MVVM Architecture**: Built on CommunityToolkit.Mvvm — responsive data binding, UI never freezes

---

## Requirements

| Item | Requirement |
|------|-------------|
| OS | Windows 10 / 11 (x64 or x86) |
| .NET Runtime | .NET 10 (bundled in the installer — no separate install needed) |

> To build from source, install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

---

## Installation

Download the zip for your architecture from the [Releases](../../releases) page:

| File | Description |
|------|-------------|
| `M3uChecker-*-win-x64.zip` | Windows 64-bit (recommended) |
| `M3uChecker-*-win-x86.zip` | Windows 32-bit |

Extract and run `M3uChecker.exe` directly — no installation required. The .NET 10 runtime and LibVLC libraries are bundled inside.

---

## Usage

### Loading a Playlist

**Option 1: Local File**
1. Click **Open M3U** in the sidebar or **Browse** in the toolbar, then select a `.m3u` / `.m3u8` file
2. Click **Load** to parse the channel list

**Option 2: Remote URL**
1. Paste the playlist URL into the URL input field on the right
2. Click **Load URL** to download and parse it

### Checking Channels

- **Check All**: Validate all loaded channels
- **Check Selected**: Only validate checked channels (use the checkbox column to select)
- **Stop**: Interrupt an in-progress check at any time

### Configuring Check Parameters

Adjust the settings in the **Check Settings** bar:
- **Timeout (s)**: Connection timeout per channel (default: 2 seconds)
- **Retries**: Number of retry attempts on failure (default: 1)
- **Threads**: Maximum concurrent check threads (default: 20)

### Filtering & Searching

- Use the **Search** box to filter channels by name keyword
- Click **All / Online / Offline / Unchecked** to filter by status

### Previewing a Stream

1. Select a channel in the list by clicking on it
2. Click the **Play** button in the right panel
3. The video stream will play in the built-in player

### Saving Online Channels

Click **Save Online** in the sidebar, choose a file path, and all channels with **Online** status will be exported to a new M3U file.

---

## Build from Source

```bash
# Clone the repository
git clone https://github.com/your-username/M3uChecker.git
cd M3uChecker

# Restore dependencies
dotnet restore M3uChecker/M3uChecker.csproj

# Run in debug mode
dotnet run --project M3uChecker/M3uChecker.csproj

# Publish (self-contained, x64)
dotnet publish M3uChecker/M3uChecker.csproj -c Release -r win-x64 --self-contained -o publish/x64
```

---

## Tech Stack

| Component | Version | Purpose |
|-----------|---------|---------|
| .NET / WPF | .NET 10 | UI Framework |
| CommunityToolkit.Mvvm | 8.4.0 | MVVM Binding |
| LibVLCSharp | 3.9.4 | Video Playback |
| LibVLCSharp.WPF | 3.9.4 | WPF Video Control |
| VideoLAN.LibVLC.Windows | 3.0.21 | LibVLC Native Libraries |

---

## Project Structure

```
M3uChecker/
├── Models/             # Data models (M3uChannel, M3uPlaylist, ValidationResult)
├── Services/           # Service layer (parser, validator, player)
├── ViewModels/         # View models (MVVM)
├── Views/              # View pages
├── Helpers/            # Utilities (RelayCommand)
└── MainWindow.xaml     # Main window
```

---

## License

This project is licensed under the [Apache License](LICENSE).
