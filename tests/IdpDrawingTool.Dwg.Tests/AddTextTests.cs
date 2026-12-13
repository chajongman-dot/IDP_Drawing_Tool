using ACadSharp;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using Cad = ACadSharp.Entities;
using Xyz = CSMath.XYZ;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>문자 추가(F-31) Dwg 어댑터 시험: 저장·재열기 값 일치, 현재 스타일 읽기, 스타일 없음 방어 (AC-199~AC-232, SP-13 이관). 가상 도면만 쓴다.</summary>
public class AddTextTests
{
    private static readonly AcadDrawingFileService Service = new();

    private static CadDocument Source(ACadVersion version, string? current = "ST_SHX1")
    {
        var doc = Fixtures.Korean(version);
        doc.TextStyles.Add(new ACadSharp.Tables.TextStyle("ST_KR") { Filename = "malgun.ttf" });
        if (current is not null)
        {
            doc.Header.CurrentTextStyleName = current;
        }

        return doc;
    }

    private static async Task<(OpenResult.Success Open, string Path)> OpenFresh(TempDir dir, ACadVersion version = ACadVersion.AC1032, string? current = "ST_SHX1")
    {
        var path = dir.File("text.dwg");
        Fixtures.Write(Source(version, current), path, version);
        return (await TestSupport.OpenOk(Service, path), path);
    }

    private static async Task<SaveResult.Success> Save(DrawingDocument doc, string path, DwgVersion v)
    {
        var r = await Service.SaveAsync(doc, TestSupport.Overwrite(path, v), CancellationToken.None);
        return Assert.IsType<SaveResult.Success>(r);
    }

    private static double Rad(double deg) => TextInputRules.NormalizeAngleRad(deg);

    [Fact]
    [Trait("AC", "AC-210")]
    public async Task AC210_Open_ReadsCurrentTextStyleName_AndChoicesListStylesWithFonts()
    {
        using var dir = new TempDir();
        var (open, _) = await OpenFresh(dir);
        var model = open.Document.Model;
        Assert.Equal("ST_SHX1", model.CurrentTextStyleName);
        Assert.Equal("ST_SHX1", TextStyleDefaults.Pick(model));
        var by = model.TextStyleChoices().ToDictionary(c => c.Style.Name, c => c.Font);
        Assert.Contains("Standard", by.Keys);
        Assert.Equal(StyleFontKind.Shx, by["ST_SHX1"].Kind);
        Assert.Equal("sample_kr.shx", by["ST_SHX1"].BigFontName);
        Assert.Equal(StyleFontKind.TrueType, by["ST_KR"].Kind);
    }

    [Fact]
    [Trait("AC", "AC-210")]
    public async Task AC210_CurrentStyleNotWrittenBack_OriginalHeaderValueSurvivesSave()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir);
        Assert.True(open.Document.Edit.Stack.Execute(new AddTextCommand(open.Document.Edit, new Point2(1, 2), "문자", 2.5, 0, "ST_KR", 256)).IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        Assert.Equal("ST_SHX1", Fixtures.ReadBack(path).Header.CurrentTextStyleName);
    }

    [Theory]
    [InlineData(ACadVersion.AC1021, DwgVersion.AC1021)]
    [InlineData(ACadVersion.AC1032, DwgVersion.AC1032)]
    [Trait("AC", "AC-221")]
    [Trait("AC", "AC-203")]
    [Trait("AC", "AC-215")]
    [Trait("Plan", "F31-D01")]
    [Trait("Category", "RoundTrip")]
    public async Task AC221_AddedTexts_RoundTrip_ValuesEqual_RealHandles_NoNewStyle(ACadVersion cad, DwgVersion v)
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir, cad);
        var before = Fixtures.ReadBack(path);
        var styleCountBefore = before.TextStyles.Count();
        var ed = open.Document.Edit;
        var cases = new (string Text, double H, double Deg, string Style, int Color, Point2 At)[]
        {
            ("수평 가나다 ABC 123", 2.5, 0, "ST_KR", 256, new Point2(10, 10)),
            ("수직 90", 3, 90, "Standard", 1, new Point2(20, 10)),
            ("임의 45.5°", 4, 45.5, "ST_KR", 0, new Point2(30, 10)),
            ("-90 → 270", 1, -90, "ST_SHX1", 255, new Point2(40, 10)),
            ("  앞뒤 공백  ", 2, 0, "ST_TTF", 7, new Point2(50, 10)),
            ("°±Ø %%d \\fArial;\\Pxx", 2, 315, "ST_KR", 5, new Point2(60, -10)),
            (new string('가', 256), 0.0001, 0, "ST_KR", 256, new Point2(70, 10)),
        };
        foreach (var c in cases)
        {
            Assert.True(ed.Stack.Execute(new AddTextCommand(ed, c.At, c.Text, c.H, Rad(c.Deg), c.Style, c.Color)).IsSuccess, c.Text);
        }

        var save = await Save(open.Document, path, v);
        Assert.Equal(cases.Length, save.RemappedHandleCount);
        Assert.DoesNotContain(open.Document.Model.ModelSpace, e => e.Handle.IsTemporary);

        var after = Fixtures.ReadBack(path);
        Assert.Equal(before.Entities.Count() + cases.Length, after.Entities.Count());
        Assert.Equal(styleCountBefore, after.TextStyles.Count());
        var known = before.Entities.Select(e => e.Handle).ToHashSet();
        var added = after.Entities.OfType<Cad.TextEntity>().Where(e => !known.Contains(e.Handle)).ToList();
        Assert.Equal(cases.Length, added.Count);
        foreach (var c in cases)
        {
            var t = Assert.Single(added, x => x.Value == c.Text);
            Assert.Equal(c.At.X, t.InsertPoint.X, 9);
            Assert.Equal(c.At.Y, t.InsertPoint.Y, 9);
            Assert.Equal(c.H, t.Height, 9);
            Assert.True(Math.Abs(Math.IEEERemainder(t.Rotation - Rad(c.Deg), 2 * Math.PI)) < 1e-9, c.Text);
            Assert.Equal(c.Style, t.Style.Name);
            Assert.Equal(Cad.TextHorizontalAlignment.Left, t.HorizontalAlignment);
            Assert.Equal(Cad.TextVerticalAlignmentType.Baseline, t.VerticalAlignment);
            Assert.Equal(1.0, t.WidthFactor, 9);
            Assert.Equal(0.0, t.ObliqueAngle, 9);
            Assert.Equal(c.Color == 256, t.Color.IsByLayer);
            Assert.Equal(c.Color == 0, t.Color.IsByBlock);
            if (c.Color is > 0 and < 256)
            {
                Assert.Equal((short)c.Color, t.Color.Index);
            }

            Assert.Equal("ByLayer", t.LineType.Name, ignoreCase: true);
        }

        // 다시 열면 Core 모델도 같다(내용·스타일), 핸들은 실제 핸들
        var reopened = await TestSupport.OpenOk(Service, path);
        var texts = reopened.Document.Model.ModelSpace.OfType<TextEntity>().Where(t => cases.Any(c => c.Text == t.Text)).ToList();
        Assert.Equal(cases.Length, texts.Count);
        Assert.All(texts, t => Assert.False(t.Handle.IsTemporary));
    }

    [Fact]
    [Trait("AC", "AC-221")]
    [Trait("Plan", "F31-D02")]
    public async Task AC221_SaveTwice_WithUndoRedoBetween_KeepsOneTextPerAdd()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir);
        var ed = open.Document.Edit;
        var baseCount = Fixtures.ReadBack(path).Entities.Count();
        Assert.True(ed.Stack.Execute(new AddTextCommand(ed, new Point2(1, 1), "첫째", 2.5, 0, "Standard", 256)).IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        Assert.True(ed.Stack.Execute(new AddTextCommand(ed, new Point2(2, 2), "둘째", 2.5, 0, "Standard", 256)).IsSuccess);
        Assert.True(ed.Stack.Undo().IsSuccess);
        Assert.True(ed.Stack.Redo().IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        Assert.Equal(baseCount + 2, Fixtures.ReadBack(path).Entities.Count());
    }

    [Fact]
    [Trait("AC", "AC-226")]
    [Trait("Plan", "F31-D03")]
    public async Task AC226_SavedTextIsAddedWhenComparedWithTheOriginal_AndStableOnRecompare()
    {
        using var dir = new TempDir();
        var original = dir.File("orig.dwg");
        Fixtures.Write(Source(ACadVersion.AC1032), original);
        var a = await TestSupport.OpenOk(Service, original);
        var (open, path) = await OpenFresh(dir);
        var ed = open.Document.Edit;
        Assert.True(ed.Stack.Execute(new AddTextCommand(ed, new Point2(5, 5), "추가 문자", 3, Rad(30), "ST_KR", 1)).IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);

        var b = await TestSupport.OpenOk(Service, path);
        var first = new CompareEngine().Compare(a.Document.Model, b.Document.Model, new CompareOptions(), null, CancellationToken.None);
        var diff = Assert.Single(first.Diffs, d => d.Kind == DiffKind.Added);
        Assert.Equal(EntityKind.Text, diff.Type);
        Assert.Equal((1, 0, 0), (first.Counts.Added, first.Counts.Deleted, first.Counts.Changed));
        var b2 = await TestSupport.OpenOk(Service, path);
        var second = new CompareEngine().Compare(a.Document.Model, b2.Document.Model, new CompareOptions(), null, CancellationToken.None);
        Assert.Equal(first.Counts, second.Counts);
    }

    [Fact]
    [Trait("AC", "AC-211")]
    [Trait("Plan", "F31-D04")]
    public async Task AC211_NewTextWithUnknownStyle_IsRefusedAtSave_NotSilentlyStandard()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir);
        var ed = open.Document.Edit;
        Assert.True(ed.Stack.Execute(new AddTextCommand(ed, new Point2(1, 1), "x", 2, 0, "ST_KR", 256)).IsSuccess);
        // Core 모델에는 스타일이 있으나 파일 문서에서는 사라진 상황을 만든다(방어선 시험).
        var session = Assert.IsType<AcadSession>(open.Document.FormatSession);
        session.Document.TextStyles.Remove("ST_KR");
        var count = Fixtures.ReadBack(path).Entities.Count();
        var r = await Service.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);
        var failure = Assert.IsType<SaveResult.Failure>(r);
        Assert.Equal(ErrorCode.InvalidTarget, failure.Code);
        Assert.Equal(count, Fixtures.ReadBack(path).Entities.Count());
    }

    [Fact]
    [Trait("AC", "AC-231")]
    [Trait("Plan", "F31-D05")]
    public async Task AC231_CopiedTextWithMissingStyle_StillFallsBackToStandard_ExistingBehaviorUnchanged()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir);
        var ed = open.Document.Edit;
        var src = open.Document.Model.ModelSpace.OfType<TextEntity>().First();
        Assert.True(ed.Stack.Execute(new CopyCommand(ed, [src.Handle], new Vector2(5, 5))).IsSuccess);
        var session = Assert.IsType<AcadSession>(open.Document.FormatSession);
        session.Document.TextStyles.Remove(src.Style);
        await Save(open.Document, path, DwgVersion.AC1032);
        var texts = Fixtures.ReadBack(path).Entities.OfType<Cad.TextEntity>().ToList();
        Assert.Equal(open.Document.Model.ModelSpace.OfType<TextEntity>().Count(), texts.Count);
        Assert.Contains(texts, t => t.Style.Name == "Standard");
    }

    [Fact]
    [Trait("AC", "AC-231")]
    [Trait("Plan", "F31-D06")]
    public async Task AC231_CopyOfNewText_WithMissingStyle_FallsBackToStandard()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir);
        var ed = open.Document.Edit;
        Assert.True(ed.Stack.Execute(new AddTextCommand(ed, new Point2(1, 1), "x", 2, 0, "ST_KR", 256)).IsSuccess);
        var added = open.Document.Model.ModelSpace.OfType<TextEntity>().Single(t => t.Handle.IsTemporary);
        Assert.True(ed.Stack.Execute(new CopyCommand(ed, [added.Handle], new Vector2(5, 5))).IsSuccess);
        // 원본(새 문자)은 저장에서 빼고 복사본만 남긴 상태로 시험하기 위해 새 문자를 지운다.
        Assert.True(ed.Stack.Execute(new DeleteCommand([added.Handle])).IsSuccess);
        var session = Assert.IsType<AcadSession>(open.Document.FormatSession);
        session.Document.TextStyles.Remove("ST_KR");
        var r = await Service.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);
        Assert.IsNotType<SaveResult.Failure>(r);
        Assert.Contains(Fixtures.ReadBack(path).Entities.OfType<Cad.TextEntity>(), t => t.Value == "x" && t.Style.Name == "Standard");
    }
}
