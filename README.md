<h1 align="center">Selex Translate</h1>

<p align="center">
  <b>Select any word or phrase on Windows, press a hotkey, read the translation in place.</b><br>
  A lightweight Windows 10/11 system-tray app powered by Microsoft Edge WebView2 —<br>
  no API keys, no accounts, no scraping, and your clipboard always comes back intact.
</p>

<p align="center">
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2010%2F11%20x64-0078D4?logo=windows&logoColor=white">
  <img alt=".NET" src="https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white">
  <img alt="Tests" src="https://img.shields.io/badge/tests-104%20passing-1f7a3f">
  <img alt="WebView2" src="https://img.shields.io/badge/engine-Edge%20WebView2-0F766E">
  <img alt="License" src="https://img.shields.io/badge/license-MIT-444">
  <a href="https://github.com/krismonteiroo/selex-translate/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/krismonteiroo/selex-translate/actions/workflows/ci.yml/badge.svg"></a>
</p>

<p align="center">
  <img alt="Selex Translate live demo: selecting text on a Wikipedia page, pressing Alt+Z, and reading the Google Translate pop-up beside the cursor" src="docs/images/demo.gif" width="900">
</p>

---

Reading documentation, emails, or chat messages in a second language usually means
copying a phrase, switching to a browser tab, pasting it, and losing your place.
Browser extensions solve only the browser — they cannot help in a PDF viewer,
Microsoft Teams, VS Code, or a terminal.

Selex stays out of the way in the system tray until you press your shortcut. It reads
the highlighted text without disturbing your clipboard, opens a pre-warmed floating
**WebView2** card right beside your cursor with the official **Google Translate**,
**DeepL Web**, or **Yandex Translate** page, and disappears the moment you press
`Esc` or click back to work.

| | |
|---|---|
| ⚡ **Cursor-side pop-up** | Opens right beside the pointer, checks monitor working areas and negative secondary-monitor coordinates, and flips left or up near screen edges. |
| 🛡️ **Terminal-safe & clipboard-safe** | Uses UI Automation first, falls back to a sentinel clipboard swap with hardware scan codes, sends `Ctrl+Shift+C` (never `Ctrl+C`) to standalone terminals, and restores your clipboard in `finally`. |
| 🌐 **Zero keys, zero scraping** | Loads official translation URLs directly in your local Edge WebView2 profile — no hidden endpoints, no sign-ups, no API quotas. |
| ⚙️ **Everything-style Options** | Simple native 3-page settings dialog with live status banner, live hotkey conflict checking, 22 target languages, and a real-time **Live Preview** pop-up beside Options. |

## How it works

### 1 — Safe selection capture across Windows apps

Every app handles selections differently: editors expose UI Automation, browsers respond
to `Ctrl+C`, standalone terminals treat `Ctrl+C` as an interrupt signal, and terminal
UIs like Claude Code auto-copy on mouse drag while ignoring synthetic copies. Selex
handles all of them through one ordered pipeline:

<p align="center">
  <img alt="Four-step selection capture pipeline: UI Automation, sentinel clipboard copy, safe fallback, and unconditional clipboard restore" src="docs/images/selection-flow.png" width="900">
</p>

Standalone terminals (`WindowsTerminal`, `powershell`, `pwsh`, `cmd`, `mintty`,
`alacritty`, `wezterm-gui`, `conhost`, `Hyper`, `kitty`) strictly receive
`Ctrl+Shift+C`. Non-terminal apps retry once with `Ctrl+Insert` (never sending
`SIGINT`). If an auto-copy terminal updated the clipboard within the last **8 seconds**
(tracked via `WM_CLIPBOARDUPDATE` and `GetClipboardSequenceNumber`), Selex reuses that
fresh selection — stale clipboard data from earlier is never translated.

### 2 — Pick your provider and languages once

The **General** tab uses simple radio buttons to choose between **Google Translate**,
**DeepL Web**, and **Yandex Translate** (also switchable in one click from the
system-tray menu). Pick any of **22 target languages** while keeping source on
**Auto-detect**, or fix both languages explicitly.

<p align="center">
  <img alt="Selex Options General tab showing live active status banner, startup toggle, provider radio buttons, and source/target language dropdowns" src="docs/images/options-general.png" width="540">
</p>

Settings are saved atomically to `%APPDATA%\selex-translate\settings.json` and survive
restarts and updates — configure once, forget it.

### 3 — Record any shortcut with live conflict checks

Click the shortcut box on the **Hotkeys** tab and press any combination with a
modifier (`Ctrl`, `Alt`, `Shift`, or `Win`), or a function key `F1–F12`. Bare letter
keys and modifier-only keys are rejected, and availability is probed immediately via
Win32 `RegisterHotKey` so you know right away if another app holds the shortcut.

<p align="center">
  <img alt="Selex Options Hotkeys tab with live shortcut recorder and Reset to Default button" src="docs/images/options-hotkeys.png" width="540">
</p>

### 4 — Tune pop-up size, zoom, and scroll with Live Preview

Every translation site renders differently in a compact window. Click **Show Live
Preview** on the **Pop-up** tab to open a real WebView2 sample card right beside
Options. Adjusting **Width**, **Height**, **Zoom level (`50%–150%`)**, **Auto-scroll**,
or **Scroll offset (`-400` to `+400 px`)** updates the preview in real time without
reloading the page.

<p align="center">
  <img alt="Selex Options Pop-up tab beside the Live Preview card showing real-time size, zoom, and scroll offset tuning" src="docs/images/live-preview.png" width="880">
</p>

Click **Show Live Preview** again (or close Options) to dismiss the preview card.
Changing **Width**, **Height**, **Zoom**, **Auto-scroll**, or **Scroll offset**
updates the open preview in place with a short debounce; switching provider or
language reloads the sample text automatically.

The auto-scroll script is strictly **non-destructive**: it calls `scrollIntoView()`
on the answer area and applies your optional pixel offset, leaving site branding,
headers, and controls intact. If a site ever changes its markup, a 4-second timeout
simply leaves the unmodified page visible.

## Install & quick start

**Requirements:** Windows 10 or 11 (x64), [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0), and Microsoft Edge WebView2 Runtime (pre-installed on Windows 10/11).

Run `install.ps1` once (no administrator rights required) to publish a single-file
`Selex.exe` to `%LOCALAPPDATA%\SelexTranslate\` and register a **Selex Translate**
Start Menu shortcut — afterwards, just press **Win**, type **`Selex`** or
**`Translate`**, and hit Enter:

```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

To uninstall:

```powershell
powershell -ExecutionPolicy Bypass -File .\uninstall.ps1
```

*(Pass `-RemoveSettings` to also delete `%APPDATA%\selex-translate\` and WebView2 cache.)*

## Controls & privacy

| Action | Control |
|---|---|
| Translate selected text | `Alt + Z` (customizable in Options) |
| Dismiss pop-up | `Esc` (works inside WebView2 too) or click outside (unless pinned) |
| Keep pop-up open / open in browser | **`Pin`** and **`↗`** in the pop-up header |
| Open Options | Click **`⚙`** in the pop-up header, double-click the tray icon, or run **Selex** again |
| Quick-switch provider / pause | Right-click the tray icon |
| Open source repo / version | Click **GitHub** (bottom-left of Options, beside `v0.1.1`) |

Right-click the **Selex** icon in the Windows system tray (`^`) for quick access without
opening Options:

<p align="center">
  <img alt="Selex Translate system-tray menu showing Translate Selection, Provider submenu, Pause Hotkey, Options, Exit, and active vs paused icon states" src="docs/images/tray-menu.png" width="700">
</p>

**Privacy:** When you press the hotkey with text selected, that text is opened
directly in the official translation site you chose inside your local WebView2
profile (`%LOCALAPPDATA%\selex-translate\webview2`). Nothing is proxied through any
third-party server. The optional local diagnostic log
(`%LOCALAPPDATA%\selex-translate\selex.log`) records only process/window metadata,
capture method, length, and navigation status — **never** selected text or URLs.

## Build & how it is checked

`Selex.Core` (`net10.0`) has zero UI or OS dependencies, separated from the thin
WinForms/WebView2 shell (`Selex.App`) through explicit port interfaces so every rule
is unit-tested directly:

- **104 xUnit tests** covering hotkey chord parsing and validation, atomic settings
  persistence and corrupt-file recovery, URL encoding (Google, DeepL, Yandex, Unicode,
  newlines, slashes), non-destructive auto-scroll and `Escape` JS generation,
  multi-monitor negative-coordinate placement, terminal process/class detection,
  sentinel clipboard capture (including `copyOnSelection`, `Ctrl+Insert` retry,
  whitespace rejection, recent auto-copy recovery, and exception-safe restore), and
  orchestrator pause/re-entrancy guards.
- **Win32 struct layout check**: `Selex.exe --verify-structs` asserts
  `Marshal.SizeOf<INPUT>() == 40` on 64-bit Windows (`28` on 32-bit) so `SendInput`
  never fails silently.
- **Live verified** on Windows 11 across Edge, VS Code (editor + Claude Code terminal
  tab), and Microsoft Teams (`TeamsWebView`), plus restart persistence verification of
  `settings.json` and `HKCU\...\Run`.

```powershell
dotnet restore Selex.sln
dotnet build Selex.sln -c Release --no-restore
dotnet test Selex.sln -c Release --no-build --no-restore
```

## Status

Version **0.1.1** — honest caveats:

- **Windows 10/11 only** by design: global selection capture, cursor coordinates, and
  WebView2 integration are OS-specific and verified on real Windows hardware.
- **Google Translate** is the most reliable default; **DeepL Web** may require
  clearing cookies or opening a fixed source language if DeepL's client-side router or
  anti-bot checks reject a hash navigation in embedded WebView2.
- **Headers are not hidden** in WebView2: removing site logos/headers via CSS
  violates provider Terms of Service and breaks when markup changes. Use **Zoom** and
  **Scroll offset** (with **Live Preview**) to frame the answer box cleanly.
- CI workflow (`.github/workflows/ci.yml`) runs green on `windows-latest` — building,
  running all 104 tests, and uploading a single-file `Selex.exe` artifact.

## License

MIT. See [LICENSE](LICENSE).

<p align="center">
  <sub>Built by <a href="https://github.com/krismonteiroo">krismonteiroo</a>.<br>
  No API keys, no hidden scraping — just a fast native wrapper around the tools you already use.</sub>
</p>
