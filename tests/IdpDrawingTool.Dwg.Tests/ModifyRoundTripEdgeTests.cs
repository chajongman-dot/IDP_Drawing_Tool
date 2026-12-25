using CSMath;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using Cad = ACadSharp.Entities;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>다듬기: 실행 취소·다시 실행 뒤 저장, 저장 전 연속 편집, 점·솔리드·문자 대칭 왕복(QA 보강). 가상 도면만 쓴다.</summary>
public partial class ModifyRoundTripTests
{
    private static async Task<DrawingDocument> UndoRedoSaveCycle(DrawingDocument doc, TempDir dir, int steps = 1)
    {
        _ = await SaveAndReopen(doc, dir);
        for (var i = 0; i < steps; i++)
        {
            Assert.True(doc.Edit.Stack.Undo().IsSuccess);
        }

        _ = await SaveAndReopen(doc, dir);
        for (var i = 0; i < steps; i++)
        {
            Assert.True(doc.Edit.Stack.Redo().IsSuccess);
        }

        return await SaveAndReopen(doc, dir);
    }

    private static List<PolylineVertex> VerticesOf(Entity e) => [.. ((PolylineEntity)e).Vertices];

    [Fact]
    public async Task AC486_TrimSplit_SaveUndoSaveRedoSave()
    {
        using var dir = new TempDir();
        var doc = await Open(dir, cad => Attach(cad, Lw(cad, closed: false, 0, (0, 0, 0), (10, 0, 0.5), (20, 0, 0), (30, 0, 0))));
        var source = (PolylineEntity)doc.Model.ModelSpace.Single();
        Run(doc, Apply(doc, source.Handle, TrimGeometry.Trim(source, new(15, -2), [Cut(12), Cut(18)]).Plan!));
        var expected = doc.Model.ModelSpace.Select(VerticesOf).ToList();

        var reopened = await UndoRedoSaveCycle(doc, dir);
        Assert.Equal(2, reopened.Model.ModelSpace.Count);
        Assert.Equal(2, reopened.Model.ModelSpace.Select(e => e.Handle).Distinct().Count());
        Assert.Equal(expected[0], VerticesOf(reopened.Model.Find(source.Handle)!));
        Assert.Equal(expected[1], VerticesOf(reopened.Model.ModelSpace.Single(e => e.Handle != source.Handle)));
        Assert.Equal("keep-me", XDataOf(Read(dir, source.Handle)));
    }

    private static async Task<(DrawingDocument Doc, CircleEntity Circle)> SavedCircleCut(TempDir dir)
    {
        var doc = await Open(dir, cad => cad.Entities.Add(new Cad.Circle { Center = new XYZ(0, 0, 9), Radius = 10, LineTypeScale = 4 }));
        var circle = (CircleEntity)doc.Model.ModelSpace.Single();
        Run(doc, Apply(doc, circle.Handle, TrimGeometry.Trim(circle, new(10, 0), [Cut(5)]).Plan!));
        _ = await SaveAndReopen(doc, dir);
        var arc = (Cad.Arc)Read(dir, doc.Model.ModelSpace.Single().Handle);
        Assert.Equal((10d, 9d, 4d), (arc.Radius, arc.Center.Z, arc.LineTypeScale));
        return (doc, circle);
    }

    [Fact]
    public async Task AC486_CircleToArc_SaveUndoSaveRedoSave_OneArc_SameShape()
    {
        using var dir = new TempDir();
        var (doc, _) = await SavedCircleCut(dir);
        var before = (ArcEntity)doc.Model.ModelSpace.Single();
        Assert.True(doc.Edit.Stack.Undo().IsSuccess);
        var undone = await SaveAndReopen(doc, dir);
        Assert.IsType<CircleEntity>(Assert.Single(undone.Model.ModelSpace));
        Assert.True(doc.Edit.Stack.Redo().IsSuccess);
        var redone = await SaveAndReopen(doc, dir);
        var arc = Assert.IsType<ArcEntity>(Assert.Single(redone.Model.ModelSpace));
        Assert.Equal((before.Radius, before.StartAngle, before.EndAngle), (arc.Radius, arc.StartAngle, arc.EndAngle));
    }

    [Fact(Skip = "결함 D-1.17-1: 원 자르기 저장 뒤 Undo·저장하면 되살린 원이, Redo·저장하면 호가 Z·선종류 축척을 잃는다(z 9→0, 4→1).")]
    public async Task AC486_CircleToArc_RedoAfterSave_KeepsZAndScale()
    {
        using var dir = new TempDir();
        var (doc, _) = await SavedCircleCut(dir);
        Assert.True(doc.Edit.Stack.Undo().IsSuccess);
        var undone = await SaveAndReopen(doc, dir);
        var circle = (Cad.Circle)Read(dir, undone.Model.ModelSpace.Single().Handle);
        Assert.Equal((9d, 4d), (circle.Center.Z, circle.LineTypeScale));
        Assert.True(doc.Edit.Stack.Redo().IsSuccess);
        var reopened = await SaveAndReopen(doc, dir);
        var file = (Cad.Arc)Read(dir, reopened.Model.ModelSpace.Single().Handle);
        Assert.Equal((9d, 4d), (file.Center.Z, file.LineTypeScale));
    }

    [Fact(Skip = "결함 D-1.17-2: 저장 전에 원 자르기 뒤 그 호를 다시 자르면 새 조각의 Z·선종류 축척이 사라진다(z 0, 축척 1).")]
    public async Task AC486_ChainBeforeSave_CircleToArc_Trim_Offset_InheritZ()
    {
        using var dir = new TempDir();
        var doc = await Open(dir, cad => cad.Entities.Add(new Cad.Circle { Center = new XYZ(0, 0, 9), Radius = 10, LineTypeScale = 4 }));
        var circle = doc.Model.ModelSpace.Single();
        Run(doc, Apply(doc, circle.Handle, TrimGeometry.Trim(circle, new(10, 0), [Cut(5)]).Plan!));
        var arc = doc.Model.ModelSpace.Single();
        Run(doc, Apply(doc, arc.Handle, TrimGeometry.Trim(arc, new(-10, 0.1), [Cut(-5)]).Plan!));
        Assert.Equal(2, doc.Model.ModelSpace.Count);
        var pieces = doc.Model.ModelSpace.ToList();
        Run(doc, new ModifyEntitiesCommand(doc.Edit, "Offset", add: [Offset(pieces[1], 2, 20, -20)]));

        var reopened = await SaveAndReopen(doc, dir);
        Assert.Equal(3, reopened.Model.ModelSpace.Select(e => e.Handle).Distinct().Count());
        foreach (var e in reopened.Model.ModelSpace)
        {
            var file = (Cad.Arc)Read(dir, e.Handle);
            Assert.Equal((9d, 4d), (file.Center.Z, file.LineTypeScale));
        }
    }

    [Fact]
    public async Task AC472_OffsetOfUnsavedOffset_SaveUndoSaveRedoSave()
    {
        using var dir = new TempDir();
        var doc = await Open(dir, cad => cad.Entities.Add(new Cad.Line { StartPoint = new XYZ(0, 0, 7), EndPoint = new XYZ(10, 0, 7), LineTypeScale = 3 }));
        var source = doc.Model.ModelSpace.Single();
        Run(doc, new ModifyEntitiesCommand(doc.Edit, "Offset", add: [Offset(source, 2, 5, 5)]));
        Run(doc, new ModifyEntitiesCommand(doc.Edit, "Offset", add: [Offset(doc.Model.ModelSpace.Last(), 2, 5, 9)]));

        var reopened = await UndoRedoSaveCycle(doc, dir, steps: 2);
        Assert.Equal([0d, 2d, 4d], reopened.Model.ModelSpace.Cast<LineEntity>().Select(l => l.Start.Y).Order());
        foreach (var e in reopened.Model.ModelSpace)
        {
            var file = (Cad.Line)Read(dir, e.Handle);
            Assert.Equal((7d, 3d), (file.EndPoint.Z, file.LineTypeScale));
        }
    }

    [Fact]
    public async Task AC486_ClosedTrim_And_Extend_UndoAfterSave_RestoresOriginals()
    {
        using var dir = new TempDir();
        var doc = await Open(dir, cad =>
        {
            Lw(cad, closed: true, 0, (0, 0, 0), (10, 0, 0), (10, 10, 0), (0, 10, 0));
            cad.Entities.Add(new Cad.Line { StartPoint = new XYZ(0, 40, 6), EndPoint = new XYZ(10, 40, 6) });
        });
        var square = doc.Model.ModelSpace.OfType<PolylineEntity>().Single();
        var line = doc.Model.ModelSpace.OfType<LineEntity>().Single();
        Run(doc, Apply(doc, square.Handle, TrimGeometry.Trim(square, new(5, 0), [Curve2.Segment(new(-5, -5), new(15, 15))]).Plan!));
        Run(doc, Apply(doc, line.Handle, ExtendGeometry.Extend(line, new(9, 40), [Cut(30)], new Extents2(new(-100, -100), new(100, 100))).Plan!));
        var redone = await UndoRedoSaveCycle(doc, dir, steps: 2);
        Assert.False(((PolylineEntity)redone.Model.Find(square.Handle)!).IsClosed);
        Assert.Equal(30, ((LineEntity)redone.Model.Find(line.Handle)!).End.X, 9);

        Assert.True(doc.Edit.Stack.Undo().IsSuccess);
        Assert.True(doc.Edit.Stack.Undo().IsSuccess);
        var restored = await SaveAndReopen(doc, dir);
        var closed = (PolylineEntity)restored.Model.Find(square.Handle)!;
        Assert.True(closed.IsClosed);
        Assert.Equal(square.Vertices, closed.Vertices);
        Assert.Equal(line, restored.Model.Find(line.Handle));
    }

    private static void AddPlainKinds(ACadSharp.CadDocument cad)
    {
        cad.Entities.Add(new Cad.Point { Location = new XYZ(3, 4, 2) });
        cad.Entities.Add(new Cad.Solid
        {
            FirstCorner = new XYZ(10, 0, 0),
            SecondCorner = new XYZ(20, 0, 0),
            ThirdCorner = new XYZ(10, 5, 0),
            FourthCorner = new XYZ(20, 8, 0),
        });
        cad.Entities.Add(new Cad.TextEntity { Value = "AB", InsertPoint = new XYZ(10, 20, 0), Height = 2 });
        cad.Entities.Add(new Cad.MText { Value = "CD", InsertPoint = new XYZ(10, 30, 0), Height = 2 });
        cad.Entities.Add(new Cad.Arc { Center = new XYZ(30, 0, 2), Radius = 4, StartAngle = 0, EndAngle = 1 });
    }

    private static void SameGeometry(Entity expected, Entity actual)
    {
        static IEnumerable<double> Numbers(Entity e) => e switch
        {
            PointEntity p => [p.Position.X, p.Position.Y],
            SolidEntity s => s.Vertices.SelectMany(v => new[] { v.X, v.Y }),
            TextEntity t => [t.Insert.X, t.Insert.Y, t.Rotation, t.Height],
            MTextEntity m => [m.Insert.X, m.Insert.Y, m.Rotation, m.Height],
            ArcEntity a => [a.Center.X, a.Center.Y, a.Radius, a.StartAngle, a.EndAngle],
            _ => throw new InvalidOperationException(e.GetType().Name),
        };
        Assert.Equal(expected.GetType(), actual.GetType());
        var (x, y) = (Numbers(expected).ToArray(), Numbers(actual).ToArray());
        Assert.Equal(x.Length, y.Length);
        for (var i = 0; i < x.Length; i++)
        {
            Assert.Equal(x[i], y[i], 6);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AC491_AC495_PointSolidTextArc_MirrorRoundTrip(bool erase)
    {
        using var dir = new TempDir();
        var doc = await Open(dir, AddPlainKinds);
        var originals = doc.Model.ModelSpace.ToList();
        Assert.Equal(5, originals.Count);
        var command = erase
            ? new ModifyEntitiesCommand(doc.Edit, "Mirror", replace: originals.Select(Mirrored))
            : new ModifyEntitiesCommand(doc.Edit, "Mirror", add: originals.Select(e => new DerivedEntity(Mirrored(e), e.Handle, DeriveKind.Clone)));
        Run(doc, command);
        var expected = originals.Select(Mirrored).ToList();

        var reopened = await UndoRedoSaveCycle(doc, dir);
        Assert.Equal(erase ? 5 : 10, reopened.Model.ModelSpace.Count);
        Assert.Equal(reopened.Model.ModelSpace.Count, reopened.Model.ModelSpace.Select(e => e.Handle).Distinct().Count());
        var results = erase
            ? originals.Select(o => reopened.Model.Find(o.Handle)!).ToList()
            : command.Added.Select(a => reopened.Model.Find(a.Handle)!).ToList();
        for (var i = 0; i < expected.Count; i++)
        {
            SameGeometry(expected[i], results[i]);
            if (!erase)
            {
                SameGeometry(originals[i], reopened.Model.Find(originals[i].Handle)!);
            }
        }
    }

    [Fact]
    public async Task AC490_MirrorCopy_WidthPolyline_KeepsWidth()
    {
        using var dir = new TempDir();
        var doc = await Open(dir, cad => Lw(cad, closed: false, 0.5, (10, 0, 0.5), (20, 0, 0)));
        var source = doc.Model.ModelSpace.Single();
        var command = new ModifyEntitiesCommand(doc.Edit, "Mirror", add: [new DerivedEntity(Mirrored(source), source.Handle, DeriveKind.Clone)]);
        Run(doc, command);
        var reopened = await SaveAndReopen(doc, dir);
        var copy = (Cad.LwPolyline)Read(dir, command.Added.Single().Handle);
        Assert.Equal((0.5, -0.5, -10d), (copy.ConstantWidth, copy.Vertices[0].Bulge, copy.Vertices[0].Location.X));
        Assert.Equal(source.Handle, reopened.Model.ModelSpace.First().Handle);
    }
}
