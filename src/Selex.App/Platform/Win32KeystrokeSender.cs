using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Selex.Core;

namespace Selex.App.Platform;

internal sealed class Win32KeystrokeSender : IKeystrokeSender
{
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
        var deadline = Environment.TickCount64 + 250;
        while (Environment.TickCount64 < deadline)
        {
            if (!AnyModifierDown())
            {
                return;
            }

            await Task.Delay(15, cancellationToken).ConfigureAwait(false);
        }
    }

    public void SendCopy(CopyShortcut shortcut)
    {
        var inputs = new List<NativeMethods.INPUT>(6)
        {
            KeyEvent(NativeMethods.VkControl, keyUp: false),
        };

        if (shortcut == CopyShortcut.CtrlShiftC)
        {
            inputs.Add(KeyEvent(NativeMethods.VkShift, keyUp: false));
        }

        inputs.Add(KeyEvent(NativeMethods.VkC, keyUp: false));
        inputs.Add(KeyEvent(NativeMethods.VkC, keyUp: true));

        if (shortcut == CopyShortcut.CtrlShiftC)
        {
            inputs.Add(KeyEvent(NativeMethods.VkShift, keyUp: true));
        }

        inputs.Add(KeyEvent(NativeMethods.VkControl, keyUp: true));

        var array = inputs.ToArray();
        var size = Marshal.SizeOf<NativeMethods.INPUT>();
        _ = NativeMethods.SendInput((uint)array.Length, array, size);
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

    private static NativeMethods.INPUT KeyEvent(ushort vk, bool keyUp) => new()
    {
        type = NativeMethods.InputKeyboard,
        u = new NativeMethods.InputUnion
        {
            ki = new NativeMethods.KEYBDINPUT
            {
                wVk = vk,
                wScan = 0,
                dwFlags = keyUp ? NativeMethods.KeyeventfKeyup : 0,
                time = 0,
                dwExtraInfo = IntPtr.Zero,
            },
        },
    };
}
