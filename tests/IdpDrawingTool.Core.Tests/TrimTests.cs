using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;

namespace IdpDrawingTool.Core.Tests;

/// <summary>자르기 기하·경계 수집(F-56, AC-473~AC-478·485·487). 가상 도면만 쓴다.</summary>
public class TrimTests
{
    private static Curve2 V(double x) => Curve2.Segment(new(x, -50), new(x, 50));

    private static void Near(Point2 expected, Point2 actual) =>
        Assert.True(CurveMath.Distance(expected, actual) < 1e-6, $"{expected} != {actual}");

    [Fact]
    public void AC474_AC476_Line_MiddleCut_StartPieceKeepsHandle()
    {
        var plan = TrimGeometry.Trim(Ents.Ln(1, 0, 0, 10, 0), new(5, 0), [V(3), V(7)]).Plan!;
        var kept = (LineEntity)plan.Kept!;
        Assert.Equal(Ents.H(1), kept.Handle);
        Near(new(3, 0), kept.End);
        var added = (LineEntity)Assert.Single(plan.Added);
        Near(new(7, 0), added.Start);
        Near(new(10, 0), added.End);
    }

    [Fact]
    public void AC474_OneSideCut_RemovesThroughTheEnd()
    {
        var plan = TrimGeometry.Trim(Ents.Ln(1, 0, 0, 10, 0), new(1, 0), [V(3)]).Plan!;
        Near(new(3, 0), ((LineEntity)plan.Kept!).Start);
        Assert.Empty(plan.Added);
    }

    [Fact]
    public void AC475_NoCut_OrTouchAtEndOnly_OrVirtualCross_IsNoBoundary()
    {
        var line = Ents.Ln(1, 0, 0, 10, 0);
        Assert.Equal(ModifyFailure.NoBoundary, TrimGeometry.Trim(line, new(5, 0), [V(10)]).Failure);
        Assert.Equal(ModifyFailure.NoBoundary, TrimGeometry.Trim(line, new(5, 0), [Curve2.Segment(new(5, 1), new(5, 9))]).Failure);
    }

    [Fact]
    public void AC477_Circle_TwoCuts_BecomesArc_OneCutRefused()
    {
        var circle = Ents.Ci(1, 0, 0, 10);
        var plan = TrimGeometry.Trim(circle, new(10, 0), [V(5)]).Plan!;
        Assert.Null(plan.Kept);
        Assert.Equal(circle.Handle, plan.Removed);
        var arc = (ArcEntity)Assert.Single(plan.Added);
        Assert.Equal(Ents.Rad(60), arc.StartAngle, 6);
        Assert.Equal(Ents.Rad(300), arc.EndAngle, 6);
        Assert.Equal(ModifyFailure.NoBoundary, TrimGeometry.Trim(circle, new(10, 0), [V(10)]).Failure);
    }

    [Fact]
    public void AC477_Arc_Trim_StaysArc()
    {
        var plan = TrimGeometry.Trim(Ents.Ar(1, 0, 0, 10, 0, 180), new(0, 10), [V(5), V(-5)]).Plan!;
        Assert.Equal(Ents.Rad(60), ((ArcEntity)plan.Kept!).EndAngle, 6);
        Assert.Equal(Ents.Rad(120), ((ArcEntity)Assert.Single(plan.Added)).StartAngle, 6);
    }

    [Fact]
    public void AC478_Polyline_ArcSegment_BulgeRecomputedOnSameCircle()
    {
        // (0,0)→(20,0) 반원(bulge 1, 중심 (10,0), 아래쪽)을 x=10에서 자른다.
        var p = Ents.Pl(1, false, "0", (0, 0, 1), (20, 0, 0));
        var plan = TrimGeometry.Trim(p, new(17, -7), [V(10)]).Plan!;
        var kept = (PolylineEntity)plan.Kept!;
        Near(new(10, -10), kept.Vertices[1].Point);
        Assert.Equal(Math.Tan(Math.PI / 8), kept.Vertices[0].Bulge, 6);
    }

    [Fact]
    public void AC478_ClosedPolyline_TwoCuts_BecomesOneOpenPolyline_SameHandle()
    {
        var square = Ents.Pl(1, true, "0", (0, 0, 0), (10, 0, 0), (10, 10, 0), (0, 10, 0));
        var plan = TrimGeometry.Trim(square, new(5, 0), [V(3), Curve2.Segment(new(7, -5), new(7, 5))]).Plan!;
        var kept = (PolylineEntity)plan.Kept!;
        Assert.False(kept.IsClosed);
        Assert.Equal(square.Handle, kept.Handle);
        Assert.Empty(plan.Added);
        Assert.Equal(6, kept.Vertices.Count);
        Near(new(7, 0), kept.Vertices[0].Point);
        Near(new(3, 0), kept.Vertices[^1].Point);
        Assert.Equal(ModifyFailure.NoBoundary, TrimGeometry.Trim(square, new(5, 0), [Curve2.Segment(new(3, -5), new(3, 5))]).Failure);
    }

    [Fact]
    public void AC485_WidthAnd2DPolyline_Unsupported()
    {
        var p = Ents.Pl(1, false, "0", (0, 0, 0), (10, 0, 0));
        Assert.Equal(ModifyFailure.Unsupported, TrimGeometry.Trim(p with { HasWidth = true }, new(5, 0), [V(3)]).Failure);
        Assert.Equal(ModifyFailure.Unsupported, TrimGeometry.Trim(p with { Source = PolylineSource.Polyline2D }, new(5, 0), [V(3)]).Failure);
    }

    [Fact]
    public void AC473_Boundaries_IncludeLockedLayer_ExcludeHiddenTextAndSelf()
    {
        var model = Ents.Doc(
            [Ents.Ln(1, 0, 0, 10, 0), Ents.Ln(2, 3, -5, 3, 5, "locked"), Ents.Ln(3, 5, -5, 5, 5, "off"), Ents.Tx(4, "x", 4, 0)],
            layers: [Ents.Lay("0"), Ents.Lay("locked", locked: true), Ents.Lay("off", on: false)]);
        var found = new HitTester(model).Boundaries(new Extents2(new(0, -1), new(10, 1)), VisibilityFilter.ForDisplay(model), Ents.H(1));
        Assert.Equal(3, Assert.Single(found).A.X);
    }

    [Fact]
    public void AC487_LargeDrawing_PickAndTrim_Within100ms_AfterIndexBuilt()
    {
        var lines = Enumerable.Range(0, 100_000).Select(i => (Entity)Ents.Ln((ulong)i + 10, i % 1000 * 20, i / 1000 * 20, (i % 1000 * 20) + 10, i / 1000 * 20));
        var target = Ents.Ln(1, 0, 3, 200, 3);
        var cross = Ents.Ln(2, 100, -5, 100, 8);
        var model = Ents.Doc(lines.Append(target).Append(cross));
        var hits = new HitTester(model);
        _ = hits.DrawingBounds; // 색인 생성은 재지 않는다(편집 뒤 재생성 지연은 기존 동작).
        var filter = VisibilityFilter.ForDisplay(model);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var plan = TrimGeometry.Trim(target, new(50, 3), hits.Boundaries(TrimGeometry.SearchArea(target)!.Value, filter, target.Handle)).Plan;
        watch.Stop();
        Assert.NotNull(plan);
        Assert.True(watch.ElapsedMilliseconds < 100, $"{watch.ElapsedMilliseconds}ms");
    }
}
