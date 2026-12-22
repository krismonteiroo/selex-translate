using System;
using System.Windows.Forms;
using Selex.Core;

namespace Selex.App.Platform;

internal sealed class Win32HotkeyService : NativeWindow, IDisposable
{
    private const int HotkeyId = 0x5345; // 'SE'
    private const int ProbeHotkeyId = 0x5346;

    private bool _registered;
    private HotkeyChord? _currentChord;

    public event EventHandler? HotkeyPressed;
    public event EventHandler? ClipboardUpdated;

    private bool _listeningClipboard;

    public HotkeyChord? CurrentChord => _currentChord;

    public Win32HotkeyService()
    {
        CreateHandle(new CreateParams());
        _listeningClipboard = NativeMethods.AddClipboardFormatListener(Handle);
    }

    public bool TryRegister(HotkeyChord chord, out string error)
    {
        error = string.Empty;
        if (!chord.IsValid)
        {
            error = "Shortcut must include at least one modifier key (or be F1-F12).";
            return false;
        }

        var previous = _currentChord;
        var wasRegistered = _registered;
        Unregister();

        if (NativeMethods.RegisterHotKey(Handle, HotkeyId, chord.ToWin32Modifiers(), (uint)chord.KeyCode))
        {
            _registered = true;
            _currentChord = chord;
            return true;
        }

        // Restore the previously active shortcut so a failed change never leaves the user deaf.
        if (wasRegistered && previous is not null)
        {
            if (NativeMethods.RegisterHotKey(Handle, HotkeyId, previous.Value.ToWin32Modifiers(), (uint)previous.Value.KeyCode))
            {
                _registered = true;
                _currentChord = previous;
            }
        }

        error = $"Shortcut {chord.ToDisplayString()} is already in use by another application.";
        return false;
    }

    public bool TryCanRegister(HotkeyChord chord)
    {
        if (!chord.IsValid)
        {
            return false;
        }

        if (_registered && _currentChord == chord)
        {
            return true;
        }

        if (NativeMethods.RegisterHotKey(Handle, ProbeHotkeyId, chord.ToWin32Modifiers(), (uint)chord.KeyCode))
        {
            _ = NativeMethods.UnregisterHotKey(Handle, ProbeHotkeyId);
            return true;
        }

        return false;
    }

    public void Unregister()
    {
        if (!_registered)
        {
            return;
        }

        _ = NativeMethods.UnregisterHotKey(Handle, HotkeyId);
        _registered = false;
        _currentChord = null;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WmHotkey && m.WParam.ToInt32() == HotkeyId)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (m.Msg == NativeMethods.WmClipboardUpdate)
        {
            ClipboardUpdated?.Invoke(this, EventArgs.Empty);
            return;
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        Unregister();
        if (_listeningClipboard && Handle != IntPtr.Zero)
        {
            _ = NativeMethods.RemoveClipboardFormatListener(Handle);
            _listeningClipboard = false;
        }
        if (Handle != IntPtr.Zero)
        {
            DestroyHandle();
        }
    }
}
