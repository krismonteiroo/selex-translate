using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Selex.Core;

namespace Selex.App.Forms;

internal sealed record OptionsStatus(bool IsPaused, bool HotkeyActive, string HotkeyText);

internal sealed class OptionsForm : Form
{
    private const string SamplePreviewText = "The quick brown fox jumps over the lazy dog.\nBreak a leg — good luck!";
    private const string RepositoryUrl = "https://github.com/krismonteiroo/selex-translate";

    private readonly Func<SelexSettings, (bool Success, string Error)> _applyCallback;
    private readonly Func<HotkeyChord, bool> _canRegisterHotkey;
    private readonly Func<OptionsStatus> _getStatus;
    private readonly Func<bool> _togglePause;
    private readonly Action<PopupRequest, bool> _previewCallback;
    private readonly Action _hidePreviewCallback;

    // Status bar
    private readonly Label _statusDot;
    private readonly Label _statusText;
    private readonly Button _pauseButton;

    // Navigation & pages
    private readonly ListBox _categoryList;
    private readonly Panel _generalPage;
    private readonly Panel _hotkeysPage;
    private readonly Panel _popupPage;

    // General controls
    private readonly CheckBox _startWithWindowsCheck;
    private readonly RadioButton _googleRadio;
    private readonly RadioButton _deepLRadio;
    private readonly RadioButton _yandexRadio;
    private readonly ComboBox _sourceCombo;
    private readonly ComboBox _targetCombo;

    // Hotkey controls
    private readonly TextBox _hotkeyBox;
    private readonly Label _hotkeyStatusLabel;
    private HotkeyChord _pendingChord;

    // Pop-up controls
    private readonly NumericUpDown _widthInput;
    private readonly NumericUpDown _heightInput;
    private readonly NumericUpDown _zoomInput;
    private readonly CheckBox _autoScrollCheck;
    private readonly Label _scrollOffsetLabel;
    private readonly NumericUpDown _scrollOffsetInput;
    private readonly Label _scrollOffsetHint;
    private readonly CheckBox _closeOutsideCheck;
    private readonly CheckBox _closeEscapeCheck;
    private readonly Button _previewButton;

    // Live preview state
    private readonly Timer _previewTimer;
    private bool _previewOpen;
    private bool _pendingReload;

    public OptionsForm(
        SelexSettings currentSettings,
        Func<HotkeyChord, bool> canRegisterHotkey,
        Func<SelexSettings, (bool Success, string Error)> applyCallback,
        Func<OptionsStatus> getStatus,
        Func<bool> togglePause,
        Action<PopupRequest, bool> previewCallback,
        Action hidePreviewCallback)
    {
        _canRegisterHotkey = canRegisterHotkey;
        _applyCallback = applyCallback;
        _getStatus = getStatus;
        _togglePause = togglePause;
        _previewCallback = previewCallback;
        _hidePreviewCallback = hidePreviewCallback;
        _pendingChord = currentSettings.GetHotkeyChord();

        _previewTimer = new Timer { Interval = 120 };
        _previewTimer.Tick += (_, _) =>
        {
            _previewTimer.Stop();
            if (_previewOpen)
            {
                var reload = _pendingReload;
                _pendingReload = false;
                _previewCallback(BuildPreviewRequest(), reload);
            }
        };

        Text = "Selex Options";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(540, 396);
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

        // --- Live status banner (always visible) ---
        var statusBar = new Panel
        {
            Location = new Point(12, 10),
            Size = new Size(516, 32),
            BackColor = Color.FromArgb(241, 245, 249),
            BorderStyle = BorderStyle.FixedSingle,
        };

        _statusDot = new Label
        {
            Text = "●",
            Location = new Point(10, 6),
            Size = new Size(16, 18),
            Font = new Font("Segoe UI", 10F, FontStyle.Bold, GraphicsUnit.Point),
        };

        _statusText = new Label
        {
            Location = new Point(28, 7),
            Size = new Size(390, 18),
            ForeColor = Color.FromArgb(30, 41, 59),
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold, GraphicsUnit.Point),
        };

        _pauseButton = new Button
        {
            Location = new Point(428, 3),
            Size = new Size(78, 24),
            Text = "Pause",
            FlatStyle = FlatStyle.System,
        };
        _pauseButton.Click += (_, _) =>
        {
            _ = _togglePause();
            RefreshStatusBanner();
        };

        statusBar.Controls.AddRange([_statusDot, _statusText, _pauseButton]);

        // --- Category list & pages ---
        _categoryList = new ListBox
        {
            Location = new Point(12, 52),
            Size = new Size(125, 290),
            IntegralHeight = false,
            BorderStyle = BorderStyle.FixedSingle,
        };
        _categoryList.Items.AddRange(["General", "Hotkeys", "Pop-up"]);
        _categoryList.SelectedIndexChanged += (_, _) => ShowSelectedPage();

        var pageBounds = new Rectangle(149, 52, 379, 290);
        _generalPage = CreatePage(pageBounds);
        _hotkeysPage = CreatePage(pageBounds);
        _popupPage = CreatePage(pageBounds);

        // --- General page ---
        _startWithWindowsCheck = new CheckBox
        {
            Text = "Start Selex with Windows",
            Location = new Point(12, 14),
            AutoSize = true,
            Checked = currentSettings.StartWithWindows,
        };

        var engineGroup = new GroupBox
        {
            Text = "Translation provider",
            Location = new Point(12, 44),
            Size = new Size(348, 86),
        };
        _googleRadio = new RadioButton
        {
            Text = "Google Translate",
            Location = new Point(12, 22),
            AutoSize = true,
            Checked = currentSettings.Engine == TranslationEngine.GoogleTranslate,
        };
        _deepLRadio = new RadioButton
        {
            Text = "DeepL Web",
            Location = new Point(165, 22),
            AutoSize = true,
            Checked = currentSettings.Engine == TranslationEngine.DeepL,
        };
        _yandexRadio = new RadioButton
        {
            Text = "Yandex Translate",
            Location = new Point(12, 50),
            AutoSize = true,
            Checked = currentSettings.Engine == TranslationEngine.YandexTranslate,
        };
        _googleRadio.CheckedChanged += (_, _) => SchedulePreviewUpdate(reload: true);
        _deepLRadio.CheckedChanged += (_, _) => SchedulePreviewUpdate(reload: true);
        _yandexRadio.CheckedChanged += (_, _) => SchedulePreviewUpdate(reload: true);
        engineGroup.Controls.AddRange([_googleRadio, _deepLRadio, _yandexRadio]);

        var sourceLabel = CreateLabel("Source language:", 12, 148);
        _sourceCombo = new ComboBox
        {
            Location = new Point(135, 144),
            Width = 225,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(LanguageOption.DisplayName),
            ValueMember = nameof(LanguageOption.Code),
            DataSource = LanguageCatalog.SourceLanguages.ToList(),
        };
        _sourceCombo.SelectedValue = currentSettings.SourceLanguage;
        _sourceCombo.SelectedIndexChanged += (_, _) => SchedulePreviewUpdate(reload: true);

        var targetLabel = CreateLabel("Target language:", 12, 184);
        _targetCombo = new ComboBox
        {
            Location = new Point(135, 180),
            Width = 225,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(LanguageOption.DisplayName),
            ValueMember = nameof(LanguageOption.Code),
            DataSource = LanguageCatalog.TargetLanguages.ToList(),
        };
        _targetCombo.SelectedValue = currentSettings.TargetLanguage;
        _targetCombo.SelectedIndexChanged += (_, _) => SchedulePreviewUpdate(reload: true);

        var privacyNote = new Label
        {
            Text = "Tip: search \"Selex\" or \"Translate\" in the Start Menu to launch anytime. Keep Source on Auto-detect and pick your language as Target.",
            Location = new Point(12, 224),
            Size = new Size(348, 48),
            ForeColor = Color.FromArgb(100, 116, 139),
        };

        _generalPage.Controls.AddRange([
            _startWithWindowsCheck,
            engineGroup,
            sourceLabel, _sourceCombo,
            targetLabel, _targetCombo,
            privacyNote,
        ]);

        // --- Hotkeys page ---
        var hotkeyPrompt = CreateLabel("Translate selection shortcut:", 12, 18);
        _hotkeyBox = new TextBox
        {
            Location = new Point(12, 42),
            Width = 220,
            ReadOnly = true,
            BackColor = SystemColors.Window,
            Text = _pendingChord.ToDisplayString(),
        };
        _hotkeyBox.KeyDown += RecordHotkey;

        var resetButton = new Button
        {
            Text = "Reset to Default",
            Location = new Point(242, 40),
            Size = new Size(118, 26),
        };
        resetButton.Click += (_, _) =>
        {
            _pendingChord = HotkeyChord.Default;
            _hotkeyBox.Text = _pendingChord.ToDisplayString();
            UpdateHotkeyFeedback(_pendingChord);
        };

        _hotkeyStatusLabel = new Label
        {
            Location = new Point(12, 76),
            Size = new Size(350, 42),
            ForeColor = Color.FromArgb(22, 101, 52),
            Text = "Click the box above and press a key combination (e.g. Alt + Z).",
        };

        var hotkeyHint = new Label
        {
            Text = "Tip: Shortcuts require at least one modifier key (Ctrl, Alt, Shift, or Win), or a function key F1–F12.",
            Location = new Point(12, 132),
            Size = new Size(348, 48),
            ForeColor = Color.FromArgb(100, 116, 139),
        };

        _hotkeysPage.Controls.AddRange([
            hotkeyPrompt, _hotkeyBox, resetButton, _hotkeyStatusLabel, hotkeyHint,
        ]);

        // --- Pop-up page ---
        var widthLabel = CreateLabel("Width (px):", 12, 18);
        _widthInput = new NumericUpDown
        {
            Location = new Point(155, 14),
            Width = 90,
            Minimum = SelexSettings.MinPopupWidth,
            Maximum = SelexSettings.MaxPopupWidth,
            Increment = 10,
            Value = currentSettings.PopupWidth,
        };
        _widthInput.ValueChanged += (_, _) => SchedulePreviewUpdate(reload: false);

        var heightLabel = CreateLabel("Height (px):", 12, 50);
        _heightInput = new NumericUpDown
        {
            Location = new Point(155, 46),
            Width = 90,
            Minimum = SelexSettings.MinPopupHeight,
            Maximum = SelexSettings.MaxPopupHeight,
            Increment = 10,
            Value = currentSettings.PopupHeight,
        };
        _heightInput.ValueChanged += (_, _) => SchedulePreviewUpdate(reload: false);

        var zoomLabel = CreateLabel("Zoom level (%):", 12, 82);
        _zoomInput = new NumericUpDown
        {
            Location = new Point(155, 78),
            Width = 90,
            Minimum = SelexSettings.MinZoomPercent,
            Maximum = SelexSettings.MaxZoomPercent,
            Increment = 5,
            Value = currentSettings.PopupZoomPercent,
        };
        _zoomInput.ValueChanged += (_, _) => SchedulePreviewUpdate(reload: false);

        _previewButton = new Button
        {
            Text = "Show Live Preview",
            Location = new Point(256, 14),
            Size = new Size(108, 56),
        };
        _previewButton.Click += (_, _) => TogglePreview();

        _autoScrollCheck = new CheckBox
        {
            Text = "Auto-scroll to the translated answer box",
            Location = new Point(12, 120),
            AutoSize = true,
            Checked = currentSettings.AutoScrollToAnswer,
        };

        _scrollOffsetLabel = CreateLabel("Scroll offset (px):", 32, 152);
        _scrollOffsetInput = new NumericUpDown
        {
            Location = new Point(155, 148),
            Width = 90,
            Minimum = SelexSettings.MinScrollOffsetPx,
            Maximum = SelexSettings.MaxScrollOffsetPx,
            Increment = 10,
            Value = currentSettings.AutoScrollOffsetPx,
        };
        _scrollOffsetInput.ValueChanged += (_, _) => SchedulePreviewUpdate(reload: false);

        _scrollOffsetHint = new Label
        {
            Text = "(+ down, - up)",
            Location = new Point(252, 152),
            AutoSize = true,
            ForeColor = Color.FromArgb(100, 116, 139),
        };
        _autoScrollCheck.CheckedChanged += (_, _) =>
        {
            UpdateScrollOffsetEnabled();
            SchedulePreviewUpdate(reload: false);
        };
        UpdateScrollOffsetEnabled();

        _closeOutsideCheck = new CheckBox
        {
            Text = "Close pop-up when clicking outside",
            Location = new Point(12, 190),
            AutoSize = true,
            Checked = currentSettings.CloseOnClickOutside,
        };

        _closeEscapeCheck = new CheckBox
        {
            Text = "Close pop-up on Esc",
            Location = new Point(12, 220),
            AutoSize = true,
            Checked = currentSettings.CloseOnEscape,
        };

        _popupPage.Controls.AddRange([
            widthLabel, _widthInput,
            heightLabel, _heightInput,
            zoomLabel, _zoomInput,
            _previewButton,
            _autoScrollCheck,
            _scrollOffsetLabel, _scrollOffsetInput, _scrollOffsetHint,
            _closeOutsideCheck,
            _closeEscapeCheck,
        ]);

        // --- Bottom bar: subtle GitHub button + version on left, OK/Cancel/Apply on right ---
        var githubButton = new Button
        {
            Text = " GitHub",
            Location = new Point(12, 356),
            Size = new Size(84, 27),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            TextAlign = ContentAlignment.MiddleCenter,
            TextImageRelation = TextImageRelation.ImageBeforeText,
            ForeColor = Color.FromArgb(51, 65, 85),
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Regular, GraphicsUnit.Point),
        };
        githubButton.FlatAppearance.BorderSize = 1;
        githubButton.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        githubButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(226, 232, 240);
        var githubMark = LoadGithubMark();
        if (githubMark is not null)
        {
            githubButton.Image = githubMark;
            githubButton.ImageAlign = ContentAlignment.MiddleLeft;
        }
        githubButton.Click += (_, _) => OpenRepository();
        var repoTip = new ToolTip();
        repoTip.SetToolTip(githubButton, "Source code on GitHub (krismonteiroo/selex-translate)");

        var version = Assembly.GetExecutingAssembly().GetName().Version;
        var versionText = version is null ? "v0.1.0" : $"v{version.Major}.{version.Minor}.{version.Build}";
        var versionLabel = new Label
        {
            Text = $"· {versionText}",
            Location = new Point(104, 362),
            AutoSize = true,
            ForeColor = Color.FromArgb(100, 116, 139),
            Font = new Font("Segoe UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point),
        };

        // --- Bottom buttons ---
        var okButton = new Button
        {
            Text = "OK",
            Location = new Point(280, 356),
            Size = new Size(76, 27),
        };
        okButton.Click += (_, _) =>
        {
            if (ApplySettings())
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        };

        var cancelButton = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(366, 356),
            Size = new Size(76, 27),
        };

        var applyButton = new Button
        {
            Text = "Apply",
            Location = new Point(452, 356),
            Size = new Size(76, 27),
        };
        applyButton.Click += (_, _) => _ = ApplySettings();

        AcceptButton = okButton;
        CancelButton = cancelButton;

        Controls.AddRange([
            statusBar,
            _categoryList,
            _generalPage,
            _hotkeysPage,
            _popupPage,
            githubButton,
            versionLabel,
            okButton,
            cancelButton,
            applyButton,
        ]);

        Move += (_, _) =>
        {
            if (_previewOpen)
            {
                SchedulePreviewUpdate(reload: false);
            }
        };

        FormClosed += (_, _) =>
        {
            _previewTimer.Stop();
            _previewTimer.Dispose();
            if (_previewOpen)
            {
                _previewOpen = false;
                _hidePreviewCallback();
            }
        };

        _categoryList.SelectedIndex = 0;
        ShowSelectedPage();
        RefreshStatusBanner();
    }

    public void RefreshStatusBanner()
    {
        var status = _getStatus();
        if (status.IsPaused)
        {
            _statusDot.ForeColor = Color.FromArgb(180, 83, 9);
            _statusText.Text = "Paused — hotkey temporarily disabled";
            _pauseButton.Text = "Resume";
        }
        else if (!status.HotkeyActive)
        {
            _statusDot.ForeColor = Color.FromArgb(185, 28, 28);
            _statusText.Text = $"Inactive — {status.HotkeyText} unavailable";
            _pauseButton.Text = "Pause";
        }
        else
        {
            _statusDot.ForeColor = Color.FromArgb(22, 163, 74);
            _statusText.Text = $"Active — press {status.HotkeyText} with text selected";
            _pauseButton.Text = "Pause";
        }
    }

    private void TogglePreview()
    {
        _previewOpen = !_previewOpen;
        if (_previewOpen)
        {
            _previewButton.Text = "Hide Live Preview";
            _previewCallback(BuildPreviewRequest(), true);
        }
        else
        {
            _previewTimer.Stop();
            _previewButton.Text = "Show Live Preview";
            _hidePreviewCallback();
        }
    }

    private void SchedulePreviewUpdate(bool reload)
    {
        if (!_previewOpen)
        {
            return;
        }

        _pendingReload |= reload;
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    private PopupRequest BuildPreviewRequest()
    {
        var settings = BuildCurrentSettings();
        var url = TranslationUrlBuilder.Build(
            settings.Engine,
            settings.SourceLanguage,
            settings.TargetLanguage,
            SamplePreviewText);

        var workArea = Screen.FromControl(this).WorkingArea;
        var rect = new ScreenRect(workArea.Left, workArea.Top, workArea.Width, workArea.Height);

        // Place preview beside the Options dialog (flip left if the right side overflows).
        var anchorX = Right;
        var anchorY = Top;
        if (anchorX + 12 + settings.PopupWidth > rect.Right)
        {
            anchorX = Math.Max(rect.Left, Left - settings.PopupWidth - 12);
        }
        else
        {
            anchorX += 12;
        }

        var clampedY = Math.Clamp(anchorY, rect.Top, Math.Max(rect.Top, rect.Bottom - settings.PopupHeight));
        var bounds = new ScreenRect(
            anchorX,
            clampedY,
            Math.Min(settings.PopupWidth, rect.Width),
            Math.Min(settings.PopupHeight, rect.Height));

        return new PopupRequest(
            Text: SamplePreviewText,
            Url: url,
            Bounds: bounds,
            ZoomFactor: settings.PopupZoomPercent / 100.0,
            Engine: settings.Engine,
            TargetLanguage: settings.TargetLanguage,
            AutoScroll: settings.AutoScrollToAnswer,
            CloseOnClickOutside: false,
            CloseOnEscape: false,
            AutoScrollOffsetPx: settings.AutoScrollOffsetPx);
    }

    private void UpdateScrollOffsetEnabled()
    {
        var enabled = _autoScrollCheck.Checked;
        _scrollOffsetLabel.Enabled = enabled;
        _scrollOffsetInput.Enabled = enabled;
        _scrollOffsetHint.Enabled = enabled;
    }

    private void ShowSelectedPage()
    {
        var index = _categoryList.SelectedIndex;
        _generalPage.Visible = index == 0;
        _hotkeysPage.Visible = index == 1;
        _popupPage.Visible = index == 2;
    }

    private void RecordHotkey(object? sender, KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;

        var keyCode = (int)e.KeyCode;
        var modifiers = KeyModifiers.None;
        if (e.Control) modifiers |= KeyModifiers.Ctrl;
        if (e.Alt) modifiers |= KeyModifiers.Alt;
        if (e.Shift) modifiers |= KeyModifiers.Shift;

        var chord = new HotkeyChord(modifiers, keyCode);
        if (!chord.IsValid)
        {
            _hotkeyStatusLabel.ForeColor = Color.FromArgb(185, 28, 28);
            _hotkeyStatusLabel.Text = "Hold Ctrl, Alt, or Shift with a key (or press F1–F12).";
            return;
        }

        _pendingChord = chord;
        _hotkeyBox.Text = chord.ToDisplayString();
        UpdateHotkeyFeedback(chord);
    }

    private void UpdateHotkeyFeedback(HotkeyChord chord)
    {
        if (_canRegisterHotkey(chord))
        {
            _hotkeyStatusLabel.ForeColor = Color.FromArgb(22, 101, 52);
            _hotkeyStatusLabel.Text = $"{chord.ToDisplayString()} is available.";
        }
        else
        {
            _hotkeyStatusLabel.ForeColor = Color.FromArgb(185, 28, 28);
            _hotkeyStatusLabel.Text = $"{chord.ToDisplayString()} is already in use by another app.";
        }
    }

    private SelexSettings BuildCurrentSettings() => new SelexSettings
    {
        StartWithWindows = _startWithWindowsCheck.Checked,
        Engine = _deepLRadio.Checked
            ? TranslationEngine.DeepL
            : _yandexRadio.Checked
                ? TranslationEngine.YandexTranslate
                : TranslationEngine.GoogleTranslate,
        SourceLanguage = (_sourceCombo.SelectedValue as string) ?? LanguageCatalog.AutoDetectCode,
        TargetLanguage = (_targetCombo.SelectedValue as string) ?? LanguageCatalog.DefaultTargetCode,
        Hotkey = _pendingChord.ToString(),
        PopupWidth = (int)_widthInput.Value,
        PopupHeight = (int)_heightInput.Value,
        PopupZoomPercent = (int)_zoomInput.Value,
        AutoScrollToAnswer = _autoScrollCheck.Checked,
        AutoScrollOffsetPx = (int)_scrollOffsetInput.Value,
        CloseOnClickOutside = _closeOutsideCheck.Checked,
        CloseOnEscape = _closeEscapeCheck.Checked,
    }.Normalize();

    private bool ApplySettings()
    {
        var settings = BuildCurrentSettings();
        var (success, error) = _applyCallback(settings);
        if (!success)
        {
            _categoryList.SelectedIndex = 1;
            _hotkeyStatusLabel.ForeColor = Color.FromArgb(185, 28, 28);
            _hotkeyStatusLabel.Text = error;
            RefreshStatusBanner();
            MessageBox.Show(this, error, "Selex Options", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        RefreshStatusBanner();
        return true;
    }

    private static void OpenRepository()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = RepositoryUrl,
                UseShellExecute = true,
            });
        }
        catch
        {
            // Ignore shell launch errors.
        }
    }

    private static Bitmap? LoadGithubMark()
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            using var stream = assembly.GetManifestResourceStream("Selex.App.Resources.github-mark.png");
            if (stream is null)
            {
                return null;
            }

            using var full = new Bitmap(stream);
            return new Bitmap(full, new Size(16, 16));
        }
        catch
        {
            return null;
        }
    }

    private static Panel CreatePage(Rectangle bounds) => new()
    {
        Bounds = bounds,
        BorderStyle = BorderStyle.FixedSingle,
        BackColor = SystemColors.Control,
        Visible = false,
    };

    private static Label CreateLabel(string text, int x, int y) => new()
    {
        Text = text,
        Location = new Point(x, y),
        AutoSize = true,
    };
}
