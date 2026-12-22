# Selex (`selex-translate`)

Select any word or phrase on Windows, press a hotkey (default **`Alt + Z`**), and read the translation in a compact pop-up right next to your cursor.

- **Works everywhere on Windows 10/11**: browsers, PDF viewers, editors, Outlook, and terminals.
- **No API keys, no accounts, no scraping**: opens the official **Google Translate** or **DeepL Web** page inside a lightweight, pre-warmed **Microsoft Edge WebView2** floating card.
- **Terminal-safe & clipboard-safe**: reads selections via Windows UI Automation first, falls back to a sentinel clipboard swap, sends `Ctrl + Shift + C` (never `Ctrl + C`) to terminal windows, and always restores your original clipboard.
- **Simple native Options dialog**: compact, Everything-style settings window for startup, translation site, languages, live hotkey recording, and pop-up geometry/zoom.

## Requirements

- Windows 10 or Windows 11 (x64)
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (already installed if you have the .NET 10 SDK)
- Microsoft Edge WebView2 Runtime (pre-installed on Windows 10/11)

## Default Controls

| Action | Control |
|---|---|
| Translate selected text | `Alt + Z` (customizable in Options) |
| Dismiss pop-up | `Esc` or click outside (unless pinned) |
| Open Options dialog | Double-click tray icon, or right-click → **Options...** |
| Pause / resume hotkey | Right-click tray icon → **Pause Hotkey** |

## Options Dialog

Open **Options...** from the system tray for three clean pages:

- **General** — start with Windows, choose **Google Translate** or **DeepL Web**, and set source/target languages.
- **Hotkeys** — click the shortcut box and press any valid key combination (requires a modifier like `Ctrl`, `Alt`, or `Shift`, or a function key `F1–F12`). Checks conflicts live against other apps.
- **Pop-up** — configure width, height, zoom level (`60%–150%`), auto-scroll to the translated answer box, and dismissal behavior.

Settings are stored locally at `%APPDATA%\selex-translate\settings.json`. WebView2 profile data is stored at `%LOCALAPPDATA%\selex-translate\webview2`.

## Auto-Scroll Behavior

When enabled, Selex injects a non-destructive `scrollIntoView()` script so the pop-up opens focused straight on the translated answer area while leaving Google Translate or DeepL branding, headers, and controls completely intact. If a site ever changes its markup, a short timeout simply falls back to displaying the unmodified page normally.

## Privacy Note

When you press the hotkey with text selected, that text is sent directly to the translation site you selected (**Google Translate** or **DeepL Web**) inside your local WebView2 session — just like opening the URL in your browser. Nothing is proxied through any third-party backend.

## Build & Test

```powershell
dotnet restore Selex.sln
dotnet build Selex.sln -c Release --no-restore
dotnet test Selex.sln -c Release --no-build --no-restore
dotnet run --project src/Selex.App/Selex.App.csproj
```

To publish a compact single-file executable (requires the .NET 10 Desktop Runtime on the target machine):

```powershell
dotnet publish src/Selex.App/Selex.App.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o artifacts/win-x64
```

## License

MIT — see [LICENSE](LICENSE).
