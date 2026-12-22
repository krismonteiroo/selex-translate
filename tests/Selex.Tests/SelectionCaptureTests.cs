using Selex.Core;

namespace Selex.Tests;

public sealed class SelectionCaptureTests
{
    private sealed class FakeUiAutomationReader(string? result) : IUiAutomationReader
    {
        public int Calls { get; private set; }

        public Task<string?> TryReadSelectedTextAsync(CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(result);
        }
    }

    private sealed class FakeForegroundInspector(ForegroundWindowInfo info) : IForegroundWindowInspector
    {
        public ForegroundWindowInfo GetForegroundWindow() => info;
    }

    private sealed class FakeClipboardAccess : IClipboardAccess
    {
        private ClipboardSnapshot _snapshot;
        public List<string> Writes { get; } = [];
        public int CaptureCalls { get; private set; }
        public int RestoreCalls { get; private set; }
        public Queue<string?> PollTexts { get; } = new();
        public ClipboardSnapshot CurrentSnapshot => _snapshot;

        public FakeClipboardAccess(ClipboardSnapshot initial) => _snapshot = initial;

        public ClipboardSnapshot CaptureSnapshot()
        {
            CaptureCalls++;
            return _snapshot;
        }

        public void SetText(string text)
        {
            Writes.Add(text);
            _snapshot = ClipboardSnapshot.FromText(text);
        }

        public string? TryGetText()
        {
            if (PollTexts.Count > 0)
            {
                var next = PollTexts.Dequeue();
                if (next is not null)
                {
                    _snapshot = ClipboardSnapshot.FromText(next);
                }
                return next;
            }

            return _snapshot.Text;
        }

        public void RestoreSnapshot(ClipboardSnapshot snapshot)
        {
            RestoreCalls++;
            _snapshot = snapshot;
        }
    }

    private sealed class FakeKeystrokeSender : IKeystrokeSender
    {
        public int WaitForReleaseCalls { get; private set; }
        public List<CopyShortcut> SentShortcuts { get; } = [];
        public Action<CopyShortcut>? OnSendCopy { get; set; }

        public Task WaitForModifiersReleasedAsync(CancellationToken cancellationToken)
        {
            WaitForReleaseCalls++;
            return Task.CompletedTask;
        }

        public void SendCopy(CopyShortcut shortcut)
        {
            SentShortcuts.Add(shortcut);
            OnSendCopy?.Invoke(shortcut);
        }
    }

    private sealed class NoOpDelayProvider : IDelayProvider
    {
        public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    [Fact]
    public async Task CaptureAsync_WhenUiAutomationReturnsText_DoesNotTouchClipboardOrKeys()
    {
        var uia = new FakeUiAutomationReader("  underfill  ");
        var fg = new FakeForegroundInspector(new ForegroundWindowInfo("chrome", "Chrome_WidgetWin_1"));
        var clipboard = new FakeClipboardAccess(ClipboardSnapshot.FromText("previous"));
        var keys = new FakeKeystrokeSender();
        var capture = new SelectionCapture(uia, fg, clipboard, keys, new NoOpDelayProvider());

        var result = await capture.CaptureAsync();

        Assert.True(result.HasText);
        Assert.Equal("underfill", result.Text);
        Assert.Equal(SelectionSource.UiAutomation, result.Source);
        Assert.Equal(0, clipboard.CaptureCalls);
        Assert.Empty(clipboard.Writes);
        Assert.Equal(0, clipboard.RestoreCalls);
        Assert.Empty(keys.SentShortcuts);
    }

    [Fact]
    public async Task CaptureAsync_StandardApp_UsesCtrlCAndRestoresOriginalClipboard()
    {
        var uia = new FakeUiAutomationReader(null);
        var fg = new FakeForegroundInspector(new ForegroundWindowInfo("chrome", "Chrome_WidgetWin_1"));
        var initial = ClipboardSnapshot.FromText("original clipboard");
        var clipboard = new FakeClipboardAccess(initial);
        var keys = new FakeKeystrokeSender
        {
            OnSendCopy = _ => clipboard.PollTexts.Enqueue("selected phrase"),
        };
        var capture = new SelectionCapture(uia, fg, clipboard, keys, new NoOpDelayProvider());

        var result = await capture.CaptureAsync();

        Assert.True(result.HasText);
        Assert.Equal("selected phrase", result.Text);
        Assert.Equal(SelectionSource.ClipboardCopy, result.Source);
        Assert.Equal(1, keys.WaitForReleaseCalls);
        Assert.Equal([CopyShortcut.CtrlC], keys.SentShortcuts);
        Assert.Equal(1, clipboard.RestoreCalls);
        Assert.Equal(initial, clipboard.CurrentSnapshot);
    }

    [Fact]
    public async Task CaptureAsync_TerminalWindow_UsesCtrlShiftCAndNeverCtrlC()
    {
        var uia = new FakeUiAutomationReader("   ");
        var fg = new FakeForegroundInspector(new ForegroundWindowInfo("WindowsTerminal", "CASCADIA_HOSTING_WINDOW_CLASS"));
        var initial = ClipboardSnapshot.FromText("old");
        var clipboard = new FakeClipboardAccess(initial);
        var keys = new FakeKeystrokeSender
        {
            OnSendCopy = _ => clipboard.PollTexts.Enqueue("terminal output"),
        };
        var capture = new SelectionCapture(uia, fg, clipboard, keys, new NoOpDelayProvider());

        var result = await capture.CaptureAsync();

        Assert.True(result.HasText);
        Assert.Equal("terminal output", result.Text);
        Assert.Equal([CopyShortcut.CtrlShiftC], keys.SentShortcuts);
        Assert.DoesNotContain(CopyShortcut.CtrlC, keys.SentShortcuts);
        Assert.Equal(1, clipboard.RestoreCalls);
        Assert.Equal(initial, clipboard.CurrentSnapshot);
    }

    [Fact]
    public async Task CaptureAsync_WhenClipboardAlreadyMatchesSelection_SentinelStillDetectsIt()
    {
        var uia = new FakeUiAutomationReader(null);
        var fg = new FakeForegroundInspector(new ForegroundWindowInfo("WindowsTerminal", "CASCADIA_HOSTING_WINDOW_CLASS"));
        var initial = ClipboardSnapshot.FromText("underfill");
        var clipboard = new FakeClipboardAccess(initial);
        var keys = new FakeKeystrokeSender
        {
            OnSendCopy = _ => clipboard.PollTexts.Enqueue("underfill"),
        };
        var capture = new SelectionCapture(uia, fg, clipboard, keys, new NoOpDelayProvider());

        var result = await capture.CaptureAsync();

        Assert.True(result.HasText);
        Assert.Equal("underfill", result.Text);
        Assert.Single(clipboard.Writes);
        Assert.StartsWith("__selex_sentinel_", clipboard.Writes[0]);
        Assert.Equal(initial, clipboard.CurrentSnapshot);
    }

    [Fact]
    public async Task CaptureAsync_StandardApp_WhenCtrlCDoesNotCopy_RetriesWithCtrlInsert()
    {
        var uia = new FakeUiAutomationReader(null);
        var fg = new FakeForegroundInspector(new ForegroundWindowInfo("Code", "Chrome_WidgetWin_1"));
        var initial = ClipboardSnapshot.FromText("original");
        var clipboard = new FakeClipboardAccess(initial);
        var keys = new FakeKeystrokeSender
        {
            OnSendCopy = shortcut =>
            {
                if (shortcut == CopyShortcut.CtrlInsert)
                {
                    clipboard.PollTexts.Enqueue("from webview");
                }
            },
        };
        var capture = new SelectionCapture(uia, fg, clipboard, keys, new NoOpDelayProvider());

        var result = await capture.CaptureAsync();

        Assert.True(result.HasText);
        Assert.Equal("from webview", result.Text);
        Assert.Equal([CopyShortcut.CtrlC, CopyShortcut.CtrlInsert], keys.SentShortcuts);
        Assert.Equal(1, clipboard.RestoreCalls);
        Assert.Equal(initial, clipboard.CurrentSnapshot);
    }

    [Fact]
    public async Task CaptureAsync_TerminalWindow_WhenNothingSelected_NeverFallsBackToCtrlC()
    {
        var uia = new FakeUiAutomationReader(null);
        var fg = new FakeForegroundInspector(new ForegroundWindowInfo("WindowsTerminal", "CASCADIA_HOSTING_WINDOW_CLASS"));
        var initial = ClipboardSnapshot.FromText("keep");
        var clipboard = new FakeClipboardAccess(initial);
        var keys = new FakeKeystrokeSender();
        var capture = new SelectionCapture(uia, fg, clipboard, keys, new NoOpDelayProvider());

        var result = await capture.CaptureAsync();

        Assert.False(result.HasText);
        Assert.Equal([CopyShortcut.CtrlShiftC], keys.SentShortcuts);
        Assert.DoesNotContain(CopyShortcut.CtrlC, keys.SentShortcuts);
        Assert.Equal(initial, clipboard.CurrentSnapshot);
    }

    [Fact]
    public async Task CaptureAsync_WhenCopyReturnsWhitespace_RetriesWithCtrlInsert()
    {
        var uia = new FakeUiAutomationReader(null);
        var fg = new FakeForegroundInspector(new ForegroundWindowInfo("Code", "Chrome_WidgetWin_1"));
        var initial = ClipboardSnapshot.FromText("original");
        var clipboard = new FakeClipboardAccess(initial);
        var keys = new FakeKeystrokeSender
        {
            OnSendCopy = shortcut =>
            {
                clipboard.PollTexts.Enqueue(shortcut == CopyShortcut.CtrlC ? "   \r\n" : "real word");
            },
        };
        var capture = new SelectionCapture(uia, fg, clipboard, keys, new NoOpDelayProvider());

        var result = await capture.CaptureAsync();

        Assert.True(result.HasText);
        Assert.Equal("real word", result.Text);
        Assert.Equal([CopyShortcut.CtrlC, CopyShortcut.CtrlInsert], keys.SentShortcuts);
        Assert.Equal(initial, clipboard.CurrentSnapshot);
    }

    [Fact]
    public async Task CaptureAsync_WhenCopyFailsButExternalAutoCopyWasRecent_UsesOriginalSnapshot()
    {
        var uia = new FakeUiAutomationReader(null);
        var fg = new FakeForegroundInspector(new ForegroundWindowInfo("Code", "Chrome_WidgetWin_1"));
        var initial = ClipboardSnapshot.FromText("auto copied sentence");
        var clipboard = new FakeClipboardAccess(initial);
        var keys = new FakeKeystrokeSender();
        var capture = new SelectionCapture(
            uia, fg, clipboard, keys, new NoOpDelayProvider(),
            hasRecentExternalCopy: () => true);

        var result = await capture.CaptureAsync();

        Assert.True(result.HasText);
        Assert.Equal("auto copied sentence", result.Text);
        Assert.Equal(SelectionSource.RecentClipboard, result.Source);
        Assert.Equal(1, clipboard.RestoreCalls);
        Assert.Equal(initial, clipboard.CurrentSnapshot);
    }

    [Fact]
    public async Task CaptureAsync_WhenCopyFailsAndClipboardIsStale_ReturnsEmpty()
    {
        var uia = new FakeUiAutomationReader(null);
        var fg = new FakeForegroundInspector(new ForegroundWindowInfo("Code", "Chrome_WidgetWin_1"));
        var initial = ClipboardSnapshot.FromText("stale secret from earlier");
        var clipboard = new FakeClipboardAccess(initial);
        var keys = new FakeKeystrokeSender();
        var capture = new SelectionCapture(
            uia, fg, clipboard, keys, new NoOpDelayProvider(),
            hasRecentExternalCopy: () => false);

        var result = await capture.CaptureAsync();

        Assert.False(result.HasText);
        Assert.Equal(SelectionSource.None, result.Source);
        Assert.Equal(initial, clipboard.CurrentSnapshot);
    }

    [Fact]
    public async Task CaptureAsync_WhenNothingSelected_ReturnsEmptyAndRestoresClipboard()
    {
        var uia = new FakeUiAutomationReader(null);
        var fg = new FakeForegroundInspector(new ForegroundWindowInfo("notepad", "Notepad"));
        var initial = ClipboardSnapshot.FromText("keep me safe");
        var clipboard = new FakeClipboardAccess(initial);
        var keys = new FakeKeystrokeSender();
        var capture = new SelectionCapture(uia, fg, clipboard, keys, new NoOpDelayProvider());

        var result = await capture.CaptureAsync();

        Assert.False(result.HasText);
        Assert.Equal(SelectionSource.None, result.Source);
        Assert.Equal(1, clipboard.RestoreCalls);
        Assert.Equal(initial, clipboard.CurrentSnapshot);
    }

    [Fact]
    public async Task CaptureAsync_WhenSendCopyThrows_StillRestoresOriginalClipboard()
    {
        var uia = new FakeUiAutomationReader(null);
        var fg = new FakeForegroundInspector(new ForegroundWindowInfo("chrome", "Chrome_WidgetWin_1"));
        var initial = ClipboardSnapshot.FromText("must survive");
        var clipboard = new FakeClipboardAccess(initial);
        var keys = new FakeKeystrokeSender
        {
            OnSendCopy = _ => throw new InvalidOperationException("simulated failure"),
        };
        var capture = new SelectionCapture(uia, fg, clipboard, keys, new NoOpDelayProvider());

        await Assert.ThrowsAsync<InvalidOperationException>(() => capture.CaptureAsync());

        Assert.Equal(1, clipboard.RestoreCalls);
        Assert.Equal(initial, clipboard.CurrentSnapshot);
    }
}
