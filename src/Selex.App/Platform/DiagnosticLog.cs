using System;
using System.IO;

namespace Selex.App.Platform;

/// <summary>
/// Privacy-safe local diagnostic log under %LOCALAPPDATA%\selex-translate\selex.log.
/// Never records selected text or translation URLs.
/// </summary>
internal static class DiagnosticLog
{
    private const long MaxBytes = 256 * 1024;
    private static readonly object Gate = new();

    public static string LogPath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "selex-translate",
            "selex.log");

    public static void Write(string message)
    {
        try
        {
            lock (Gate)
            {
                var path = LogPath;
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                if (File.Exists(path) && new FileInfo(path).Length > MaxBytes)
                {
                    File.WriteAllText(path, string.Empty);
                }

                var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}{Environment.NewLine}";
                File.AppendAllText(path, line);
            }
        }
        catch
        {
            // Logging must never break lookups.
        }
    }
}
