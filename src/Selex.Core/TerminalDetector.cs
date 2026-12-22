namespace Selex.Core;

public static class TerminalDetector
{
    private static readonly HashSet<string> TerminalProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "windowsterminal",
        "powershell",
        "pwsh",
        "cmd",
        "mintty",
        "alacritty",
        "wezterm-gui",
        "conhost",
        "hyper",
        "kitty",
    };

    private static readonly HashSet<string> TerminalWindowClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "ConsoleWindowClass",
        "CASCADIA_HOSTING_WINDOW_CLASS",
    };

    public static bool IsTerminal(string? processName, string? windowClassName)
    {
        if (!string.IsNullOrWhiteSpace(windowClassName) &&
            TerminalWindowClasses.Contains(windowClassName.Trim()))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(processName))
        {
            return false;
        }

        var normalized = processName.Trim();
        if (normalized.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            normalized = normalized[..^4];
        }

        return TerminalProcesses.Contains(normalized);
    }
}
