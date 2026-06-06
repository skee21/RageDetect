# RageDetect

A lightweight Windows system tray application that monitors your microphone volume in real time and warns you when you get too loud. Built with .NET 10 and WASAPI via NAudio.

## Download

Pre-built binaries are available on the [Releases](https://github.com/skee21/RageDetect/releases) page. Download `RageDetect.exe` and run it directly. Requires the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## First Launch

On the first run, RageDetect opens a calibration wizard:

1. **Step 1** -- Read the displayed sentence at your normal, conversational volume. Click "Start Recording" and speak for up to 10 seconds. You can click "Finish Early" once you are done.
2. **Step 2** -- Repeat the same sentence loudly (shouting tone). Same process as above.
- Keep in mind that the loudness threshold depends on what you feed the program. So it will only warn you if your voice gets close to your loud reading.

RageDetect calculates a threshold from these two readings and saves it to `calibration.json` next to the executable. Subsequent launches skip calibration entirely. It is recommended it keep the exe in a seperate folder as it will create some config files next to it.

To recalibrate, delete `calibration.json` and relaunch the application.

## Usage

Once calibrated, RageDetect sits in the system tray with no visible window. A small overlay dot appears on your screen:

| Dot Color | Meaning |
|---|---|
| Green | Normal audio detected |
| Red (blinking) | Volume exceeds the loud threshold |
| Gray | Silence or microphone not available |

Right-click the tray icon to access the context menu:

- **Pause / Resume** -- Temporarily stops audio monitoring and hides the overlay dot. Click again to resume.
- **Relocate** -- Opens a submenu with six position options: Top Left, Top Center, Top Right, Bottom Left, Bottom Center, Bottom Right. Your selection is saved to `settings.json` and persists across launches.
- **Exit** -- Shuts down the application and releases all resources.

The overlay dot is click-through and will not interfere with full-screen applications or games.

## Building From Source

Prerequisites:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Windows 10 or later

```bash
git clone https://github.com/skee21/RageDetect.git
cd RageDetect
dotnet build
```

To produce a single-file executable:

```bash
dotnet publish -c Release
```

The output will be at `bin/Release/net10.0-windows/win-x64/publish/RageDetect.exe`.

## Contributing

1. Fork the repository.
2. Create a feature branch: `git checkout -b feature/your-feature`.
3. Commit your changes: `git commit -m "Add your feature"`.
4. Push to the branch: `git push origin feature/your-feature`.
5. Open a pull request against `main`.

Contributions are appreciated.
