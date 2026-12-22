# INDEX — selex-translate

File registry for the Windows `Selex` selection translator (`.NET 10` + WinForms + WebView2).

| Area | Files | Purpose |
|---|---|---|
| Solution & CI | `Selex.sln`, `.github/workflows/ci.yml`, `.gitignore`, `LICENSE` | Solution file, Windows build/test/publish workflow, ignore rules, and MIT license |
| Core (`src/Selex.Core/`) | `HotkeyChord.cs`, `Settings.cs`, `SettingsStore.cs`, `LanguageCatalog` (in `Settings.cs`) | Hotkey parsing/validation, language catalog, normalized settings, atomic JSON persistence |
| Core (`src/Selex.Core/`) | `TranslationUrlBuilder.cs`, `AutoScrollScript.cs` | Official Google Translate / DeepL Web URL encoding and non-destructive auto-scroll / Esc scripts |
| Core (`src/Selex.Core/`) | `Geometry.cs`, `PopupPlacement.cs` | Multi-monitor, negative-coordinate-safe cursor pop-up placement |
| Core (`src/Selex.Core/`) | `Ports.cs`, `TerminalDetector.cs`, `SelectionCapture.cs`, `LookupOrchestrator.cs` | OS port interfaces, terminal detection, sentinel clipboard capture state machine, lookup orchestration |
| App (`src/Selex.App/`) | `Program.cs`, `TrayApplicationContext.cs`, `app.manifest`, `Selex.App.csproj` | Single-instance entry point, tray icon lifecycle, WinForms high-DPI manifest |
| App UI (`src/Selex.App/Forms/`) | `PopupForm.cs`, `OptionsForm.cs` | Pre-warmed frameless WebView2 pop-up and Everything-style Options dialog |
| App Platform (`src/Selex.App/Platform/`) | `NativeMethods.cs`, `UiAutomationSelectionReader.cs`, `Win32ClipboardAccess.cs`, `Win32KeystrokeSender.cs`, `Win32ForegroundWindowInspector.cs`, `Win32HotkeyService.cs`, `Win32CursorScreenProvider.cs`, `RegistryStartupService.cs`, `TrayIconFactory.cs` | Win32 P/Invoke adapters, UI Automation reader, terminal-safe SendInput, hotkey listener, startup registration, generated tray icon |
| Tests (`tests/Selex.Tests/`) | `HotkeyChordTests.cs`, `SettingsStoreTests.cs`, `TranslationUrlBuilderTests.cs`, `AutoScrollScriptTests.cs`, `PopupPlacementTests.cs`, `TerminalDetectorTests.cs`, `SelectionCaptureTests.cs`, `LookupOrchestratorTests.cs` | xUnit unit test suite (84 tests) covering all core logic and edge cases |
| Meta | `README.md`, `INDEX.md`, `LOG.md` | Public documentation, file registry, and chronological project log |

**Next free numbered doc/script slot:** `01`.
