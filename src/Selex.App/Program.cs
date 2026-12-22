using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Selex.App.Platform;

namespace Selex.App;

internal static class Program
{
    private const string MutexName = @"Local\SelexTranslateSingleInstance";
    private const string OpenOptionsEventName = @"Local\SelexTranslateOpenOptions";

    [STAThread]
    private static int Main(string[] args)
    {
        // Fast automated verification hook for the critical Win32 SendInput union size.
        if (args.Length == 1 && string.Equals(args[0], "--verify-structs", StringComparison.Ordinal))
        {
            var expected = IntPtr.Size == 8 ? 40 : 28;
            var actual = Marshal.SizeOf<NativeMethods.INPUT>();
            Console.WriteLine($"INPUT size: actual={actual}, expected={expected}, ptrSize={IntPtr.Size}");
            return actual == expected ? 0 : 1;
        }

        using var openOptionsSignal = new EventWaitHandle(
            initialState: false,
            EventResetMode.AutoReset,
            OpenOptionsEventName);

        using var mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        if (!createdNew)
        {
            // Running Selex.exe while it is already active opens its Options dialog.
            openOptionsSignal.Set();
            return 0;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext(openOptionsSignal));
        return 0;
    }
}
