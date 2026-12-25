using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Tests;

/// <summary>다듬기(F-55~F-58)의 기하 퇴화: 접선·끝점 접촉·겹침·자기교차·교차 없음(QA 보강). 가상 도면만 쓴다.</summary>
public class ModifyEdgeTests
{
    private static readonly Extents2 Area = new(new Point2(-100, -100), new Point2(100, 100));

    private static Curve2 Seg(double x1, double y1, double x2, double y2) => Curve2.Segment(new(x1, y1), new(x2, y2));

    private static void Near(Point2 expected, Point2 actual) =>
        Assert.True(CurveMath.Distance(expected, actual) < 1e-6, $"{expected} != {actual}");

    [Fact]
    public void AC474_Trim_TangentCircle_CutsAtTheTangentPoint()
    {
        var plan = TrimGeometry.Trim(Ents.Ln(1, -10, 10, 10, 10), new(5, 10), [Curve2.Circle(new(0, 0), 10)]).Plan!;
        Near(new(0, 10), ((LineEntity)plan.Kept!).End);
        Assert.Empty(plan.Added);
    }

    [Fact]
    public void AC477_Circle_OneTangent_Refused_TwoTangents_BecomesArc()
    {
        var circle = Ents.Ci(1, 0, 0, 10);
        var one = Seg(10, -20, 10, 20);
        Assert.Equal(ModifyFailure.NoBoundary, TrimGeometry.Trim(circle, new(-10, 0), [one, one]).Failure);
        var arc = (ArcEntity)Assert.Single(TrimGeometry.Trim(circle, new(7, 7), [one, Seg(-20, 10, 20, 10)]).Plan!.Added);
        Assert.Equal(Ents.Rad(90), arc.StartAngle, 6);
        Assert.Equal(0, arc.EndAngle, 6);
    }

    [Theory]
    [InlineData(3, 0, 7, 0)] // 같은 직선 위의 겹침
    [InlineData(0, 0, 10, 0)] // 똑같은 선
    [InlineData(0, 1, 10, 1)] // 평행
    [InlineData(5, 0.01, 5, 9)] // 허용 오차 밖
    public void AC475_Trim_OverlapParallelOrGap_IsNoBoundary(double x1, double y1, double x2, double y2) =>
        Assert.Equal(ModifyFailure.NoBoundary, TrimGeometry.Trim(Ents.Ln(1, 0, 0, 10, 0), new(2, 0), [Seg(x1, y1, x2, y2)]).Failure);

    [Fact]
    public void AC475_Trim_SameOrConcentricCircle_And_ArcEndTouch_IsNoBoundary()
    {
        var circle = Ents.Ci(1, 0, 0, 10);
        Assert.Equal(ModifyFailure.NoBoundary, TrimGeometry.Trim(circle, new(10, 0), [Curve2.Circle(new(0, 0), 10), Curve2.Circle(new(0, 0), 5)]).Failure);
        Assert.Equal(ModifyFailure.NoBoundary, TrimGeometry.Trim(Ents.Ar(2, 0, 0, 10, 0, 180), new(0, 10), [Seg(10, -5, 10, 5)]).Failure);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.0005)]
    public void AC474_Trim_BoundaryEndingOnTheTarget_Counts(double gap)
    {
        var plan = TrimGeometry.Trim(Ents.Ln(1, 0, 0, 10, 0), new(2, 0), [Seg(5, gap, 5, 9)]).Plan!;
        Near(new(5, 0), ((LineEntity)plan.Kept!).Start);
    }

    [Fact]
    public void AC478_ClosedPolyline_CutThroughTwoCorners_SeamCountedOnce()
    {
        var square = Ents.Pl(1, true, "0", (0, 0, 0), (10, 0, 0), (10, 10, 0), (0, 10, 0));
        var kept = (PolylineEntity)TrimGeometry.Trim(square, new(5, 0), [Seg(-5, -5, 15, 15)]).Plan!.Kept!;
        Assert.False(kept.IsClosed);
        Assert.Equal([new Point2(10, 10), new Point2(0, 10), new Point2(0, 0)], kept.Vertices.Select(v => v.Point));
    }

    [Fact]
    public void AC478_SelfCrossingPolyline_OwnCrossingIgnored_ExternalBoundaryWorks()
    {
        var bow = Ents.Pl(1, false, "0", (0, 0, 0), (10, 10, 0), (10, 0, 0), (0, 10, 0));
        Assert.Equal(ModifyFailure.NoBoundary, TrimGeometry.Trim(bow, new(2, 2), []).Failure);
        var kept = (PolylineEntity)TrimGeometry.Trim(bow, new(2, 2), [Seg(5, -5, 5, 15)]).Plan!.Kept!;
        Near(new(5, 5), kept.Vertices[0].Point);
        Assert.Equal(4, kept.Vertices.Count);
        Near(new(0, 10), kept.Vertices[^1].Point);
    }

    [Fact]
    public void AC478_ClockwiseBulge_Trim_KeepsDirection()
    {
        // (0,0)→(20,0) 위쪽 반원(bulge -1)을 x=10에서 잘라 왼쪽 절반을 없앤다.
        var plan = TrimGeometry.Trim(Ents.Pl(1, false, "0", (0, 0, -1), (20, 0, 0)), new(3, 7), [Seg(10, 0.5, 10, 20)]).Plan!;
        var kept = (PolylineEntity)plan.Kept!;
        Near(new(10, 10), kept.Vertices[0].Point);
        Assert.Equal(-Math.Tan(Math.PI / 8), kept.Vertices[0].Bulge, 6);
    }

    [Fact]
    public void AC479_Extend_ToTangentCircle_And_PastAnAlreadyTouchingBoundary()
    {
        var line = Ents.Ln(1, 0, 0, 10, 0);
        var tangent = ExtendGeometry.Extend(line, new(9, 0), [Curve2.Circle(new(20, 10), 10)], Area).Plan!;
        Near(new(20, 0), ((LineEntity)tangent.Kept!).End);
        var next = ExtendGeometry.Extend(line, new(9, 0), [Seg(10, -5, 10, 5), Seg(20, -5, 20, 5)], Area).Plan!;
        Near(new(20, 0), ((LineEntity)next.Kept!).End);
    }

    [Fact]
    public void AC480_Extend_CollinearSegmentAhead_IsNotABoundary()
    {
        // 겹침·같은 직선은 교차로 보지 않는다(CurveMath 규칙). 현재 동작을 고정한다.
        var outcome = ExtendGeometry.Extend(Ents.Ln(1, 0, 0, 10, 0), new(9, 0), [Seg(20, 0, 30, 0)], Area);
        Assert.Equal(ModifyFailure.NoBoundary, outcome.Failure);
    }

    [Fact]
    public void AC480_Extend_Arc_NeverClosesIntoFullCircle()
    {
        var outcome = ExtendGeometry.Extend(Ents.Ar(1, 0, 0, 10, 0, 90), new(0, 10), [Seg(10, -5, 10, 5)], Area);
        Assert.Equal(ModifyFailure.NoBoundary, outcome.Failure);
    }

    [Fact]
    public void AC479_Extend_ClockwiseBulgeEnd_StaysOnSameCircle()
    {
        var p = Ents.Pl(1, false, "0", (0, 0, -1), (20, 0, 0));
        var kept = (PolylineEntity)ExtendGeometry.Extend(p, new(19, 3), [Seg(0, -5, 30, -5)], Area).Plan!.Kept!;
        Near(new(10 + Math.Sqrt(75), -5), kept.Vertices[1].Point);
        Assert.Equal(-Math.Tan(Ents.Rad(210) / 4), kept.Vertices[0].Bulge, 6);
    }

    [Fact]
    public void AC465_ClockwiseSquare_And_TwoArcCircle_Outward()
    {
        var clockwise = Ents.Pl(1, true, "0", (0, 0, 0), (0, 10, 0), (10, 10, 0), (10, 0, 0));
        var outer = (PolylineEntity)OffsetGeometry.ByDistance(clockwise, 1, new(20, 5))!;
        Assert.Equal((-1d, 11d), (outer.Vertices.Min(v => v.Point.X), outer.Vertices.Max(v => v.Point.X)));

        var round = Ents.Pl(2, true, "0", (0, 0, 1), (10, 0, 1));
        var bigger = (PolylineEntity)OffsetGeometry.ByDistance(round, 1, new(20, 0))!;
        Near(new(-1, 0), bigger.Vertices[0].Point);
        Near(new(11, 0), bigger.Vertices[1].Point);
        Assert.All(bigger.Vertices, v => Assert.Equal(1, v.Bulge, 6));
    }

    [Fact]
    public void AC466_NarrowU_And_SelfTouchingSource()
    {
        var u = Ents.Pl(1, false, "0", (0, 0, 0), (10, 0, 0), (10, 2, 0), (0, 2, 0));
        Assert.NotNull(OffsetGeometry.ByDistance(u, 0.5, new(5, 0.5)));
        Assert.Null(OffsetGeometry.ByDistance(u, 1.5, new(5, 0.5)));
        var touching = Ents.Pl(2, false, "0", (0, 0, 0), (10, 0, 0), (10, 10, 0), (5, 0, 0));
        Assert.Null(OffsetGeometry.ByDistance(touching, 0.5, new(20, 5)));
    }

    [Fact]
    public void AC462_ThroughPoint_BeyondSegmentEnd()
    {
        var line = Ents.Ln(1, 0, 0, 10, 0);
        var result = (LineEntity)OffsetGeometry.ThroughPoint(line, new(13, 4))!;
        Assert.Equal((5d, 5d), (result.Start.Y, result.End.Y));
        // 연장선 위의 점은 쪽을 정할 수 없어 만들지 않는다. 현재 동작을 고정한다.
        Assert.Null(OffsetGeometry.ThroughPoint(line, new(20, 0)));
        Assert.Null(OffsetGeometry.ThroughPoint(Ents.Ci(2, 0, 0, 10), new(0, 10)));
    }

    [Theory]
    [InlineData(9.999)]
    [InlineData(10)]
    [InlineData(11)]
    public void AC464_Arc_InwardCollapse_ReturnsNull(double distance) =>
        Assert.Null(OffsetGeometry.ByDistance(Ents.Ar(1, 0, 0, 10, 0, 90), distance, new(1, 1)));

    [Fact]
    public void AC491_Point_And_Solid_ReflectedExactly()
    {
        var point = new PointEntity(Ents.H(1), "0", CadColor.ByLayer, "ByLayer", new Point2(3, 4));
        var mirrored = (PointEntity)MirrorGeometry.Mirror(point, new(0, 0), new(1, 1), ApproxTextMetrics.Instance)!;
        Near(new(4, 3), mirrored.Position);

        var solid = new SolidEntity(Ents.H(2), "0", CadColor.ByLayer, "ByLayer", [new Point2(1, 0), new Point2(5, 0), new Point2(1, 2)]);
        var flipped = (SolidEntity)MirrorGeometry.Mirror(solid, new(0, 0), new(0, 1), ApproxTextMetrics.Instance)!;
        Assert.Equal([new Point2(-1, 0), new Point2(-5, 0), new Point2(-1, 2)], flipped.Vertices);
    }
}
