using System;
using System.Drawing;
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

    private readonly Win32HotkeyService _hotkeyService;
    private readonly PopupForm _popupForm;
    private readonly LookupOrchestrator _orchestrator;
    private OptionsForm? _openOptionsForm;

    public TrayApplicationContext()
    {
        _settingsStore = new SettingsStore(SettingsStore.DefaultPath);
        _settings = _settingsStore.Load();

        _activeIcon = TrayIconFactory.CreateAppIcon(paused: false);
        _pausedIcon = TrayIconFactory.CreateAppIcon(paused: true);

        _popupForm = new PopupForm();
        _hotkeyService = new Win32HotkeyService();

        var capture = new SelectionCapture(
            new UiAutomationSelectionReader(),
            new Win32ForegroundWindowInspector(),
            new Win32ClipboardAccess(_popupForm),
            new Win32KeystrokeSender(),
            new SystemDelayProvider());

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

        var optionsItem = new ToolStripMenuItem("Options...");
        optionsItem.Click += (_, _) => ShowOptions();

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitThread();

        var menu = new ContextMenuStrip();
        menu.Items.Add(_translateItem);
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
                "Selex Translate",
                error + " Open Options to choose a different shortcut.",
                ToolTipIcon.Warning);
        }

        RegistryStartupService.SetEnabled(_settings.StartWithWindows);
        UpdateTrayUi();

        _ = _popupForm.PreWarmAsync();
    }

    private async Task TriggerLookupAsync()
    {
        try
        {
            await _orchestrator.TriggerAsync().ConfigureAwait(true);
        }
        catch
        {
            // Keep tray app alive across unexpected target-app or shell failures.
        }
    }

    private void TogglePause()
    {
        _orchestrator.IsPaused = !_orchestrator.IsPaused;
        UpdateTrayUi();
    }

    private void UpdateTrayUi()
    {
        var chordText = _settings.GetHotkeyChord().ToDisplayString();
        _translateItem.Text = $"Translate Selection ({chordText})";
        _pauseItem.Checked = _orchestrator.IsPaused;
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
            _openOptionsForm.Activate();
            return;
        }

        using var form = new OptionsForm(
            _settings,
            _hotkeyService.TryCanRegister,
            ApplySettings);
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
        _notifyIcon.Visible = false;
        _hotkeyService.Dispose();
        _popupForm.DisposeForExit();
        _notifyIcon.Dispose();
        _activeIcon.Dispose();
        _pausedIcon.Dispose();
        base.ExitThreadCore();
    }
}
