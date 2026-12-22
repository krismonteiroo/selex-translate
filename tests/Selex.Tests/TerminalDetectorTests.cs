using Selex.Core;

namespace Selex.Tests;

public sealed class TerminalDetectorTests
{
    [Theory]
    [InlineData("WindowsTerminal", "CASCADIA_HOSTING_WINDOW_CLASS")]
    [InlineData("windowsterminal.exe", "")]
    [InlineData("powershell", "ConsoleWindowClass")]
    [InlineData("pwsh.exe", "ConsoleWindowClass")]
    [InlineData("cmd", "ConsoleWindowClass")]
    [InlineData("mintty", "mintty")]
    [InlineData("alacritty", "Alacritty")]
    [InlineData("wezterm-gui", "org.wezfurlong.wezterm")]
    [InlineData("conhost.exe", "ConsoleWindowClass")]
    [InlineData("kitty", "")]
    [InlineData("Hyper", "")]
    [InlineData("unknown-app", "CASCADIA_HOSTING_WINDOW_CLASS")]
    [InlineData("unknown-app", "ConsoleWindowClass")]
    public void IsTerminal_MatchesKnownTerminalProcessesAndClasses(string processName, string className)
    {
        Assert.True(TerminalDetector.IsTerminal(processName, className));
    }

    [Theory]
    [InlineData("chrome", "Chrome_WidgetWin_1")]
    [InlineData("msedge.exe", "Chrome_WidgetWin_1")]
    [InlineData("notepad", "Notepad")]
    [InlineData("Code", "Chrome_WidgetWin_1")]
    [InlineData("OUTLOOK", "rctrl_renwnd32")]
    [InlineData("Acrobat", "AcrobatSDIWindow")]
    [InlineData("", "")]
    public void IsTerminal_DoesNotMisclassifyStandardApps(string processName, string className)
    {
        Assert.False(TerminalDetector.IsTerminal(processName, className));
    }
}
