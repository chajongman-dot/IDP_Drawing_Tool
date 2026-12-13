using ACadSharp;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Symbols;
using Cad = ACadSharp.Entities;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>심볼(F-43) Dwg 어댑터 시험: 블록 정의 생성·INSERT 저장→재열기 동일, 재사용, 이름 충돌, 수정, 안 쓴 도면 비회귀(AC-295~AC-298·AC-301·AC-308, SP-14 이관). 가상 도면만 쓴다.</summary>
public class SymbolTests
{
    private static readonly AcadDrawingFileService Service = new();

    private static async Task<(OpenResult.Success Open, string Path)> OpenFresh(TempDir dir, ACadVersion version = ACadVersion.AC1032, Action<CadDocument>? tweak = null)
    {
        var path = dir.File("sym.dwg");
        var doc = Fixtures.Basic(version);
        tweak?.Invoke(doc);
        Fixtures.Write(doc, path, version);
        return (await TestSupport.OpenOk(Service, path), path);
    }

    private static async Task<SaveResult.Success> Save(DrawingDocument doc, string path, DwgVersion v) =>
        Assert.IsType<SaveResult.Success>(await Service.SaveAsync(doc, TestSupport.Overwrite(path, v), CancellationToken.None));

    private static List<Cad.Insert> Syms(CadDocument d) =>
        [.. d.Entities.OfType<Cad.Insert>().Where(i => i.Block.Name.StartsWith("IDP_SYM_", StringComparison.Ordinal))];

    private static SymbolDefinition Def(string code) => BuiltinSymbols.FindByCode(code)!;

    private static AddSymbolCommand Add(EditSession s, string code, double x, double y, double scale = 1, double rad = 0, string layer = "0") =>
        new(s, Def(code), new Point2(x, y), scale, rad, layer);

    [Theory]
    [InlineData(ACadVersion.AC1021, DwgVersion.AC1021)]
    [InlineData(ACadVersion.AC1032, DwgVersion.AC1032)]
    [Trait("AC", "AC-295")]
    [Trait("AC", "AC-297")]
    [Trait("Plan", "F43-D01")]
    [Trait("Category", "RoundTrip")]
    public async Task AC297_AddedSymbols_RoundTrip_OneDefinitionPerSymbol_InsertValuesEqual(ACadVersion cad, DwgVersion v)
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir, cad);
        var ed = open.Document.Edit;
        var blocksBefore = Fixtures.ReadBack(path).BlockRecords.Count;
        Assert.True(ed.Stack.Execute(Add(ed, "ARROW", 10, 20.5, 2, 30 * Math.PI / 180)).IsSuccess);
        Assert.True(ed.Stack.Execute(Add(ed, "ARROW", 30, 20.5, 0.001)).IsSuccess);
        Assert.True(ed.Stack.Execute(Add(ed, "ARROW", 40, 20.5, 1000, 3.0)).IsSuccess);
        Assert.True(ed.Stack.Execute(Add(ed, "NORTH", 50, 60, 1.5)).IsSuccess);
        Assert.Contains("IDP_SYM_ARROW", ed.PendingBlocks);

        var save = await Save(open.Document, path, v);
        Assert.Equal(4, save.RemappedHandleCount);
        Assert.Empty(ed.PendingBlocks);
        Assert.DoesNotContain(open.Document.Model.ModelSpace, e => e.Handle.IsTemporary);
        Assert.False(open.Document.Model.Blocks["IDP_SYM_ARROW"].Handle.IsTemporary);

        var after = Fixtures.ReadBack(path);
        Assert.Equal(blocksBefore + 2, after.BlockRecords.Count);
        Assert.Single(after.BlockRecords, b => b.Name == "IDP_SYM_ARROW");
        Assert.Single(after.BlockRecords, b => b.Name == "IDP_SYM_NORTH");
        var arrow = after.BlockRecords["IDP_SYM_ARROW"];
        Assert.Equal(3, arrow.Entities.Count());
        Assert.All(arrow.Entities, e => Assert.True(e.Color.IsByBlock));
        Assert.All(arrow.Entities, e => Assert.Equal("0", e.Layer.Name));
        Assert.Equal(4, after.BlockRecords["IDP_SYM_NORTH"].Entities.Count());

        var inserts = Syms(after);
        Assert.Equal(4, inserts.Count);
        Assert.Single(inserts.Select(i => i.Block).Where(b => b.Name == "IDP_SYM_ARROW").Distinct());
        var first = inserts.Single(i => i.XScale == 2);
        Assert.Equal(10, first.InsertPoint.X, 9);
        Assert.Equal(20.5, first.InsertPoint.Y, 9);
        Assert.Equal(30 * Math.PI / 180, first.Rotation, 9);
        Assert.Contains(inserts, i => i.XScale == 0.001);
        Assert.Contains(inserts, i => i.XScale == 1000 && Math.Abs(i.Rotation - 3.0) < 1e-9);

        // 앱으로 다시 열면 같은 정의·INSERT
        var reopened = await TestSupport.OpenOk(Service, path);
        var model = reopened.Document.Model;
        Assert.True(model.Blocks.ContainsKey("IDP_SYM_ARROW"));
        Assert.True(SymbolBlockResolver.SameContent(model.Blocks["IDP_SYM_ARROW"].Entities, Def("ARROW").Shapes));
        Assert.Equal(4, model.ModelSpace.OfType<InsertEntity>().Count(i => i.BlockName.StartsWith("IDP_SYM_", StringComparison.Ordinal)));
    }

    [Fact]
    [Trait("AC", "AC-296")]
    [Trait("AC", "AC-295")]
    public async Task AC296_SaveTwice_WithUndoRedo_NoDuplicateDefinition_OrphanDefinitionKept()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir);
        var ed = open.Document.Edit;
        Assert.True(ed.Stack.Execute(Add(ed, "CROSS", 1, 1)).IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        Assert.True(ed.Stack.Execute(Add(ed, "CROSS", 5, 5)).IsSuccess);
        Assert.False(ed.PendingBlocks.Contains("IDP_SYM_CROSS")); // 재사용: 정의를 다시 만들지 않는다
        await Save(open.Document, path, DwgVersion.AC1032);
        Assert.Single(Fixtures.ReadBack(path).BlockRecords, b => b.Name == "IDP_SYM_CROSS");

        // 정의를 만든 단계를 실행 취소 → 저장해도 정의는 파일에 남고(고아 허용) INSERT는 사라진다. 다시 실행해도 정의는 하나.
        Assert.True(ed.Stack.Undo().IsSuccess);
        Assert.True(ed.Stack.Undo().IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        var afterUndo = Fixtures.ReadBack(path);
        Assert.Empty(Syms(afterUndo));
        Assert.Single(afterUndo.BlockRecords, b => b.Name == "IDP_SYM_CROSS");
        Assert.True(ed.Stack.Redo().IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        var afterRedo = Fixtures.ReadBack(path);
        Assert.Single(Syms(afterRedo));
        Assert.Single(afterRedo.BlockRecords, b => b.Name == "IDP_SYM_CROSS");
    }

    [Fact]
    [Trait("AC", "AC-295")]
    public async Task AC295_SameNameUserBlock_IsKept_SymbolUsesSuffix2_RoundTrip()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir, tweak: doc =>
        {
            var user = new ACadSharp.Tables.BlockRecord("IDP_SYM_ARROW");
            doc.BlockRecords.Add(user);
            user.Entities.Add(new Cad.Line { StartPoint = new CSMath.XYZ(0, 0, 0), EndPoint = new CSMath.XYZ(9, 9, 0) });
        });
        var ed = open.Document.Edit;
        var cmd = Add(ed, "ARROW", 3, 3);
        Assert.True(ed.Stack.Execute(cmd).IsSuccess);
        Assert.Equal("IDP_SYM_ARROW_2", cmd.BlockName);
        await Save(open.Document, path, DwgVersion.AC1032);
        var after = Fixtures.ReadBack(path);
        Assert.Single(after.BlockRecords, b => b.Name == "IDP_SYM_ARROW");
        Assert.Single(after.BlockRecords["IDP_SYM_ARROW"].Entities);
        Assert.Equal(3, after.BlockRecords["IDP_SYM_ARROW_2"].Entities.Count());
        Assert.Equal("IDP_SYM_ARROW_2", Syms(after).Single().Block.Name);

        // 다시 열고 같은 심볼을 또 넣으면 _2를 재사용한다(내용이 같음)
        var reopened = await TestSupport.OpenOk(Service, path);
        var ed2 = reopened.Document.Edit;
        var again = Add(ed2, "ARROW", 8, 8);
        Assert.True(ed2.Stack.Execute(again).IsSuccess);
        Assert.Equal("IDP_SYM_ARROW_2", again.BlockName);
        Assert.False(again.CreatedDefinition);
    }

    [Fact]
    [Trait("AC", "AC-298")]
    [Trait("AC", "AC-301")]
    public async Task AC298_AC301_MoveCopyRotateDeleteAndEditInsert_Persist()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir);
        var ed = open.Document.Edit;
        var add = Add(ed, "TARGET", 10, 10, 2);
        Assert.True(ed.Stack.Execute(add).IsSuccess);
        var h = add.TouchedHandles.Single();
        await Save(open.Document, path, DwgVersion.AC1032);
        var real = ed.Model.ModelSpace.OfType<InsertEntity>().Single(i => i.BlockName == "IDP_SYM_TARGET").Handle;

        Assert.True(ed.Stack.Execute(new EditInsertCommand(real, 4, 45 * Math.PI / 180, "0")).IsSuccess);
        var copy = new CopyCommand(ed, [real], new Vector2(20, 0));
        Assert.True(ed.Stack.Execute(copy).IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);

        var after = Fixtures.ReadBack(path);
        var inserts = Syms(after).OrderBy(i => i.InsertPoint.X).ToList();
        Assert.Equal(2, inserts.Count);
        Assert.Equal(4, inserts[0].XScale, 9);
        Assert.Equal(4, inserts[0].YScale, 9);
        Assert.Equal(45 * Math.PI / 180, inserts[0].Rotation, 9);
        Assert.Equal(30, inserts[1].InsertPoint.X, 9);
        Assert.Same(inserts[0].Block, inserts[1].Block);
        Assert.Single(after.BlockRecords, b => b.Name == "IDP_SYM_TARGET");
        Assert.NotEqual(Handle.None, h);

        Assert.True(ed.Stack.Execute(new DeleteCommand([real])).IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        Assert.Single(Syms(Fixtures.ReadBack(path)));
    }

    [Fact]
    [Trait("AC", "AC-300")]
    public async Task AC300_Compare_InsertAdded_ButDefinitionAloneIsNoDifference()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir);
        var ed = open.Document.Edit;
        var original = dir.File("orig.dwg");
        File.Copy(path, original);
        Assert.True(ed.Stack.Execute(Add(ed, "WARN", 3, 4)).IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        var a = (await TestSupport.OpenOk(Service, original)).Document.Model;
        var b = (await TestSupport.OpenOk(Service, path)).Document.Model;
        var diff = new CompareEngine().Compare(a, b, new CompareOptions(), null, CancellationToken.None);
        var added = Assert.Single(diff.Diffs, d => d.Kind == DiffKind.Added);
        Assert.Equal(EntityKind.Insert, added.Type);
        Assert.Equal((1, 0, 0), (diff.Counts.Added, diff.Counts.Deleted, diff.Counts.Changed));
    }

    [Fact]
    [Trait("AC", "AC-308")]
    public async Task AC308_NoSymbolUsed_SaveDoesNotCreateBlockDefinitions()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir);
        var before = Fixtures.ReadBack(path).BlockRecords.Select(b => b.Name).OrderBy(x => x).ToList();
        var ed = open.Document.Edit;
        Assert.True(ed.Stack.Execute(new AddLineCommand(ed, new Point2(0, 0), new Point2(5, 5))).IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        Assert.Equal(before, Fixtures.ReadBack(path).BlockRecords.Select(b => b.Name).OrderBy(x => x).ToList());
    }

    [Fact]
    [Trait("AC", "AC-308")]
    public async Task AC308_ApplyBlockDefinitions_IsIdempotent_AndSkipsDefinitionsAlreadyInFile()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir);
        var ed = open.Document.Edit;
        Assert.True(ed.Stack.Execute(Add(ed, "LEVEL", 1, 2)).IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        // 두 번째 반영(변경 없음)도 정의를 늘리지 않는다
        Assert.True(ed.Stack.Execute(Add(ed, "LEVEL", 3, 4)).IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        Assert.Single(Fixtures.ReadBack(path).BlockRecords, b => b.Name == "IDP_SYM_LEVEL");
    }

    private static SymbolDefinition CustomDef(string baseName, double x2)
    {
        var line = new LineEntity(Handle.Temporary((1UL << 40) + 1), "0", CadColor.ByBlock, "ByBlock", new Point2(0, 0), new Point2(x2, 0));
        return new SymbolDefinition("custom-" + x2, SymbolSource.User, baseName, null, baseName, [line], SymbolBounds.Of([line]));
    }

    private static AddSymbolCommand AddCustom(EditSession s, SymbolDefinition def, double x, double y) =>
        new(s, def, new Point2(x, y), 1, 0, "0");

    [Fact]
    [Trait("AC", "AC-296")]
    [Trait("S", "S-14")]
    public async Task AC296_SaveUndoInsertDifferentContentSameName_ReopenShowsNewContent_NoTempHandleLeft()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir);
        var ed = open.Document.Edit;
        Assert.True(ed.Stack.Execute(AddCustom(ed, CustomDef("IDP_SYM_X", 5), 1, 1)).IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        Assert.False(open.Document.Model.Blocks["IDP_SYM_X"].Handle.IsTemporary);

        Assert.True(ed.Stack.Undo().IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032); // INSERT 삭제, 고아 정의 유지
        var second = AddCustom(ed, CustomDef("IDP_SYM_X", 9), 2, 2);
        Assert.True(ed.Stack.Execute(second).IsSuccess);
        Assert.Equal("IDP_SYM_X", second.BlockName); // 모델에는 없는 이름이라 새 정의
        await Save(open.Document, path, DwgVersion.AC1032);

        var model = open.Document.Model;
        Assert.False(model.Blocks["IDP_SYM_X"].Handle.IsTemporary);
        Assert.All(model.Blocks["IDP_SYM_X"].Entities, e => Assert.False(e.Handle.IsTemporary));
        var after = Fixtures.ReadBack(path);
        var block = Assert.Single(after.BlockRecords, b => b.Name == "IDP_SYM_X");
        var line = Assert.IsType<Cad.Line>(Assert.Single(block.Entities));
        Assert.Equal(9, line.EndPoint.X, 6);
        Assert.Equal("IDP_SYM_X", Assert.Single(after.Entities.OfType<Cad.Insert>(), i => i.Block.Name == "IDP_SYM_X").Block.Name);
    }

    [Fact]
    [Trait("AC", "AC-296")]
    [Trait("S", "S-14")]
    public async Task AC296_SaveUndoInsertSameContent_Reuses_AndMapsRealHandlesToModel()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir);
        var ed = open.Document.Edit;
        Assert.True(ed.Stack.Execute(Add(ed, "CROSS", 1, 1)).IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        Assert.True(ed.Stack.Undo().IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        Assert.True(ed.Stack.Execute(Add(ed, "CROSS", 4, 4)).IsSuccess);
        Assert.Contains("IDP_SYM_CROSS", ed.PendingBlocks);
        await Save(open.Document, path, DwgVersion.AC1032);

        var block = open.Document.Model.Blocks["IDP_SYM_CROSS"];
        Assert.False(block.Handle.IsTemporary);
        Assert.All(block.Entities, e => Assert.False(e.Handle.IsTemporary));
        Assert.Single(Fixtures.ReadBack(path).BlockRecords, b => b.Name == "IDP_SYM_CROSS");
    }

    [Fact]
    [Trait("AC", "AC-296")]
    [Trait("S", "S-14")]
    public async Task AC296_FailedSaveThenRetry_NoDuplicateDefinition_NoTempHandle()
    {
        var failing = new FailingWriter { FailTimes = 1 };
        var svc = new AcadDrawingFileService(new AdapterOptions { Writer = failing });
        using var dir = new TempDir();
        var path = dir.File("sym.dwg");
        Fixtures.Write(Fixtures.Basic(ACadVersion.AC1032), path, ACadVersion.AC1032);
        var open = await TestSupport.OpenOk(svc, path);
        var ed = open.Document.Edit;
        Assert.True(ed.Stack.Execute(Add(ed, "ARROW", 1, 1)).IsSuccess);

        var failed = await svc.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);
        Assert.IsType<SaveResult.Failure>(failed);
        var retry = await svc.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);
        Assert.IsType<SaveResult.Success>(retry);

        var block = open.Document.Model.Blocks["IDP_SYM_ARROW"];
        Assert.False(block.Handle.IsTemporary);
        Assert.All(block.Entities, e => Assert.False(e.Handle.IsTemporary));
        var after = Fixtures.ReadBack(path);
        Assert.Single(after.BlockRecords, b => b.Name == "IDP_SYM_ARROW");
        Assert.Single(Syms(after));
    }

    [Fact]
    [Trait("AC", "AC-296")]
    [Trait("S", "S-14")]
    public async Task AC296_ReplaceOrphanWithoutAppPrefix_IsRejected_UserBlockUntouched()
    {
        using var dir = new TempDir();
        var (open, path) = await OpenFresh(dir);
        var ed = open.Document.Edit;
        Assert.True(ed.Stack.Execute(AddCustom(ed, CustomDef("MYBLK", 5), 1, 1)).IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        Assert.True(ed.Stack.Undo().IsSuccess);
        await Save(open.Document, path, DwgVersion.AC1032);
        Assert.True(ed.Stack.Execute(AddCustom(ed, CustomDef("MYBLK", 9), 2, 2)).IsSuccess);

        var result = await Service.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);
        Assert.IsType<SaveResult.Failure>(result);
        var line = Assert.IsType<Cad.Line>(Assert.Single(Assert.Single(Fixtures.ReadBack(path).BlockRecords, b => b.Name == "MYBLK").Entities));
        Assert.Equal(5, line.EndPoint.X, 6);
    }

    [Fact]
    [Trait("AC", "AC-296")]
    [Trait("S", "S-14")]
    public async Task AC296_FailedWriteDuringDefinitionReplace_KeepsFileIntact_RetrySucceeds()
    {
        var failing = new FailingWriter();
        var svc = new AcadDrawingFileService(new AdapterOptions { Writer = failing });
        using var dir = new TempDir();
        var path = dir.File("sym.dwg");
        Fixtures.Write(Fixtures.Basic(ACadVersion.AC1032), path, ACadVersion.AC1032);
        var open = await TestSupport.OpenOk(svc, path);
        var ed = open.Document.Edit;
        Assert.True(ed.Stack.Execute(AddCustom(ed, CustomDef("IDP_SYM_X", 5), 1, 1)).IsSuccess);
        Assert.IsType<SaveResult.Success>(await svc.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));
        Assert.True(ed.Stack.Undo().IsSuccess);
        Assert.IsType<SaveResult.Success>(await svc.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));
        Assert.True(ed.Stack.Execute(AddCustom(ed, CustomDef("IDP_SYM_X", 9), 2, 2)).IsSuccess);

        failing.FailTimes = 1;
        Assert.IsType<SaveResult.Failure>(await svc.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));
        var kept = Assert.IsType<Cad.Line>(Assert.Single(Assert.Single(Fixtures.ReadBack(path).BlockRecords, b => b.Name == "IDP_SYM_X").Entities));
        Assert.Equal(5, kept.EndPoint.X, 6); // 파일은 그대로

        Assert.IsType<SaveResult.Success>(await svc.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));
        var after = Fixtures.ReadBack(path);
        var line = Assert.IsType<Cad.Line>(Assert.Single(Assert.Single(after.BlockRecords, b => b.Name == "IDP_SYM_X").Entities));
        Assert.Equal(9, line.EndPoint.X, 6);
        Assert.Single(after.Entities.OfType<Cad.Insert>(), i => i.Block.Name == "IDP_SYM_X");
    }
}
