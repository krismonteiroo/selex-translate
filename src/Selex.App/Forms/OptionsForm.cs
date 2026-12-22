using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Selex.Core;

namespace Selex.App.Forms;

internal sealed class OptionsForm : Form
{
    private readonly Func<SelexSettings, (bool Success, string Error)> _applyCallback;
    private readonly Func<HotkeyChord, bool> _canRegisterHotkey;

    private readonly ListBox _categoryList;
    private readonly Panel _generalPage;
    private readonly Panel _hotkeysPage;
    private readonly Panel _popupPage;

    // General controls
    private readonly CheckBox _startWithWindowsCheck;
    private readonly ComboBox _engineCombo;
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
    private readonly CheckBox _closeOutsideCheck;
    private readonly CheckBox _closeEscapeCheck;

    public OptionsForm(
        SelexSettings currentSettings,
        Func<HotkeyChord, bool> canRegisterHotkey,
        Func<SelexSettings, (bool Success, string Error)> applyCallback)
    {
        _canRegisterHotkey = canRegisterHotkey;
        _applyCallback = applyCallback;
        _pendingChord = currentSettings.GetHotkeyChord();

        Text = "Selex Options";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(540, 355);
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

        _categoryList = new ListBox
        {
            Location = new Point(12, 12),
            Size = new Size(125, 290),
            IntegralHeight = false,
            BorderStyle = BorderStyle.FixedSingle,
        };
        _categoryList.Items.AddRange(["General", "Hotkeys", "Pop-up"]);
        _categoryList.SelectedIndexChanged += (_, _) => ShowSelectedPage();

        var pageBounds = new Rectangle(149, 12, 379, 290);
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

        var engineLabel = CreateLabel("Translation site:", 12, 54);
        _engineCombo = new ComboBox
        {
            Location = new Point(135, 50),
            Width = 220,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        _engineCombo.Items.Add("Google Translate");
        _engineCombo.Items.Add("DeepL Web");
        _engineCombo.SelectedIndex = currentSettings.Engine == TranslationEngine.DeepL ? 1 : 0;

        var sourceLabel = CreateLabel("Source language:", 12, 92);
        _sourceCombo = new ComboBox
        {
            Location = new Point(135, 88),
            Width = 220,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(LanguageOption.DisplayName),
            ValueMember = nameof(LanguageOption.Code),
            DataSource = LanguageCatalog.SourceLanguages.ToList(),
        };
        _sourceCombo.SelectedValue = currentSettings.SourceLanguage;

        var targetLabel = CreateLabel("Target language:", 12, 130);
        _targetCombo = new ComboBox
        {
            Location = new Point(135, 126),
            Width = 220,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(LanguageOption.DisplayName),
            ValueMember = nameof(LanguageOption.Code),
            DataSource = LanguageCatalog.TargetLanguages.ToList(),
        };
        _targetCombo.SelectedValue = currentSettings.TargetLanguage;

        var privacyNote = new Label
        {
            Text = "Selected text is opened directly inside a local WebView2 window. No API keys or accounts are required.",
            Location = new Point(12, 180),
            Size = new Size(345, 50),
            ForeColor = Color.FromArgb(100, 116, 139),
        };

        _generalPage.Controls.AddRange([
            _startWithWindowsCheck,
            engineLabel, _engineCombo,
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

        var heightLabel = CreateLabel("Height (px):", 12, 52);
        _heightInput = new NumericUpDown
        {
            Location = new Point(155, 48),
            Width = 90,
            Minimum = SelexSettings.MinPopupHeight,
            Maximum = SelexSettings.MaxPopupHeight,
            Increment = 10,
            Value = currentSettings.PopupHeight,
        };

        var zoomLabel = CreateLabel("Zoom level (%):", 12, 86);
        _zoomInput = new NumericUpDown
        {
            Location = new Point(155, 82),
            Width = 90,
            Minimum = SelexSettings.MinZoomPercent,
            Maximum = SelexSettings.MaxZoomPercent,
            Increment = 5,
            Value = currentSettings.PopupZoomPercent,
        };

        _autoScrollCheck = new CheckBox
        {
            Text = "Auto-scroll to the translated answer box",
            Location = new Point(12, 130),
            AutoSize = true,
            Checked = currentSettings.AutoScrollToAnswer,
        };

        _closeOutsideCheck = new CheckBox
        {
            Text = "Close pop-up when clicking outside",
            Location = new Point(12, 160),
            AutoSize = true,
            Checked = currentSettings.CloseOnClickOutside,
        };

        _closeEscapeCheck = new CheckBox
        {
            Text = "Close pop-up on Esc",
            Location = new Point(12, 190),
            AutoSize = true,
            Checked = currentSettings.CloseOnEscape,
        };

        _popupPage.Controls.AddRange([
            widthLabel, _widthInput,
            heightLabel, _heightInput,
            zoomLabel, _zoomInput,
            _autoScrollCheck,
            _closeOutsideCheck,
            _closeEscapeCheck,
        ]);

        // --- Bottom buttons ---
        var okButton = new Button
        {
            Text = "OK",
            Location = new Point(280, 316),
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
            Location = new Point(366, 316),
            Size = new Size(76, 27),
        };

        var applyButton = new Button
        {
            Text = "Apply",
            Location = new Point(452, 316),
            Size = new Size(76, 27),
        };
        applyButton.Click += (_, _) => _ = ApplySettings();

        AcceptButton = okButton;
        CancelButton = cancelButton;

        Controls.AddRange([
            _categoryList,
            _generalPage,
            _hotkeysPage,
            _popupPage,
            okButton,
            cancelButton,
            applyButton,
        ]);

        _categoryList.SelectedIndex = 0;
        ShowSelectedPage();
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

    private bool ApplySettings()
    {
        var settings = new SelexSettings
        {
            StartWithWindows = _startWithWindowsCheck.Checked,
            Engine = _engineCombo.SelectedIndex == 1
                ? TranslationEngine.DeepL
                : TranslationEngine.GoogleTranslate,
            SourceLanguage = (_sourceCombo.SelectedValue as string) ?? LanguageCatalog.AutoDetectCode,
            TargetLanguage = (_targetCombo.SelectedValue as string) ?? LanguageCatalog.DefaultTargetCode,
            Hotkey = _pendingChord.ToString(),
            PopupWidth = (int)_widthInput.Value,
            PopupHeight = (int)_heightInput.Value,
            PopupZoomPercent = (int)_zoomInput.Value,
            AutoScrollToAnswer = _autoScrollCheck.Checked,
            CloseOnClickOutside = _closeOutsideCheck.Checked,
            CloseOnEscape = _closeEscapeCheck.Checked,
        }.Normalize();

        var (success, error) = _applyCallback(settings);
        if (!success)
        {
            _categoryList.SelectedIndex = 1;
            _hotkeyStatusLabel.ForeColor = Color.FromArgb(185, 28, 28);
            _hotkeyStatusLabel.Text = error;
            MessageBox.Show(this, error, "Selex Options", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        return true;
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
