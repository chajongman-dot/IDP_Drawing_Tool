using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Core.Snapping;
using static IdpDrawingTool.Core.Tests.Ents;

namespace IdpDrawingTool.Core.Tests;

public class SnapMeasureTests
{
    private static VisibilityFilter Disp(DrawingModel m, ViewVisibility? v = null) => VisibilityFilter.ForDisplay(m, v);

    [Fact]
    [Trait("AC", "AC-87")]
    public void AC87_Snap_EndpointMidpoint_Within10px()
    {
        var m = Doc(Ln(1, 0, 0, 10, 0));
        var s = new SnapService(m);
        var end = s.Find(new Point2(0.4, 0.3), 0.5, SnapModes.All, Disp(m));
        Assert.NotNull(end);
        Assert.Equal(new Point2(0, 0), end!.Point);
        Assert.Equal(SnapKind.Endpoint, end.Kind);
        Assert.Equal(H(1), end.Source);

        var mid = s.Find(new Point2(5.2, 0.1), 0.5, SnapModes.All, Disp(m));
        Assert.Equal(new Point2(5, 0), mid!.Point);
        Assert.Equal(SnapKind.Midpoint, mid.Kind);
    }

    [Fact]
    [Trait("AC", "AC-87")]
    public void AC87_Snap_Beyond10px_None_ExactBoundaryIncluded_EmptyDrawing()
    {
        var m = Doc(Ln(1, 0, 0, 10, 0));
        var s = new SnapService(m);
        Assert.Null(s.Find(new Point2(2, 2), 0.5, SnapModes.All, Disp(m)));
        Assert.NotNull(s.Find(new Point2(0.5, 0), 0.5, SnapModes.All, Disp(m)));
        Assert.Null(s.Find(new Point2(0.5001, 0), 0.5, SnapModes.All, Disp(m)));
        var empty = Doc();
        Assert.Null(new SnapService(empty).Find(new Point2(0, 0), 5, SnapModes.All, Disp(empty)));
    }

    [Fact]
    [Trait("AC", "AC-87")]
    public void AC87_Snap_MultipleCandidates_NearestWins_TieEndpointFirst()
    {
        var m = Doc(Ln(1, 0, 0, 10, 0), Ln(2, 1, 0, 11, 0));
        var s = new SnapService(m);
        Assert.Equal(new Point2(1, 0), s.Find(new Point2(0.7, 0), 1, SnapModes.All, Disp(m))!.Point);
        // 선 (0,0)-(2,0): 끝점 (0,0), 중점 (1,0). 커서 0.5: 둘 다 거리 0.5 → 끝점
        var tie = Doc(Ln(1, 0, 0, 2, 0));
        var r = new SnapService(tie).Find(new Point2(0.5, 0), 1, SnapModes.All, Disp(tie));
        Assert.Equal(SnapKind.Endpoint, r!.Kind);
    }

    [Fact]
    [Trait("AC", "AC-87")]
    public void AC87_Snap_InsideBlock_TransformedPoints()
    {
        var block = Blk("BLK", Ln(100, 0, 0, 4, 0));
        var m = Doc([Ins(1, "BLK", 10, 10, sx: 2, sy: 2, rotDeg: 90)], [block], null);
        var s = new SnapService(m);
        var r = s.Find(new Point2(10.1, 18.1), 0.5, SnapModes.All, Disp(m));
        Assert.Equal(10, r!.Point.X, 9);
        Assert.Equal(18, r.Point.Y, 9);
        Assert.Equal(H(1), r.Source);
    }

    [Fact]
    [Trait("AC", "AC-87")]
    public void AC87_Snap_CircleAndFullEllipse_NoCandidates()
    {
        // 끝점·중점 후보는 여전히 없다(중심·사분점은 F-53에서 따로, AC-444·446).
        var m = Doc(Ci(1, 0, 0, 10), El(2, 100, 0, 10, 0.5, 0, 2 * Math.PI));
        var s = new SnapService(m);
        const SnapModes EndMid = SnapModes.Endpoint | SnapModes.Midpoint;
        Assert.Null(s.Find(new Point2(10, 0), 1, EndMid, Disp(m)));
        Assert.Null(s.Find(new Point2(110, 0), 1, EndMid, Disp(m)));
        Assert.Null(s.Find(new Point2(0, 0), 1, EndMid, Disp(m)));
    }

    [Fact]
    [Trait("AC", "AC-87")]
    public void AC87_Snap_OpenEllipse_EndsAndMid()
    {
        var m = Doc(El(1, 0, 0, 10, 1, 0, Math.PI));
        var s = new SnapService(m);
        Assert.Equal(new Point2(10, 0), s.Find(new Point2(10, 0.1), 0.5, SnapModes.All, Disp(m))!.Point);
        var mid = s.Find(new Point2(0, 10), 0.5, SnapModes.All, Disp(m))!;
        Assert.Equal(SnapKind.Midpoint, mid.Kind);
        Assert.Equal(10, mid.Point.Y, 9);
    }

    [Fact]
    [Trait("AC", "AC-87")]
    public void AC87_Snap_ArcAndBulgeSegment_EndAndMid()
    {
        var m = Doc(Ar(1, 0, 0, 10, 0, 90), Pl(2, false, "0", (100, 0, 1), (120, 0, 0)));
        var s = new SnapService(m);
        var arcMid = s.Find(new Point2(10 * Math.Cos(Rad(45)), 10 * Math.Sin(Rad(45))), 0.1, SnapModes.All, Disp(m))!;
        Assert.Equal(SnapKind.Midpoint, arcMid.Kind);
        Assert.Equal(10 * Math.Cos(Rad(45)), arcMid.Point.X, 9);
        var arcEnd = s.Find(new Point2(0.05, 10), 0.2, SnapModes.All, Disp(m))!;
        Assert.Equal(SnapKind.Endpoint, arcEnd.Kind);
        // bulge 1 = 반원, 오른쪽으로 볼록 → 중점은 (110, -10)
        var bulgeMid = s.Find(new Point2(110, -10), 0.2, SnapModes.All, Disp(m))!;
        Assert.Equal(SnapKind.Midpoint, bulgeMid.Kind);
        Assert.Equal(-10, bulgeMid.Point.Y, 9);
        Assert.Null(s.Find(new Point2(110, 0), 0.2, SnapModes.Midpoint, Disp(m))); // 현의 중점에는 후보가 없다
    }

    [Fact]
    [Trait("AC", "AC-87")]
    public void AC87_Snap_ClosedPolyline_ClosingSegmentMidpoint()
    {
        var m = Doc(Pl(1, true, "0", (0, 0, 0), (10, 0, 0), (10, 10, 0)));
        var r = new SnapService(m).Find(new Point2(5.1, 5), 0.5, SnapModes.All, Disp(m))!; // 닫는 변 (10,10)-(0,0)의 중점
        Assert.Equal(new Point2(5, 5), r.Point);
    }

    [Fact]
    [Trait("AC", "AC-87")]
    public void AC87_Snap_MidpointDisabled_OnlyEndpoint()
    {
        var m = Doc(Ln(1, 0, 0, 10, 0));
        var s = new SnapService(m);
        Assert.Null(s.Find(new Point2(5, 0), 0.5, SnapModes.Endpoint, Disp(m)));
        Assert.Null(s.Find(new Point2(0, 0), 0.5, SnapModes.Midpoint, Disp(m)));
        Assert.Null(s.Find(new Point2(0, 0), 0.5, SnapModes.None, Disp(m)));
    }

    [Fact]
    [Trait("AC", "AC-88")]
    public void AC88_SnapModes_FromSettings_EnabledAndKinds()
    {
        const SnapModes Initial = SnapModes.Endpoint | SnapModes.Midpoint | SnapModes.Center | SnapModes.Intersection; // AC-443 처음 기본
        Assert.Equal(Initial, SnapModesExtensions.FromSettings(new SnapDefaults()));
        Assert.Equal(SnapModes.All, SnapModesExtensions.FromSettings(new SnapDefaults { Quadrant = true, Perpendicular = true, Tangent = true }));
        Assert.Equal(SnapModes.None, SnapModesExtensions.FromSettings(new SnapDefaults { Enabled = false }));
        Assert.Equal(Initial & ~SnapModes.Midpoint, SnapModesExtensions.FromSettings(new SnapDefaults { Midpoint = false }));
        Assert.Equal(SnapModes.None, SnapModesExtensions.FromSettings(new SnapDefaults { Endpoint = false, Midpoint = false, Center = false, Intersection = false }));
    }

    [Fact]
    [Trait("AC", "AC-87")]
    public void AC87_Snap_HiddenOffLayer_NoSnap_LockedLayer_StillSnaps()
    {
        var m = Doc(Ln(1, 0, 0, 10, 0, "OFF"), Ln(2, 0, 10, 10, 10, "LOCK"), Ln(3, 0, 20, 10, 20, "A"));
        var view = new ViewVisibility();
        view.SetLayerHidden("A", true);
        var s = new SnapService(m);
        Assert.Null(s.Find(new Point2(0, 0), 0.5, SnapModes.All, Disp(m, view)));
        Assert.NotNull(s.Find(new Point2(0, 10), 0.5, SnapModes.All, Disp(m, view)));
        Assert.Null(s.Find(new Point2(0, 20), 0.5, SnapModes.All, Disp(m, view)));
    }

    [Fact]
    [Trait("AC", "AC-39")]
    public void AC39_Distance_ReturnsDistanceDxDy()
    {
        var r = Measure.Distance(new Point2(0, 0), new Point2(3, 4));
        Assert.Equal((5.0, 3.0, 4.0), (r.Distance, r.Dx, r.Dy));
        var neg = Measure.Distance(new Point2(3, 4), new Point2(0, 0));
        Assert.Equal((5.0, -3.0, -4.0), (neg.Distance, neg.Dx, neg.Dy));
        Assert.Equal(0, Measure.Distance(new Point2(2, 2), new Point2(2, 2)).Distance);
        var far = Measure.Distance(new Point2(1e9, 1e9), new Point2(1e9 + 3, 1e9 + 4));
        Assert.Equal(5.0, far.Distance, 5);
    }

    [Fact]
    [Trait("AC", "AC-39")]
    public void AC39_Format_FollowsDrawingPrecision_InvariantCulture()
    {
        Assert.Equal("5.0000", Measure.Format(5, new DrawingUnits("Decimal", 4, "Degrees")));
        Assert.Equal("3", Measure.Format(2.5000001, new DrawingUnits("Decimal", 0, "Degrees")));
        Assert.Equal("1234.57", Measure.Format(1234.567, new DrawingUnits("Decimal", 2, "Degrees")));
        Assert.Equal("0.00", Measure.Format(-0.0001, new DrawingUnits("Decimal", 2, "Degrees"))); // -0.00 방지
        Assert.Equal("-1.50", Measure.Format(-1.5, new DrawingUnits("Decimal", 2, "Degrees")));
    }

    [Theory]
    [Trait("AC", "AC-40")]
    [InlineData(0, 0)]
    [InlineData(45, 45)]
    [InlineData(90, 90)]
    [InlineData(180, 180)]
    [InlineData(270, 90)]
    [InlineData(-135, 135)]
    public void AC40_Angle_VertexTwoPoints_Range0To180(double deg, double expected)
    {
        var v = new Point2(5, 5);
        var p1 = new Point2(15, 5);
        var p2 = new Point2(5 + (10 * Math.Cos(Rad(deg))), 5 + (10 * Math.Sin(Rad(deg))));
        Assert.Equal(expected, Measure.AngleDegrees(v, p1, p2)!.Value, 9);
    }

    [Fact]
    [Trait("AC", "AC-40")]
    public void AC40_Angle_TwoLines_SharedEndpointOrDirection_ParallelIsZero()
    {
        Assert.Equal(90, Measure.AngleDegrees(Ln(1, 0, 0, 10, 0), Ln(2, 0, 0, 0, 5))!.Value, 9);
        Assert.Equal(90, Measure.AngleDegrees(Ln(1, 10, 0, 0, 0), Ln(2, 0, 5, 0, 0))!.Value, 9); // 공유 끝점(0,0)
        Assert.Equal(0, Measure.AngleDegrees(Ln(1, 0, 0, 10, 0), Ln(2, 0, 5, 20, 5))!.Value, 9);
        Assert.Equal(45, Measure.AngleDegrees(Ln(1, 0, 0, 10, 0), Ln(2, 20, 20, 30, 30))!.Value, 9);
        Assert.Null(Measure.AngleDegrees(Ln(1, 0, 0, 0, 0), Ln(2, 0, 0, 1, 1)));
    }

    [Fact]
    [Trait("AC", "AC-40")]
    public void AC40_Angle_CoincidentPoints_ReturnsUndefined()
    {
        Assert.Null(Measure.AngleDegrees(new Point2(1, 1), new Point2(1, 1), new Point2(5, 5)));
        Assert.Null(Measure.AngleDegrees(new Point2(1, 1), new Point2(5, 5), new Point2(1, 1)));
        Assert.Equal(0, Measure.AngleDegrees(new Point2(0, 0), new Point2(1, 1), new Point2(2, 2))!.Value, 9); // p1·p2 가 겹치는 방향은 0도
    }

    [Fact]
    [Trait("AC", "AC-41")]
    public void AC41_Area_ClosedPolyline_AreaPerimeter()
    {
        var rect = Measure.Area(Pl(1, true, "0", (0, 0, 0), (10, 0, 0), (10, 5, 0), (0, 5, 0)));
        Assert.True(rect.IsClosed);
        Assert.Equal(50, rect.Area, 9);
        Assert.Equal(30, rect.Perimeter, 9);
        Assert.False(rect.SelfIntersecting);
        var cw = Measure.Area(Pl(2, true, "0", (0, 0, 0), (0, 5, 0), (10, 5, 0), (10, 0, 0)));
        Assert.Equal(50, cw.Area, 9);
    }

    [Fact]
    [Trait("AC", "AC-41")]
    public void AC41_Area_BulgeSemicircle_AndFullDiscFromTwoBulges()
    {
        // 지름 10 의 반원: 꼭짓점 둘, bulge 1(반시계) + 닫는 직선
        var half = Measure.Area(Pl(1, true, "0", (0, 0, 1), (10, 0, 0)));
        Assert.Equal(Math.PI * 25 / 2, half.Area, 9);
        Assert.Equal((Math.PI * 5) + 10, half.Perimeter, 9);
        // 시계 방향 반원도 같은 면적
        Assert.Equal(Math.PI * 25 / 2, Measure.Area(Pl(2, true, "0", (0, 0, -1), (10, 0, 0))).Area, 9);
        var disc = Measure.Area(Pl(3, true, "0", (0, 0, 1), (10, 0, 1)));
        Assert.Equal(Math.PI * 25, disc.Area, 9);
        Assert.Equal(2 * Math.PI * 5, disc.Perimeter, 9);
        // 사각형 한 변이 바깥으로 볼록한 호(bulge)이면 면적이 커진다
        var rect = Measure.Area(Pl(4, true, "0", (0, 0, 0), (10, 0, 0), (10, 10, 0), (0, 10, 0))).Area;
        var bulged = Measure.Area(Pl(5, true, "0", (0, 0, 0.5), (10, 0, 0), (10, 10, 0), (0, 10, 0))).Area;
        Assert.True(bulged > rect);
    }

    [Fact]
    [Trait("AC", "AC-41")]
    public void AC41_Area_Circle_PiR2()
    {
        var c = Measure.Area(Ci(1, 0, 0, 3));
        Assert.Equal(Math.PI * 9, c.Area, 9);
        Assert.Equal(6 * Math.PI, c.Perimeter, 9);
    }

    [Fact]
    [Trait("AC", "AC-41")]
    public void AC41_Area_OpenPolylineOrLine_NotClosed()
    {
        Assert.False(Measure.Area(Pl(1, false, "0", (0, 0, 0), (10, 0, 0), (10, 5, 0))).IsClosed);
        Assert.False(Measure.Area(Ln(2, 0, 0, 1, 1)).IsClosed);
        Assert.False(Measure.Area(Tx(3, "x", 0, 0)).IsClosed);
        Assert.False(Measure.Area(Pl(4, true, "0", (0, 0, 0), (1, 1, 0))).IsClosed); // 꼭짓점 2개
    }

    [Fact]
    [Trait("AC", "AC-41")]
    public void AC41_Area_SelfIntersectingBowTie_FlaggedWithNetArea()
    {
        // 나비넥타이: 순면적 0, 자기 교차 표시 [가정]
        var bow = Measure.Area(Pl(1, true, "0", (0, 0, 0), (10, 10, 0), (10, 0, 0), (0, 10, 0)));
        Assert.True(bow.IsClosed);
        Assert.True(bow.SelfIntersecting);
        Assert.Equal(0, bow.Area, 9);
    }

    [Fact]
    [Trait("AC", "AC-13")]
    public void AC13_LocalOrigin_RoundTrip_KeepsPrecisionForHugeCoordinates()
    {
        var origin = LocalOrigin.FromExtents(new Extents2(new Point2(1e9, 2e9), new Point2(1e9 + 100, 2e9 + 100)));
        Assert.Equal(new Point2(1e9 + 50, 2e9 + 50), origin.Origin);
        var world = new Point2(1e9 + 12.345678, 2e9 + 50.5);
        var (x, y) = origin.ToLocalSingle(world);
        Assert.Equal(-37.654322, x, 4); // float 에서도 로컬 좌표는 1e-4 정밀도 유지
        Assert.Equal(0.5, y, 4);
        var back = origin.ToWorld(origin.ToLocal(world));
        Assert.Equal(world, back);
        Assert.Equal(new Point2(0, 0), LocalOrigin.FromExtents(null).Origin);
    }

    [Fact]
    [Trait("AC", "AC-9")]
    public void AC9_Transform2_InsertCompose_InverseAndSimilarity()
    {
        var t = Transform2.ForInsert(new Point2(1, 1), new Point2(10, 10), new Vector2(2, 2), Math.PI / 2);
        var p = t.Apply(new Point2(2, 1)); // (1,0) 만큼 + 2배 + 90도 회전 → (0,2) + (10,10)
        Assert.Equal(10, p.X, 9);
        Assert.Equal(12, p.Y, 9);
        Assert.True(t.IsSimilarity);
        Assert.False(Transform2.ForInsert(new Point2(0, 0), new Point2(0, 0), new Vector2(1, 2), 0).IsSimilarity);
        var back = t.Inverse()!.Value.Apply(p);
        Assert.Equal(2, back.X, 9);
        Assert.Equal(1, back.Y, 9);
        Assert.Null(new Transform2(0, 0, 0, 0, 0, 0).Inverse());
    }
}
