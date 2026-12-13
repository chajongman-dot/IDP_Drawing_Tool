using ACadSharp;
using ACadSharp.Tables;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Dwg.Reading;
using Cad = ACadSharp.Entities;
using Xy = CSMath.XY;
using Xyz = CSMath.XYZ;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>새 편집 기능의 Dwg 어댑터 시험 N-D01~N-D18 (docs/test-plan.md 1.7.2).</summary>
public class NewToolsTests
{
    private static readonly AcadDrawingFileService Service = new();
    private const double PivotX = 50;
    private const double PivotY = -20;

    private static double Rad(double deg) => deg * Math.PI / 180;

    private static async Task<(OpenResult.Success Open, string Path)> OpenCopy(TempDir dir, string fixture)
    {
        var path = NewFixtures.CopyTo(dir, fixture, "work.dwg");
        return (await TestSupport.OpenOk(Service, path), path);
    }

    private static async Task<SaveResult.Success> SaveOk(DrawingDocument doc, string path, DwgVersion v = DwgVersion.AC1032, AcadDrawingFileService? svc = null)
    {
        var r = await (svc ?? Service).SaveAsync(doc, TestSupport.Overwrite(path, v), CancellationToken.None);
        return Assert.IsType<SaveResult.Success>(r);
    }

    private static List<Handle> Handles(DrawingModel m) => [.. m.ModelSpace.Select(e => e.Handle)];

    private static Dictionary<ulong, Cad.Entity> ByHandle(CadDocument d) => d.Entities.ToDictionary(e => e.Handle);

    private static void Rotate(DrawingDocument doc, IEnumerable<Handle> h, double deg, double px = PivotX, double py = PivotY) =>
        Assert.True(doc.Edit.Stack.Execute(new RotateCommand(h, new Point2(px, py), Rad(deg))).IsSuccess);

    /// <summary>처음 문서의 모든 객체에 rigOf 를 적용한 기대값과 저장 뒤 값을 비교해 어긋난 항목 목록을 돌려준다.</summary>
    private static List<string> Diff(CadDocument before, CadDocument after, Func<Cad.Entity, Rig> rigOf, double posTol = 1e-9, Func<Cad.Entity, bool>? only = null)
    {
        var bad = new List<string>();
        var a = ByHandle(after);
        foreach (var e in before.Entities)
        {
            if (only is not null && !only(e))
            {
                continue;
            }

            if (!a.TryGetValue(e.Handle, out var n))
            {
                bad.Add($"{e.ObjectName} {e.Handle:X}: missing");
                continue;
            }

            if (Sig.Compare(Sig.Of(e), Sig.Of(n), rigOf(e), posTol) is { } msg)
            {
                bad.Add($"{e.ObjectName} {e.Handle:X}: {msg}");
            }
        }

        return bad;
    }

    [Theory]
    [Trait("AC", "AC-125")]
    [Trait("AC", "AC-129")]
    [Trait("AC", "AC-131")]
    [Trait("Plan", "N-D01")]
    [Trait("Category", "RoundTrip")]
    [InlineData(90, DwgVersion.AC1032)]
    [InlineData(30, DwgVersion.AC1032)]
    [InlineData(-45, DwgVersion.AC1032)]
    [InlineData(450, DwgVersion.AC1032)]
    [InlineData(90, DwgVersion.AC1021)]
    [InlineData(30, DwgVersion.AC1021)]
    [InlineData(-45, DwgVersion.AC1021)]
    [InlineData(450, DwgVersion.AC1021)]
    public async Task AC125_N_D01_every_kind_rotates_and_reopens_within_1e9(double deg, DwgVersion version)
    {
        using var dir = new TempDir();
        var (open, path) = await OpenCopy(dir, NewFixtures.Rot);
        var before = Fixtures.ReadBack(path);
        Rotate(open.Document, Handles(open.Document.Model), deg);

        await SaveOk(open.Document, path, version);

        var bad = Diff(before, Fixtures.ReadBack(path), _ => Rig.Rotation(PivotX, PivotY, Rad(deg)));
        Assert.Empty(bad);
    }

    [Fact]
    [Trait("AC", "AC-125")]
    [Trait("AC", "AC-131")]
    [Trait("Plan", "N-D02")]
    public async Task AC125_N_D02_chained_rotations_moves_undo_and_repeated_saves_match_the_composed_transform()
    {
        var cases = new (string Name, Action<DrawingDocument, List<Handle>, Func<Task>> Steps, Rig Rig)[]
        {
            ("30+60", (d, h, _) => { Rotate(d, h, 30); Rotate(d, h, 60); }, Rig.Rotation(PivotX, PivotY, Rad(30)).ThenRotate(PivotX, PivotY, Rad(60))),
            ("rot-move-rot", (d, h, _) =>
            {
                Rotate(d, h, 30);
                Assert.True(d.Edit.Stack.Execute(new MoveCommand(h, new Vector2(7, -3))).IsSuccess);
                Rotate(d, h, 45, 10, 10);
            }, Rig.Rotation(PivotX, PivotY, Rad(30)).ThenMove(7, -3).ThenRotate(10, 10, Rad(45))),
            ("move-rot", (d, h, _) =>
            {
                Assert.True(d.Edit.Stack.Execute(new MoveCommand(h, new Vector2(11, 5))).IsSuccess);
                Rotate(d, h, -45);
            }, Rig.Translation(11, 5).ThenRotate(PivotX, PivotY, Rad(-45))),
            ("rot-undo-rot", (d, h, _) =>
            {
                Rotate(d, h, 30);
                Assert.True(d.Edit.Stack.Undo().IsSuccess);
                Rotate(d, h, 75);
            }, Rig.Rotation(PivotX, PivotY, Rad(75))),
        };
        foreach (var c in cases)
        {
            using var dir = new TempDir();
            var (open, path) = await OpenCopy(dir, NewFixtures.Rot);
            var before = Fixtures.ReadBack(path);
            c.Steps(open.Document, Handles(open.Document.Model), () => Task.CompletedTask);
            await SaveOk(open.Document, path);
            Assert.True(Diff(before, Fixtures.ReadBack(path), _ => c.Rig).Count == 0, c.Name);
        }

        // 회전 → 저장 → 회전 → 저장
        using var dir2 = new TempDir();
        var (open2, path2) = await OpenCopy(dir2, NewFixtures.Rot);
        var before2 = Fixtures.ReadBack(path2);
        var all = Handles(open2.Document.Model);
        Rotate(open2.Document, all, 30);
        await SaveOk(open2.Document, path2);
        Rotate(open2.Document, all, 60);
        await SaveOk(open2.Document, path2);
        Assert.Empty(Diff(before2, Fixtures.ReadBack(path2), _ => Rig.Rotation(PivotX, PivotY, Rad(90))));
        // 되돌린 뒤 저장하면 원래 모양
        Assert.True(open2.Document.Edit.Stack.Undo().IsSuccess);
        Assert.True(open2.Document.Edit.Stack.Undo().IsSuccess);
        await SaveOk(open2.Document, path2);
        Assert.Empty(Diff(before2, Fixtures.ReadBack(path2), _ => Rig.Identity));
    }

    [Fact]
    [Trait("AC", "AC-129")]
    [Trait("Plan", "N-D03")]
    public async Task AC129_N_D03_dimension_star_D_shapes_follow_the_definition_points()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenCopy(dir, NewFixtures.Rot);
        var before = Fixtures.ReadBack(path);
        var dims = open.Document.Model.ModelSpace.OfType<DimensionEntity>().Select(d => d.Handle).ToList();
        Assert.True(dims.Count >= 5);
        Rotate(open.Document, dims, 30);

        await SaveOk(open.Document, path);

        var after = Fixtures.ReadBack(path);
        var rig = Rig.Rotation(PivotX, PivotY, Rad(30));
        Assert.Empty(Diff(before, after, _ => rig, only: e => e is Cad.Dimension));
        var b = ByHandle(before);
        foreach (var d in after.Entities.OfType<Cad.Dimension>())
        {
            var o = (Cad.Dimension)b[d.Handle];
            Assert.Equal(o.Measurement, d.Measurement, 12);
            Assert.Equal(o.Block!.Entities.Count(), d.Block!.Entities.Count());
            if (d is Cad.DimensionLinear dl)
            {
                Assert.True(Sig.AngDiff(((Cad.DimensionLinear)o).Rotation + Rad(30), dl.Rotation) < 1e-9);
            }
        }
    }

    [Fact]
    [Trait("AC", "AC-129")]
    [Trait("Plan", "N-D04")]
    public async Task AC129_N_D04_hatch_pattern_rotates_and_association_is_cut_only_when_the_boundary_stays()
    {
        var rig = Rig.Rotation(PivotX, PivotY, Rad(30));
        using (var dir = new TempDir())
        {
            var (open, path) = await OpenCopy(dir, NewFixtures.Rot);
            var before = Fixtures.ReadBack(path);
            var hatches = open.Document.Model.ModelSpace.OfType<HatchEntity>().Select(h => h.Handle).ToList();
            Assert.Equal(3, hatches.Count);
            Rotate(open.Document, hatches, 30);
            await SaveOk(open.Document, path);
            var after = Fixtures.ReadBack(path);
            Assert.Empty(Diff(before, after, e => e is Cad.Hatch ? rig : Rig.Identity));
            foreach (var h in after.Entities.OfType<Cad.Hatch>())
            {
                Assert.False(h.IsAssociative);
                Assert.All(h.Paths, p => Assert.Empty(p.Entities));
            }
        }

        using (var dir = new TempDir())
        {
            var (open, path) = await OpenCopy(dir, NewFixtures.Rot);
            var before = Fixtures.ReadBack(path);
            Rotate(open.Document, Handles(open.Document.Model), 30);
            await SaveOk(open.Document, path);
            var after = Fixtures.ReadBack(path);
            Assert.Empty(Diff(before, after, _ => rig));
            Assert.Contains(after.Entities.OfType<Cad.Hatch>(), h => h.IsAssociative && h.Paths.All(p => p.Entities.Any()));
        }
    }

    [Fact]
    [Trait("AC", "AC-129")]
    [Trait("Plan", "N-D05")]
    public async Task AC129_N_D05_attribute_blocks_rotate_with_scale_and_definition_unchanged()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenCopy(dir, NewFixtures.Rot);
        var before = Fixtures.ReadBack(path);
        var inserts = open.Document.Model.ModelSpace.OfType<InsertEntity>().Select(i => i.Handle).ToList();
        Assert.Equal(2, inserts.Count);
        Rotate(open.Document, inserts, 30);

        await SaveOk(open.Document, path);

        var after = Fixtures.ReadBack(path);
        var rig = Rig.Rotation(PivotX, PivotY, Rad(30));
        Assert.Empty(Diff(before, after, e => e is Cad.Insert ? rig : Rig.Identity));
        var mirrored = after.Entities.OfType<Cad.Insert>().Single(i => i.XScale < 0);
        Assert.Equal(-1, mirrored.XScale);
        foreach (var rec in before.BlockRecords.Where(b => b.Name == "BLK_ROT"))
        {
            var rec2 = after.BlockRecords["BLK_ROT"];
            Assert.Equal(rec.Entities.Count(), rec2.Entities.Count());
            Assert.Equal(rec.Entities.OfType<Cad.Line>().Single().EndPoint, rec2.Entities.OfType<Cad.Line>().Single().EndPoint);
        }
    }

    [Fact]
    [Trait("AC", "AC-125")]
    [Trait("Plan", "N-D06")]
    public async Task AC125_N_D06_spline_tangents_mtext_direction_and_ellipse_axis_rotate()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenCopy(dir, NewFixtures.Rot);
        var before = Fixtures.ReadBack(path);
        Rotate(open.Document, Handles(open.Document.Model), 30);
        await SaveOk(open.Document, path);
        var after = Fixtures.ReadBack(path);
        var rig = Rig.Rotation(PivotX, PivotY, Rad(30));
        Assert.Empty(Diff(before, after, _ => rig, only: e => e is Cad.Spline or Cad.MText or Cad.Ellipse));
        var fit = after.Entities.OfType<Cad.Spline>().Single(s => s.FitPoints.Count > 0);
        var o = before.Entities.OfType<Cad.Spline>().Single(s => s.FitPoints.Count > 0);
        var (ex, ey) = rig.V(o.StartTangent.X, o.StartTangent.Y);
        Assert.True(Math.Abs(o.StartTangent.X) + Math.Abs(o.StartTangent.Y) > 0);
        Assert.Equal(ex, fit.StartTangent.X, 9);
        Assert.Equal(ey, fit.StartTangent.Y, 9);
    }

    [Fact]
    [Trait("AC", "AC-125")]
    [Trait("Plan", "N-D07")]
    public async Task AC125_N_D07_arc_end_below_start_is_kept_and_no_negative_zero_is_written()
    {
        foreach (var deg in new double[] { 250, 90, 180, 270, -90 })
        {
            using var dir = new TempDir();
            var (open, path) = await OpenCopy(dir, NewFixtures.Rot);
            var before = Fixtures.ReadBack(path);
            Rotate(open.Document, open.Document.Model.ModelSpace.OfType<ArcEntity>().Select(a => a.Handle).ToList(), deg);
            await SaveOk(open.Document, path);
            var after = Fixtures.ReadBack(path);
            Assert.Empty(Diff(before, after, e => e is Cad.Arc ? Rig.Rotation(PivotX, PivotY, Rad(deg)) : Rig.Identity));
            foreach (var a in after.Entities.OfType<Cad.Arc>())
            {
                Assert.False(a.StartAngle == 0 && double.IsNegative(a.StartAngle));
                Assert.False(a.EndAngle == 0 && double.IsNegative(a.EndAngle));
                if (deg == 250)
                {
                    Assert.InRange(a.StartAngle, 0, 2 * Math.PI);
                }
            }
        }
    }

    private static CadDocument BuildFar()
    {
        const double b = 1e9;
        var doc = new CadDocument();
        doc.Header.Version = ACadVersion.AC1032;
        Fixtures.AddLayers(doc);
        var layer = doc.Layers[Fixtures.LayerOutline];
        T Add<T>(T e)
            where T : Cad.Entity
        {
            e.Layer = layer;
            doc.Entities.Add(e);
            return e;
        }

        Add(new Cad.Line { StartPoint = new Xyz(b, b, 0), EndPoint = new Xyz(b + 0.01, b + 10, 0) });
        Add(new Cad.Circle { Center = new Xyz(b + 3, b + 2, 0), Radius = 0.5 });
        Add(new Cad.Arc { Center = new Xyz(b + 5, b, 0), Radius = 2, StartAngle = 0.3, EndAngle = 2.0 });
        var d = Add(new Cad.DimensionLinear { FirstPoint = new Xyz(b, b + 20, 0), SecondPoint = new Xyz(b + 8, b + 20, 0), DefinitionPoint = new Xyz(b + 8, b + 22, 0), Offset = 2, Style = doc.DimensionStyles["Standard"] });
        d.UpdateBlock();
        return doc;
    }

    [Fact]
    [Trait("AC", "AC-122")]
    [Trait("AC", "AC-125")]
    [Trait("Plan", "N-D08")]
    public async Task AC125_N_D08_far_coordinates_keep_translation_error_below_1e6()
    {
        foreach (var deg in new double[] { 30, 90, -45 })
        {
            using var dir = new TempDir();
            var path = dir.File("far.dwg");
            Fixtures.Write(BuildFar(), path);
            var before = Fixtures.ReadBack(path);
            var open = await TestSupport.OpenOk(Service, path);
            const double px = 1e9 + 4;
            const double py = 1e9 + 6;
            Rotate(open.Document, Handles(open.Document.Model), deg, px, py);
            await SaveOk(open.Document, path);
            var bad = Diff(before, Fixtures.ReadBack(path), _ => Rig.Rotation(px, py, Rad(deg)), posTol: 1e-6);
            Assert.Empty(bad);
        }
    }

    [Fact]
    [Trait("AC", "AC-131")]
    [Trait("Plan", "N-D09")]
    public async Task AC131_N_D09_handles_stay_and_handseed_stays_above_the_maximum()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenCopy(dir, NewFixtures.Rot);
        var before = Fixtures.ReadBack(path);
        Rotate(open.Document, Handles(open.Document.Model), 30);
        var save = await SaveOk(open.Document, path);

        Assert.Equal(0, save.RemappedHandleCount);
        var after = Fixtures.ReadBack(path);
        Assert.Equal(before.Entities.Select(e => e.Handle).Order(), after.Entities.Select(e => e.Handle).Order());
        Assert.True(after.Header.HandleSeed > HandleScanner.MaxHandle(after));
        Assert.NotEmpty(Diff(before, after, _ => Rig.Identity));
    }

    private static CadDocument BuildDimMove()
    {
        var doc = new CadDocument();
        doc.Header.Version = ACadVersion.AC1032;
        Fixtures.AddLayers(doc);
        var layer = doc.Layers[Fixtures.LayerOutline];
        T Add<T>(T e)
            where T : Cad.Entity
        {
            e.Layer = layer;
            doc.Entities.Add(e);
            return e;
        }

        var std = doc.DimensionStyles["Standard"];
        Add(new Cad.DimensionLinear { FirstPoint = new Xyz(1000, 1000, 0), SecondPoint = new Xyz(1060, 1000, 0), DefinitionPoint = new Xyz(1060, 1012, 0), Offset = 12, Style = std }).UpdateBlock();
        var da = Add(new Cad.DimensionAligned { FirstPoint = new Xyz(1100, 1000, 0), SecondPoint = new Xyz(1150, 1030, 0), Offset = 10, Style = std });
        da.DefinitionPoint = new Xyz(1150 - (10 * Math.Sin(Math.Atan2(30, 50))), 1030 + (10 * Math.Cos(Math.Atan2(30, 50))), 0);
        da.UpdateBlock();
        Add(new Cad.Circle { Center = new Xyz(1220, 1020, 0), Radius = 20 });
        Add(new Cad.DimensionRadius { DefinitionPoint = new Xyz(1220, 1020, 0), AngleVertex = new Xyz(1240, 1020, 0), LeaderLength = 10, Style = std }).UpdateBlock();
        Add(new Cad.Circle { Center = new Xyz(1300, 1020, 0), Radius = 15 });
        Add(new Cad.DimensionDiameter { DefinitionPoint = new Xyz(1285, 1020, 0), AngleVertex = new Xyz(1315, 1020, 0), LeaderLength = 5, Style = std }).UpdateBlock();
        var ang = Add(new Cad.DimensionAngular2Line { FirstPoint = new Xyz(1500, 1000, 0), SecondPoint = new Xyz(1540, 1000, 0), AngleVertex = new Xyz(1500, 1000, 0), DefinitionPoint = new Xyz(1500, 1040, 0), DimensionArc = new Xyz(1520, 1020, 0), Style = std });
        var block = new BlockRecord("*D900");
        block.Entities.Add(new Cad.Arc { Center = new Xyz(1500, 1000, 0), Radius = 25, StartAngle = 0, EndAngle = Math.PI / 2 });
        block.Entities.Add(new Cad.Line { StartPoint = new Xyz(1540, 1000, 0), EndPoint = new Xyz(1525, 1000, 0) });
        block.Entities.Add(new Cad.MText { Value = "90", InsertPoint = new Xyz(1515, 1015, 0), Height = 2.5, AlignmentPoint = new Xyz(1, 0, 0) });
        doc.BlockRecords.Add(block);
        ang.Block = block;
        ang.TextMiddlePoint = new Xyz(1515, 1015, 0);
        return doc;
    }

    [Fact]
    [Trait("AC", "AC-90")]
    [Trait("AC", "AC-91")]
    [Trait("Plan", "N-D10")]
    [Trait("Category", "Regression")]
    public async Task AC90_N_D10_all_dimension_kinds_move_and_copy_with_their_star_D_shapes()
    {
        using var dir = new TempDir();
        var path = dir.File("dim.dwg");
        Fixtures.Write(BuildDimMove(), path);
        var before = Fixtures.ReadBack(path);
        var dimsBefore = before.Entities.OfType<Cad.Dimension>().ToList();
        Assert.Equal(5, dimsBefore.Count);
        var open = await TestSupport.OpenOk(Service, path);
        var dims = open.Document.Model.ModelSpace.OfType<DimensionEntity>().Select(d => d.Handle).ToList();
        Assert.True(open.Document.Edit.Stack.Execute(new MoveCommand(dims, new Vector2(37.5, -12.25))).IsSuccess);
        var copy = new CopyCommand(open.Document.Edit, dims, new Vector2(-20, 15));
        Assert.True(open.Document.Edit.Stack.Execute(copy).IsSuccess);

        await SaveOk(open.Document, path);

        var after = Fixtures.ReadBack(path);
        var moved = Rig.Translation(37.5, -12.25);
        Assert.Empty(Diff(before, after, e => e is Cad.Dimension ? moved : Rig.Identity));
        var byHandle = ByHandle(after);
        var all = new HashSet<ulong>();
        for (var i = 0; i < dims.Count; i++)
        {
            var src = dimsBefore.Single(d => d.Handle == dims[i].Value);
            var cp = byHandle[copy.Copies[i].Handle.Value];
            var rigCopy = Rig.Translation(17.5, 2.75);
            Assert.Null(Sig.Compare(Sig.Of(src, includeBlock: false), Sig.Of(cp, includeBlock: false), rigCopy));
            var copyShapes = ((Cad.Dimension)cp).Block!.Entities.ToList();
            var srcShapes = ((Cad.Dimension)src).Block!.Entities.ToList();
            Assert.Equal(srcShapes.Count, copyShapes.Count);
            foreach (var shape in srcShapes)
            {
                var expected = Sig.OfShape(shape);
                Assert.Contains(copyShapes, c => c.GetType() == shape.GetType() && Sig.Compare(expected, Sig.OfShape(c), rigCopy) is null);
            }

            Assert.NotEqual(byHandle[src.Handle].Handle, cp.Handle);
            Assert.True(all.Add(cp.Handle));
        }

        Assert.Equal(10, after.Entities.OfType<Cad.Dimension>().Select(d => d.Block!.Name).Distinct().Count());
    }

    [Fact]
    [Trait("AC", "AC-135")]
    [Trait("AC", "AC-145")]
    [Trait("Plan", "N-D11")]
    [Trait("Category", "RoundTrip")]
    public async Task AC135_N_D11_added_circles_and_arcs_round_trip_with_real_handles()
    {
        foreach (var v in new[] { DwgVersion.AC1021, DwgVersion.AC1032 })
        {
            using var dir = new TempDir();
            var (open, path) = await OpenCopy(dir, NewFixtures.Rot);
            var before = Fixtures.ReadBack(path);
            var ed = open.Document.Edit;
            Assert.True(ed.Stack.Execute(new AddCircleCommand(ed, new Point2(10, 20), 7.5)).IsSuccess);
            Assert.True(ed.Stack.Execute(new AddArcCommand(ed, new Point2(10, 0), new Point2(0, -10), new Point2(0, 10))).IsSuccess);
            Assert.True(ed.Stack.Execute(new AddArcCommand(ed, new Point2(0, 10), new Point2(10, 0), new Point2(0, -10))).IsSuccess);

            var save = await SaveOk(open.Document, path, v);

            Assert.Equal(3, save.RemappedHandleCount);
            var after = Fixtures.ReadBack(path);
            Assert.Equal(before.Entities.Count() + 3, after.Entities.Count());
            var known = before.Entities.Select(e => e.Handle).ToHashSet();
            var added = after.Entities.Where(e => !known.Contains(e.Handle)).ToList();
            var c = added.OfType<Cad.Circle>().Single(x => x is not Cad.Arc);
            Assert.Equal(7.5, c.Radius, 9);
            Assert.Equal(20, c.Center.Y, 9);
            var arcs = added.OfType<Cad.Arc>().ToList();
            Assert.Equal(2, arcs.Count);
            // 270° 호: (10,0)→(0,-10)→(0,10) 시계 입력 = 시작 90°, 끝 0° (반시계 270°)
            var big = arcs.Single(a => Math.Abs(a.Radius - 10) < 1e-9 && Sig.AngDiff(a.StartAngle, Math.PI / 2) < 1e-9);
            Assert.True(Sig.AngDiff(big.EndAngle, 0) < 1e-9);
            Assert.Equal(0, big.Center.X, 9);
            Assert.Equal(0, big.Center.Y, 9);
            Assert.All(open.Document.Model.ModelSpace.Where(e => !e.Handle.IsTemporary), _ => { });
            Assert.DoesNotContain(open.Document.Model.ModelSpace, e => e.Handle.IsTemporary);
        }
    }

    [Fact]
    [Trait("AC", "AC-153")]
    [Trait("Plan", "N-D12")]
    [Trait("Category", "Regression")]
    public async Task AC153_N_D12_saving_a_linetype_change_does_not_add_linetype_definitions()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenCopy(dir, NewFixtures.Style);
        var session = Assert.IsType<AcadSession>(open.Document.FormatSession);
        var countBefore = session.Document.LineTypes.Count();
        Assert.Contains("DASHED", open.Document.Model.Linetypes);
        Assert.DoesNotContain("Continuous", open.Document.Model.Linetypes);
        var lines = open.Document.Model.ModelSpace.OfType<LineEntity>().Select(l => l.Handle).ToList();
        Assert.True(open.Document.Edit.Stack.Execute(new ChangeColorLinetypeCommand(lines, null, "dashed")).IsSuccess);

        await SaveOk(open.Document, path);

        Assert.Equal(countBefore, session.Document.LineTypes.Count());
        var after = Fixtures.ReadBack(path);
        Assert.Equal(countBefore, after.LineTypes.Count());
        foreach (var l in after.Entities.OfType<Cad.Line>())
        {
            Assert.Equal("DASHED", l.LineType.Name);
            Assert.Same(after.LineTypes["DASHED"], l.LineType);
        }
    }

    [Fact]
    [Trait("AC", "AC-153")]
    [Trait("Plan", "N-D13")]
    [Trait("Category", "Regression")]
    public async Task AC153_N_D13_an_undefined_linetype_name_fails_the_save_before_touching_the_document()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenCopy(dir, NewFixtures.Style);
        var hash = Fixtures.Sha256(path);
        var session = Assert.IsType<AcadSession>(open.Document.FormatSession);
        var countBefore = session.Document.LineTypes.Count();
        var entitiesBefore = session.Document.Entities.Count();
        open.Document.Model.Linetypes = [.. open.Document.Model.Linetypes, "GHOST"]; // Core 검증을 우회
        var lines = open.Document.Model.ModelSpace.OfType<LineEntity>().Select(l => l.Handle).ToList();
        Assert.True(open.Document.Edit.Stack.Execute(new ChangeColorLinetypeCommand(lines, 1, "GHOST")).IsSuccess);

        var r = await Service.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);

        Assert.Equal(ErrorCode.SaveFailed, Assert.IsType<SaveResult.Failure>(r).Code);
        Assert.Equal(hash, Fixtures.Sha256(path));
        Assert.Equal(countBefore, session.Document.LineTypes.Count());
        Assert.False(session.Document.LineTypes.Contains("GHOST"));
        Assert.Equal(entitiesBefore, session.Document.Entities.Count());
        Assert.All(session.Document.Entities.OfType<Cad.Line>(), l => Assert.NotEqual("GHOST", l.LineType.Name));
    }

    [Theory]
    [Trait("AC", "AC-149")]
    [Trait("AC", "AC-154")]
    [Trait("Plan", "N-D14")]
    [Trait("Category", "RoundTrip")]
    [InlineData(DwgVersion.AC1021)]
    [InlineData(DwgVersion.AC1024)]
    [InlineData(DwgVersion.AC1027)]
    [InlineData(DwgVersion.AC1032)]
    public async Task AC154_N_D14_color_values_round_trip_and_true_color_becomes_aci(DwgVersion v)
    {
        foreach (var index in new[] { 0, 1, 255, 256 })
        {
            using var dir = new TempDir();
            var (open, path) = await OpenCopy(dir, NewFixtures.Style);
            var trueColor = open.Document.Model.ModelSpace.Where(e => e.Color.Kind == ColorKind.TrueColor).Select(e => e.Handle).ToList();
            Assert.NotEmpty(trueColor);
            Assert.True(open.Document.Edit.Stack.Execute(new ChangeColorLinetypeCommand(trueColor, index, null)).IsSuccess);

            await SaveOk(open.Document, path, v);

            var after = Fixtures.ReadBack(path);
            foreach (var h in trueColor)
            {
                var e = ByHandle(after)[h.Value];
                Assert.False(e.Color.IsTrueColor);
                Assert.Null(e.BookColor);
                var core = ColorMap.ToCore(e.Color);
                Assert.Equal(CadColor.FromIndex(index), core);
            }
        }
    }

    [Fact]
    [Trait("AC", "AC-157")]
    [Trait("Plan", "N-D15")]
    public async Task AC157_N_D15_style_change_scope_insert_dimension_and_hatch()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenCopy(dir, NewFixtures.Style);
        var before = Fixtures.ReadBack(path);
        var model = open.Document.Model;
        var targets = model.ModelSpace.Where(e => e.Kind is EntityKind.Insert or EntityKind.Dimension or EntityKind.Hatch).Select(e => e.Handle).ToList();
        Assert.Equal(3, targets.Count);
        Assert.True(open.Document.Edit.Stack.Execute(new ChangeColorLinetypeCommand(targets, 1, "DASHED")).IsSuccess);

        await SaveOk(open.Document, path);

        var after = Fixtures.ReadBack(path);
        var ins = after.Entities.OfType<Cad.Insert>().Single();
        var insBefore = before.Entities.OfType<Cad.Insert>().Single();
        Assert.Equal(1, ins.Color.Index);
        Assert.Equal(insBefore.Block.Entities.Select(e => e.Color.Index), ins.Block.Entities.Select(e => e.Color.Index));
        Assert.Equal(insBefore.Attributes.Select(a => a.Color.Index), ins.Attributes.Select(a => a.Color.Index));
        var dim = after.Entities.OfType<Cad.Dimension>().Single();
        Assert.Equal(10, dim.Block!.Entities.Count());
        Assert.All(dim.Block.Entities, e =>
        {
            Assert.True(e.Color.IsByBlock);
            Assert.Equal("ByBlock", e.LineType.Name);
        });
        var hatch = after.Entities.OfType<Cad.Hatch>().Single();
        Assert.Equal(1, hatch.Color.Index);
        var boundaryBefore = before.Entities.OfType<Cad.LwPolyline>().Select(p => (p.Handle, p.Color.Index, p.LineType.Name)).ToList();
        Assert.Equal(boundaryBefore, after.Entities.OfType<Cad.LwPolyline>().Select(p => (p.Handle, p.Color.Index, p.LineType.Name)).ToList());
    }

    [Fact]
    [Trait("AC", "AC-153")]
    [Trait("AC", "AC-160")]
    [Trait("Plan", "N-D16")]
    public async Task AC160_N_D16_color_only_and_linetype_only_changes_compare_as_changed_unless_geometry_only()
    {
        foreach (var (color, lt, key) in new (int?, string?, PropertyKey)[] { (1, null, PropertyKey.Color), (null, "DASHED", PropertyKey.Linetype) })
        {
            using var dir = new TempDir();
            var original = NewFixtures.CopyTo(dir, NewFixtures.Style, "a.dwg");
            var (open, path) = await OpenCopy(dir, NewFixtures.Style);
            var target = open.Document.Model.ModelSpace.OfType<LineEntity>().First(l => l.Color.Kind != ColorKind.Aci || l.Color.Aci != 1);
            Assert.True(open.Document.Edit.Stack.Execute(new ChangeColorLinetypeCommand([target.Handle], color, lt)).IsSuccess);
            await SaveOk(open.Document, path);

            var a = (await TestSupport.OpenOk(Service, original, new OpenOptions { RetainForSave = false })).Document.Model;
            var b = (await TestSupport.OpenOk(Service, path, new OpenOptions { RetainForSave = false })).Document.Model;
            var normal = new CompareEngine().Compare(a, b, new CompareOptions(), null, CancellationToken.None);
            Assert.Equal(1, normal.Counts.Changed);
            Assert.Equal(0, normal.Counts.Added + normal.Counts.Deleted);
            Assert.Contains(normal.Diffs.Single(d => d.Kind == DiffKind.Changed).Changes, c => c.Key == key);
            var geo = new CompareEngine().Compare(a, b, new CompareOptions { GeometryOnly = true }, null, CancellationToken.None);
            Assert.Equal(0, geo.Counts.Changed);
        }
    }

    [Fact]
    [Trait("AC", "AC-83")]
    [Trait("Plan", "N-D17")]
    [Trait("Category", "RoundTrip")]
    public async Task AC83_N_D17_round_trip_after_each_new_command()
    {
        var steps = new (string Name, Func<EditSession, DrawingModel, IEditCommand> Make, int Added)[]
        {
            ("rotate", (_, m) => new RotateCommand(Handles(m), new Point2(PivotX, PivotY), Rad(33)), 0),
            ("circle", (s, _) => new AddCircleCommand(s, new Point2(1, 2), 3), 1),
            ("arc", (s, _) => new AddArcCommand(s, new Point2(10, 0), new Point2(0, 10), new Point2(-10, 0)), 1),
            ("color", (_, m) => new ChangeColorLinetypeCommand(Handles(m).Take(5), 3, null), 0),
            ("linetype", (_, m) => new ChangeColorLinetypeCommand(Handles(m).Take(5), null, "CENTER"), 0),
        };
        foreach (var step in steps)
        {
            using var dir = new TempDir();
            var path = NewFixtures.CopyTo(dir, step.Name == "color" || step.Name == "linetype" ? NewFixtures.Style : NewFixtures.Rot, "w.dwg");
            var open = await TestSupport.OpenOk(Service, path);
            var countBefore = open.Document.Model.ModelSpace.Count;
            var kindsBefore = TestSupport.KindCounts(open.Document.Model);
            Assert.True(open.Document.Edit.Stack.Execute(step.Make(open.Document.Edit, open.Document.Model)).IsSuccess, step.Name);
            await SaveOk(open.Document, path);

            var reopened = await TestSupport.OpenOk(Service, path);
            Assert.Equal(countBefore + step.Added, reopened.Document.Model.ModelSpace.Count);
            var kindsAfter = TestSupport.KindCounts(reopened.Document.Model);
            foreach (var (k, n) in kindsBefore)
            {
                Assert.True(kindsAfter.GetValueOrDefault(k) >= n, step.Name);
            }

            Assert.Equal(open.Document.Model.ModelSpace.Count, reopened.Document.Model.ModelSpace.Count);
        }
    }

    /// <summary>
    /// 회전한 해치·스플라인(제어점형·맞춤점형)의 복사본을 저장한 뒤 다시 편집해도 변환이 이중 적용되지 않는다(리뷰 r1 B1).
    /// 기대값은 해석적: 원본에 θ 회전 → 복사 이동 d1 → (복사본에) 이동 d2 또는 회전 φ.
    /// </summary>
    [Theory]
    [Trait("AC", "AC-129")]
    [Trait("AC", "AC-90")]
    [Trait("AC", "AC-91")]
    [Trait("Plan", "N-D19")]
    [Trait("Category", "Regression")]
    [InlineData("move-after-save")]
    [InlineData("rotate-after-save")]
    [InlineData("move-then-undo-after-save")]
    [InlineData("move-before-save")]
    [InlineData("save-twice-after-move")]
    public async Task AC129_N_D19_copy_of_a_rotated_hatch_or_spline_is_not_transformed_twice_when_edited_again(string scenario)
    {
        const double theta = 30;
        var d1 = new Vector2(40, -15);
        var d2 = new Vector2(7.5, 3.25);
        using var dir = new TempDir();
        var (open, path) = await OpenCopy(dir, NewFixtures.Rot);
        var before = Fixtures.ReadBack(path);
        var ed = open.Document.Edit;
        var sources = open.Document.Model.ModelSpace.Where(e => e is HatchEntity or SplineEntity).Select(e => e.Handle).ToList();
        Assert.True(sources.Count >= 4); // 해치 3 + 스플라인(제어점형·맞춤점형)
        Rotate(open.Document, sources, theta);
        var copy = new CopyCommand(ed, sources, d1);
        Assert.True(ed.Stack.Execute(copy).IsSuccess);
        Rig RotTheta() => Rig.Rotation(PivotX, PivotY, Rad(theta)); // Rig 는 변경 가능하므로 매번 새로 만든다
        Rig expected;
        switch (scenario)
        {
            case "move-before-save":
                Assert.True(ed.Stack.Execute(new MoveCommand(copy.Copies.Select(c => c.Handle), d2)).IsSuccess);
                expected = RotTheta().ThenMove(d1.X, d1.Y).ThenMove(d2.X, d2.Y);
                await SaveOk(open.Document, path);
                break;
            case "move-after-save":
            case "save-twice-after-move":
                await SaveOk(open.Document, path);
                Assert.True(ed.Stack.Execute(new MoveCommand(copy.Copies.Select(c => c.Handle), d2)).IsSuccess);
                await SaveOk(open.Document, path);
                if (scenario == "save-twice-after-move")
                {
                    await SaveOk(open.Document, path);
                }

                expected = RotTheta().ThenMove(d1.X, d1.Y).ThenMove(d2.X, d2.Y);
                break;
            case "rotate-after-save":
                await SaveOk(open.Document, path);
                Rotate(open.Document, copy.Copies.Select(c => c.Handle).ToList(), 50, 5, 9);
                await SaveOk(open.Document, path);
                expected = RotTheta().ThenMove(d1.X, d1.Y).ThenRotate(5, 9, Rad(50));
                break;
            default: // move-then-undo-after-save
                await SaveOk(open.Document, path);
                Assert.True(ed.Stack.Execute(new MoveCommand(copy.Copies.Select(c => c.Handle), d2)).IsSuccess);
                Assert.True(ed.Stack.Undo().IsSuccess);
                await SaveOk(open.Document, path);
                expected = RotTheta().ThenMove(d1.X, d1.Y);
                break;
        }

        var after = Fixtures.ReadBack(path);
        var byHandle = ByHandle(after);
        var byBefore = ByHandle(before);
        var bad = new List<string>();
        for (var i = 0; i < sources.Count; i++)
        {
            var src = byBefore[sources[i].Value];
            var cp = byHandle[copy.Copies[i].Handle.Value];
            if (Sig.Compare(Sig.Of(src), Sig.Of(cp), expected) is { } msg)
            {
                bad.Add($"{src.ObjectName} {src.Handle:X}: {msg}");
            }

            // 원본은 θ 회전만 되어 있다
            if (Sig.Compare(Sig.Of(src), Sig.Of(byHandle[src.Handle]), RotTheta()) is { } msgSrc)
            {
                bad.Add($"source {src.ObjectName} {src.Handle:X}: {msgSrc}");
            }
        }

        Assert.Empty(bad);
    }

    /// <summary>치수 복사본(BlockRotation 0 으로 초기화)도 같은 조합에서 이중 변환이 없다 — 해치·스플라인과의 일관성 확인(리뷰 r1 B1).</summary>
    [Theory]
    [Trait("AC", "AC-129")]
    [Trait("AC", "AC-91")]
    [Trait("Plan", "N-D19")]
    [Trait("Category", "Regression")]
    [InlineData("move-after-save")]
    [InlineData("rotate-after-save")]
    [InlineData("move-then-undo-after-save")]
    public async Task AC129_N_D19_copy_of_a_rotated_dimension_is_not_transformed_twice_when_edited_again(string scenario)
    {
        var d1 = new Vector2(40, -15);
        var d2 = new Vector2(7.5, 3.25);
        using var dir = new TempDir();
        var (open, path) = await OpenCopy(dir, NewFixtures.Rot);
        var before = Fixtures.ReadBack(path);
        var ed = open.Document.Edit;
        var dims = open.Document.Model.ModelSpace.OfType<DimensionEntity>().Select(e => e.Handle).ToList();
        Assert.True(dims.Count >= 5);
        Rotate(open.Document, dims, 30);
        var copy = new CopyCommand(ed, dims, d1);
        Assert.True(ed.Stack.Execute(copy).IsSuccess);
        await SaveOk(open.Document, path);
        var copies = copy.Copies.Select(c => c.Handle).ToList();
        Rig expected = Rig.Rotation(PivotX, PivotY, Rad(30)).ThenMove(d1.X, d1.Y);
        switch (scenario)
        {
            case "move-after-save":
                Assert.True(ed.Stack.Execute(new MoveCommand(copies, d2)).IsSuccess);
                expected.ThenMove(d2.X, d2.Y);
                break;
            case "rotate-after-save":
                Rotate(open.Document, copies, 50, 5, 9);
                expected.ThenRotate(5, 9, Rad(50));
                break;
            default:
                Assert.True(ed.Stack.Execute(new MoveCommand(copies, d2)).IsSuccess);
                Assert.True(ed.Stack.Undo().IsSuccess);
                break;
        }

        await SaveOk(open.Document, path);

        var after = Fixtures.ReadBack(path);
        var byHandle = ByHandle(after);
        for (var i = 0; i < dims.Count; i++)
        {
            var src = (Cad.Dimension)before.Entities.Single(e => e.Handle == dims[i].Value);
            var cp = (Cad.Dimension)byHandle[copies[i].Value];
            Assert.Null(Sig.Compare(Sig.Of(src, includeBlock: false), Sig.Of(cp, includeBlock: false), expected));
            foreach (var shape in src.Block!.Entities)
            {
                var exp = Sig.OfShape(shape);
                Assert.Contains(cp.Block!.Entities, c => c.GetType() == shape.GetType() && Sig.Compare(exp, Sig.OfShape(c), expected) is null);
            }
        }
    }

    /// <summary>블록 없는 기존 치수를 이동하면 <c>UpdateBlock()</c>으로 도형이 만들어진다(EntityWriter.Transforms 의 <c>dim.Block is null</c> 분기, 리뷰 r1 R1).</summary>
    [Fact]
    [Trait("AC", "AC-90")]
    [Trait("Plan", "N-D20")]
    [Trait("Category", "Regression")]
    public async Task AC90_N_D20_moving_an_existing_dimension_without_a_block_writes_a_reopenable_file()
    {
        var doc = new CadDocument();
        doc.Header.Version = ACadVersion.AC1032;
        Fixtures.AddLayers(doc);
        var layer = doc.Layers[Fixtures.LayerOutline];
        var dim = new Cad.DimensionLinear
        {
            FirstPoint = new Xyz(1000, 1000, 0),
            SecondPoint = new Xyz(1060, 1000, 0),
            DefinitionPoint = new Xyz(1060, 1012, 0),
            Offset = 12,
            Style = doc.DimensionStyles["Standard"],
            Layer = layer,
        };
        doc.Entities.Add(dim); // UpdateBlock 을 부르지 않아 *D 블록이 없다
        using var dir = new TempDir();
        var path = dir.File("noblock.dwg");
        Fixtures.Write(doc, path);
        var open = await TestSupport.OpenOk(Service, path);
        var h = open.Document.Model.ModelSpace.OfType<DimensionEntity>().Select(e => e.Handle).ToList();
        Assert.Single(h);
        Assert.True(open.Document.Edit.Stack.Execute(new MoveCommand(h, new Vector2(10, 5))).IsSuccess);

        await SaveOk(open.Document, path);

        var after = Fixtures.ReadBack(path);
        var moved = after.Entities.OfType<Cad.DimensionLinear>().Single();
        Assert.Equal(1010, moved.FirstPoint.X, 9);
        Assert.Equal(1005, moved.FirstPoint.Y, 9);
        Assert.Equal(1070, moved.DefinitionPoint.X, 9);
        Assert.Equal(1017, moved.DefinitionPoint.Y, 9);
        Assert.NotNull(moved.Block);
    }

    private sealed class CountingAdder : IEntityAdder
    {
        public int Calls { get; private set; }

        public void Add(CadDocument document, Cad.Entity entity)
        {
            Calls++;
            document.Entities.Add(entity);
        }
    }

    [Fact]
    [Trait("AC", "AC-130")]
    [Trait("AC", "AC-138")]
    [Trait("AC", "AC-146")]
    [Trait("AC", "AC-158")]
    [Trait("Plan", "N-D18")]
    [Trait("Category", "ReadOnly")]
    public async Task AC130_N_D18_read_only_session_rejects_new_commands_and_never_touches_the_document()
    {
        using var dir = new TempDir();
        var path = NewFixtures.CopyTo(dir, NewFixtures.Rot, "ro.dwg");
        var adder = new CountingAdder();
        var svc = new AcadDrawingFileService(new AdapterOptions
        {
            Adder = adder,
            AfterRead = d => Fixtures.SetHandleSeed(d, HandleScanner.MaxHandle(d)),
        });
        var open = await TestSupport.OpenOk(svc, path);
        Assert.True(open.Document.Edit.IsReadOnly);
        var session = Assert.IsType<AcadSession>(open.Document.FormatSession);
        var objects = session.Document.Entities.Count();
        var seed = session.Document.Header.HandleSeed;
        var handles = Handles(open.Document.Model);
        var ed = open.Document.Edit;

        Assert.Equal(ErrorCode.DocumentReadOnly, ed.Stack.Execute(new RotateCommand(handles, new Point2(0, 0), 1)).Error);
        Assert.Equal(ErrorCode.DocumentReadOnly, ed.Stack.Execute(new AddCircleCommand(ed, new Point2(0, 0), 1)).Error);
        Assert.Equal(ErrorCode.DocumentReadOnly, ed.Stack.Execute(new AddArcCommand(ed, new Point2(10, 0), new Point2(0, 10), new Point2(-10, 0))).Error);
        Assert.Equal(ErrorCode.DocumentReadOnly, ed.Stack.Execute(new ChangeColorLinetypeCommand(handles, 1, null)).Error);
        var save = await svc.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);

        Assert.Equal(ErrorCode.DocumentReadOnly, Assert.IsType<SaveResult.Failure>(save).Code);
        Assert.Equal(0, adder.Calls);
        Assert.Empty(ed.PendingSaveHandles);
        Assert.Equal(objects, session.Document.Entities.Count());
        Assert.Equal(seed, session.Document.Header.HandleSeed);
    }
}
