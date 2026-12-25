using ACadSharp;
using ACadSharp.XData;
using CSMath;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using Cad = ACadSharp.Entities;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>다듬기(F-55~F-58) 저장 → 다시 읽기 왕복(AC-472·486·495, architecture 5.19.4). 가상 도면만 쓴다.</summary>
public partial class ModifyRoundTripTests
{
    private static readonly AcadDrawingFileService Service = new();

    private static void Attach(CadDocument doc, Cad.Entity e)
    {
        if (!doc.AppIds.TryGetValue("TESTAPP", out var app))
        {
            app = new ACadSharp.Tables.AppId("TESTAPP");
            doc.AppIds.Add(app);
        }

        e.ExtendedData.Add(app, new ExtendedData(new List<ExtendedDataRecord> { new ExtendedDataString("keep-me") }));
    }

    private static Cad.LwPolyline Lw(CadDocument doc, bool closed, double width, params (double X, double Y, double B)[] vertices)
    {
        var lw = new Cad.LwPolyline { IsClosed = closed, ConstantWidth = width, LineTypeScale = 2.5, Elevation = 5 };
        foreach (var (x, y, b) in vertices)
        {
            lw.Vertices.Add(new Cad.LwPolyline.Vertex(new XY(x, y)) { Bulge = b });
        }

        doc.Entities.Add(lw);
        return lw;
    }

    private static async Task<DrawingDocument> Open(TempDir dir, Action<CadDocument> build)
    {
        var cad = new CadDocument();
        cad.Header.Version = ACadVersion.AC1032;
        build(cad);
        var path = dir.File("modify.dwg");
        Fixtures.Write(cad, path);
        return (await TestSupport.OpenOk(Service, path)).Document;
    }

    private static async Task<DrawingDocument> SaveAndReopen(DrawingDocument doc, TempDir dir)
    {
        var path = dir.File("modify.dwg");
        Assert.IsType<SaveResult.Success>(await Service.SaveAsync(doc, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));
        return (await TestSupport.OpenOk(Service, path)).Document;
    }

    private static Cad.Entity Read(TempDir dir, Handle handle)
    {
        var cad = Fixtures.ReadBack(dir.File("modify.dwg"));
        Assert.True(cad.TryGetCadObject<Cad.Entity>(handle.Value, out var e), "handle " + handle.Value);
        return e;
    }

    private static string XDataOf(Cad.Entity e) =>
        string.Join(",", e.ExtendedData.SelectMany(kv => kv.Value.Records).Select(r => r.RawValue?.ToString()));

    private static void Run(DrawingDocument doc, IEditCommand command) => Assert.True(doc.Edit.Stack.Execute(command).IsSuccess);

    private static Entity Mirrored(Entity e) => MirrorGeometry.Mirror(e, new(0, 0), new(0, 1), ApproxTextMetrics.Instance)!;

    [Fact]
    public async Task AC495_MirrorInPlace_WritesBulge_KeepsHandleWidthXData()
    {
        using var dir = new TempDir();
        var doc = await Open(dir, cad =>
        {
            var lw = Lw(cad, closed: true, 0.5, (10, 0, 0.5), (20, 0, 0), (20, 10, -0.25));
            Attach(cad, lw);
            var pl = new Cad.Polyline2D();
            pl.Vertices.Add(new Cad.Vertex2D(new XYZ(0, 20, 0)) { Bulge = 0.3 });
            pl.Vertices.Add(new Cad.Vertex2D(new XYZ(10, 20, 0)));
            cad.Entities.Add(pl);
        });
        var all = doc.Model.ModelSpace.OfType<PolylineEntity>().ToList();
        Assert.True(all.Single(p => p.Source == PolylineSource.LightWeight).HasWidth);
        Run(doc, new ModifyEntitiesCommand(doc.Edit, "Mirror", replace: all.Select(Mirrored)));

        var reopened = await SaveAndReopen(doc, dir);
        foreach (var before in all)
        {
            var after = (PolylineEntity)reopened.Model.Find(before.Handle)!;
            Assert.Equal(before.Vertices.Select(v => -v.Bulge + 0.0), after.Vertices.Select(v => v.Bulge));
            Assert.Equal(before.Vertices.Select(v => -v.Point.X + 0.0), after.Vertices.Select(v => v.Point.X));
            Assert.Equal(before.IsClosed, after.IsClosed);
        }

        var file = (Cad.LwPolyline)Read(dir, all.Single(p => p.Source == PolylineSource.LightWeight).Handle);
        Assert.Equal(0.5, file.ConstantWidth);
        Assert.Equal("keep-me", XDataOf(file));
    }

    [Fact]
    public async Task AC495_MirrorCopy_NewRealHandle_InheritsStyle_OriginalUntouched()
    {
        using var dir = new TempDir();
        var doc = await Open(dir, cad =>
        {
            cad.Entities.Add(new Cad.Line { StartPoint = new XYZ(10, 0, 7), EndPoint = new XYZ(20, 5, 7), LineTypeScale = 3 });
            cad.Entities.Add(new Cad.Arc { Center = new XYZ(30, 0, 2), Radius = 4, StartAngle = 0, EndAngle = 1 });
        });
        var originals = doc.Model.ModelSpace.ToList();
        Run(doc, new ModifyEntitiesCommand(doc.Edit, "Mirror", add: originals.Select(e => new DerivedEntity(Mirrored(e), e.Handle, DeriveKind.Clone))));

        var reopened = await SaveAndReopen(doc, dir);
        Assert.Equal(4, reopened.Model.ModelSpace.Count);
        Assert.Equal(4, reopened.Model.ModelSpace.Select(e => e.Handle).Distinct().Count());
        foreach (var o in originals)
        {
            Assert.Equal(o, reopened.Model.Find(o.Handle));
        }

        var line = reopened.Model.ModelSpace.OfType<LineEntity>().Single(l => l.Start.X < 0);
        var file = (Cad.Line)Read(dir, line.Handle);
        Assert.Equal(7, file.StartPoint.Z);
        Assert.Equal(3, file.LineTypeScale);
    }
}

public partial class ModifyRoundTripTests
{
    private static DerivedEntity Offset(Entity e, double distance, double x, double y) =>
        new(OffsetGeometry.ByDistance(e, distance, new(x, y))!, e.Handle, DeriveKind.Inherit);

    [Fact]
    public async Task AC472_AC467_Offset_Results_InheritZAndScale_NoWidthNoXData_SourceHandlesKept()
    {
        using var dir = new TempDir();
        var doc = await Open(dir, cad =>
        {
            Attach(cad, Lw(cad, closed: true, 0.5, (0, 0, 0), (10, 0, 0), (10, 10, 0), (0, 10, 0)));
            cad.Entities.Add(new Cad.Line { StartPoint = new XYZ(0, 40, 7), EndPoint = new XYZ(10, 40, 7), LineTypeScale = 3 });
            cad.Entities.Add(new Cad.Circle { Center = new XYZ(30, 30, 4), Radius = 5 });
        });
        var originals = doc.Model.ModelSpace.ToList();
        var square = originals.OfType<PolylineEntity>().Single();
        var line = originals.OfType<LineEntity>().Single();
        var circle = originals.OfType<CircleEntity>().Single();
        var command = new ModifyEntitiesCommand(doc.Edit, "Offset", add: [Offset(square, 1, 20, 5), Offset(line, 2, 5, 50), Offset(circle, 2, 50, 30)]);
        Run(doc, command);

        var reopened = await SaveAndReopen(doc, dir);
        Assert.Equal(6, reopened.Model.ModelSpace.Select(e => e.Handle).Distinct().Count());
        foreach (var o in originals.Where(e => e is not PolylineEntity))
        {
            Assert.Equal(o, reopened.Model.Find(o.Handle));
        }

        var added = command.Added.Select(a => a.Handle).ToList(); // 저장 뒤 실제 핸들
        Assert.All(added, h => Assert.False(h.IsTemporary));
        var lw = (Cad.LwPolyline)Read(dir, added[0]);
        Assert.Equal((0d, 5d, 2.5, 4), (lw.ConstantWidth, lw.Elevation, lw.LineTypeScale, lw.Vertices.Count));
        Assert.Equal(string.Empty, XDataOf(lw));
        var newLine = (Cad.Line)Read(dir, added[1]);
        Assert.Equal((42d, 7d, 7d, 3d), (newLine.StartPoint.Y, newLine.StartPoint.Z, newLine.EndPoint.Z, newLine.LineTypeScale));
        var newCircle = (Cad.Circle)Read(dir, added[2]);
        Assert.Equal((7d, 4d), (newCircle.Radius, newCircle.Center.Z));
    }

    [Fact]
    public async Task AC472_OffsetUndoAfterSave_AndSaveAgain_RemovesResult()
    {
        using var dir = new TempDir();
        var doc = await Open(dir, cad => cad.Entities.Add(new Cad.Line { StartPoint = new XYZ(0, 0, 0), EndPoint = new XYZ(10, 0, 0) }));
        var source = doc.Model.ModelSpace.Single();
        Run(doc, new ModifyEntitiesCommand(doc.Edit, "Offset", add: [Offset(source, 2, 5, 5)]));
        _ = await SaveAndReopen(doc, dir);
        Assert.True(doc.Edit.Stack.Undo().IsSuccess);
        var reopened = await SaveAndReopen(doc, dir);
        Assert.Equal(source, Assert.Single(reopened.Model.ModelSpace));
    }
}

public partial class ModifyRoundTripTests
{
    private static ModifyEntitiesCommand Apply(DrawingDocument doc, Handle handle, ModifyPlan plan) => new(
        doc.Edit,
        "Modify",
        replace: plan.Kept is { } kept ? [kept] : null,
        add: plan.Added.Select(a => new DerivedEntity(a, handle, plan.Removed is null ? DeriveKind.Clone : DeriveKind.Inherit)),
        remove: plan.Removed is { } removed ? [removed] : null);

    private static Curve2 Cut(double x) => Curve2.Segment(new(x, -100), new(x, 100));

    [Fact]
    public async Task AC486_TrimSplit_FewerAndMoreVertices_KeptHandleXData_NewHandleForPiece()
    {
        using var dir = new TempDir();
        var doc = await Open(dir, cad => Attach(cad, Lw(cad, closed: false, 0, (0, 0, 0), (10, 0, 0), (20, 0, 1), (30, 0, 0), (40, 0, 0))));
        var source = (PolylineEntity)doc.Model.ModelSpace.Single();
        var command = Apply(doc, source.Handle, TrimGeometry.Trim(source, new(15, 0), [Cut(12), Cut(25)]).Plan!);
        Run(doc, command);
        var expected = doc.Model.ModelSpace.Cast<PolylineEntity>().ToList();
        Assert.Equal(3, expected[0].Vertices.Count);

        var reopened = await SaveAndReopen(doc, dir);
        var after = reopened.Model.ModelSpace.Cast<PolylineEntity>().ToList();
        Assert.Equal(2, after.Count);
        Assert.Equal(2, after.Select(e => e.Handle).Distinct().Count());
        var kept = (PolylineEntity)reopened.Model.Find(source.Handle)!;
        Assert.Equal(expected[0].Vertices, kept.Vertices);
        var piece = after.Single(p => p.Handle != source.Handle);
        Assert.Equal(command.Added.Single().Handle, piece.Handle);
        Assert.Equal(expected[1].Vertices, piece.Vertices);
        Assert.Equal((5d, false), (piece.Elevation, piece.IsClosed));
        Assert.Equal("keep-me", XDataOf(Read(dir, source.Handle)));
        Assert.Equal(2.5, Read(dir, piece.Handle).LineTypeScale);

        // 정점 수가 늘어나는 방향: 실행 취소 후 다시 저장하면 원래 정점 목록과 조각 삭제.
        Assert.True(reopened.Edit.Stack.UndoCount == 0 && doc.Edit.Stack.Undo().IsSuccess);
        var restored = await SaveAndReopen(doc, dir);
        Assert.Equal(source.Vertices, ((PolylineEntity)Assert.Single(restored.Model.ModelSpace)).Vertices);
        Assert.Equal(source.Handle, restored.Model.ModelSpace.Single().Handle);
    }

    [Fact]
    public async Task AC486_ClosedPolylineBecomesOpen_And_CircleBecomesArc()
    {
        using var dir = new TempDir();
        var doc = await Open(dir, cad =>
        {
            Lw(cad, closed: true, 0, (0, 0, 0), (10, 0, 0), (10, 10, 0), (0, 10, 0));
            var circle = new Cad.Circle { Center = new XYZ(50, 0, 9), Radius = 10, LineTypeScale = 4 };
            cad.Entities.Add(circle);
        });
        var square = doc.Model.ModelSpace.OfType<PolylineEntity>().Single();
        var round = doc.Model.ModelSpace.OfType<CircleEntity>().Single();
        Run(doc, Apply(doc, square.Handle, TrimGeometry.Trim(square, new(5, 0), [Cut(3), Cut(7) with { B = new(7, 5) }]).Plan!));
        var toArc = Apply(doc, round.Handle, TrimGeometry.Trim(round, new(60, 0), [Cut(55)]).Plan!);
        Run(doc, toArc);

        var reopened = await SaveAndReopen(doc, dir);
        var open = (PolylineEntity)reopened.Model.Find(square.Handle)!;
        Assert.False(open.IsClosed);
        Assert.Equal(6, open.Vertices.Count);
        Assert.Null(reopened.Model.Find(round.Handle));
        var arc = (ArcEntity)reopened.Model.Find(toArc.Added.Single().Handle)!;
        Assert.Equal(10, arc.Radius);
        var file = (Cad.Arc)Read(dir, arc.Handle);
        Assert.Equal((9d, 4d), (file.Center.Z, file.LineTypeScale));
    }

    [Fact]
    public async Task AC485_WidthPolyline_VertexCountChange_FailsSave_NotSilently()
    {
        using var dir = new TempDir();
        var doc = await Open(dir, cad => Lw(cad, closed: false, 0.5, (0, 0, 0), (10, 0, 0), (20, 0, 0)));
        var source = (PolylineEntity)doc.Model.ModelSpace.Single();
        Run(doc, new ModifyEntitiesCommand(doc.Edit, "Modify", replace: [source with { Vertices = [.. source.Vertices.Take(2)] }]));
        var result = await Service.SaveAsync(doc, TestSupport.Overwrite(dir.File("modify.dwg"), DwgVersion.AC1032), CancellationToken.None);
        Assert.IsType<SaveResult.Failure>(result);
        Assert.Equal(3, ((Cad.LwPolyline)Read(dir, source.Handle)).Vertices.Count);
    }
}

public partial class ModifyRoundTripTests
{
    [Fact]
    public async Task AC479_AC486_Extend_LineAndArcEndPolyline_KeepHandleXData()
    {
        using var dir = new TempDir();
        var doc = await Open(dir, cad =>
        {
            var line = new Cad.Line { StartPoint = new XYZ(0, 40, 6), EndPoint = new XYZ(10, 40, 6), LineTypeScale = 3 };
            cad.Entities.Add(line);
            Attach(cad, line);
            Attach(cad, Lw(cad, closed: false, 0, (0, 0, 1), (20, 0, 0)));
        });
        var line = doc.Model.ModelSpace.OfType<LineEntity>().Single();
        var pl = doc.Model.ModelSpace.OfType<PolylineEntity>().Single();
        var area = new Extents2(new(-100, -100), new(100, 100));
        var a = ExtendGeometry.Extend(line, new(9, 40), [Cut(30)], area).Plan!;
        var b = ExtendGeometry.Extend(pl, new(19.9, -1), [Curve2.Segment(new(15, 5), new(25, 5))], area).Plan!;
        Run(doc, new ModifyEntitiesCommand(doc.Edit, "Extend", replace: [a.Kept!, b.Kept!]));

        var reopened = await SaveAndReopen(doc, dir);
        Assert.Equal(30, ((LineEntity)reopened.Model.Find(line.Handle)!).End.X, 9);
        var after = (PolylineEntity)reopened.Model.Find(pl.Handle)!;
        Assert.Equal(((PolylineEntity)b.Kept!).Vertices, after.Vertices);
        var file = (Cad.Line)Read(dir, line.Handle);
        Assert.Equal((6d, 3d, "keep-me"), (file.EndPoint.Z, file.LineTypeScale, XDataOf(file)));
        Assert.Equal("keep-me", XDataOf(Read(dir, pl.Handle)));
    }
}
