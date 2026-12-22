namespace Selex.Core;

public enum CopyShortcut
{
    CtrlC,
    CtrlShiftC,
    CtrlInsert,
}

public enum SelectionSource
{
    None,
    UiAutomation,
    ClipboardCopy,
    RecentClipboard,
}

public sealed record SelectionResult(string Text, SelectionSource Source)
{
    public static SelectionResult Empty { get; } = new(string.Empty, SelectionSource.None);

    public bool HasText => !string.IsNullOrWhiteSpace(Text);

    public static SelectionResult From(string text, SelectionSource source) =>
        string.IsNullOrWhiteSpace(text) ? Empty : new SelectionResult(text.Trim(), source);
}

public readonly record struct ForegroundWindowInfo(string ProcessName, string ClassName);

public sealed record ClipboardSnapshot(
    bool IsEmpty,
    string? Text,
    IReadOnlyList<string>? FileDropPaths)
{
    public static ClipboardSnapshot Empty { get; } = new(true, null, null);

    public static ClipboardSnapshot FromText(string text) => new(false, text, null);

    public static ClipboardSnapshot FromFiles(IReadOnlyList<string> paths) => new(false, null, paths);

    public bool Equals(ClipboardSnapshot? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (IsEmpty != other.IsEmpty || !string.Equals(Text, other.Text, StringComparison.Ordinal))
        {
            return false;
        }

        if (FileDropPaths is null && other.FileDropPaths is null) return true;
        if (FileDropPaths is null || other.FileDropPaths is null) return false;
        return FileDropPaths.SequenceEqual(other.FileDropPaths, StringComparer.OrdinalIgnoreCase);
    }

    public override int GetHashCode() => HashCode.Combine(IsEmpty, Text, FileDropPaths?.Count ?? 0);
}

public sealed record PopupRequest(
    string Text,
    string Url,
    ScreenRect Bounds,
    double ZoomFactor,
    TranslationEngine Engine,
    string TargetLanguage,
    bool AutoScroll,
    bool CloseOnClickOutside,
    bool CloseOnEscape,
    int AutoScrollOffsetPx = 0);

public interface IUiAutomationReader
{
    Task<string?> TryReadSelectedTextAsync(CancellationToken cancellationToken);
}

public interface IForegroundWindowInspector
{
    ForegroundWindowInfo GetForegroundWindow();
}

public interface IClipboardAccess
{
    ClipboardSnapshot CaptureSnapshot();
    void SetText(string text);
    string? TryGetText();
    void RestoreSnapshot(ClipboardSnapshot snapshot);
}

public interface IKeystrokeSender
{
    Task WaitForModifiersReleasedAsync(CancellationToken cancellationToken);
    void SendCopy(CopyShortcut shortcut);
}

public interface IDelayProvider
{
    Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken);
}

public interface ISelectionCapture
{
    Task<SelectionResult> CaptureAsync(CancellationToken cancellationToken = default);
}

public interface ICursorScreenProvider
{
    ScreenPoint GetCursorPosition();
    ScreenRect GetMonitorWorkArea(ScreenPoint point);
}

public interface IPopupPresenter
{
    Task ShowTranslationAsync(PopupRequest request, CancellationToken cancellationToken = default);
}

public sealed class SystemDelayProvider : IDelayProvider
{
    public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken) =>
        Task.Delay(delay, cancellationToken);
}
