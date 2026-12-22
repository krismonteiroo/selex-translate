using Selex.Core;

namespace Selex.Tests;

public sealed class PopupPlacementTests
{
    private static readonly ScreenRect PrimaryMonitor = new(0, 0, 1920, 1040);

    [Fact]
    public void Compute_NormalCursor_PlacesRightAndBelowWithOffset()
    {
        var bounds = PopupPlacement.Compute(
            new ScreenPoint(500, 400),
            PrimaryMonitor,
            width: 360,
            height: 240,
            offset: 12);

        Assert.Equal(new ScreenRect(512, 412, 360, 240), bounds);
    }

    [Fact]
    public void Compute_NearRightEdge_FlipsLeftOfCursor()
    {
        var bounds = PopupPlacement.Compute(
            new ScreenPoint(1800, 400),
            PrimaryMonitor,
            width: 360,
            height: 240,
            offset: 12);

        Assert.Equal(new ScreenRect(1800 - 360 - 12, 412, 360, 240), bounds);
    }

    [Fact]
    public void Compute_NearBottomEdge_FlipsAboveCursor()
    {
        var bounds = PopupPlacement.Compute(
            new ScreenPoint(500, 900),
            PrimaryMonitor,
            width: 360,
            height: 240,
            offset: 12);

        Assert.Equal(new ScreenRect(512, 900 - 240 - 12, 360, 240), bounds);
    }

    [Fact]
    public void Compute_NearBottomRightCorner_FlipsLeftAndAbove()
    {
        var bounds = PopupPlacement.Compute(
            new ScreenPoint(1900, 1020),
            PrimaryMonitor,
            width: 360,
            height: 240,
            offset: 12);

        Assert.Equal(new ScreenRect(1900 - 360 - 12, 1020 - 240 - 12, 360, 240), bounds);
    }

    [Fact]
    public void Compute_SecondaryMonitorWithNegativeCoordinates_StaysInsideLeftMonitor()
    {
        var leftMonitor = new ScreenRect(-1920, 0, 1920, 1040);

        var bounds = PopupPlacement.Compute(
            new ScreenPoint(-100, 950),
            leftMonitor,
            width: 360,
            height: 240,
            offset: 12);

        Assert.Equal(new ScreenRect(-100 - 360 - 12, 950 - 240 - 12, 360, 240), bounds);
        Assert.True(bounds.Left >= leftMonitor.Left);
        Assert.True(bounds.Right <= leftMonitor.Right);
        Assert.True(bounds.Top >= leftMonitor.Top);
        Assert.True(bounds.Bottom <= leftMonitor.Bottom);
    }

    [Fact]
    public void Compute_CursorNearLeftTopOfNegativeMonitor_ClampsInsideWorkArea()
    {
        var leftMonitor = new ScreenRect(-1920, -1080, 1920, 1040);

        var bounds = PopupPlacement.Compute(
            new ScreenPoint(-1918, -1075),
            leftMonitor,
            width: 360,
            height: 240,
            offset: 12);

        Assert.Equal(-1906, bounds.Left);
        Assert.Equal(-1063, bounds.Top);
    }

    [Fact]
    public void Compute_PopupLargerThanWorkArea_ClampsToTopLeftAndShrinksToFit()
    {
        var tinyMonitor = new ScreenRect(100, 50, 300, 200);

        var bounds = PopupPlacement.Compute(
            new ScreenPoint(200, 150),
            tinyMonitor,
            width: 500,
            height: 400,
            offset: 12);

        Assert.Equal(new ScreenRect(100, 50, 300, 200), bounds);
    }
}
