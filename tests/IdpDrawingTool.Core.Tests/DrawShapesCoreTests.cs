using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Core.Snapping;

namespace IdpDrawingTool.Core.Tests;

/// <summary>그리기 확장(F-48~F-51) Core 시험(test-plan 1.15). 가상 도면만 쓴다.</summary>
public class DrawShapesCoreTests
{
    private static readonly Point2[] Abc = [new(0, 0), new(10, 0), new(10, 5)];

    [Fact]
    [Trait("AC", "AC-391")]
    public void AC391_AddPolyline_Open_CreatesOneLwPolyline()
    {
        var (session, model) = TestData.Open();
        var cmd = new AddPolylineCommand(session, Abc, closed: false);
        Assert.True(session.Stack.Execute(cmd).IsSuccess);
        var p = Assert.IsType<PolylineEntity>(Assert.Single(model.ModelSpace));
        Assert.Equal(Abc, p.Vertices.Select(v => v.Point));
        Assert.All(p.Vertices, v => Assert.Equal(0, v.Bulge));
        Assert.False(p.IsClosed);
        Assert.Equal(PolylineSource.LightWeight, p.Source);
        Assert.Equal(CadColor.ByLayer, p.Color);
        Assert.Equal("ByLayer", p.Linetype);
        Assert.Equal("0", p.Layer);
    }

    [Theory]
    [Trait("AC", "AC-391")]
    [Trait("AC", "AC-395")]
    [InlineData(false, ErrorCode.InvalidArgument, 0.0, 0.0)]
    [InlineData(false, ErrorCode.InvalidArgument, 0.0, 0.0, double.NaN, 1.0)]
    [InlineData(true, ErrorCode.InvalidArgument, 0.0, 0.0, 1.0, 0.0)]
    [InlineData(false, ErrorCode.DegenerateGeometry, 0.0, 0.0, 0.001, 0.0)]
    [InlineData(true, ErrorCode.DegenerateGeometry, 0.0, 0.0, 5.0, 0.0, 0.0, 0.001)]
    public void AC391_AddPolyline_InvalidInput_Rejected(bool closed, ErrorCode expected, params double[] xy)
    {
        var (session, model) = TestData.Open();
        var points = Enumerable.Range(0, xy.Length / 2).Select(i => new Point2(xy[2 * i], xy[(2 * i) + 1])).ToList();
        var result = session.Stack.Execute(new AddPolylineCommand(session, points, closed));
        Assert.Equal(expected, result.Error);
        Assert.Empty(model.ModelSpace);
        Assert.Equal(0, session.Stack.UndoCount);
    }

    [Fact]
    [Trait("AC", "AC-393")]
    public void AC393_AddPolyline_Closed_NoDuplicateStart()
    {
        var (session, model) = TestData.Open();
        Assert.True(session.Stack.Execute(new AddPolylineCommand(session, Abc, closed: true)).IsSuccess);
        var p = Assert.IsType<PolylineEntity>(Assert.Single(model.ModelSpace));
        Assert.True(p.IsClosed);
        Assert.Equal(3, p.Vertices.Count);
    }

    [Fact]
    [Trait("AC", "AC-421")]
    public void AC421_AddPolyline_SingleUndoStep_SameHandleOnRedo()
    {
        var (session, model) = TestData.Open();
        var points = Abc.ToList();
        var cmd = new AddPolylineCommand(session, points, closed: false);
        points.Clear(); // 명령은 입력 목록을 복사해 둔다.
        Assert.True(session.Stack.Execute(cmd).IsSuccess);
        var handle = Assert.Single(model.ModelSpace).Handle;
        Assert.Equal(1, session.Stack.UndoCount);
        Assert.True(session.Stack.Undo().IsSuccess);
        Assert.Empty(model.ModelSpace);
        Assert.True(session.Stack.Redo().IsSuccess);
        var again = Assert.IsType<PolylineEntity>(Assert.Single(model.ModelSpace));
        Assert.Equal(handle, again.Handle);
        Assert.Equal(3, again.Vertices.Count);
    }

    [Fact]
    [Trait("AC", "AC-422")]
    public void AC422_AddPolyline_LockedLayer_Rejected()
    {
        var (session, model) = TestData.Open();
        model.Header = model.Header with { CurrentLayer = TestData.Locked };
        var result = session.Stack.Execute(new AddPolylineCommand(session, Abc, closed: false));
        Assert.Equal(ErrorCode.LayerLocked, result.Error);
        Assert.Empty(model.ModelSpace);
    }

    [Fact]
    [Trait("AC", "AC-400")]
    public void AC400_SnapFind_PendingPath_EndpointAndMidpoint()
    {
        var (_, model) = TestData.Open();
        var snap = new SnapService(model);
        var filter = VisibilityFilter.ForSelection(model, new ViewVisibility());
        Point2[] path = [new(0, 0), new(10, 0), new(10, 6)];

        SnapResult? Find(double x, double y, SnapModes modes, IReadOnlyList<Point2>? pending) => snap.Find(new Point2(x, y), 1, modes, filter, pending);

        Assert.Null(Find(0.2, 0.2, SnapModes.All, null));
        Assert.Null(Find(0.2, 0.2, SnapModes.All, []));
        var end = Find(0.2, 0.2, SnapModes.All, path);
        Assert.Equal((new Point2(0, 0), SnapKind.Endpoint, Handle.None), (end!.Point, end.Kind, end.Source));
        Assert.Equal(new Point2(10, 3), Find(10.2, 3.1, SnapModes.All, path)!.Point);
        Assert.Null(Find(5, 3, SnapModes.All, path)); // 닫기 구간은 후보가 아니다.
        Assert.Null(Find(5.1, 0, SnapModes.Endpoint, path));
        Assert.Null(Find(0.2, 0.2, SnapModes.Midpoint, path));
        Assert.Null(Find(0.2, 0.2, SnapModes.None, path));
        Assert.Equal(new Point2(3, 3), Find(3.1, 3, SnapModes.All, [new Point2(3, 3)])!.Point);
    }

    [Theory]
    [Trait("AC", "AC-401")]
    [Trait("AC", "AC-402")]
    [InlineData(0, 0, 10, 5)]
    [InlineData(10, 5, 0, 0)]
    [InlineData(0, 5, 10, 0)]
    [InlineData(10, 0, 0, 5)]
    public void AC401_RectangleFromCorners_SameVertexOrderForAnyDirection(double ax, double ay, double bx, double by) =>
        Assert.Equal(
            [new Point2(0, 0), new Point2(10, 0), new Point2(10, 5), new Point2(0, 5)],
            RectangleGeometry.FromCorners(new Point2(ax, ay), new Point2(bx, by))!);

    [Theory]
    [Trait("AC", "AC-403")]
    [InlineData(0, 0, false)]
    [InlineData(0.001, 5, false)]
    [InlineData(5, 0.001, false)]
    [InlineData(-0.001, 5, false)]
    [InlineData(double.NaN, 5, false)]
    [InlineData(0.0011, 5, true)]
    [InlineData(5, -0.0011, true)]
    public void AC403_RectangleDegenerate_ReturnsNull(double dx, double dy, bool made) =>
        Assert.Equal(made, RectangleGeometry.FromCorners(new Point2(5, 5), new Point2(5 + dx, 5 + dy)) is not null);

    [Fact]
    [Trait("AC", "AC-407")]
    public void AC407_CircleFromDiameter() =>
        Assert.Equal((new Point2(5, 0), 5.0), CircleGeometry.FromDiameter(new Point2(0, 0), new Point2(10, 0)));

    [Theory]
    [Trait("AC", "AC-408")]
    [InlineData(0, false)]
    [InlineData(0.001, false)]
    [InlineData(0.0011, true)]
    [InlineData(2e9, true)]
    [InlineData(2.000001e9, false)]
    [InlineData(double.NaN, false)]
    public void AC408_CircleFromDiameter_Limits(double distance, bool made) =>
        Assert.Equal(made, CircleGeometry.FromDiameter(new Point2(0, 0), new Point2(distance, 0)) is not null);

    [Fact]
    [Trait("AC", "AC-409")]
    public void AC409_CircleFromThreePoints_OrderIndependent()
    {
        Point2 a = new(10, 0), b = new(0, 10), c = new(-10, 0);
        foreach (var (p, q, r) in new[] { (a, b, c), (a, c, b), (b, a, c), (b, c, a), (c, a, b), (c, b, a) })
        {
            var circle = CircleGeometry.FromThreePoints(p, q, r)!.Value;
            Assert.Equal(0, circle.Center.X, 9);
            Assert.Equal(0, circle.Center.Y, 9);
            Assert.Equal(10, circle.Radius, 9);
        }
    }

    [Theory]
    [Trait("AC", "AC-410")]
    [InlineData(0, 0, 10, 0, 5, 0)]
    [InlineData(0, 0, 10, 0, 5, 0.0009)]
    [InlineData(0, 0, 10, 0, 0, 0)]
    [InlineData(0, 0, 10, 0, 10, 0.0005)]
    [InlineData(0, 0, 0.0005, 0, 5, 5)]
    [InlineData(0, 0, 1e7, 0, 2e7, 1)]
    public void AC410_CircleFromThreePoints_Degenerate(double ax, double ay, double bx, double by, double cx, double cy) =>
        Assert.Null(CircleGeometry.FromThreePoints(new Point2(ax, ay), new Point2(bx, by), new Point2(cx, cy)));

    private static Point2 Polar(double r, double deg) => new(r * Math.Cos(deg * Math.PI / 180), r * Math.Sin(deg * Math.PI / 180));

    private static double Deg(double rad) => rad * 180 / Math.PI;

    [Theory]
    [Trait("AC", "AC-414")]
    [Trait("AC", "AC-415")]
    [InlineData(0, 90)]
    [InlineData(0, 270)]
    [InlineData(90, 0)]
    [InlineData(350, 10)]
    public void AC414_AC415_ArcFromCenterStartEnd_AlwaysCounterClockwise(double start, double end)
    {
        var arc = ArcGeometry.FromCenterStartEnd(new Point2(0, 0), Polar(10, start), Polar(10, end))!.Value;
        Assert.Equal(10, arc.Radius, 9);
        Assert.Equal(start, Deg(arc.StartAngle), 9);
        Assert.Equal(end, Deg(arc.EndAngle), 9);
    }

    [Fact]
    [Trait("AC", "AC-416")]
    public void AC416_EndPointOnlyGivesAngle()
    {
        var arc = ArcGeometry.FromCenterStartEnd(new Point2(0, 0), new Point2(10, 0), new Point2(0, 3))!.Value;
        Assert.Equal((10.0, 90.0), (arc.Radius, Math.Round(Deg(arc.EndAngle), 9)));
    }

    [Theory]
    [Trait("AC", "AC-417")]
    [InlineData(0.001, 0, 0, 5, false)]
    [InlineData(0.0011, 0, 0, 5, true)]
    [InlineData(1e9, 0, 0, 5, true)]
    [InlineData(1.000001e9, 0, 0, 5, false)]
    [InlineData(10, 0, 0, 0, false)]
    [InlineData(10, 0, 0.001, 0, false)]
    [InlineData(10, 0, 20, 0, false)]
    [InlineData(10, 0, 20, 0.0001, false)]
    [InlineData(10, 0, 20, -0.0001, false)]
    [InlineData(10, 0, 10, 0.01, true)]
    [InlineData(double.NaN, 0, 0, 5, false)]
    public void AC417_ArcCenterStartEnd_Limits(double sx, double sy, double ex, double ey, bool made) =>
        Assert.Equal(made, ArcGeometry.FromCenterStartEnd(new Point2(0, 0), new Point2(sx, sy), new Point2(ex, ey)) is not null);

    [Fact]
    [Trait("AC", "AC-417")]
    [Trait("AC", "AC-421")]
    public void AC417_AddArcCommand_Geometry_UndoRedo_AndInvalidRejected()
    {
        var (session, model) = TestData.Open();
        foreach (var bad in new[]
        {
            new ArcGeometry(new Point2(0, 0), 0, 0, 1), new ArcGeometry(new Point2(0, 0), 2e9, 0, 1),
            new ArcGeometry(new Point2(0, 0), 1, double.NaN, 1), new ArcGeometry(new Point2(double.NaN, 0), 1, 0, 1),
        })
        {
            Assert.Equal(ErrorCode.DegenerateGeometry, session.Stack.Execute(new AddArcCommand(session, bad)).Error);
        }

        Assert.Empty(model.ModelSpace);
        Assert.True(session.Stack.Execute(new AddArcCommand(session, new ArcGeometry(new Point2(1, 2), 3, 0, 1))).IsSuccess);
        var arc = Assert.IsType<ArcEntity>(Assert.Single(model.ModelSpace));
        Assert.Equal((3.0, 0.0, 1.0), (arc.Radius, arc.StartAngle, arc.EndAngle));
        Assert.True(session.Stack.Undo().IsSuccess);
        Assert.Empty(model.ModelSpace);
        Assert.True(session.Stack.Redo().IsSuccess);
        Assert.Equal(arc.Handle, Assert.Single(model.ModelSpace).Handle);
    }
}
