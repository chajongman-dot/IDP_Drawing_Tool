using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Tests;

/// <summary>간격띄우기 기하(F-55, AC-462~AC-468). 가상 도면만 쓴다.</summary>
public class OffsetTests
{
    private static PolylineEntity Square() => Ents.Pl(1, true, "0", (0, 0, 0), (10, 0, 0), (10, 10, 0), (0, 10, 0));

    private static (double Width, double Height) Size(Entity? e)
    {
        var v = ((PolylineEntity)e!).Vertices;
        return (v.Max(p => p.Point.X) - v.Min(p => p.Point.X), v.Max(p => p.Point.Y) - v.Min(p => p.Point.Y));
    }

    [Fact]
    public void AC464_Circle_And_Arc_RadiusOnly()
    {
        var c = Ents.Ci(1, 0, 0, 10);
        Assert.Equal(12, ((CircleEntity)OffsetGeometry.ByDistance(c, 2, new(20, 0))!).Radius);
        Assert.Equal(8, ((CircleEntity)OffsetGeometry.ByDistance(c, 2, new(1, 0))!).Radius);
        Assert.Null(OffsetGeometry.ByDistance(c, 10, new(1, 0)));
        var a = Ents.Ar(2, 0, 0, 10, 10, 80);
        var result = (ArcEntity)OffsetGeometry.ByDistance(a, 2, new(30, 30))!;
        Assert.Equal((a.Center, 12d, a.StartAngle, a.EndAngle), (result.Center, result.Radius, result.StartAngle, result.EndAngle));
    }

    [Fact]
    public void AC465_Square_Outward12_Inward8_StaysClosed()
    {
        var outer = OffsetGeometry.ByDistance(Square(), 1, new(20, 5));
        Assert.Equal((12, 12), Size(outer));
        Assert.True(((PolylineEntity)outer!).IsClosed);
        Assert.Equal((8, 8), Size(OffsetGeometry.ByDistance(Square(), 1, new(5, 5))));
    }

    [Fact]
    public void AC465_LineArcTangent_Polyline_KeepsConcentricArc()
    {
        // (0,0)-(10,0) 직선 뒤에 반원(bulge 1)으로 (10,10), 다시 (0,10)으로 가는 직선.
        var p = Ents.Pl(1, false, "0", (0, 0, 0), (10, 0, 1), (10, 10, 0), (0, 10, 0));
        var result = (PolylineEntity)OffsetGeometry.ByDistance(p, 1, new(5, -3))!;
        Assert.Equal([0, 1, 0, 0], result.Vertices.Select(v => Math.Round(v.Bulge, 9)));
        Assert.Equal(new Point2(10, -1), result.Vertices[1].Point);
        Assert.Equal(11, result.Vertices[2].Point.Y, 9);
        Assert.False(result.HasWidth);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public void AC466_CollapsedOrReversed_ReturnsNull(double distance) =>
        Assert.Null(OffsetGeometry.ByDistance(Square(), distance, new(5, 5)));

    [Fact]
    public void AC466_SelfIntersectingSource_ReturnsNull()
    {
        var bow = Ents.Pl(1, true, "0", (0, 0, 0), (10, 10, 0), (10, 0, 0), (0, 10, 0));
        Assert.Null(OffsetGeometry.ByDistance(bow, 1, new(20, 5)));
    }

    [Fact]
    public void AC462_ThroughPoint_UsesNearestDistance_RejectsPointOnSource()
    {
        var l = Ents.Ln(1, 0, 0, 10, 0);
        var result = (LineEntity)OffsetGeometry.ThroughPoint(l, new(4, -3))!;
        Assert.Equal((new Point2(0, -3), new Point2(10, -3)), (result.Start, result.End));
        Assert.Null(OffsetGeometry.ThroughPoint(l, new(4, 0)));
    }

    [Fact]
    public void AC468_UnsupportedKind_ReturnsNull()
    {
        Assert.False(OffsetGeometry.Supports(Ents.Tx(1, "a", 0, 0)));
        Assert.Null(OffsetGeometry.ByDistance(Ents.El(2, 0, 0, 5, 0.5, 0, 6), 1, new(9, 9)));
    }
}
