using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Core.Snapping;
using static IdpDrawingTool.Core.Tests.Ents;

namespace IdpDrawingTool.Core.Tests;

/// <summary>수직·접점·교차점의 경계값(F-53, AC-445~448·452·460). 가상 도면만.</summary>
public class PrecisionBoundaryTests
{
    private static SnapResult? Find(DrawingModel m, double x, double y, SnapModes modes, Point2? from = null, double tol = 1) =>
        new SnapService(m).Find(new Point2(x, y), tol, modes, VisibilityFilter.ForDisplay(m, null), from: from);

    [Theory]
    [InlineData(10, true)]
    [InlineData(10.0005, true)]
    [InlineData(10.01, false)]
    [InlineData(-0.01, false)]
    [Trait("AC", "AC-447")]
    public void AC447_FootAtSegmentEnd_WithinThousandth(double fromX, bool found) =>
        Assert.Equal(found, Find(Doc(Ln(1, 0, 0, 10, 0)), 5, 0, SnapModes.Perpendicular, new Point2(fromX, 5)) is not null);

    [Fact]
    [Trait("AC", "AC-447")]
    public void AC447_Arc_FootOutsideSweep_IsNone_CenterAsPrevious_IsNone()
    {
        var arc = Doc(Ar(1, 0, 0, 10, 0, 90));
        Assert.Null(Find(arc, 7.07, 7.07, SnapModes.Perpendicular, new Point2(-20, 5)));
        Assert.Null(Find(arc, 7.07, 7.07, SnapModes.Perpendicular, new Point2(0, 0)));
    }

    [Theory]
    [InlineData(10, false)]
    [InlineData(10.0005, false)]
    [InlineData(10.01, true)]
    [Trait("AC", "AC-448")]
    public void AC448_Tangent_PreviousPointOnCircleBoundary(double distance, bool found) =>
        Assert.Equal(found, Find(Doc(Ci(1, 0, 0, 10)), 10, 0, SnapModes.Tangent, new Point2(distance, 0)) is not null);

    [Fact]
    [Trait("AC", "AC-448")]
    public void AC448_Tangent_ArcWithoutSolutionInSweep_IsNone() =>
        Assert.Null(Find(Doc(Ar(1, 0, 0, 10, 170, 190)), -10, 0, SnapModes.Tangent, new Point2(20, 0)));

    [Theory]
    [InlineData(0.0005, true)]
    [InlineData(0.01, false)]
    [Trait("AC", "AC-445")]
    public void AC445_NearTouchingSegment_ToleranceBoundary(double gap, bool found) =>
        Assert.Equal(found, Find(Doc(Ln(1, 0, 0, 10, 0), Ln(2, 5, gap, 5, 10)), 5, 0, SnapModes.Intersection) is not null);

    [Fact]
    [Trait("AC", "AC-445")]
    public void AC445_ConcentricAndEllipse_NoCandidate()
    {
        Assert.Null(Find(Doc(Ci(1, 0, 0, 10), Ci(2, 0, 0, 10)), 10, 0, SnapModes.Intersection));
        Assert.Null(Find(Doc(El(1, 0, 0, 10, 0.5, 0, 2 * Math.PI), Ln(2, 10, -5, 10, 5)), 10, 0, SnapModes.Intersection));
    }

    [Theory]
    [InlineData(198, true)]
    [InlineData(200, false)]
    [Trait("AC", "AC-460")]
    public void AC460_OnlyNearest200Curves_AreIntersected(int nearer, bool found)
    {
        // 커서에 가까운 평행선 nearer개와, 그보다 먼 세로선 하나. 세로선이 200개 안에 들어야 교차점이 생긴다.
        var lines = Enumerable.Range(1, nearer).Select(i => (Entity)Ln((ulong)i, -10, i * 0.001, 10, i * 0.001))
            .Append(Ln(1000, 0.5, -10, 0.5, 10));
        Assert.Equal(found, Find(Doc(lines, null, null), 0, 0, SnapModes.Intersection) is not null);
    }

    [Fact]
    [Trait("AC", "AC-452")]
    public void AC452_NewKinds_LockedLayerSnaps_OffAndFrozenDoNot()
    {
        var m = Doc(Ln(1, 0, 0, 10, 10, "LOCK"), Ln(2, 0, 10, 10, 0, "LOCK"));
        Assert.NotNull(Find(m, 5, 5, SnapModes.Intersection));
        foreach (var layer in new[] { "OFF", "FRZ" })
        {
            Assert.Null(Find(Doc(Ln(1, 0, 0, 10, 10), Ln(2, 0, 10, 10, 0, layer)), 5, 5, SnapModes.Intersection));
            Assert.Null(Find(Doc(Ln(1, 0, 0, 10, 0, layer)), 3, 0, SnapModes.Perpendicular, new Point2(3, 5)));
        }
    }
}
