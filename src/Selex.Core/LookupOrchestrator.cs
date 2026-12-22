namespace Selex.Core;

public sealed class LookupOrchestrator
{
    private readonly ISelectionCapture _capture;
    private readonly ICursorScreenProvider _cursorScreen;
    private readonly IPopupPresenter _presenter;
    private readonly Func<SelexSettings> _settingsProvider;
    private int _busy;

    public bool IsPaused { get; set; }

    public LookupOrchestrator(
        ISelectionCapture capture,
        ICursorScreenProvider cursorScreen,
        IPopupPresenter presenter,
        Func<SelexSettings> settingsProvider)
    {
        _capture = capture;
        _cursorScreen = cursorScreen;
        _presenter = presenter;
        _settingsProvider = settingsProvider;
    }

    public async Task<bool> TriggerAsync(CancellationToken cancellationToken = default)
    {
        if (IsPaused)
        {
            return false;
        }

        if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
        {
            return false;
        }

        try
        {
            var selection = await _capture.CaptureAsync(cancellationToken).ConfigureAwait(false);
            if (!selection.HasText)
            {
                return false;
            }

            var settings = _settingsProvider().Normalize();
            var url = TranslationUrlBuilder.Build(
                settings.Engine,
                settings.SourceLanguage,
                settings.TargetLanguage,
                selection.Text);

            var cursor = _cursorScreen.GetCursorPosition();
            var workArea = _cursorScreen.GetMonitorWorkArea(cursor);
            var bounds = PopupPlacement.Compute(
                cursor,
                workArea,
                settings.PopupWidth,
                settings.PopupHeight);

            var request = new PopupRequest(
                Text: selection.Text,
                Url: url,
                Bounds: bounds,
                ZoomFactor: settings.PopupZoomPercent / 100.0,
                Engine: settings.Engine,
                TargetLanguage: settings.TargetLanguage,
                AutoScroll: settings.AutoScrollToAnswer,
                CloseOnClickOutside: settings.CloseOnClickOutside,
                CloseOnEscape: settings.CloseOnEscape,
                AutoScrollOffsetPx: settings.AutoScrollOffsetPx);

            await _presenter.ShowTranslationAsync(request, cancellationToken).ConfigureAwait(false);
            return true;
        }
        finally
        {
            Interlocked.Exchange(ref _busy, 0);
        }
    }
}
