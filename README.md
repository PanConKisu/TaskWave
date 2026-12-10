# TaskWave

> # ✨ [TranslucentTB](https://github.com/TranslucentTB/TranslucentTB) is highly recommended! ✨
> Set it to **Clear** to see TaskWave in all its glory behind your taskbar.

An audio visualizer that lives behind the Windows taskbar.

A silly idea I had years ago, finally turned into real code.

## Download

Get `TaskWave-Setup-<version>.exe` from the [releases](https://github.com/PanConKisu/TaskWave/releases)
page and run it. It installs into `C:\Program Files\Kiisum!\TaskWave` and already includes .NET.
There is also a portable zip that needs no installation.

The installer is not code-signed, so Windows SmartScreen may warn you: **More info → Run anyway**.

## Usage

Open TaskWave. A tray icon appears:

- **Left click:** settings
- **Right click:** pause or exit

The settings window only shows the options that apply to the selected style and color mode. Right click a slider to reset it.
Colors can be semi-transparent (Opacity in the color picker). The tray icon can be colorful, white or black.

**Priority mode** keeps TaskWave drawing at all times: it never sleeps, ignores fullscreen apps and taskbar
changes from tools like Windhawk, and asks Windows not to throttle it. It uses a bit more CPU.

Settings are saved to `%APPDATA%\Kiisum!\TaskWave\settings.json`.

## Styles

| Style | Description |
| --- | --- |
| Bars | Frequency spectrum bars |
| Mountain | Filled, smooth spectrum |
| Wave | Oscilloscope line |
| Waveform | Oscilloscope with an adjustable number of samples |
| Scrolling waveform | Audio history sliding to the left (2 to 60 s) |

## Color by audio level

With **Color mode → By audio level** you pick three colors and the level (% of the maximum
height) where each one takes over, with a gradient in between. In the scrolling waveform each
section keeps the color of its loudness. In the other styles the color depends on height.

## Seeing it clearly behind the taskbar

The Windows 11 taskbar has an acrylic background that blurs whatever is behind it, so you only
see a color tint. A transparent taskbar is needed, for example with
[TranslucentTB](https://github.com/TranslucentTB/TranslucentTB) (free, Microsoft Store) in
**Clear** mode.

Without installing anything: **Position → On top (translucent)**. Clicks still go through.

If the height is larger than the taskbar, the overflow is drawn over your windows (without
blocking clicks).

## Building

Requires the .NET 10 SDK. Close the app before building.

```powershell
dotnet publish TaskWave.csproj -c Release -o dist
```

`TaskWave.exe --demo` uses a fake signal, so you can test without playing anything.

## Code

| File | Purpose |
| --- | --- |
| `src/AudioCapture.cs` | Captures system audio (WASAPI loopback) |
| `src/SpectrumAnalyzer.cs` | FFT, frequency bands and smoothing |
| `src/OverlayWindow.cs` | Transparent, click-through window under the taskbar |
| `src/Renderer.cs` | Drawing for every style and color mode |
| `src/WaveHistory.cs` | Up to 60 s of history for the scrolling waveform |
| `src/Visualizer.cs` | Main loop; sleeps when there is no sound |
| `src/SettingsForm.cs` | Settings window |
