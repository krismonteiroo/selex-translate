# LOG — selex-translate

## 2026-12-22 — Clean-start v0.1.0: native Windows tray translator

- **Pivot**: Replaced the earlier offline Wiktionary / VS Code prototype completely and reset the repository to a clean history suitable for public GitHub release.
- **Why**: A system-wide floating **WebView2** pop-up next to the cursor works in every Windows application (editors, browsers, PDF readers, Outlook, and terminals), avoids scraping fragile hidden endpoints, requires zero API keys, and keeps latency low without an LLM call.
- **Architecture**:
  - `src/Selex.Core` (pure `net10.0`, zero OS/UI dependencies): hotkey chord validation, settings & atomic JSON store, official Google Translate & DeepL Web URL builders, non-destructive `scrollIntoView()` and `Escape` JS helpers, multi-monitor pop-up placement, terminal detector, sentinel clipboard selection capture state machine, and lookup orchestrator.
  - `src/Selex.App` (`net10.0-windows`, WinForms + `Microsoft.Web.WebView2`): single-instance system tray shell, pre-warmed frameless pop-up next to the cursor (with Pin, Open in Browser, and Close controls), Everything-style 3-page Options dialog (`General`, `Hotkeys`, `Pop-up`), and Win32 adapters (UI Automation first, modifier-release polling, 64-bit `INPUT` struct union for `SendInput`, unconditional clipboard restore).
  - `tests/Selex.Tests` (`xUnit`): built test-first (TDD) with 84 passing unit tests covering core rules and edge cases.
- **Next steps**: Push clean initial commit when ready, test interactively across Windows Terminal / VS Code / Chrome / PDF readers, and tag `v0.1.0` to publish the single-file artifact via GitHub Actions.
