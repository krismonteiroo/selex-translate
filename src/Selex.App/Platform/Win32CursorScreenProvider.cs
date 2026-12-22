using System.Windows.Forms;
using Selex.Core;

namespace Selex.App.Platform;

internal sealed class Win32CursorScreenProvider : ICursorScreenProvider
{
    public ScreenPoint GetCursorPosition()
    {
        var pos = Cursor.Position;
        return new ScreenPoint(pos.X, pos.Y);
    }

    public ScreenRect GetMonitorWorkArea(ScreenPoint point)
    {
        var area = Screen.FromPoint(new System.Drawing.Point(point.X, point.Y)).WorkingArea;
        return new ScreenRect(area.Left, area.Top, area.Width, area.Height);
    }
}
