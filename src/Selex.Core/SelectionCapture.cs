namespace Selex.Core;

public sealed class SelectionCapture : ISelectionCapture
{
    public const int MaxPollAttempts = 10;
    public static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(15);

    private readonly IUiAutomationReader _uiAutomation;
    private readonly IForegroundWindowInspector _foregroundInspector;
    private readonly IClipboardAccess _clipboard;
    private readonly IKeystrokeSender _keystrokes;
    private readonly IDelayProvider _delay;

    public SelectionCapture(
        IUiAutomationReader uiAutomation,
        IForegroundWindowInspector foregroundInspector,
        IClipboardAccess clipboard,
        IKeystrokeSender keystrokes,
        IDelayProvider delay)
    {
        _uiAutomation = uiAutomation;
        _foregroundInspector = foregroundInspector;
        _clipboard = clipboard;
        _keystrokes = keystrokes;
        _delay = delay;
    }

    public async Task<SelectionResult> CaptureAsync(CancellationToken cancellationToken = default)
    {
        var uiaText = await _uiAutomation.TryReadSelectedTextAsync(cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(uiaText))
        {
            return SelectionResult.From(uiaText, SelectionSource.UiAutomation);
        }

        await _keystrokes.WaitForModifiersReleasedAsync(cancellationToken).ConfigureAwait(false);

        var foreground = _foregroundInspector.GetForegroundWindow();
        var shortcut = TerminalDetector.IsTerminal(foreground.ProcessName, foreground.ClassName)
            ? CopyShortcut.CtrlShiftC
            : CopyShortcut.CtrlC;

        var originalSnapshot = _clipboard.CaptureSnapshot();
        var sentinel = $"__selex_sentinel_{Guid.NewGuid():N}__";

        try
        {
            _clipboard.SetText(sentinel);
            _keystrokes.SendCopy(shortcut);

            for (var attempt = 0; attempt < MaxPollAttempts; attempt++)
            {
                await _delay.DelayAsync(PollInterval, cancellationToken).ConfigureAwait(false);
                var current = _clipboard.TryGetText();
                if (!string.IsNullOrEmpty(current) && !string.Equals(current, sentinel, StringComparison.Ordinal))
                {
                    return SelectionResult.From(current, SelectionSource.ClipboardCopy);
                }
            }

            return SelectionResult.Empty;
        }
        finally
        {
            _clipboard.RestoreSnapshot(originalSnapshot);
        }
    }
}
