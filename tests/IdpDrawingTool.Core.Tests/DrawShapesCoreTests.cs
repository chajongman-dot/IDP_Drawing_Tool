using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Core.Snapping;

namespace IdpDrawingTool.Core.Tests;

/// <summary>그리기 확장(F-48 폴리선·F-49 사각형) Core 시험(test-plan 1.15). 가상 도면만 쓴다.</summary>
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
}
