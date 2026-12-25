using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Tests;

/// <summary>연장 기하(F-57, AC-479~AC-481). 가상 도면만 쓴다.</summary>
public class ExtendTests
{
    private static readonly Extents2 Area = new(new Point2(-100, -100), new Point2(100, 100));

    private static Curve2 V(double x) => Curve2.Segment(new(x, -50), new(x, 50));

    private static void Near(Point2 expected, Point2 actual) =>
        Assert.True(CurveMath.Distance(expected, actual) < 1e-6, $"{expected} != {actual}");

    private static T Extend<T>(Entity e, Point2 pick, params Curve2[] boundaries)
        where T : Entity => (T)ExtendGeometry.Extend(e, pick, boundaries, Area).Plan!.Kept!;

    [Fact]
    public void AC479_Line_ExtendsNearEnd_ToFirstBoundary()
    {
        var line = Ents.Ln(1, 0, 0, 10, 0);
        var end = Extend<LineEntity>(line, new(9, 0), V(30), V(20), V(-5));
        Near(new(20, 0), end.End);
        Assert.Equal((line.Start, line.Handle), (end.Start, end.Handle));
        Near(new(-5, 0), Extend<LineEntity>(line, new(1, 0), V(30), V(20), V(-5)).Start);
    }

    [Fact]
    public void AC480_NoRealBoundary_Unchanged()
    {
        var line = Ents.Ln(1, 0, 0, 10, 0);
        var behind = ExtendGeometry.Extend(line, new(9, 0), [V(-5), Curve2.Segment(new(20, 1), new(20, 9))], Area);
        Assert.Equal(ModifyFailure.NoBoundary, behind.Failure);
        Assert.Equal(ModifyFailure.NoBoundary, ExtendGeometry.Extend(Ents.Ar(2, 0, 0, 10, 0, 90), new(0, 10), [V(50)], Area).Failure);
    }

    [Fact]
    public void AC479_Arc_BothEnds()
    {
        var arc = Ents.Ar(1, 0, 0, 10, 0, 90);
        Assert.Equal(Ents.Rad(120), Extend<ArcEntity>(arc, new(1, 10), V(-5)).EndAngle, 6);
        var start = Extend<ArcEntity>(arc, new(10, 1), Curve2.Segment(new(0, -5), new(20, -5)));
        Assert.Equal(Ents.Rad(330), start.StartAngle, 6);
        Assert.Equal(arc.EndAngle, start.EndAngle);
    }

    [Fact]
    public void AC479_Polyline_LineEnd_And_ArcStart()
    {
        // 시작 구간은 (0,0)→(20,0) 아래 반원, 끝 구간은 (20,0)→(20,5) 직선.
        var p = Ents.Pl(1, false, "0", (0, 0, 1), (20, 0, 0), (20, 5, 0));
        var tail = Extend<PolylineEntity>(p, new(20, 4), Curve2.Segment(new(0, 30), new(40, 30)));
        Near(new(20, 30), tail.Vertices[2].Point);
        Assert.Equal(p.Vertices.Count, tail.Vertices.Count);
        // 시작 끝은 같은 원(중심 (10,0))을 따라 위로 늘어난다.
        var head = Extend<PolylineEntity>(p, new(0.1, -1), Curve2.Segment(new(0, 5), new(5, 5)));
        Near(new(10 - Math.Sqrt(75), 5), head.Vertices[0].Point);
        Assert.Equal(Math.Tan((Math.PI + (Math.PI / 6)) / 4), head.Vertices[0].Bulge, 6);
    }

    [Fact]
    public void AC481_CircleAndClosed_NotExtended()
    {
        Assert.Equal(ModifyFailure.Closed, ExtendGeometry.Extend(Ents.Ci(1, 0, 0, 5), new(5, 0), [V(9)], Area).Failure);
        var closed = Ents.Pl(2, true, "0", (0, 0, 0), (5, 0, 0), (5, 5, 0));
        Assert.Equal(ModifyFailure.Closed, ExtendGeometry.Extend(closed, new(1, 0), [V(9)], Area).Failure);
    }

    [Fact]
    public void AC479_CoincidentEndVerticesWithBulge_NoNaN_NoBoundary()
    {
        var p = new PolylineEntity(
            new Handle(1), "0", CadColor.ByLayer, "ByLayer", [new(new(0, 0), 0), new(new(10, 0), 1), new(new(10, 0), 0)], false, PolylineSource.LightWeight, 0);
        Assert.Null(ExtendGeometry.SearchArea(p, new(10, 0), Area));
        Assert.Equal(ModifyFailure.NoBoundary, ExtendGeometry.Extend(p, new(10, 0), [V(20)], Area).Failure);
    }
}
