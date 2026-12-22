using System;
using System.Diagnostics;
using System.Text;
using Selex.Core;

namespace Selex.App.Platform;

internal sealed class Win32ForegroundWindowInspector : IForegroundWindowInspector
{
    public ForegroundWindowInfo GetForegroundWindow()
    {
        var hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
        {
            return new ForegroundWindowInfo(string.Empty, string.Empty);
        }

        var classBuilder = new StringBuilder(256);
        _ = NativeMethods.GetClassName(hwnd, classBuilder, classBuilder.Capacity);
        var className = classBuilder.ToString();

        var processName = string.Empty;
        _ = NativeMethods.GetWindowThreadProcessId(hwnd, out var pid);
        if (pid != 0)
        {
            try
            {
                using var process = Process.GetProcessById((int)pid);
                processName = process.ProcessName;
            }
            catch
            {
                processName = string.Empty;
            }
        }

        return new ForegroundWindowInfo(processName, className);
    }
}
