using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Selex.App.Platform;
using Selex.Core;

namespace Selex.App.Forms;

internal sealed class PopupForm : Form, IPopupPresenter
{
    private readonly Panel _header;
    private readonly Label _titleLabel;
    private readonly Button _pinButton;
    private readonly Button _optionsButton;
    private readonly Button _openButton;
    private readonly Button _closeButton;
    private readonly WebView2 _webView;
    private readonly Label _statusLabel;

    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _webViewReady;
    private bool _allowDispose;
    private bool _isPinned;
    private bool _previewMode;
    private PopupRequest? _currentRequest;

    public event EventHandler? OptionsRequested;

    public bool IsPreviewOpen => _previewMode && Visible;

    public PopupForm()
    {
        Text = "Selex";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = false;
        KeyPreview = true;
        BackColor = Color.FromArgb(45, 55, 72);
        Padding = new Padding(1);
        Size = new Size(360, 240);
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

        _header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 24,
            BackColor = Color.FromArgb(241, 245, 249),
            Padding = new Padding(8, 0, 2, 0),
        };
        _header.MouseDown += DragHeader;

        _titleLabel = new Label
        {
            Text = "Selex",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(30, 41, 59),
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold, GraphicsUnit.Point),
        };
        _titleLabel.MouseDown += DragHeader;

        _closeButton = CreateHeaderButton("×", "Close (Esc)", 24);
        _closeButton.Click += (_, _) => HidePopup();

        _optionsButton = CreateHeaderButton("⚙", "Options", 24);
        _optionsButton.Click += (_, _) =>
        {
            if (!_isPinned && !_previewMode)
            {
                HidePopup();
            }
            OptionsRequested?.Invoke(this, EventArgs.Empty);
        };

        _openButton = CreateHeaderButton("↗", "Open in default browser", 24);
        _openButton.Click += (_, _) => OpenCurrentInBrowser();

        _pinButton = CreateHeaderButton("Pin", "Keep pop-up open when clicking outside", 42);
        _pinButton.Click += (_, _) => TogglePin();

        _header.Controls.Add(_titleLabel);
        _header.Controls.Add(_pinButton);
        _header.Controls.Add(_openButton);
        _header.Controls.Add(_optionsButton);
        _header.Controls.Add(_closeButton);

        var bodyHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
        };

        _statusLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Loading translator...",
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(100, 116, 139),
            BackColor = Color.White,
        };

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Color.White,
            Visible = false,
        };
        _webView.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape && !_previewMode && (_currentRequest?.CloseOnEscape ?? true))
            {
                e.SuppressKeyPress = true;
                HidePopup();
            }
        };

        bodyHost.Controls.Add(_webView);
        bodyHost.Controls.Add(_statusLabel);

        Controls.Add(bodyHost);
        Controls.Add(_header);

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape && !_previewMode && (_currentRequest?.CloseOnEscape ?? true))
            {
                e.SuppressKeyPress = true;
                HidePopup();
            }
        };

        Deactivate += (_, _) =>
        {
            if (!_isPinned && !_previewMode && (_currentRequest?.CloseOnClickOutside ?? true))
            {
                HidePopup();
            }
        };

        FormClosing += (_, e) =>
        {
            if (!_allowDispose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HidePopup();
            }
        };

        // Ensure window handle exists immediately so STA Invoke calls from background threads work.
        _ = Handle;
    }

    public async Task PreWarmAsync()
    {
        try
        {
            await EnsureWebViewReadyAsync().ConfigureAwait(true);
        }
        catch
        {
            // Keep app running; error will surface clearly if the user invokes a lookup.
        }
    }

    public async Task ShowTranslationAsync(PopupRequest request, CancellationToken cancellationToken = default)
    {
        if (InvokeRequired)
        {
            var tcs = new TaskCompletionSource();
            BeginInvoke(async () =>
            {
                try
                {
                    await ShowTranslationCoreAsync(request, preview: false, activate: true, cancellationToken).ConfigureAwait(true);
                    tcs.SetResult();
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            });
            await tcs.Task.ConfigureAwait(false);
            return;
        }

        await ShowTranslationCoreAsync(request, preview: false, activate: true, cancellationToken).ConfigureAwait(true);
    }

    public Task ShowPreviewAsync(PopupRequest request) =>
        ShowTranslationCoreAsync(request, preview: true, activate: false, CancellationToken.None);

    public async Task UpdatePreviewAsync(PopupRequest request, bool reloadPage)
    {
        if (!_previewMode)
        {
            return;
        }

        if (reloadPage || _currentRequest?.Url != request.Url)
        {
            await ShowTranslationCoreAsync(request, preview: true, activate: false, CancellationToken.None)
                .ConfigureAwait(true);
            return;
        }

        _currentRequest = request;
        SetBounds(request.Bounds.Left, request.Bounds.Top, request.Bounds.Width, request.Bounds.Height);
        if (_webViewReady)
        {
            _webView.ZoomFactor = request.ZoomFactor;
            await ApplyScrollNowAsync(request).ConfigureAwait(true);
        }
    }

    public void HidePreview()
    {
        _previewMode = false;
        HidePopup();
    }

    public void DisposeForExit()
    {
        _allowDispose = true;
        if (!IsDisposed)
        {
            Close();
            Dispose();
        }
    }

    private async Task ShowTranslationCoreAsync(
        PopupRequest request,
        bool preview,
        bool activate,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _previewMode = preview;
        _currentRequest = request;

        var providerTitle = request.Engine switch
        {
            TranslationEngine.DeepL => "DeepL",
            TranslationEngine.YandexTranslate => "Yandex Translate",
            _ => "Google Translate",
        };
        _titleLabel.Text = preview
            ? $"Selex Preview — {providerTitle}"
            : $"Selex — {providerTitle}";

        SetBounds(request.Bounds.Left, request.Bounds.Top, request.Bounds.Width, request.Bounds.Height);
        if (!Visible)
        {
            Show();
        }

        BringToFront();
        if (activate)
        {
            Activate();
        }

        try
        {
            await EnsureWebViewReadyAsync().ConfigureAwait(true);
            _webView.ZoomFactor = request.ZoomFactor;
            _statusLabel.Visible = false;
            _webView.Visible = true;

            var targetUri = new Uri(request.Url);
            if (request.Engine == TranslationEngine.DeepL &&
                _webView.CoreWebView2 is not null &&
                _webView.Source is not null &&
                string.Equals(_webView.Source.Host, targetUri.Host, StringComparison.OrdinalIgnoreCase) &&
                _webView.Source.AbsolutePath.StartsWith("/en/translator", StringComparison.OrdinalIgnoreCase))
            {
                // Update the fragment via JS so DeepL's client-side router always reloads the new text.
                var fragmentLiteral = JsonSerializer.Serialize(targetUri.Fragment);
                await _webView.CoreWebView2
                    .ExecuteScriptAsync($"window.location.hash = {fragmentLiteral};")
                    .ConfigureAwait(true);
                await InjectScriptsAsync(request).ConfigureAwait(true);
            }
            else
            {
                _webView.Source = targetUri;
            }
        }
        catch (Exception ex)
        {
            DiagnosticLog.Write($"popup-error type={ex.GetType().Name} msg={ex.Message}");
            _webView.Visible = false;
            _statusLabel.Visible = true;
            _statusLabel.Text = $"WebView2 error:\n{ex.Message}\n\nClick ↗ to open in your browser.";
        }
    }

    private async Task EnsureWebViewReadyAsync()
    {
        if (_webViewReady)
        {
            return;
        }

        await _initLock.WaitAsync().ConfigureAwait(true);
        try
        {
            if (_webViewReady)
            {
                return;
            }

            var userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "selex-translate",
                "webview2");
            Directory.CreateDirectory(userDataFolder);

            var environment = await CoreWebView2Environment
                .CreateAsync(browserExecutableFolder: null, userDataFolder: userDataFolder)
                .ConfigureAwait(true);

            await _webView.EnsureCoreWebView2Async(environment).ConfigureAwait(true);

            var core = _webView.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;

            core.WebMessageReceived += (_, e) =>
            {
                try
                {
                    if (string.Equals(e.TryGetWebMessageAsString(), "close", StringComparison.Ordinal) &&
                        !_previewMode &&
                        (_currentRequest?.CloseOnEscape ?? true))
                    {
                        HidePopup();
                    }
                }
                catch
                {
                    // Ignore non-string messages from third-party scripts.
                }
            };

            core.NavigationCompleted += async (_, e) =>
            {
                if (_currentRequest is not null)
                {
                    LogNavigationMeta(core.Source, e.IsSuccess);
                }

                if (!e.IsSuccess || _currentRequest is null)
                {
                    return;
                }

                await InjectScriptsAsync(_currentRequest).ConfigureAwait(true);
            };

            await core
                .AddScriptToExecuteOnDocumentCreatedAsync(AutoScrollScript.BuildEscapeListener())
                .ConfigureAwait(true);

            _webViewReady = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    private async Task InjectScriptsAsync(PopupRequest request)
    {
        if (!_webViewReady || _webView.CoreWebView2 is null)
        {
            return;
        }

        try
        {
            await _webView.CoreWebView2
                .ExecuteScriptAsync(AutoScrollScript.BuildEscapeListener())
                .ConfigureAwait(true);

            var scrollScript = AutoScrollScript.Build(
                request.Engine,
                request.TargetLanguage,
                request.AutoScroll,
                request.AutoScrollOffsetPx);

            if (!string.IsNullOrEmpty(scrollScript))
            {
                await _webView.CoreWebView2.ExecuteScriptAsync(scrollScript).ConfigureAwait(true);
            }
        }
        catch
        {
            // Non-fatal: the unmodified page remains visible and usable.
        }
    }

    private async Task ApplyScrollNowAsync(PopupRequest request)
    {
        if (!_webViewReady || _webView.CoreWebView2 is null)
        {
            return;
        }

        try
        {
            var script = AutoScrollScript.BuildScrollNow(
                request.Engine,
                request.TargetLanguage,
                request.AutoScroll,
                request.AutoScrollOffsetPx);
            await _webView.CoreWebView2.ExecuteScriptAsync(script).ConfigureAwait(true);
        }
        catch
        {
            // Non-fatal during live preview drag.
        }
    }

    private static void LogNavigationMeta(string? source, bool isSuccess)
    {
        if (string.IsNullOrWhiteSpace(source) || !Uri.TryCreate(source, UriKind.Absolute, out var uri))
        {
            return;
        }

        // Privacy-safe: log only host, path, and language-pair metadata — never the translated text.
        var fragPrefix = string.Empty;
        if (!string.IsNullOrEmpty(uri.Fragment))
        {
            var parts = uri.Fragment.TrimStart('#').Split('/');
            fragPrefix = parts.Length >= 2 ? $"{parts[0]}/{parts[1]}" : $"len={uri.Fragment.Length}";
        }

        DiagnosticLog.Write($"nav ok={isSuccess} host={uri.Host} path={uri.AbsolutePath} hash={fragPrefix}");
    }

    private void HidePopup()
    {
        if (!IsDisposed && Visible)
        {
            Hide();
        }
    }

    private void TogglePin()
    {
        _isPinned = !_isPinned;
        _pinButton.Text = _isPinned ? "Pinned" : "Pin";
        _pinButton.ForeColor = _isPinned
            ? Color.FromArgb(15, 118, 110)
            : Color.FromArgb(71, 85, 105);
        _pinButton.Font = new Font(
            _pinButton.Font,
            _isPinned ? FontStyle.Bold : FontStyle.Regular);
    }

    private void OpenCurrentInBrowser()
    {
        if (_currentRequest is null)
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _currentRequest.Url,
                UseShellExecute = true,
            });
            if (!_isPinned && !_previewMode)
            {
                HidePopup();
            }
        }
        catch
        {
            // Ignore shell launch errors.
        }
    }

    private void DragHeader(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        _ = NativeMethods.ReleaseCapture();
        _ = NativeMethods.SendMessage(Handle, NativeMethods.WmNclButtonDown, NativeMethods.HtCaption, IntPtr.Zero);
    }

    private static Button CreateHeaderButton(string text, string tooltipText, int width)
    {
        var button = new Button
        {
            Text = text,
            Dock = DockStyle.Right,
            Width = width,
            FlatStyle = FlatStyle.Flat,
            TabStop = false,
            Cursor = Cursors.Hand,
            ForeColor = Color.FromArgb(71, 85, 105),
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point),
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(226, 232, 240);
        var tip = new ToolTip();
        tip.SetToolTip(button, tooltipText);
        return button;
    }
}
