<div align="center">

<img src="docs/images/logo.png" alt="KeyBridge Logo" width="132" />

# KeyBridge

![KeyBridge Banner](docs/images/banner.png)

**Instant, lightweight Windows keyboard layout converter for mistyped Arabic ↔ English text.**

[![Release](https://img.shields.io/github/v/release/MoaazBesher/keyBridge?style=flat-square&color=2563eb)](https://github.com/MoaazBesher/keyBridge/releases/latest)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011%20(x64)-0f172a?style=flat-square)](https://github.com/MoaazBesher/keyBridge/releases/latest)
[![.NET](https://img.shields.io/badge/.NET-9.0%20Windows%20Forms-512bd4?style=flat-square)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/privacy-100%25%20offline%20%26%20no%20keylogger-16a34a?style=flat-square)](#privacy--security)

[Download Latest Release](https://github.com/MoaazBesher/keyBridge/releases/latest) • [How to Use](#how-to-use) • [Shortcuts](#default-shortcuts) • [Architecture](#architecture)

</div>

---

## Why KeyBridge?

We have all typed an entire sentence in **Arabic** while the keyboard was set to **English** (or vice versa):

| Mistyped Input | Shortcut | Converted Result |
| :--- | :---: | :--- |
| `اثممخ` | `Alt + Shift` | `hello` |
| `h.d;` | `Alt + Shift` | `ازيك` |
| `sghl ugd;l` | `Alt + Shift` | `سلام عليكم` |
| `اثممخ world` *(mixed)* | `Alt + Shift` | `hello world` |

Instead of deleting and retyping everything, **KeyBridge** converts the text in-place based on **physical keyboard key positions** while preserving your clipboard, whitespace, numbers, emojis, and unaffected text.

---

## How to Use

![How KeyBridge Works](docs/images/how-it-works.png)

1. **Install & Run**:
   - Download **`KeyBridge-v1.0.0-win-x64.zip`** from the [Releases page](https://github.com/MoaazBesher/keyBridge/releases/latest).
   - Extract the ZIP and either:
     - Run **`Install-KeyBridge.ps1`** in PowerShell (installs to `%LocalAppData%\Programs\KeyBridge`, creates Start Menu / Desktop shortcuts, and optionally enables Windows Startup), **or**
     - Run **`KeyBridge.exe`** directly.
   - Look for the blue **KB** icon in your **Windows System Tray** (bottom-right near the clock).
2. **Convert Text Anywhere**:
   - Works in **Notepad, Microsoft Word, VS Code, Google Chrome, Microsoft Edge, Telegram Desktop**, and standard Windows text fields.
   - **Selected text**: Highlight any text and press **`Alt + Shift`**.
   - **Current line**: Leave the cursor on a line (with no selection) and press **`Alt + Shift`** to convert the whole line automatically.
3. **Undo Anytime**:
   - Press **`Ctrl + Alt + Z`** to revert the most recent conversion in place.
4. **Customize Settings**:
   - Double-click the **KB** tray icon or press **`Ctrl + Alt + S`** to open Settings.

---

## Default Shortcuts

| Action | Default Shortcut | Notes |
| :--- | :--- | :--- |
| **Convert Selected Text / Current Line** | `Alt + Shift` | Configurable in Settings |
| **Undo Last Conversion** | `Ctrl + Alt + Z` | In-memory only (not saved to disk) |
| **Enable / Disable KeyBridge** | `Ctrl + Alt + K` | Pause or resume conversion anytime |
| **Open Settings** | `Ctrl + Alt + S` | Also accessible from the System Tray |

> All shortcuts are fully customizable under **Settings → Keyboard Shortcuts**, with automatic conflict detection.

---

## Key Features

- **Physical-Key Mapping Engine**: Built-in `English (US)`, `English (UK)`, `Arabic (101)`, and `Arabic (102)` profiles (including Arabic multi-character keys `لا`, `لآ`, `لأ`, `لإ`), plus automatic detection of other installed Windows keyboard layouts via `ToUnicodeEx`.
- **Bidirectional Auto-Detection**: Automatically detects whether the selected text is Arabic → English or English → Arabic without altering unaffected mixed-language words.
- **Safe Clipboard Preservation**: Snapshots your existing clipboard (text, RTF, HTML, images, file drops) and restores it immediately after pasting.
- **Always-On Background Operation**: Runs silently in the System Tray with zero polling (`0.00%` idle CPU, ~`7.4 MB` Working Set / ~`15.0 MB` Private RAM), single-instance protection, and per-user Windows Startup (`HKCU\...\Run`, no admin rights required).
- **Non-Intrusive Language Handling**: Never installs or adds extra keyboard languages to Windows; switches only between layouts already installed on your PC.
- **Automatic Update Notifications**: Checks `version.json` in this repository on startup (or manually via Tray → *Check for Updates...*) and opens the GitHub Releases page when a new version is published.

---

## Performance & Resource Footprint

KeyBridge is built with native **Windows Forms + Win32 P/Invoke** (no Electron, Chromium, or background polling). Measured while running idle in the System Tray on Windows 11 x64:

![KeyBridge Resource Usage](docs/images/resource-usage.png)

| Metric | Measured Value | Notes |
| :--- | :--- | :--- |
| **Working Set RAM (Task Manager)** | **~7.4 MB** | Trimmed automatically after startup & when Settings closes |
| **Private Commit RAM** | **~15.0 MB** | Dedicated process memory |
| **Idle CPU Usage** | **0.00%** (`0 ms` / 3s) | Purely event-driven (`WM_HOTKEY` / hook); zero polling |
| **App Binary Size** | **~266 KB** | `KeyBridge.exe` + `Core` + `Windows` assemblies |

---

## Architecture

```text
KeyBridge/
├── version.json                  # Release manifest checked by the built-in updater
├── installer/
│   ├── Install-KeyBridge.ps1     # Per-user Windows installer (no admin required)
│   ├── Uninstall-KeyBridge.ps1   # Clean uninstaller
│   └── KeyBridge.iss             # Inno Setup script for single-file setup EXE
└── src/
    ├── KeyBridge.Core/           # Pure .NET 9 mapping engine, layout profiles, JSON settings, updater
    ├── KeyBridge.Windows/        # P/Invoke, global hotkeys, SendInput, clipboard, layout manager, startup
    ├── KeyBridge.App/            # Windows Forms System Tray app & 6-tab Settings UI
    └── KeyBridge.Tests/          # xUnit test suite
```

---

## Building from Source

Requires the **.NET 9 SDK** on Windows (`win-x64`):

```powershell
# Run unit & integration tests
dotnet test KeyBridge.sln -c Release

# Publish Release build
dotnet publish src/KeyBridge.App/KeyBridge.App.csproj -c Release -r win-x64 --no-self-contained -o dist/KeyBridge
```

---

## Privacy & Security

- **100% Local**: No typed text is ever logged, stored on disk, or sent over the network.
- **No Keylogger**: Global shortcuts use Windows `RegisterHotKey` (and a modifier-only tap detector strictly for modifier-only shortcuts like `Alt + Shift` without recording characters).
- **Minimal Network**: The only network request is a lightweight read-only check against `version.json` on GitHub when update checking is enabled.
