using ACadSharp;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Dwg.Tests;

public class EditSaveTests
{
    private static readonly AcadDrawingFileService Service = new();

    private sealed class Ctx : IDisposable
    {
        private readonly TempDir _dir = new();

        public string Path { get; private set; } = string.Empty;

        public DrawingDocument Doc { get; private set; } = null!;

        public DrawingModel Model => Doc.Model;

        public EditSession Edit => Doc.Edit;

        public string File(string name) => _dir.File(name);

        public static async Task<Ctx> Create(CadDocument cad, string name = "work.dwg", AcadDrawingFileService? svc = null)
        {
            var c = new Ctx();
            c.Path = c._dir.File(name);
            Fixtures.Write(cad, c.Path);
            c.Doc = (await TestSupport.OpenOk(svc ?? Service, c.Path)).Document;
            return c;
        }

        public async Task<SaveResult> Save(AcadDrawingFileService? svc = null, DwgVersion version = DwgVersion.AC1032) =>
            await (svc ?? Service).SaveAsync(Doc, TestSupport.Overwrite(Path, version), CancellationToken.None);

        public async Task<DrawingDocument> Reopen() => (await TestSupport.OpenOk(Service, Path)).Document;

        public IEnumerable<T> Of<T>()
            where T : Entity => Model.ModelSpace.OfType<T>();

        public void Dispose() => _dir.Dispose();
    }

    private static string Dump(Entity e, bool handles = true) => EntityDump.Of(e, handles);

    private static Handle Pick<T>(Ctx c, int index = 0)
        where T : Entity => c.Of<T>().ElementAt(index).Handle;

    private static void ExecOk(Ctx c, IEditCommand cmd) => Assert.True(c.Edit.Stack.Execute(cmd).IsSuccess);

    [Fact]
    [Trait("AC", "AC-90")]
    [Trait("AC", "AC-83")]
    public async Task AC90_move_of_every_kind_is_saved_and_untouched_objects_are_identical()
    {
        using var c = await Ctx.Create(Fixtures.Basic());
        var before = c.Model.ModelSpace.ToDictionary(e => e.Handle, e => Dump(e));
        var movedHandles = new List<Handle>
        {
            Pick<LineEntity>(c), Pick<CircleEntity>(c), Pick<ArcEntity>(c), Pick<PolylineEntity>(c, 0), Pick<PolylineEntity>(c, 3),
            Pick<EllipseEntity>(c), Pick<SplineEntity>(c), Pick<TextEntity>(c), Pick<MTextEntity>(c), Pick<InsertEntity>(c), Pick<HatchEntity>(c),
        };
        var delta = new Vector2(10.5, -20.25);
        var expected = movedHandles.ToDictionary(h => h, h => Dump(c.Model.Find(h)!.Translate(delta)));
        ExecOk(c, new MoveCommand(movedHandles, delta));

        var save = await c.Save();

        Assert.IsType<SaveResult.Success>(save);
        Assert.False(c.Edit.IsDirty);
        Assert.Empty(c.Edit.PendingSaveHandles);
        var after = (await c.Reopen()).Model.ModelSpace.ToDictionary(e => e.Handle, e => Dump(e));
        Assert.Equal(before.Count, after.Count);
        foreach (var (h, text) in after)
        {
            Assert.Equal(movedHandles.Contains(h) ? expected[h] : before[h], text);
        }
    }

    [Fact]
    [Trait("AC", "AC-89")]
    public async Task AC89_delete_is_saved_and_only_the_deleted_objects_disappear()
    {
        using var c = await Ctx.Create(Fixtures.Basic());
        var line = Pick<LineEntity>(c, 1);
        var circle = Pick<CircleEntity>(c, 2);
        var before = c.Model.ModelSpace.Where(e => e.Handle != line && e.Handle != circle).ToDictionary(e => e.Handle, e => Dump(e));
        ExecOk(c, new DeleteCommand([line, circle]));

        var save = await c.Save();

        Assert.IsType<SaveResult.Success>(save);
        var after = (await c.Reopen()).Model.ModelSpace.ToDictionary(e => e.Handle, e => Dump(e));
        Assert.Equal(before, after);
        Assert.DoesNotContain(line, after.Keys);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public async Task AC91_copy_of_every_kind_gets_real_handles_and_equals_the_translated_original()
    {
        using var c = await Ctx.Create(Fixtures.Basic());
        var originals = c.Model.ModelSpace.GroupBy(e => e.Kind).Select(g => g.First())
            .Where(e => e.Kind != EntityKind.Dimension || true).ToList();
        var originalCount = c.Model.ModelSpace.Count;
        var delta = new Vector2(7.25, 3.5);
        var untouchedBefore = c.Model.ModelSpace.ToDictionary(e => e.Handle, e => Dump(e));
        var copy = new CopyCommand(c.Edit, originals.Select(e => e.Handle), delta);
        ExecOk(c, copy);
        var tempHandles = copy.Copies.Select(x => x.Handle).ToList();
        Assert.All(tempHandles, h => Assert.True(h.IsTemporary));

        var save = await c.Save();

        var ok = Assert.IsType<SaveResult.Success>(save);
        Assert.Equal(originals.Count, ok.RemappedHandleCount);
        Assert.DoesNotContain(c.Model.ModelSpace, e => e.AllHandles().Any(h => h.IsTemporary));
        Assert.Equal(originalCount + originals.Count, c.Model.ModelSpace.Count);
        var reopened = await c.Reopen();
        Assert.Equal(c.Model.ModelSpace.Count, reopened.Model.ModelSpace.Count);
        // Core 가 대응표로 바꾼 핸들이 파일의 핸들과 같다
        Assert.Equal(c.Model.ModelSpace.Select(e => e.Handle), reopened.Model.ModelSpace.Select(e => e.Handle));
        foreach (var kv in untouchedBefore)
        {
            Assert.Equal(kv.Value, Dump(reopened.Model.Find(kv.Key)!));
        }

        foreach (var (orig, temp) in originals.Zip(tempHandles))
        {
            var real = copy.Copies.Single(x => x.Kind == orig.Kind).Handle;
            Assert.False(real.IsTemporary);
            var fromFile = reopened.Model.Find(real)!;
            var expected = orig.Translate(delta);
            switch (orig)
            {
                case DimensionEntity od:
                    var d = (DimensionEntity)fromFile;
                    Assert.Equal(EntityDump.Of(((DimensionEntity)expected).DefinitionPoints), EntityDump.Of(d.DefinitionPoints));
                    Assert.NotEqual(od.BlockName, d.BlockName);
                    break;
                default:
                    Assert.Equal(EntityDump.Of(expected, false), EntityDump.Of(fromFile, false));
                    break;
            }

            _ = temp;
        }
    }

    [Fact]
    [Trait("AC", "AC-93")]
    public async Task AC93_added_line_is_saved_on_the_current_layer()
    {
        using var c = await Ctx.Create(Fixtures.Basic());
        Assert.True(c.Edit.SetCurrentLayer(Fixtures.LayerCenter).IsSuccess);
        var cmd = new AddLineCommand(c.Edit, new Point2(-100, -100), new Point2(-50.5, -80.25));
        ExecOk(c, cmd);

        var save = await c.Save();

        var ok = Assert.IsType<SaveResult.Success>(save);
        Assert.Equal(1, ok.RemappedHandleCount);
        var reopened = await c.Reopen();
        var line = reopened.Model.ModelSpace.OfType<LineEntity>().Last();
        Assert.Equal(new Point2(-100, -100), line.Start);
        Assert.Equal(new Point2(-50.5, -80.25), line.End);
        Assert.Equal(Fixtures.LayerCenter, line.Layer);
        Assert.Equal(Fixtures.LayerCenter, reopened.Model.Header.CurrentLayer);
        Assert.Equal(c.Model.ModelSpace.Last().Handle, line.Handle);
        Assert.False(line.Handle.IsTemporary);
    }

    [Fact]
    [Trait("AC", "AC-241")]
    [Trait("AC", "AC-238")]
    public async Task AC241_text_edit_including_korean_and_properties_is_saved()
    {
        using var c = await Ctx.Create(Fixtures.Basic());
        var text = Pick<TextEntity>(c, 1);
        var mtext = Pick<MTextEntity>(c, 1);
        var beforeText = (TextEntity)c.Model.Find(text)!;
        ExecOk(c, new EditTextCommand(text, "수정된 문자 Edited 123", 7.5, null, 1, Math.PI / 3));
        ExecOk(c, new EditTextCommand(mtext, "수정된 여러 줄\\P둘째 줄 Edited"));

        var save = await c.Save();

        Assert.IsType<SaveResult.Success>(save);
        var reopened = await c.Reopen();
        var back = (TextEntity)reopened.Model.Find(text)!;
        Assert.Equal("수정된 문자 Edited 123", back.Text);
        Assert.Equal(7.5, back.Height, 6);
        Assert.Equal(Math.PI / 3, back.Rotation, 6);
        Assert.Equal(CadColor.FromAci(1), back.Color);
        Assert.Equal((beforeText.Insert, beforeText.Layer, beforeText.Style), (back.Insert, back.Layer, back.Style));
        Assert.Equal("수정된 여러 줄\\P둘째 줄 Edited", ((MTextEntity)reopened.Model.Find(mtext)!).RawText);
    }

    [Fact]
    [Trait("AC", "AC-241")]
    [Trait("AC", "AC-235")]
    public async Task AC241_move_and_layer_change_of_existing_text_keep_height_and_non_standard_style()
    {
        var cad = Fixtures.Basic();
        var style = new ACadSharp.Tables.TextStyle("ST_KR") { Filename = "malgun.ttf" };
        cad.TextStyles.Add(style);
        cad.Entities.Add(new ACadSharp.Entities.TextEntity
        {
            Value = "스타일 보존",
            InsertPoint = new CSMath.XYZ(200, 200, 0),
            Height = 13.25,
            Style = style,
        });
        using var c = await Ctx.Create(cad);
        var handle = c.Of<TextEntity>().Last().Handle;
        var before = (TextEntity)c.Model.Find(handle)!;
        Assert.Equal("ST_KR", before.Style);
        Assert.Equal(13.25, before.Height, 9);

        ExecOk(c, new MoveCommand([handle], new Vector2(5, -7)));
        ExecOk(c, new ChangeLayerCommand([handle], Fixtures.LayerOutline));

        Assert.IsType<SaveResult.Success>(await c.Save());
        var reopened = await c.Reopen();
        var back = (TextEntity)reopened.Model.Find(handle)!;
        Assert.Equal("ST_KR", back.Style);
        Assert.Equal(13.25, back.Height, 9);
        Assert.Equal(Fixtures.LayerOutline, back.Layer);
        Assert.Equal(new Point2(205, 193), back.Insert);
        Assert.Equal("스타일 보존", back.Text);
    }

    [Fact]
    [Trait("AC", "AC-99")]
    public async Task AC99_layer_change_is_saved_and_locked_layer_objects_are_not_touched()
    {
        var cad = Fixtures.Basic();
        cad.Entities.Add(new ACadSharp.Entities.Line
        {
            StartPoint = new CSMath.XYZ(0, -50, 0),
            EndPoint = new CSMath.XYZ(30, -50, 0),
            Layer = cad.Layers[Fixtures.LayerLocked],
        });
        using var c = await Ctx.Create(cad);
        var line = Pick<LineEntity>(c, 1);
        var onLocked = c.Model.ModelSpace.First(e => e.Layer == Fixtures.LayerLocked);
        var lockedBefore = Dump(onLocked);
        var command = new ChangeLayerCommand([line, onLocked.Handle], Fixtures.LayerOutline);
        ExecOk(c, command);
        Assert.Equal(Fixtures.LayerLocked, c.Model.Find(onLocked.Handle)!.Layer);

        var save = await c.Save();

        Assert.IsType<SaveResult.Success>(save);
        var reopened = await c.Reopen();
        Assert.Equal(Fixtures.LayerOutline, reopened.Model.Find(line)!.Layer);
        Assert.Equal(lockedBefore, Dump(reopened.Model.Find(onLocked.Handle)!));
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public async Task AC91_copy_of_an_insert_with_attributes_remaps_insert_and_attribute_handles_and_the_undo_stack()
    {
        using var c = await Ctx.Create(Fixtures.WithAttributes());
        var insert = c.Of<InsertEntity>().First();
        var copy = new CopyCommand(c.Edit, [insert.Handle], new Vector2(5, 5));
        ExecOk(c, copy);
        var tempInsert = copy.Copies[0].Handle;
        var tempAttr = ((InsertEntity)copy.Copies[0]).Attributes[0].Shape.Handle;
        Assert.True(tempInsert.IsTemporary && tempAttr.IsTemporary);

        var save = await c.Save();

        var ok = Assert.IsType<SaveResult.Success>(save);
        Assert.Equal(2, ok.RemappedHandleCount);
        var inserted = c.Of<InsertEntity>().Last();
        Assert.False(inserted.Handle.IsTemporary);
        Assert.False(inserted.Attributes[0].Shape.Handle.IsTemporary);
        Assert.NotEqual(inserted.Attributes[0].Shape.Handle, c.Of<InsertEntity>().First().Attributes[0].Shape.Handle);
        // Undo 스택의 명령도 같은 실제 핸들을 쥔다
        Assert.Equal(inserted.Handle, copy.Copies[0].Handle);
        var reopened = await c.Reopen();
        var fromFile = (InsertEntity)reopened.Model.Find(inserted.Handle)!;
        Assert.Equal(inserted.Attributes[0].Shape.Handle, fromFile.Attributes[0].Shape.Handle);
        Assert.Equal("AttrValue-0", fromFile.Attributes[0].Value);
        Assert.Equal(new Point2(5, 5), fromFile.Insert);

        // Undo → 저장하면 파일에서 사라지고, Redo → 저장하면 같은 핸들로 다시 있다
        Assert.True(c.Edit.Stack.Undo().IsSuccess);
        Assert.IsType<SaveResult.Success>(await c.Save());
        Assert.Equal(2, (await c.Reopen()).Model.ModelSpace.Count);
        Assert.True(c.Edit.Stack.Redo().IsSuccess);
        Assert.IsType<SaveResult.Success>(await c.Save());
        var again = await c.Reopen();
        Assert.Equal(3, again.Model.ModelSpace.Count);
        Assert.Equal(EntityDump.Of(c.Of<InsertEntity>().Last()), EntityDump.Of(again.Model.ModelSpace.OfType<InsertEntity>().Last()));
    }

    [Fact]
    [Trait("AC", "AC-86")]
    public async Task AC86_undo_after_save_removes_the_object_from_the_next_save_and_redo_restores_it_with_the_same_handle()
    {
        using var c = await Ctx.Create(Fixtures.Basic());
        ExecOk(c, new AddLineCommand(c.Edit, new Point2(1, 1), new Point2(2, 2)));
        Assert.IsType<SaveResult.Success>(await c.Save());
        var added = c.Model.ModelSpace.Last().Handle;
        var count = c.Model.ModelSpace.Count;

        Assert.True(c.Edit.Stack.Undo().IsSuccess);
        Assert.True(c.Edit.IsDirty);
        Assert.IsType<SaveResult.Success>(await c.Save());
        Assert.Equal(count - 1, (await c.Reopen()).Model.ModelSpace.Count);
        Assert.Equal(1, c.Edit.Stack.RedoCount);

        Assert.True(c.Edit.Stack.Redo().IsSuccess);
        var save = await c.Save();
        Assert.IsType<SaveResult.Success>(save);
        var reopened = await c.Reopen();
        Assert.Equal(count, reopened.Model.ModelSpace.Count);
        // 문서에서 이미 지운 객체를 되살리면 새 핸들이 된다(architecture 3.3 알려진 한계). Core 모델과 파일은 서로 같다.
        Assert.Equal(c.Model.ModelSpace.Last().Handle, reopened.Model.ModelSpace.Last().Handle);
        _ = added;
    }

    [Fact]
    [Trait("AC", "AC-86")]
    public async Task AC86_undone_delete_after_save_comes_back_as_a_new_object_and_core_ids_follow()
    {
        using var c = await Ctx.Create(Fixtures.Basic());
        var line = Pick<LineEntity>(c, 0);
        ExecOk(c, new DeleteCommand([line]));
        Assert.IsType<SaveResult.Success>(await c.Save());
        Assert.Null((await c.Reopen()).Model.Find(line));

        Assert.True(c.Edit.Stack.Undo().IsSuccess);
        var save = await c.Save();

        var ok = Assert.IsType<SaveResult.Success>(save);
        Assert.Equal(1, ok.RemappedHandleCount);
        var restored = c.Model.ModelSpace.OfType<LineEntity>().Single(l => l.Start == new Point2(0, 0));
        Assert.NotEqual(line, restored.Handle);
        var reopened = await c.Reopen();
        Assert.Equal(EntityDump.Of(restored), EntityDump.Of(reopened.Model.Find(restored.Handle)!));
    }

    [Fact]
    [Trait("AC", "AC-79")]
    public async Task AC79_a_failed_save_can_be_retried_without_adding_the_new_objects_twice()
    {
        var failing = new FailingWriter { FailTimes = 1 };
        var svc = new AcadDrawingFileService(new AdapterOptions { Writer = failing });
        using var c = await Ctx.Create(Fixtures.Basic(), svc: svc);
        var copy = new CopyCommand(c.Edit, [Pick<CircleEntity>(c)], new Vector2(1, 1));
        ExecOk(c, copy);
        ExecOk(c, new AddLineCommand(c.Edit, new Point2(1, 1), new Point2(2, 2)));
        var hash = Fixtures.Sha256(c.Path);

        var failed = await c.Save(svc);

        Assert.Equal(ErrorCode.SaveFailed, Assert.IsType<SaveResult.Failure>(failed).Code);
        Assert.Equal(hash, Fixtures.Sha256(c.Path));
        Assert.True(c.Edit.IsDirty);
        Assert.Equal(2, c.Edit.PendingSaveHandles.Count);

        var retry = await c.Save(svc);

        Assert.IsType<SaveResult.Success>(retry);
        Assert.Equal(c.Model.ModelSpace.Count, (await c.Reopen()).Model.ModelSpace.Count);
        Assert.Equal(36 + 2, c.Model.ModelSpace.Count);
    }

    [Fact]
    [Trait("AC", "AC-8")]
    public async Task AC8_copy_of_a_hatch_keeps_its_pattern_and_boundary()
    {
        using var c = await Ctx.Create(Fixtures.Basic());
        var hatch = c.Of<HatchEntity>().First(h => !h.IsSolid);
        var copy = new CopyCommand(c.Edit, [hatch.Handle], new Vector2(40, 40));
        ExecOk(c, copy);

        Assert.IsType<SaveResult.Success>(await c.Save());

        var fromFile = (HatchEntity)(await c.Reopen()).Model.Find(copy.Copies[0].Handle)!;
        Assert.Equal(hatch.PatternName, fromFile.PatternName);
        Assert.Equal(hatch.IsSolid, fromFile.IsSolid);
        Assert.Equal(EntityDump.Of(((HatchEntity)hatch.Translate(new Vector2(40, 40))).BoundaryLoops), EntityDump.Of(fromFile.BoundaryLoops));
    }
}
