using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Selex.Core;

namespace Selex.App.Platform;

internal sealed class Win32KeystrokeSender : IKeystrokeSender
{
    private const uint KeyeventfExtendedKey = 0x0001;
    private const int ModifierSettleMs = 15;
    private const int KeyHoldMs = 15;
    private const int ReleaseGapMs = 10;

    private static readonly ushort[] Modifiers =
    [
        NativeMethods.VkMenu,
        NativeMethods.VkControl,
        NativeMethods.VkShift,
        NativeMethods.VkLWin,
        NativeMethods.VkRWin,
    ];

    public async Task WaitForModifiersReleasedAsync(CancellationToken cancellationToken)
    {
        var deadline = Environment.TickCount64 + 600;
        while (Environment.TickCount64 < deadline)
        {
            if (!AnyModifierDown())
            {
                return;
            }

            await Task.Delay(15, cancellationToken).ConfigureAwait(false);
        }

        DiagnosticLog.Write("keys warn=modifiers-still-down-after-600ms");
    }

    public void SendCopy(CopyShortcut shortcut)
    {
        // Electron / xterm.js apps (e.g., VS Code's Claude terminal tab) can drop
        // zero-delay batches with wScan=0. Send real hardware scan codes with brief
        // press/hold gaps matching a manual keystroke.
        SendSingle(shortcut, NativeMethods.VkControl, keyUp: false, extended: false);
        if (shortcut == CopyShortcut.CtrlShiftC)
        {
            SendSingle(shortcut, NativeMethods.VkShift, keyUp: false, extended: false);
        }
        Thread.Sleep(ModifierSettleMs);

        if (shortcut == CopyShortcut.CtrlInsert)
        {
            SendSingle(shortcut, NativeMethods.VkInsert, keyUp: false, extended: true);
            Thread.Sleep(KeyHoldMs);
            SendSingle(shortcut, NativeMethods.VkInsert, keyUp: true, extended: true);
        }
        else
        {
            SendSingle(shortcut, NativeMethods.VkC, keyUp: false, extended: false);
            Thread.Sleep(KeyHoldMs);
            SendSingle(shortcut, NativeMethods.VkC, keyUp: true, extended: false);
        }

        Thread.Sleep(ReleaseGapMs);
        if (shortcut == CopyShortcut.CtrlShiftC)
        {
            SendSingle(shortcut, NativeMethods.VkShift, keyUp: true, extended: false);
        }
        SendSingle(shortcut, NativeMethods.VkControl, keyUp: true, extended: false);
    }

    private static void SendSingle(CopyShortcut shortcut, ushort vk, bool keyUp, bool extended)
    {
        var input = new[] { KeyEvent(vk, keyUp, extended) };
        var size = Marshal.SizeOf<NativeMethods.INPUT>();
        var sent = NativeMethods.SendInput(1, input, size);
        if (sent != 1)
        {
            DiagnosticLog.Write($"keys warn=sendinput-failed shortcut={shortcut} vk=0x{vk:X2} keyUp={keyUp} sent={sent}");
        }
    }

    private static bool AnyModifierDown()
    {
        foreach (var vk in Modifiers)
        {
            if ((NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0)
            {
                return true;
            }
        }

        return false;
    }

    private static NativeMethods.INPUT KeyEvent(ushort vk, bool keyUp, bool extended)
    {
        uint flags = 0;
        if (extended) flags |= KeyeventfExtendedKey;
        if (keyUp) flags |= NativeMethods.KeyeventfKeyup;

        var scanCode = (ushort)NativeMethods.MapVirtualKey(vk, NativeMethods.MapvkVkToVsc);

        return new NativeMethods.INPUT
        {
            type = NativeMethods.InputKeyboard,
            u = new NativeMethods.InputUnion
            {
                ki = new NativeMethods.KEYBDINPUT
                {
                    wVk = vk,
                    wScan = scanCode,
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero,
                },
            },
        };
    }
}
