namespace Selex.Core;

public static class PopupPlacement
{
    public const int DefaultOffset = 12;

    public static ScreenRect Compute(
        ScreenPoint cursor,
        ScreenRect workArea,
        int width,
        int height,
        int offset = DefaultOffset)
    {
        var actualWidth = Math.Min(Math.Max(1, width), Math.Max(1, workArea.Width));
        var actualHeight = Math.Min(Math.Max(1, height), Math.Max(1, workArea.Height));

        var x = cursor.X + offset;
        if (x + actualWidth > workArea.Right)
        {
            x = cursor.X - actualWidth - offset;
        }

        var y = cursor.Y + offset;
        if (y + actualHeight > workArea.Bottom)
        {
            y = cursor.Y - actualHeight - offset;
        }

        var maxLeft = Math.Max(workArea.Left, workArea.Right - actualWidth);
        var maxTop = Math.Max(workArea.Top, workArea.Bottom - actualHeight);

        x = Math.Clamp(x, workArea.Left, maxLeft);
        y = Math.Clamp(y, workArea.Top, maxTop);

        return new ScreenRect(x, y, actualWidth, actualHeight);
    }
}
