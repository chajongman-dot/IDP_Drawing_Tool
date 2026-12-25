using ACadSharp;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>그리기 확장의 새 LWPOLYLINE 저장 왕복(AC-420, SP-15 항목 이식). 가상 도면만 쓴다.</summary>
public class DrawShapesTests
{
    private static readonly AcadDrawingFileService Service = new();

    private static readonly Point2[] Open = [new(1.5, 2.25), new(31.5, 2.25), new(31.5, 22.75)];
    private static readonly Point2[] Closed = [new(40, 0), new(55, 0), new(55, 12), new(40, 12)];

    private static async Task<DrawingDocument> OpenNew(TempDir dir, ACadVersion source)
    {
        var path = dir.File("draw.dwg");
        var cad = Fixtures.Basic();
        cad.Header.Version = source;
        Fixtures.Write(cad, path);
        return (await TestSupport.OpenOk(Service, path)).Document;
    }

    /// <summary>현재 레이어를 "0"이 아닌 쓸 수 있는 레이어로 바꿔, 저장 뒤 레이어 유지를 실제로 확인한다(AC-420).</summary>
    private static string UseOtherLayer(DrawingDocument doc)
    {
        var layer = doc.Model.Layers.Values.First(l => l.Name != doc.Edit.CurrentLayer && !l.IsLocked && l.IsOn && !l.IsFrozen).Name;
        Assert.True(doc.Edit.SetCurrentLayer(layer).IsSuccess);
        return layer;
    }

    private static (PolylineEntity Open, PolylineEntity Closed) Draw(DrawingDocument doc)
    {
        var a = new AddPolylineCommand(doc.Edit, Open, closed: false);
        var b = new AddPolylineCommand(doc.Edit, Closed, closed: true);
        Assert.True(doc.Edit.Stack.Execute(a).IsSuccess);
        Assert.True(doc.Edit.Stack.Execute(b).IsSuccess);
        return ((PolylineEntity)doc.Model.Find(a.TouchedHandles.Single())!, (PolylineEntity)doc.Model.Find(b.TouchedHandles.Single())!);
    }

    private static async Task<DrawingModel> SaveAndReopen(DrawingDocument doc, TempDir dir, DwgVersion version)
    {
        var path = dir.File("draw.dwg");
        Assert.IsType<SaveResult.Success>(await Service.SaveAsync(doc, TestSupport.Overwrite(path, version), CancellationToken.None));
        return (await TestSupport.OpenOk(Service, path)).Document.Model;
    }

    private static void AssertSame(PolylineEntity expected, DrawingModel actual, string layer, Vector2 delta = default)
    {
        var p = Assert.Single(
            actual.ModelSpace.OfType<PolylineEntity>(),
            x => x.Vertices.Count == expected.Vertices.Count && x.IsClosed == expected.IsClosed
                && x.Vertices.Zip(expected.Vertices).All(z => Math.Abs(z.First.Point.X - z.Second.Point.X - delta.X) < 1e-6 && Math.Abs(z.First.Point.Y - z.Second.Point.Y - delta.Y) < 1e-6));
        Assert.Equal(layer, p.Layer);
        Assert.Equal(PolylineSource.LightWeight, p.Source);
        Assert.All(p.Vertices, v => Assert.Equal(0, v.Bulge));
    }

    [Theory]
    [Trait("AC", "AC-420")]
    [InlineData(ACadVersion.AC1021, DwgVersion.AC1021)]
    [InlineData(ACadVersion.AC1024, DwgVersion.AC1024)]
    [InlineData(ACadVersion.AC1027, DwgVersion.AC1027)]
    [InlineData(ACadVersion.AC1032, DwgVersion.AC1032)]
    [InlineData(ACadVersion.AC1015, DwgVersion.AC1032)]
    [InlineData(ACadVersion.AC1018, DwgVersion.AC1032)]
    public async Task AC420_RoundTrip_Polyline_PerVersion(ACadVersion source, DwgVersion target)
    {
        using var dir = new TempDir();
        var doc = await OpenNew(dir, source);
        var count = doc.Model.ModelSpace.Count;
        var layer = UseOtherLayer(doc);
        var (open, closed) = Draw(doc);
        Assert.Equal((layer, layer), (open.Layer, closed.Layer));

        var after = await SaveAndReopen(doc, dir, target);

        Assert.Equal(count + 2, after.ModelSpace.Count);
        AssertSame(open, after, open.Layer);
        AssertSame(closed, after, closed.Layer);
    }

    [Theory]
    [Trait("AC", "AC-420")]
    [InlineData(ACadVersion.AC1021, DwgVersion.AC1021)]
    [InlineData(ACadVersion.AC1024, DwgVersion.AC1024)]
    [InlineData(ACadVersion.AC1027, DwgVersion.AC1027)]
    [InlineData(ACadVersion.AC1032, DwgVersion.AC1032)]
    [InlineData(ACadVersion.AC1015, DwgVersion.AC1032)]
    [InlineData(ACadVersion.AC1018, DwgVersion.AC1032)]
    public async Task AC420_RoundTrip_Rectangle_PerVersion(ACadVersion source, DwgVersion target)
    {
        using var dir = new TempDir();
        var doc = await OpenNew(dir, source);
        var layer = UseOtherLayer(doc);
        var cmd = new AddPolylineCommand(doc.Edit, RectangleGeometry.FromCorners(new Point2(60.5, 41), new Point2(40, 20.25))!, closed: true);
        Assert.True(doc.Edit.Stack.Execute(cmd).IsSuccess);
        var rect = (PolylineEntity)doc.Model.Find(cmd.TouchedHandles.Single())!;

        AssertSame(rect, await SaveAndReopen(doc, dir, target), layer);
    }

    [Theory]
    [Trait("AC", "AC-420")]
    [InlineData(ACadVersion.AC1021, DwgVersion.AC1021)]
    [InlineData(ACadVersion.AC1024, DwgVersion.AC1024)]
    [InlineData(ACadVersion.AC1027, DwgVersion.AC1027)]
    [InlineData(ACadVersion.AC1032, DwgVersion.AC1032)]
    [InlineData(ACadVersion.AC1015, DwgVersion.AC1032)]
    [InlineData(ACadVersion.AC1018, DwgVersion.AC1032)]
    public async Task AC420_RoundTrip_TwoAndThreePointCircle_PerVersion(ACadVersion source, DwgVersion target)
    {
        using var dir = new TempDir();
        var doc = await OpenNew(dir, source);
        var layer = UseOtherLayer(doc);
        var circles = new[]
        {
            CircleGeometry.FromDiameter(new Point2(100, 100), new Point2(120, 100))!.Value,
            CircleGeometry.FromThreePoints(new Point2(210, 200), new Point2(200, 210), new Point2(190, 200))!.Value,
        };
        foreach (var (center, radius) in circles)
        {
            Assert.True(doc.Edit.Stack.Execute(new AddCircleCommand(doc.Edit, center, radius)).IsSuccess);
        }

        var after = await SaveAndReopen(doc, dir, target);

        foreach (var (center, radius) in circles)
        {
            Assert.Single(after.ModelSpace.OfType<CircleEntity>(), c =>
                Math.Abs(c.Center.X - center.X) < 1e-6 && Math.Abs(c.Center.Y - center.Y) < 1e-6 && Math.Abs(c.Radius - radius) < 1e-6 && c.Layer == layer);
        }
    }

    [Theory]
    [Trait("AC", "AC-420")]
    [InlineData(ACadVersion.AC1021, DwgVersion.AC1021)]
    [InlineData(ACadVersion.AC1024, DwgVersion.AC1024)]
    [InlineData(ACadVersion.AC1027, DwgVersion.AC1027)]
    [InlineData(ACadVersion.AC1032, DwgVersion.AC1032)]
    [InlineData(ACadVersion.AC1015, DwgVersion.AC1032)]
    [InlineData(ACadVersion.AC1018, DwgVersion.AC1032)]
    public async Task AC420_RoundTrip_CenterStartEndArc_PerVersion(ACadVersion source, DwgVersion target)
    {
        using var dir = new TempDir();
        var doc = await OpenNew(dir, source);
        var layer = UseOtherLayer(doc);
        var geometry = ArcGeometry.FromCenterStartEnd(new Point2(300, 300), new Point2(312.5, 300), new Point2(300, 280))!.Value;
        Assert.True(doc.Edit.Stack.Execute(new AddArcCommand(doc.Edit, geometry)).IsSuccess);

        var after = await SaveAndReopen(doc, dir, target);

        Assert.Single(after.ModelSpace.OfType<ArcEntity>(), a =>
            Math.Abs(a.Center.X - 300) < 1e-6 && Math.Abs(a.Center.Y - 300) < 1e-6 && Math.Abs(a.Radius - 12.5) < 1e-6
            && Math.Abs(a.StartAngle - geometry.StartAngle) < 1e-6 && Math.Abs(a.EndAngle - geometry.EndAngle) < 1e-6 && a.Layer == layer);
    }

    [Fact]
    [Trait("AC", "AC-420")]
    public async Task AC420_RoundTrip_PolylineAfterSaveMoveUndoRedo()
    {
        using var dir = new TempDir();
        var doc = await OpenNew(dir, ACadVersion.AC1032);
        var count = doc.Model.ModelSpace.Count;
        var (open, closed) = Draw(doc);
        var temp = closed.Handle;
        await SaveAndReopen(doc, dir, DwgVersion.AC1032);

        // 저장 뒤 실제 핸들로 바뀌고, 그 객체의 이동·실행 취소·다시 실행이 저장에 반영된다.
        var saved = doc.Model.ModelSpace.OfType<PolylineEntity>().Last();
        Assert.NotEqual(temp, saved.Handle);
        var delta = new Vector2(5, -3);
        Assert.True(doc.Edit.Stack.Execute(new MoveCommand([saved.Handle], delta)).IsSuccess);
        AssertSame(closed, await SaveAndReopen(doc, dir, DwgVersion.AC1032), closed.Layer, delta);

        Assert.True(doc.Edit.Stack.Undo().IsSuccess); // 이동 취소
        Assert.True(doc.Edit.Stack.Undo().IsSuccess); // 닫힌 폴리선 생성 취소
        var removed = await SaveAndReopen(doc, dir, DwgVersion.AC1032);
        Assert.Equal(count + 1, removed.ModelSpace.Count);
        AssertSame(open, removed, open.Layer);

        Assert.True(doc.Edit.Stack.Redo().IsSuccess);
        var redone = await SaveAndReopen(doc, dir, DwgVersion.AC1032);
        Assert.Equal(count + 2, redone.ModelSpace.Count);
        AssertSame(closed, redone, closed.Layer);
    }
}
