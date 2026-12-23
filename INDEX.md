# INDEX — selex-translate

File registry for the Windows `Selex Translate` application (`.NET 10` + WinForms + WebView2).

| Area | Files | Purpose |
|---|---|---|
| Solution, Installer & CI | `Selex.sln`, `install.ps1`, `uninstall.ps1`, `.github/workflows/ci.yml`, `.gitignore`, `LICENSE` | Solution file, zero-admin Start Menu installer/uninstaller, Windows CI build/test/publish workflow, ignore rules, and MIT license |
| Core (`src/Selex.Core/`) | `HotkeyChord.cs`, `Settings.cs`, `SettingsStore.cs` | Hotkey parsing/validation, 22-language catalog, normalized settings (`AutoScrollOffsetPx`, zoom `50%–150%`), atomic JSON persistence |
| Core (`src/Selex.Core/`) | `TranslationUrlBuilder.cs`, `AutoScrollScript.cs` | Official Google Translate / DeepL Web / Yandex Translate URL builders, non-destructive `scrollIntoView()` + `BuildScrollNow()` + `Escape` JS helpers |
| Core (`src/Selex.Core/`) | `Geometry.cs`, `PopupPlacement.cs` | Multi-monitor, negative-coordinate-safe cursor pop-up placement |
| Core (`src/Selex.Core/`) | `Ports.cs`, `TerminalDetector.cs`, `SelectionCapture.cs`, `LookupOrchestrator.cs` | OS port interfaces, terminal detection, sentinel clipboard capture with `Ctrl+Insert` fallback and 8 s recent auto-copy recovery, orchestrator |
| App (`src/Selex.App/`) | `Program.cs`, `TrayApplicationContext.cs`, `app.manifest`, `app.ico`, `Resources/github-mark.png`, `Selex.App.csproj` | Single-instance entry point (second launch opens Options), tray lifecycle + 1-click Provider menu + status balloons, app icon, embedded GitHub mark |
| App UI (`src/Selex.App/Forms/`) | `PopupForm.cs`, `OptionsForm.cs` | Pre-warmed frameless WebView2 pop-up (`Pin`, `↗`, `⚙`, `×`, preview mode) and Everything-style Options dialog (live status banner, provider radio buttons, Live Preview) |
| App Platform (`src/Selex.App/Platform/`) | `NativeMethods.cs`, `UiAutomationSelectionReader.cs`, `Win32ClipboardAccess.cs`, `Win32KeystrokeSender.cs`, `Win32ForegroundWindowInspector.cs`, `Win32HotkeyService.cs`, `Win32CursorScreenProvider.cs`, `RegistryStartupService.cs`, `TrayIconFactory.cs`, `DiagnosticLog.cs` | Win32 P/Invoke adapters (`INPUT` 40-byte union, `MapVirtualKey` scan codes, stepped key hold, `WM_CLIPBOARDUPDATE` sequence tracking), UI Automation reader, startup registration, privacy-safe log |
| Tests (`tests/Selex.Tests/`) | `HotkeyChordTests.cs`, `SettingsStoreTests.cs`, `TranslationUrlBuilderTests.cs`, `AutoScrollScriptTests.cs`, `PopupPlacementTests.cs`, `TerminalDetectorTests.cs`, `SelectionCaptureTests.cs`, `LookupOrchestratorTests.cs` | xUnit unit test suite (**104 passing tests**) covering core logic and edge cases |
| Docs & Visuals | `README.md`, `INDEX.md`, `LOG.md`, `docs/images/hero-overview.png`, `docs/images/selection-flow.png`, `docs/images/options-general.png`, `docs/images/options-hotkeys.png`, `docs/images/options-popup.png`, `docs/images/live-preview.png` | Editorial README, registry, chronological log, diagrams, real Options screenshots, and side-by-side Live Preview showcase |

**Next free numbered doc/script slot:** `01`.
