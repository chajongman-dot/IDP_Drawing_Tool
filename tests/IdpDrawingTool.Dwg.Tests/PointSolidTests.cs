using ACadSharp;
using ACadSharp.IO;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using Cad = ACadSharp.Entities;
using Xyz = CSMath.XYZ;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>F-46 POINT·SOLID 지원: 읽기·왕복·편집 저장·보존·헤더 점 스타일 (가상 도면만).</summary>
public class PointSolidTests
{
    private static readonly AcadDrawingFileService Service = new();

    private static CadDocument Sample(int mode = 35, double size = 4)
    {
        var doc = new CadDocument();
        doc.Header.Version = ACadVersion.AC1032;
        Fixtures.AddLayers(doc);
        doc.Header.PointDisplayMode = (short)mode;
        doc.Header.PointDisplaySize = size;
        doc.Entities.Add(new Cad.Point(new Xyz(10, 20, 0)) { Layer = doc.Layers[Fixtures.LayerOutline], Color = new Color(1), Thickness = 2.5 });
        doc.Entities.Add(new Cad.Point(new Xyz(-5.5, 7.25, 0)) { Layer = doc.Layers[Fixtures.LayerLocked] });
        doc.Entities.Add(new Cad.Solid
        {
            FirstCorner = new Xyz(0, 0, 0),
            SecondCorner = new Xyz(10, 0, 0),
            ThirdCorner = new Xyz(0, 10, 0),
            FourthCorner = new Xyz(10, 10, 0),
            Layer = doc.Layers[Fixtures.LayerCenter],
            Color = new Color(3),
            Thickness = 1.5,
        });
        doc.Entities.Add(new Cad.Solid
        {
            FirstCorner = new Xyz(30, 0, 0),
            SecondCorner = new Xyz(40, 0, 0),
            ThirdCorner = new Xyz(35, 8, 0),
            FourthCorner = new Xyz(35, 8, 0),
        });
        return doc;
    }

    private static async Task<(TempDir Dir, string Path, DrawingDocument Doc)> OpenSample(CadDocument cad)
    {
        var dir = new TempDir();
        var path = dir.File("ps.dwg");
        Fixtures.Write(cad, path);
        return (dir, path, (await TestSupport.OpenOk(Service, path)).Document);
    }

    [Fact]
    [Trait("AC", "AC-342")]
    [Trait("AC", "AC-343")]
    [Trait("AC", "AC-344")]
    [Trait("AC", "AC-354")]
    public async Task AC342_point_and_solid_are_read_as_supported_not_counted_as_skipped()
    {
        using var dir = new TempDir();
        var path = dir.File("a.dwg");
        Fixtures.Write(Sample(), path);

        var ok = await TestSupport.OpenOk(Service, path);

        var m = ok.Document.Model;
        Assert.Equal(2, m.ModelSpace.OfType<PointEntity>().Count());
        Assert.Equal(new Point2(10, 20), m.ModelSpace.OfType<PointEntity>().First().Position);
        var solids = m.ModelSpace.OfType<SolidEntity>().ToList();
        Assert.Equal(4, solids[0].Vertices.Count);
        Assert.Equal([new Point2(0, 0), new Point2(10, 0), new Point2(10, 10), new Point2(0, 10)], solids[0].Outline);
        Assert.Equal(3, solids[1].Vertices.Count);
        Assert.Empty(ok.Report.SkippedEntities);
        Assert.Equal(0, ok.Report.UnreadInfoCount);
        Assert.Equal(new PointStyle(35, 4), m.PointStyle);
    }

    [Fact]
    [Trait("AC", "AC-343")]
    [Trait("AC", "AC-360")]
    public async Task AC343_unknown_pdmode_falls_back_to_cross_marker()
    {
        var (dir, _, doc) = await OpenSample(Sample(mode: 7, size: 3));
        using (dir)
        {
            Assert.Equal(PointStyle.Fallback, doc.Model.PointStyle);
        }
    }

    [Fact]
    [Trait("AC", "AC-345")]
    public void AC345_dxf_trace_is_read_by_acadsharp_as_solid_and_supported()
    {
        // ACadSharp 3.8.67 에는 TRACE 전용 형식이 없다. DXF 의 TRACE 가 어떻게 읽히는지 확인한다.
        var dxf = string.Join('\n',
            "0", "SECTION", "2", "ENTITIES",
            "0", "TRACE", "8", "0", "10", "0", "20", "0", "30", "0", "11", "10", "21", "0", "31", "0", "12", "0", "22", "5", "32", "0", "13", "10", "23", "5", "33", "0",
            "0", "ENDSEC", "0", "EOF", string.Empty);
        using var dir = new TempDir();
        var path = dir.File("trace.dxf");
        File.WriteAllText(path, dxf);
        var cad = DxfReader.Read(path);
        var mapped = cad.Entities.Select(ModelMapperProbe.Map).ToList();
        // 결과: DXF TRACE 는 Cad.Solid 로 읽혀 SOLID 와 똑같이 지원된다(DWG TRACE 는 시험 도면을 만들 수 없어 DXF 로만 확인).
        var solid = Assert.IsType<SolidEntity>(Assert.Single(mapped));
        Assert.Equal([new Point2(0, 0), new Point2(10, 0), new Point2(0, 5), new Point2(10, 5)], solid.Vertices);
    }

    [Fact]
    [Trait("AC", "AC-353")]
    [Trait("AC", "AC-354")]
    [Trait("AC", "AC-360")]
    public async Task AC353_save_without_edit_keeps_point_solid_thickness_and_header_style()
    {
        var (dir, path, doc) = await OpenSample(Sample());
        using (dir)
        {
            doc.Edit.Stack.Execute(new ChangeColorLinetypeCommand([doc.Model.ModelSpace.OfType<PointEntity>().First().Handle], 5, null));
            var save = await Service.SaveAsync(doc, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);
            Assert.IsType<SaveResult.Success>(save);

            var back = Fixtures.ReadBack(path);
            Assert.Equal(35, back.Header.PointDisplayMode);
            Assert.Equal(4, back.Header.PointDisplaySize);
            var pts = back.Entities.OfType<Cad.Point>().ToList();
            Assert.Equal(2.5, pts[0].Thickness);
            Assert.Equal(5, pts[0].Color.Index);
            var solid = back.Entities.OfType<Cad.Solid>().First();
            Assert.Equal(1.5, solid.Thickness);
            Assert.Equal(new Xyz(10, 10, 0), solid.FourthCorner);
            var reopened = (await TestSupport.OpenOk(Service, path)).Document.Model;
            Assert.Equal(EntityDump.Of(doc.Model.ModelSpace.ToList()), EntityDump.Of(reopened.ModelSpace.ToList()));
        }
    }

    [Fact]
    [Trait("AC", "AC-350")]
    [Trait("AC", "AC-351")]
    [Trait("AC", "AC-352")]
    [Trait("AC", "AC-353")]
    public async Task AC351_move_copy_rotate_delete_are_saved_and_reopen_identically()
    {
        var (dir, path, doc) = await OpenSample(Sample());
        using (dir)
        {
            var model = doc.Model;
            var pt = model.ModelSpace.OfType<PointEntity>().First().Handle;
            var quad = model.ModelSpace.OfType<SolidEntity>().First().Handle;
            var tri = model.ModelSpace.OfType<SolidEntity>().Last().Handle;
            var locked = model.ModelSpace.OfType<PointEntity>().Last().Handle;
            Assert.True(doc.Edit.Stack.Execute(new MoveCommand([pt, quad], new Vector2(3, -4))).IsSuccess);
            Assert.True(doc.Edit.Stack.Execute(new RotateCommand([quad, tri], new Point2(0, 0), Math.PI / 2)).IsSuccess);
            var copy = new CopyCommand(doc.Edit, [pt, tri], new Vector2(100, 0));
            Assert.True(doc.Edit.Stack.Execute(copy).IsSuccess);
            Assert.False(doc.Edit.Stack.Execute(new DeleteCommand([locked])).IsSuccess); // 잠긴 레이어(AC-350)
            Assert.True(doc.Edit.Stack.Execute(new DeleteCommand([pt])).IsSuccess);

            var expected = EntityDump.Of(model.ModelSpace.ToList(), includeHandles: false);
            var save = await Service.SaveAsync(doc, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);
            Assert.IsType<SaveResult.Success>(save);

            var reopened = (await TestSupport.OpenOk(Service, path)).Document.Model;
            Assert.Equal(expected, EntityDump.Of(reopened.ModelSpace.ToList(), includeHandles: false));
            Assert.Equal(1, reopened.ModelSpace.OfType<PointEntity>().Count(p => p.Position.X > 50));
            Assert.Equal(3, reopened.ModelSpace.OfType<SolidEntity>().Count());
            var back = Fixtures.ReadBack(path);
            Assert.Equal(1.5, back.Entities.OfType<Cad.Solid>().First().Thickness); // 편집해도 모르는 속성은 그대로
        }
    }

    [Fact]
    [Trait("AC", "AC-354")]
    public async Task AC354_drawing_with_only_point_and_solid_saves_without_loss_warning_and_keeps_unknown_properties()
    {
        var (dir, path, doc) = await OpenSample(Sample());
        using (dir)
        {
            Assert.Equal(0, doc.Edit.Model.ModelSpace.Count(e => e is UnsupportedEntity));
            var save = await Service.SaveAsync(doc, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);
            Assert.IsType<SaveResult.Success>(save); // NeedsConfirmation(손실 경고)이 아니다
            var back = Fixtures.ReadBack(path);
            Assert.Equal(2.5, back.Entities.OfType<Cad.Point>().First().Thickness);
            Assert.Equal(1.5, back.Entities.OfType<Cad.Solid>().First().Thickness);
        }
    }

    [Fact]
    [Trait("AC", "AC-364")]
    public async Task AC364_layer_and_color_change_on_point_and_solid_survive_save_and_reopen()
    {
        var (dir, path, doc) = await OpenSample(Sample());
        using (dir)
        {
            var pt = doc.Model.ModelSpace.OfType<PointEntity>().First().Handle;
            var so = doc.Model.ModelSpace.OfType<SolidEntity>().First().Handle;
            Assert.True(doc.Edit.Stack.Execute(new ChangeLayerCommand([pt, so], Fixtures.LayerCenter)).IsSuccess);
            Assert.True(doc.Edit.Stack.Execute(new ChangeColorLinetypeCommand([pt, so], 5, null)).IsSuccess);
            Assert.IsType<SaveResult.Success>(await Service.SaveAsync(doc, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));

            var model = (await TestSupport.OpenOk(Service, path)).Document.Model;
            Assert.All(new[] { pt, so }, h =>
            {
                var e = model.Find(h)!;
                Assert.Equal(Fixtures.LayerCenter, e.Layer);
                Assert.Equal(CadColor.FromAci(5), e.Color);
            });
        }
    }

    [Fact]
    [Trait("AC", "AC-359")]
    public async Task AC359_non_finite_point_and_solid_are_skipped_and_counted_as_not_displayed()
    {
        var cad = Sample();
        cad.Entities.Add(new Cad.Point(new Xyz(double.NaN, 1, 0)));
        cad.Entities.Add(new Cad.Solid { FirstCorner = new Xyz(0, 0, 0), SecondCorner = new Xyz(1, 0, 0), ThirdCorner = new Xyz(0, double.PositiveInfinity, 0), FourthCorner = new Xyz(1, 1, 0) });
        cad.Entities.Add(new Cad.Point(new Xyz(1e30, 1, 0)));
        using var dir = new TempDir();
        var path = dir.File("bad.dwg");
        Fixtures.Write(cad, path);

        var ok = await TestSupport.OpenOk(Service, path);

        Assert.Equal(2, ok.Document.Model.ModelSpace.OfType<PointEntity>().Count());
        Assert.Equal(2, ok.Document.Model.ModelSpace.OfType<SolidEntity>().Count());
        Assert.Equal(2, ok.Report.SkippedEntities["POINT"]);
        Assert.Equal(1, ok.Report.SkippedEntities["SOLID"]);
    }

    [Fact]
    [Trait("AC", "AC-365")]
    public async Task AC365_drawing_without_point_or_solid_is_unchanged()
    {
        using var dir = new TempDir();
        var path = dir.File("basic.dwg");
        Fixtures.Write(Fixtures.Basic(), path);

        var ok = await TestSupport.OpenOk(Service, path);

        Assert.Equal(36, ok.Document.Model.ModelSpace.Count);
        Assert.DoesNotContain(ok.Document.Model.ModelSpace, e => e is PointEntity or SolidEntity);
    }
}

/// <summary>시험이 어댑터의 내부 변환을 직접 확인하기 위한 통로(InternalsVisibleTo).</summary>
internal static class ModelMapperProbe
{
    public static Entity? Map(Cad.Entity e) => IdpDrawingTool.Dwg.Reading.ModelMapper.MapEntity(e);
}
