# Capstan

A Windows utility that repurposes the Caps Lock key for keyboard layout switching and adds macOS-style accent input via long-press.

## Features

- **Layout Switching**: Press Caps Lock to switch keyboard layouts — toggle between two favorites or cycle through all installed layouts
- **Accent Input**: Long-press a letter to see available accents (like macOS), then select with number keys or mouse
- **Currency Symbols**: Long-press $ (or £, €, ¥) to quickly access other currency symbols
- **On-screen Overlay**: Shows current layout when switching and accent options when long-pressing
- **Shift for Case**: Hold Shift while the accent overlay is open to toggle between lowercase and uppercase accents
- **Your Choice of Features**: Turn Caps Lock switching off to use Capstan for accents only, and set your own cycle order
- **Background Operation**: Runs quietly in the system tray

## Installation

### Microsoft Store (Recommended)

Get Capstan from the Microsoft Store. It updates automatically and can start with Windows.

### Portable download

1. Go to the [Releases](https://github.com/ciscoriordan/capstan/releases) page
2. Download the latest `Capstan-vX.X.X-win-x64.zip` file
3. Extract to a folder of your choice (e.g., `C:\Capstan`)
4. Run `Capstan.exe`
5. (Optional) Enable "Run at Windows startup" in the app settings

No .NET installation required — everything is included.

## Building from Source

### Prerequisites

- Visual Studio 2022 with ".NET desktop development" workload
- .NET 8.0 SDK

### Steps

1. Clone the repository:
   ```
   git clone https://github.com/ciscoriordan/capstan.git
   ```

2. Open `Capstan.sln` in Visual Studio 2022

3. Build and run:
   - Press `F5` to build and run in debug mode, or
   - Select **Build → Publish** to create a release package

### Creating a Release Package

```powershell
dotnet publish Capstan.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish
```

Zip the `publish` folder for distribution.

### Microsoft Store package

`packaging/build-msix.ps1` builds an MSIX bundle (x64 and arm64). The GitHub Actions **Build** workflow runs it on every push, and on a `v*` tag it also publishes the portable zip as a GitHub release. See [store/PARTNER_CENTER.md](store/PARTNER_CENTER.md) for the Store submission steps.

## Usage

### Layout Switching

1. Run Capstan
2. Choose your switching mode:
   - **Toggle between two favorites**: Select your two preferred layouts from the dropdowns — Caps Lock switches between just these two
   - **Cycle through all layouts**: Caps Lock cycles through all keyboard layouts you have installed in Windows, in the order you set with the arrow buttons
3. Click "Hide to Background"
4. Press **Caps Lock** to switch layouts

### Accent Input

1. Enable "Long-press for accents" in settings
2. In any text field, hold down a letter (e.g., `e`)
3. After a moment, the accent overlay appears
4. Select an accent by:
   - Pressing a number key (1-9)
   - Clicking with the mouse
   - Using arrow keys and Enter
5. Hold **Shift** to see uppercase variants

### Supported Characters

- **Vowels**: a, e, i, o, u, y (and uppercase)
- **Consonants**: c, n, s, z, l, d, t (and uppercase)
- **Punctuation**: ? ! " ' -
- **Currency**: $ € £ ¥ ¢ ₹ ₽ ₩ ₪ ₿
- **Greek & Cyrillic**: Common accented variants

## Notes

- Caps Lock no longer toggles capitalization — use Shift for capitals, or press **Shift+Caps Lock** to turn real Caps Lock on or off
- Only want accents? Untick "Use Caps Lock to switch keyboard layouts" and Caps Lock works normally
- The app runs in the background after hiding
- Right-click the system tray icon to access settings or exit
- Settings are preserved between sessions

## Troubleshooting

**The overlay doesn't appear**: Make sure "Long-press for accents" is enabled in settings.

**Layouts aren't switching**: Ensure you have at least two keyboard layouts installed in Windows Settings.

**App won't start**: Make sure you extracted all files from the zip, not just the .exe.

**App crashes or behaves unexpectedly**: Check `%LOCALAPPDATA%\Capstan\capstan.log` for error details. The log file is automatically kept under 1MB.

## Logging

Capstan writes diagnostic information to `%LOCALAPPDATA%\Capstan\capstan.log`. This log:
- Records app startup, shutdown, and errors, never what you type
- Helps diagnose crashes and unexpected behavior
- Automatically resets when it exceeds 1MB
- Can be safely deleted if not needed

## Privacy

Capstan never records keystrokes and makes no network connections. See [PRIVACY.md](PRIVACY.md).
