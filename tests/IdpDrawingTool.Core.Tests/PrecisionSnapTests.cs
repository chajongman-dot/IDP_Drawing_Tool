using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Core.Snapping;
using static IdpDrawingTool.Core.Tests.Ents;

namespace IdpDrawingTool.Core.Tests;

/// <summary>객체 스냅 추가(F-53, AC-444~450). 가상 도면만.</summary>
public class PrecisionSnapTests
{
    private static SnapResult? Find(DrawingModel m, double x, double y, SnapModes modes = SnapModes.All, Point2? from = null, double tol = 1) =>
        new SnapService(m).Find(new Point2(x, y), tol, modes, VisibilityFilter.ForDisplay(m, null), from: from);

    private static void Assert2(SnapResult? r, SnapKind kind, double x, double y)
    {
        Assert.NotNull(r);
        Assert.Equal(kind, r!.Kind);
        Assert.Equal(x, r.Point.X, 3);
        Assert.Equal(y, r.Point.Y, 3);
    }

    [Fact]
    [Trait("AC", "AC-444")]
    public void AC444_Center_ByCenterPointOrByLine_CircleArcEllipsePolylineArc()
    {
        var m = Doc(Ci(1, 0, 0, 20), Ar(2, 100, 0, 50, 0, 90), El(3, 300, 0, 10, 0.5, 0, 2 * Math.PI), Pl(4, false, "0", (400, 0, 1), (420, 0, 0)));
        Assert2(Find(m, 0.2, 0.2, SnapModes.Center), SnapKind.Center, 0, 0);
        Assert2(Find(m, -20.3, 0, SnapModes.Center), SnapKind.Center, 0, 0); // 원 선 위
        Assert2(Find(m, 100.2, 0.2, SnapModes.Center), SnapKind.Center, 100, 0); // 호 중심(경계 상자 밖)
        Assert2(Find(m, 300.2, 0, SnapModes.Center), SnapKind.Center, 300, 0);
        Assert2(Find(m, 410, 0.2, SnapModes.Center), SnapKind.Center, 410, 0);
        Assert.Null(Find(m, 0.2, 0.2, SnapModes.Endpoint));
    }

    [Fact]
    [Trait("AC", "AC-444")]
    public void AC444_Center_InsideBlock_HiddenLayerExcluded_AndRebuiltAfterEdit()
    {
        var block = Blk("B", Ar(100, 0, 0, 10, 0, 90));
        var m = Doc([Ins(1, "B", 50, 50, sx: 2, sy: 2), Ar(2, 200, 0, 30, 0, 90, "OFF")], [block], null);
        var s = new SnapService(m);
        var f = VisibilityFilter.ForDisplay(m, null);
        Assert2(s.Find(new Point2(50.2, 50), 1, SnapModes.Center, f), SnapKind.Center, 50, 50);
        Assert.Null(s.Find(new Point2(200, 0), 1, SnapModes.Center, f));
        m.ModelSpace.Add(Ar(3, 500, 500, 40, 0, 90));
        Assert2(s.Find(new Point2(500, 500), 1, SnapModes.Center, f), SnapKind.Center, 500, 500);
    }

    [Fact]
    [Trait("AC", "AC-446")]
    public void AC446_Quadrant_InSweepOnly_NonUniformBlockExcluded()
    {
        var m = Doc(Ci(1, 0, 0, 10), Ar(2, 100, 0, 10, 45, 135));
        foreach (var (x, y) in new[] { (10.0, 0.0), (0.0, 10.0), (-10.0, 0.0), (0.0, -10.0) })
        {
            Assert2(Find(m, x + 0.2, y + 0.2, SnapModes.Quadrant), SnapKind.Quadrant, x, y);
        }

        Assert2(Find(m, 100, 10.2, SnapModes.Quadrant), SnapKind.Quadrant, 100, 10);
        Assert.Null(Find(m, 110, 0, SnapModes.Quadrant));
        var block = Blk("B", Ci(100, 0, 0, 10));
        var squashed = Doc([Ins(1, "B", 0, 0, sx: 2, sy: 1)], [block], null);
        Assert.Null(Find(squashed, 20, 0, SnapModes.Quadrant));
        Assert2(Find(squashed, 0, 0, SnapModes.Center), SnapKind.Center, 0, 0);
        var mirrored = Doc([Ins(1, "B2", 0, 0, sx: -1, sy: 1)], [Blk("B2", Ar(100, 0, 0, 10, -45, 45))], null);
        Assert2(Find(mirrored, -10, 0, SnapModes.Quadrant), SnapKind.Quadrant, -10, 0);
        Assert.Null(Find(mirrored, 10, 0, SnapModes.Quadrant));
    }

    [Fact]
    [Trait("AC", "AC-445")]
    public void AC445_Intersection_LinesArcsBlocks_NoVirtualOrOverlap()
    {
        var m = Doc(Ln(1, 0, 0, 10, 10), Ln(2, 0, 10, 10, 0));
        Assert2(Find(m, 5.3, 5.2, SnapModes.Intersection), SnapKind.Intersection, 5, 5);
        Assert.Null(Find(Doc(Ln(1, 0, 0, 4, 0), Ln(2, 5, -5, 5, 5)), 5, 0, SnapModes.Intersection)); // 연장선
        Assert.Null(Find(Doc(Ln(1, 0, 0, 10, 0), Ln(2, 5, 0, 20, 0)), 7, 0, SnapModes.Intersection)); // 겹침
        Assert2(Find(Doc(Ln(1, -20, 6, 20, 6), Ci(2, 0, 0, 10)), 8.2, 6.1, SnapModes.Intersection), SnapKind.Intersection, 8, 6);
        Assert2(Find(Doc(Ci(1, 0, 0, 10), Ci(2, 16, 0, 10)), 8, 6.2, SnapModes.Intersection), SnapKind.Intersection, 8, 6);
        Assert2(Find(Doc(Ci(1, 0, 0, 10), Ln(2, -5, 10, 5, 10)), 0.2, 10, SnapModes.Intersection), SnapKind.Intersection, 0, 10); // 접촉
        Assert.Null(Find(Doc(Ar(1, 0, 0, 10, 90, 180), Ln(2, -20, 6, 20, 6)), 8, 6, SnapModes.Intersection));
        var block = Blk("B", Ln(100, 0, 0, 10, 10));
        var inBlock = Doc([Ins(1, "B", 100, 0), Ln(2, 100, 10, 110, 0)], [block], null);
        Assert2(Find(inBlock, 105, 5, SnapModes.Intersection), SnapKind.Intersection, 105, 5);
    }

    [Fact]
    [Trait("AC", "AC-445")]
    public void AC445_Intersection_LargeCoordinates_WithinThousandth()
    {
        const double O = 1e9;
        var m = Doc(Ln(1, O, O, O + 10, O + 10), Ln(2, O, O + 10, O + 10, O));
        Assert2(Find(m, O + 5.2, O + 5, SnapModes.Intersection), SnapKind.Intersection, O + 5, O + 5);
    }

    [Fact]
    [Trait("AC", "AC-452")]
    public void AC452_Intersection_IncludesPendingPolylineSegments()
    {
        var m = Doc(Ln(1, 5, -5, 5, 5));
        var r = new SnapService(m).Find(new Point2(5.1, 0.1), 1, SnapModes.Intersection, VisibilityFilter.ForDisplay(m, null), [new Point2(0, 0), new Point2(10, 0)]);
        Assert2(r, SnapKind.Intersection, 5, 0);
    }

    [Fact]
    [Trait("AC", "AC-460")]
    public void AC460_Intersection_ManyCurvesAtOnePoint_IsCappedAndAnswers()
    {
        var lines = Enumerable.Range(1, 1000).Select(i => (Entity)Ln((ulong)i, -10, -10 * Math.Sin(i * 0.001), 10, 10 * Math.Sin(i * 0.001)));
        Assert.NotNull(Find(Doc(lines, null, null), 0, 0, SnapModes.Intersection));
    }

    [Fact]
    [Trait("AC", "AC-447")]
    [Trait("AC", "AC-449")]
    public void AC447_AC449_Perpendicular_FootInRangeOnly_NeedsPreviousPoint()
    {
        var m = Doc(Ln(1, 0, 0, 10, 0));
        var from = new Point2(3, 5);
        Assert2(Find(m, 8, 0.3, SnapModes.Perpendicular, from), SnapKind.Perpendicular, 3, 0); // 발이 커서에서 멀어도 낸다
        Assert.Null(Find(m, 8, 0.3, SnapModes.Perpendicular));
        Assert.Null(Find(m, 8, 0.3, SnapModes.Perpendicular, new Point2(30, 5))); // 연장선
        var circle = Doc(Ci(1, 0, 0, 10));
        Assert2(Find(circle, -10.2, 0, SnapModes.Perpendicular, new Point2(20, 0)), SnapKind.Perpendicular, -10, 0);
        Assert.Null(Find(circle, 10, 0, SnapModes.Perpendicular, new Point2(0, 0)));
    }

    [Fact]
    [Trait("AC", "AC-448")]
    [Trait("AC", "AC-449")]
    public void AC448_Tangent_NearestSolutionInRange_NoneInsideCircle()
    {
        var m = Doc(Ci(1, 0, 0, 10));
        var from = new Point2(20, 0);
        var h = 10 * Math.Sin(Rad(60));
        Assert2(Find(m, 0, 10.3, SnapModes.Tangent, from), SnapKind.Tangent, 5, h);
        Assert2(Find(m, 0, -10.3, SnapModes.Tangent, from), SnapKind.Tangent, 5, -h);
        Assert.Null(Find(m, 0, 10, SnapModes.Tangent, new Point2(3, 3)));
        Assert.Null(Find(m, 0, 10, SnapModes.Tangent));
        var lower = Doc(Ar(1, 0, 0, 10, 180, 360));
        Assert2(Find(lower, 0, -10, SnapModes.Tangent, from), SnapKind.Tangent, 5, -h);
    }

    [Fact]
    [Trait("AC", "AC-450")]
    public void AC450_PerpendicularBeforeTangentBeforeCenterOnLine()
    {
        var m = Doc(Ci(1, 0, 0, 10));
        var from = new Point2(20, 0);
        Assert.Equal(SnapKind.Perpendicular, Find(m, 0, 10, SnapModes.Perpendicular | SnapModes.Tangent | SnapModes.Center, new Point2(0, 30))!.Kind);
        Assert.Equal(SnapKind.Tangent, Find(m, 0, 10, SnapModes.Tangent | SnapModes.Center, from)!.Kind);
        Assert.Equal(SnapKind.Center, Find(m, 0, 10, SnapModes.Center, from)!.Kind);
    }

    [Fact]
    [Trait("AC", "AC-450")]
    public void AC450_Priority_WithinOnePixel_KindWins_OtherwiseNearest_PointBeatsOnLine()
    {
        // 끝점 (0,0)과 중심 (0.05,0): 1px(= tol/10 = 0.1) 이내면 끝점.
        var m = Doc(Ln(1, 0, 0, 0, 50), Ci(2, 0.05, 0, 30));
        Assert2(Find(m, 0.05, 0), SnapKind.Endpoint, 0, 0);
        // 1px 넘게 가까우면 거리 순.
        var far = Doc(Ln(1, 0, 0, 0, 50), Ci(2, 0.5, 0, 30));
        Assert2(Find(far, 0.5, 0), SnapKind.Center, 0.5, 0);
        // 점 후보가 원 선 위 중심보다 앞선다.
        var line = Doc(Ci(1, 0, 0, 10), Ln(2, 10.5, 0, 40, 0));
        Assert2(Find(line, 10, 0, SnapModes.Endpoint | SnapModes.Center), SnapKind.Endpoint, 10.5, 0);
    }
}
