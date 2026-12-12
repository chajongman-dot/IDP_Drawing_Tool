using ACadSharp;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Dwg.Tests;

public class RoundTripTests
{
    private static readonly AcadDrawingFileService Service = new();

    private static List<string> Dumps(DrawingModel m, bool handles = true) => [.. m.ModelSpace.Select(e => EntityDump.Of(e, handles))];

    private static void AssertSameDrawing(DrawingModel before, DrawingModel after)
    {
        Assert.Equal(before.ModelSpace.Count, after.ModelSpace.Count);
        Assert.Equal(before.ModelSpace.Select(e => e.Kind), after.ModelSpace.Select(e => e.Kind));
        Assert.Equal(Dumps(before), Dumps(after));
        Assert.Equal(
            before.Layers.Values.OrderBy(l => l.Name, StringComparer.Ordinal).Select(l => EntityDump.Of(l)),
            after.Layers.Values.OrderBy(l => l.Name, StringComparer.Ordinal).Select(l => EntityDump.Of(l)));
        Assert.Equal(
            before.TextStyles.Values.OrderBy(s => s.Name, StringComparer.Ordinal).Select(s => EntityDump.Of(s)),
            after.TextStyles.Values.OrderBy(s => s.Name, StringComparer.Ordinal).Select(s => EntityDump.Of(s)));
        Assert.Equal(
            before.Blocks.Values.OrderBy(b => b.Name, StringComparer.Ordinal).Select(b => EntityDump.Of(b)),
            after.Blocks.Values.OrderBy(b => b.Name, StringComparer.Ordinal).Select(b => EntityDump.Of(b)));
    }

    [Theory]
    [Trait("AC", "AC-83")]
    [InlineData(ACadVersion.AC1021, DwgVersion.AC1021)]
    [InlineData(ACadVersion.AC1024, DwgVersion.AC1024)]
    [InlineData(ACadVersion.AC1027, DwgVersion.AC1027)]
    [InlineData(ACadVersion.AC1032, DwgVersion.AC1032)]
    public async Task AC83_open_save_open_keeps_count_kind_coordinates_layers_text_and_handles(ACadVersion written, DwgVersion version)
    {
        using var dir = new TempDir();
        var source = dir.File("src.dwg");
        Fixtures.Write(Fixtures.Basic(written), source);
        var first = await TestSupport.OpenOk(Service, source);
        var target = dir.File("copy.dwg");

        var save = await Service.SaveAsync(first.Document, TestSupport.SaveAs(target, version), CancellationToken.None);

        var ok = Assert.IsType<SaveResult.Success>(save);
        Assert.Equal(version, ok.SavedVersion);
        Assert.Equal(0, ok.RemappedHandleCount);
        var second = await TestSupport.OpenOk(Service, target);
        Assert.Equal(version, second.Report.Version);
        AssertSameDrawing(first.Document.Model, second.Document.Model);
    }

    [Theory]
    [Trait("AC", "AC-83")]
    [InlineData(DwgVersion.AC1021)]
    [InlineData(DwgVersion.AC1024)]
    [InlineData(DwgVersion.AC1027)]
    [InlineData(DwgVersion.AC1032)]
    public async Task AC83_saving_in_every_writable_version_writes_that_version_and_reopens_equal(DwgVersion target)
    {
        using var dir = new TempDir();
        var source = dir.File("src.dwg");
        Fixtures.Write(Fixtures.Basic(ACadVersion.AC1032), source);
        var first = await TestSupport.OpenOk(Service, source);
        var path = dir.File("out.dwg");

        var save = await Service.SaveAsync(first.Document, TestSupport.SaveAs(path, target), CancellationToken.None);

        Assert.IsType<SaveResult.Success>(save);
        Assert.Equal(target.Code(), System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(path)[..6]));
        var second = await TestSupport.OpenOk(Service, path);
        Assert.Equal(first.Document.Model.ModelSpace.Count, second.Document.Model.ModelSpace.Count);
        Assert.Equal(Dumps(first.Document.Model, false), Dumps(second.Document.Model, false));
    }

    [Fact]
    [Trait("AC", "AC-83")]
    public async Task AC83_blocks_with_attributes_survive_the_round_trip()
    {
        using var dir = new TempDir();
        var source = dir.File("att.dwg");
        Fixtures.Write(Fixtures.WithAttributes(), source);
        var first = await TestSupport.OpenOk(Service, source);
        var target = dir.File("att2.dwg");

        await Service.SaveAsync(first.Document, TestSupport.SaveAs(target, DwgVersion.AC1032), CancellationToken.None);

        var second = await TestSupport.OpenOk(Service, target);
        AssertSameDrawing(first.Document.Model, second.Document.Model);
        var insert = Assert.IsType<InsertEntity>(second.Document.Model.ModelSpace[0]);
        Assert.Equal("AttrValue-0", Assert.Single(insert.Attributes).Value);
    }

    [Theory]
    [Trait("AC", "AC-12")]
    [InlineData(ACadVersion.AC1021)]
    [InlineData(ACadVersion.AC1024)]
    [InlineData(ACadVersion.AC1027)]
    [InlineData(ACadVersion.AC1032)]
    public async Task AC12_korean_text_is_preserved_through_open_and_save_for_AC1021_and_later(ACadVersion version)
    {
        using var dir = new TempDir();
        var source = dir.File("kr.dwg");
        Fixtures.Write(Fixtures.Korean(version), source);
        var first = await TestSupport.OpenOk(Service, source);
        Assert.Contains(first.Document.Model.ModelSpace.OfType<TextEntity>(), t => t.Text == "한글 문자 0 가나다라 ABC 123");
        Assert.Contains(first.Document.Model.ModelSpace.OfType<MTextEntity>(), t => t.RawText.Contains("한글과 English", StringComparison.Ordinal));
        var target = dir.File("kr2.dwg");

        var save = await Service.SaveAsync(first.Document, TestSupport.SaveAs(target, Enum.Parse<DwgVersion>(version.ToString())), CancellationToken.None);

        Assert.IsType<SaveResult.Success>(save);
        var second = await TestSupport.OpenOk(Service, target);
        Assert.Equal(Dumps(first.Document.Model, false), Dumps(second.Document.Model, false));
        Assert.DoesNotContain(second.Document.Model.ModelSpace.OfType<TextEntity>(), t => t.Text.Contains('?', StringComparison.Ordinal));
        Assert.Equal(["malgun.ttf", "sample_kr.shx", "txt.shx"], second.Report.FontsUsed.Order(StringComparer.Ordinal));
    }

    [Fact]
    [Trait("AC", "AC-109")]
    public async Task AC109_an_AC1015_source_is_saved_as_AC1032_and_the_document_version_follows()
    {
        using var dir = new TempDir();
        var source = dir.File("old.dwg");
        Fixtures.Write(Fixtures.Basic(ACadVersion.AC1015), source);
        var first = await TestSupport.OpenOk(Service, source);
        Assert.Equal(DwgVersion.AC1015, first.Document.Source.Version);

        var save = await Service.SaveAsync(first.Document, TestSupport.Overwrite(source, DwgVersion.AC1032), CancellationToken.None);

        var ok = Assert.IsType<SaveResult.Success>(save);
        Assert.True(ok.BackupCreated);
        Assert.Equal(DwgVersion.AC1032, first.Document.Source.Version);
        Assert.Equal(DwgVersion.AC1032, first.Document.Model.Header.SourceVersion);
        var second = await TestSupport.OpenOk(Service, source);
        Assert.Equal(DwgVersion.AC1032, second.Report.Version);
        Assert.Equal(Dumps(first.Document.Model, false), Dumps(second.Document.Model, false));
        // .bak 은 원래 AC1015 파일이다
        Assert.Equal("AC1015", System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(source + ".bak")[..6]));
    }

    [Fact]
    [Trait("AC", "AC-78")]
    public async Task AC78_saving_in_AC1015_or_AC1018_is_refused_before_touching_any_file()
    {
        using var dir = new TempDir();
        var source = dir.File("src.dwg");
        Fixtures.Write(Fixtures.Basic(), source);
        var hash = Fixtures.Sha256(source);
        var first = await TestSupport.OpenOk(Service, source);

        foreach (var v in new[] { DwgVersion.AC1015, DwgVersion.AC1018 })
        {
            var r = await Service.SaveAsync(first.Document, TestSupport.Overwrite(source, v), CancellationToken.None);
            Assert.Equal(ErrorCode.UnsupportedSaveVersion, Assert.IsType<SaveResult.Failure>(r).Code);
        }

        Assert.Equal(hash, Fixtures.Sha256(source));
        Assert.Equal([DwgVersion.AC1021, DwgVersion.AC1024, DwgVersion.AC1027, DwgVersion.AC1032], Service.WritableVersions);
        Assert.Equal(DwgVersion.AC1032, Service.DefaultSaveVersion);
        Assert.Single(Directory.GetFiles(dir.Path));
    }

    [Fact]
    [Trait("AC", "AC-8")]
    public async Task AC8_fixture_sample_dxf_converted_to_dwg_opens_with_its_seven_objects()
    {
        var dxf = Path.Combine(TestSupport.RepoRoot(), "tests", "fixtures", "sample", "sample.dxf");
        var hashBefore = Fixtures.Sha256(dxf);
        using var dir = new TempDir();
        var path = dir.File("sample.dwg");
        using (var reader = new ACadSharp.IO.DxfReader(dxf))
        {
            var doc = reader.Read();
            Fixtures.Write(doc, path, ACadVersion.AC1032);
        }

        var ok = await TestSupport.OpenOk(Service, path);

        var counts = TestSupport.KindCounts(ok.Document.Model);
        Assert.Equal(7, ok.Document.Model.ModelSpace.Count);
        Assert.Equal(2, counts[EntityKind.Line]);
        Assert.Equal(1, counts[EntityKind.Polyline]);
        Assert.Equal(1, counts[EntityKind.Circle]);
        Assert.Equal(1, counts[EntityKind.Arc]);
        Assert.Equal(1, counts[EntityKind.Ellipse]);
        Assert.Equal(1, counts[EntityKind.Text]);
        Assert.Contains(ok.Document.Model.ModelSpace.OfType<TextEntity>(), t => t.Text.Contains("샘플 도면", StringComparison.Ordinal));
        Assert.Equal(hashBefore, Fixtures.Sha256(dxf));
    }
}
