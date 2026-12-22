using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Selex.App.Forms;
using Selex.App.Platform;
using Selex.Core;

namespace Selex.App;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly SettingsStore _settingsStore;
    private SelexSettings _settings;

    private readonly Icon _activeIcon;
    private readonly Icon _pausedIcon;
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _translateItem;
    private readonly ToolStripMenuItem _pauseItem;
    private readonly ToolStripMenuItem _providerGoogleItem;
    private readonly ToolStripMenuItem _providerDeepLItem;
    private readonly ToolStripMenuItem _providerYandexItem;

    private readonly Win32HotkeyService _hotkeyService;
    private readonly PopupForm _popupForm;
    private readonly LookupOrchestrator _orchestrator;
    private readonly EventWaitHandle? _openOptionsSignal;
    private readonly RegisteredWaitHandle? _openOptionsWait;
    private DateTime _lastExternalClipboardUtc = DateTime.MinValue;
    private OptionsForm? _openOptionsForm;

    public TrayApplicationContext(EventWaitHandle? openOptionsSignal = null)
    {
        _openOptionsSignal = openOptionsSignal;
        _settingsStore = new SettingsStore(SettingsStore.DefaultPath);
        var isFirstRun = !File.Exists(SettingsStore.DefaultPath);
        _settings = _settingsStore.Load();

        _activeIcon = TrayIconFactory.CreateAppIcon(paused: false);
        _pausedIcon = TrayIconFactory.CreateAppIcon(paused: true);

        _popupForm = new PopupForm();
        _popupForm.OptionsRequested += (_, _) => ShowOptions();
        _hotkeyService = new Win32HotkeyService();

        if (_openOptionsSignal is not null)
        {
            _openOptionsWait = ThreadPool.RegisterWaitForSingleObject(
                _openOptionsSignal,
                (_, _) =>
                {
                    if (!_popupForm.IsDisposed)
                    {
                        _popupForm.BeginInvoke(ShowOptions);
                    }
                },
                state: null,
                millisecondsTimeOutInterval: -1,
                executeOnlyOnce: false);
        }

        var clipboard = new Win32ClipboardAccess(_popupForm);
        _hotkeyService.ClipboardUpdated += (_, _) =>
        {
            var seq = NativeMethods.GetClipboardSequenceNumber();
            if (!clipboard.IsSelfSequence(seq))
            {
                _lastExternalClipboardUtc = DateTime.UtcNow;
            }
        };

        var capture = new SelectionCapture(
            new UiAutomationSelectionReader(),
            new Win32ForegroundWindowInspector(),
            clipboard,
            new Win32KeystrokeSender(),
            new SystemDelayProvider(),
            DiagnosticLog.Write,
            hasRecentExternalCopy: () =>
                DateTime.UtcNow - _lastExternalClipboardUtc <= TimeSpan.FromSeconds(8));

        _orchestrator = new LookupOrchestrator(
            capture,
            new Win32CursorScreenProvider(),
            _popupForm,
            () => _settings);

        _translateItem = new ToolStripMenuItem("Translate Selection")
        {
            Font = new Font(SystemFonts.MenuFont ?? SystemFonts.DefaultFont, FontStyle.Bold),
        };
        _translateItem.Click += (_, _) => _ = TriggerLookupAsync();

        _pauseItem = new ToolStripMenuItem("Pause Hotkey")
        {
            CheckOnClick = false,
        };
        _pauseItem.Click += (_, _) => TogglePause();

        _providerGoogleItem = CreateProviderItem("Google Translate", TranslationEngine.GoogleTranslate);
        _providerDeepLItem = CreateProviderItem("DeepL Web", TranslationEngine.DeepL);
        _providerYandexItem = CreateProviderItem("Yandex Translate", TranslationEngine.YandexTranslate);
        var providerMenu = new ToolStripMenuItem("Provider");
        providerMenu.DropDownItems.AddRange([_providerGoogleItem, _providerDeepLItem, _providerYandexItem]);

        var optionsItem = new ToolStripMenuItem("Options...");
        optionsItem.Click += (_, _) => ShowOptions();

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitThread();

        var menu = new ContextMenuStrip();
        menu.Items.Add(_translateItem);
        menu.Items.Add(providerMenu);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_pauseItem);
        menu.Items.Add(optionsItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = _activeIcon,
            Text = "Selex Translate",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _notifyIcon.DoubleClick += (_, _) => ShowOptions();

        _hotkeyService.HotkeyPressed += (_, _) => _ = TriggerLookupAsync();

        if (!_hotkeyService.TryRegister(_settings.GetHotkeyChord(), out var error))
        {
            _notifyIcon.ShowBalloonTip(
                4000,
                "Selex Translate — Hotkey Conflict",
                error + " Open Options to choose a different shortcut.",
                ToolTipIcon.Warning);
        }
        else
        {
            var chordText = _settings.GetHotkeyChord().ToDisplayString();
            var hint = isFirstRun
                ? $"Active on {chordText}. Check the system tray (^) or click ⚙ in a pop-up for Options."
                : $"Active on {chordText}. Run Selex again or check the system tray (^) for Options.";
            _notifyIcon.ShowBalloonTip(3000, "Selex Translate is active", hint, ToolTipIcon.Info);
        }

        RegistryStartupService.SetEnabled(_settings.StartWithWindows);
        UpdateTrayUi();

        _ = _popupForm.PreWarmAsync();
    }

    private async Task TriggerLookupAsync()
    {
        try
        {
            var fg = new Win32ForegroundWindowInspector().GetForegroundWindow();
            var shown = await _orchestrator.TriggerAsync().ConfigureAwait(true);
            DiagnosticLog.Write(
                $"trigger shown={shown} paused={_orchestrator.IsPaused} proc={fg.ProcessName} class={fg.ClassName} engine={_settings.Engine} sl={_settings.SourceLanguage} tl={_settings.TargetLanguage}");
        }
        catch (Exception ex)
        {
            DiagnosticLog.Write($"trigger-error type={ex.GetType().Name} msg={ex.Message}");
        }
    }

    private void TogglePause()
    {
        _orchestrator.IsPaused = !_orchestrator.IsPaused;
        UpdateTrayUi();
    }

    private ToolStripMenuItem CreateProviderItem(string label, TranslationEngine engine)
    {
        var item = new ToolStripMenuItem(label);
        item.Click += (_, _) => SwitchEngine(engine);
        return item;
    }

    private void SwitchEngine(TranslationEngine engine)
    {
        var next = (_settings with { Engine = engine }).Normalize();
        _settings = next;
        _settingsStore.Save(next);
        UpdateTrayUi();
    }

    private void UpdateTrayUi()
    {
        var chordText = _settings.GetHotkeyChord().ToDisplayString();
        _translateItem.Text = $"Translate Selection ({chordText})";
        _pauseItem.Checked = _orchestrator.IsPaused;
        _providerGoogleItem.Checked = _settings.Engine == TranslationEngine.GoogleTranslate;
        _providerDeepLItem.Checked = _settings.Engine == TranslationEngine.DeepL;
        _providerYandexItem.Checked = _settings.Engine == TranslationEngine.YandexTranslate;
        _notifyIcon.Icon = _orchestrator.IsPaused ? _pausedIcon : _activeIcon;

        var tooltip = _orchestrator.IsPaused
            ? $"Selex Translate (Paused)"
            : $"Selex Translate ({chordText})";
        _notifyIcon.Text = tooltip.Length <= 63 ? tooltip : tooltip[..63];
    }

    private void ShowOptions()
    {
        if (_openOptionsForm is { IsDisposed: false })
        {
            _openOptionsForm.RefreshStatusBanner();
            _openOptionsForm.Activate();
            return;
        }

        using var form = new OptionsForm(
            _settings,
            _hotkeyService.TryCanRegister,
            ApplySettings,
            () => new OptionsStatus(
                IsPaused: _orchestrator.IsPaused,
                HotkeyActive: _hotkeyService.CurrentChord is not null,
                HotkeyText: _settings.GetHotkeyChord().ToDisplayString()),
            () =>
            {
                TogglePause();
                return _orchestrator.IsPaused;
            },
            (req, reload) =>
            {
                if (_popupForm.IsPreviewOpen)
                {
                    _ = _popupForm.UpdatePreviewAsync(req, reload);
                }
                else
                {
                    _ = _popupForm.ShowPreviewAsync(req);
                }
            },
            () => _popupForm.HidePreview());
        _openOptionsForm = form;
        try
        {
            form.ShowDialog();
        }
        finally
        {
            _openOptionsForm = null;
        }
    }

    private (bool Success, string Error) ApplySettings(SelexSettings next)
    {
        var nextChord = next.GetHotkeyChord();
        if (!_hotkeyService.TryRegister(nextChord, out var error))
        {
            return (false, error);
        }

        _settings = next;
        _settingsStore.Save(next);
        RegistryStartupService.SetEnabled(next.StartWithWindows);
        UpdateTrayUi();
        return (true, string.Empty);
    }

    protected override void ExitThreadCore()
    {
        _openOptionsWait?.Unregister(null);
        _notifyIcon.Visible = false;
        _hotkeyService.Dispose();
        _popupForm.DisposeForExit();
        _notifyIcon.Dispose();
        _activeIcon.Dispose();
        _pausedIcon.Dispose();
        base.ExitThreadCore();
    }
}
