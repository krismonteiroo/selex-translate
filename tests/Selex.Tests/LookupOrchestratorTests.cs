using Selex.Core;

namespace Selex.Tests;

public sealed class LookupOrchestratorTests
{
    private sealed class FakeSelectionCapture : ISelectionCapture
    {
        private readonly Func<CancellationToken, Task<SelectionResult>> _handler;
        public int Calls { get; private set; }

        public FakeSelectionCapture(Func<CancellationToken, Task<SelectionResult>> handler) =>
            _handler = handler;

        public Task<SelectionResult> CaptureAsync(CancellationToken cancellationToken = default)
        {
            Calls++;
            return _handler(cancellationToken);
        }
    }

    private sealed class FakeCursorScreenProvider(ScreenPoint cursor, ScreenRect workArea) : ICursorScreenProvider
    {
        public ScreenPoint GetCursorPosition() => cursor;
        public ScreenRect GetMonitorWorkArea(ScreenPoint point) => workArea;
    }

    private sealed class FakePopupPresenter : IPopupPresenter
    {
        public List<PopupRequest> Requests { get; } = [];

        public Task ShowTranslationAsync(PopupRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task TriggerAsync_WhenPaused_DoesNothing()
    {
        var capture = new FakeSelectionCapture(_ => Task.FromResult(SelectionResult.From("hello", SelectionSource.UiAutomation)));
        var screen = new FakeCursorScreenProvider(new ScreenPoint(100, 100), new ScreenRect(0, 0, 1920, 1040));
        var presenter = new FakePopupPresenter();
        var orchestrator = new LookupOrchestrator(capture, screen, presenter, SelexSettings.CreateDefault);
        orchestrator.IsPaused = true;

        var shown = await orchestrator.TriggerAsync();

        Assert.False(shown);
        Assert.Equal(0, capture.Calls);
        Assert.Empty(presenter.Requests);
    }

    [Fact]
    public async Task TriggerAsync_WithValidSelection_BuildsUrlPlacesPopupAndShows()
    {
        var settings = new SelexSettings
        {
            Engine = TranslationEngine.GoogleTranslate,
            SourceLanguage = "en",
            TargetLanguage = "pt",
            PopupWidth = 380,
            PopupHeight = 260,
            PopupZoomPercent = 95,
            AutoScrollToAnswer = true,
            AutoScrollOffsetPx = -40,
        };
        var capture = new FakeSelectionCapture(_ => Task.FromResult(SelectionResult.From("break a leg", SelectionSource.UiAutomation)));
        var screen = new FakeCursorScreenProvider(new ScreenPoint(500, 400), new ScreenRect(0, 0, 1920, 1040));
        var presenter = new FakePopupPresenter();
        var orchestrator = new LookupOrchestrator(capture, screen, presenter, () => settings);

        var shown = await orchestrator.TriggerAsync();

        Assert.True(shown);
        var req = Assert.Single(presenter.Requests);
        Assert.Equal("break a leg", req.Text);
        Assert.Equal("https://translate.google.com/?sl=en&tl=pt&text=break%20a%20leg&op=translate", req.Url);
        Assert.Equal(new ScreenRect(512, 412, 380, 260), req.Bounds);
        Assert.Equal(0.95, req.ZoomFactor, precision: 4);
        Assert.Equal(TranslationEngine.GoogleTranslate, req.Engine);
        Assert.Equal("pt", req.TargetLanguage);
        Assert.True(req.AutoScroll);
        Assert.Equal(-40, req.AutoScrollOffsetPx);
    }

    [Fact]
    public async Task TriggerAsync_WithEmptySelection_DoesNotShowPopup()
    {
        var capture = new FakeSelectionCapture(_ => Task.FromResult(SelectionResult.Empty));
        var screen = new FakeCursorScreenProvider(new ScreenPoint(500, 400), new ScreenRect(0, 0, 1920, 1040));
        var presenter = new FakePopupPresenter();
        var orchestrator = new LookupOrchestrator(capture, screen, presenter, SelexSettings.CreateDefault);

        var shown = await orchestrator.TriggerAsync();

        Assert.False(shown);
        Assert.Empty(presenter.Requests);
    }

    [Fact]
    public async Task TriggerAsync_ReentrantCallWhileBusy_IsIgnored()
    {
        var tcs = new TaskCompletionSource<SelectionResult>();
        var capture = new FakeSelectionCapture(_ => tcs.Task);
        var screen = new FakeCursorScreenProvider(new ScreenPoint(500, 400), new ScreenRect(0, 0, 1920, 1040));
        var presenter = new FakePopupPresenter();
        var orchestrator = new LookupOrchestrator(capture, screen, presenter, SelexSettings.CreateDefault);

        var first = orchestrator.TriggerAsync();
        var second = await orchestrator.TriggerAsync();

        Assert.False(second);
        Assert.Equal(1, capture.Calls);

        tcs.SetResult(SelectionResult.From("hello", SelectionSource.UiAutomation));
        Assert.True(await first);
        Assert.Single(presenter.Requests);
    }
}
