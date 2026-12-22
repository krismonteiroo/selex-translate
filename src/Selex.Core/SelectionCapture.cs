namespace Selex.Core;

public sealed class SelectionCapture : ISelectionCapture
{
    public const int MaxPollAttempts = 20;
    public const int FallbackPollAttempts = 10;
    public static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(15);
    public static readonly TimeSpan SentinelSettleDelay = TimeSpan.FromMilliseconds(10);

    private readonly IUiAutomationReader _uiAutomation;
    private readonly IForegroundWindowInspector _foregroundInspector;
    private readonly IClipboardAccess _clipboard;
    private readonly IKeystrokeSender _keystrokes;
    private readonly IDelayProvider _delay;
    private readonly Action<string>? _trace;
    private readonly Func<bool>? _hasRecentExternalCopy;

    public SelectionCapture(
        IUiAutomationReader uiAutomation,
        IForegroundWindowInspector foregroundInspector,
        IClipboardAccess clipboard,
        IKeystrokeSender keystrokes,
        IDelayProvider delay,
        Action<string>? trace = null,
        Func<bool>? hasRecentExternalCopy = null)
    {
        _uiAutomation = uiAutomation;
        _foregroundInspector = foregroundInspector;
        _clipboard = clipboard;
        _keystrokes = keystrokes;
        _delay = delay;
        _trace = trace;
        _hasRecentExternalCopy = hasRecentExternalCopy;
    }

    public async Task<SelectionResult> CaptureAsync(CancellationToken cancellationToken = default)
    {
        var uiaText = await _uiAutomation.TryReadSelectedTextAsync(cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(uiaText))
        {
            _trace?.Invoke($"capture src=uia len={uiaText.Trim().Length}");
            return SelectionResult.From(uiaText, SelectionSource.UiAutomation);
        }

        await _keystrokes.WaitForModifiersReleasedAsync(cancellationToken).ConfigureAwait(false);

        var foreground = _foregroundInspector.GetForegroundWindow();
        var isTerminal = TerminalDetector.IsTerminal(foreground.ProcessName, foreground.ClassName);
        var primaryShortcut = isTerminal ? CopyShortcut.CtrlShiftC : CopyShortcut.CtrlC;

        var originalSnapshot = _clipboard.CaptureSnapshot();
        var sentinel = $"__selex_sentinel_{Guid.NewGuid():N}__";

        try
        {
            _clipboard.SetText(sentinel);
            await _delay.DelayAsync(SentinelSettleDelay, cancellationToken).ConfigureAwait(false);

            var captured = await TryCopyWithShortcutAsync(primaryShortcut, sentinel, MaxPollAttempts, cancellationToken)
                .ConfigureAwait(false);
            if (captured is not null)
            {
                _trace?.Invoke($"capture src=clip shortcut={primaryShortcut} len={captured.Length} proc={foreground.ProcessName}");
                return SelectionResult.From(captured, SelectionSource.ClipboardCopy);
            }

            // On non-terminal apps (e.g., VS Code webviews/embedded terminals), retry once with
            // Ctrl+Insert, which copies without sending SIGINT or opening an external console.
            if (!isTerminal)
            {
                captured = await TryCopyWithShortcutAsync(CopyShortcut.CtrlInsert, sentinel, FallbackPollAttempts, cancellationToken)
                    .ConfigureAwait(false);
                if (captured is not null)
                {
                    _trace?.Invoke($"capture src=clip shortcut=CtrlInsert len={captured.Length} proc={foreground.ProcessName}");
                    return SelectionResult.From(captured, SelectionSource.ClipboardCopy);
                }
            }

            // Auto-copy terminals (e.g., Claude Code TUI inside VS Code) copy text on mouse
            // selection and can drop synthetic copy shortcuts. Only reuse the pre-existing
            // clipboard text if an external app updated it moments ago (never stale clipboard).
            if (_hasRecentExternalCopy?.Invoke() == true && !string.IsNullOrWhiteSpace(originalSnapshot.Text))
            {
                var recent = originalSnapshot.Text.Trim();
                _trace?.Invoke($"capture src=recent-clip len={recent.Length} proc={foreground.ProcessName}");
                return SelectionResult.From(recent, SelectionSource.RecentClipboard);
            }

            _trace?.Invoke($"capture src=none shortcut={primaryShortcut} isTerm={isTerminal} proc={foreground.ProcessName}");
            return SelectionResult.Empty;
        }
        finally
        {
            _clipboard.RestoreSnapshot(originalSnapshot);
        }
    }

    private async Task<string?> TryCopyWithShortcutAsync(
        CopyShortcut shortcut,
        string sentinel,
        int maxAttempts,
        CancellationToken cancellationToken)
    {
        _keystrokes.SendCopy(shortcut);

        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            await _delay.DelayAsync(PollInterval, cancellationToken).ConfigureAwait(false);
            var current = _clipboard.TryGetText();
            if (!string.IsNullOrWhiteSpace(current) && !string.Equals(current, sentinel, StringComparison.Ordinal))
            {
                return current.Trim();
            }
        }

        return null;
    }
}
