using System.Security.Cryptography;
using ACadSharp;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Dwg.Reading;
using Cad = ACadSharp.Entities;
using Xyz = CSMath.XYZ;

namespace IdpDrawingTool.Dwg.Tests;

public class SafetyTests
{
    private static readonly AcadDrawingFileService Service = new();

    private static ulong MaxHandleOf(string path) => HandleScanner.MaxHandle(Fixtures.ReadBack(path));

    private static string Make(TempDir dir, string name)
    {
        var path = dir.File(name);
        Fixtures.Write(Fixtures.Basic(), path);
        return path;
    }

    /// <summary>읽은 직후 HANDSEED 를 (최대 핸들 + delta)로 바꾸는 서비스. 비정상 HANDSEED 파일을 열 때와 같은 상태를 만든다.</summary>
    private static AcadDrawingFileService WithSeedDelta(long delta, AdapterOptions? baseOptions = null) =>
        new(new AdapterOptions
        {
            AfterRead = d => Fixtures.SetHandleSeed(d, (ulong)((long)HandleScanner.MaxHandle(d) + delta)),
            Adder = baseOptions?.Adder ?? new DefaultEntityAdder(),
        });

    [Fact]
    [Trait("AC", "AC-110")]
    public void AC110_ACadSharp_writer_always_stores_a_seed_above_the_maximum_handle_so_bad_files_cannot_be_generated()
    {
        using var dir = new TempDir();
        var path = dir.File("seed.dwg");
        var doc = Fixtures.Basic();
        var max = HandleScanner.MaxHandle(doc);
        Fixtures.SetHandleSeed(doc, max - 5);

        Fixtures.Write(doc, path);

        var reread = Fixtures.ReadBack(path);
        Assert.True(reread.Header.HandleSeed > HandleScanner.MaxHandle(reread));
    }

    [Theory]
    [Trait("AC", "AC-110")]
    [InlineData(-5, true)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    public async Task AC110_handle_seed_at_or_below_the_maximum_handle_opens_read_only_boundary_exact(int delta, bool readOnly)
    {
        using var dir = new TempDir();
        var path = Make(dir, "seed.dwg");
        var svc = WithSeedDelta(delta);

        var ok = await TestSupport.OpenOk(svc, path);

        Assert.Equal((ulong)((long)MaxHandleOf(path) + delta), ok.Document.Model.Header.HandleSeed.Value);

        Assert.Equal(readOnly, ok.Document.Edit.IsReadOnly);
        Assert.Equal(readOnly ? ReadOnlyReason.HandleSeedInvalid : null, ok.Report.ReadOnlyReason);
        Assert.Equal(ok.Report.ReadOnlyReason, ok.Document.Edit.ReadOnlyReason);
        Assert.Equal(36, ok.Document.Model.ModelSpace.Count);
    }

    [Fact]
    [Trait("AC", "AC-110")]
    public async Task AC110_a_normal_file_is_editable_and_the_seed_is_above_every_handle()
    {
        using var dir = new TempDir();
        var path = Make(dir, "normal.dwg");

        var ok = await TestSupport.OpenOk(Service, path);

        Assert.False(ok.Document.Edit.IsReadOnly);
        Assert.True(ok.Document.Model.Header.HandleSeed.Value > MaxHandleOf(path));
        Assert.All(ok.Document.Model.ModelSpace, e => Assert.True(e.Handle.Value <= MaxHandleOf(path)));
    }

    [Fact]
    [Trait("AC", "AC-110")]
    public async Task AC110_a_failing_handle_check_opens_read_only_with_HandleCheckFailed()
    {
        using var dir = new TempDir();
        var path = Make(dir, "normal.dwg");
        var svc = new AcadDrawingFileService(new AdapterOptions { MaxHandle = _ => throw new InvalidOperationException("scan failed") });

        var ok = await TestSupport.OpenOk(svc, path);

        Assert.True(ok.Document.Edit.IsReadOnly);
        Assert.Equal(ReadOnlyReason.HandleCheckFailed, ok.Report.ReadOnlyReason);
    }

    [Fact]
    [Trait("AC", "AC-114")]
    public async Task AC114_documents_opened_for_comparison_are_not_checked_and_cannot_be_saved()
    {
        using var dir = new TempDir();
        var path = Make(dir, "seed.dwg");

        var ok = await TestSupport.OpenOk(WithSeedDelta(-3), path, new OpenOptions { RetainForSave = false });

        Assert.Null(ok.Document.FormatSession);
        Assert.Null(ok.Report.ReadOnlyReason);
        Assert.Equal(36, ok.Document.Model.ModelSpace.Count);
        var save = await Service.SaveAsync(ok.Document, TestSupport.SaveAs(dir.File("x.dwg"), DwgVersion.AC1032), CancellationToken.None);
        Assert.Equal(ErrorCode.Unexpected, Assert.IsType<SaveResult.Failure>(save).Code);
    }

    [Fact]
    [Trait("AC", "AC-112")]
    [Trait("AC", "AC-113")]
    public async Task AC113_read_only_document_rejects_edits_and_saves_and_the_file_is_untouched()
    {
        using var dir = new TempDir();
        var path = Make(dir, "seed.dwg");
        var hash = Fixtures.Sha256(path);
        var time = File.GetLastWriteTimeUtc(path);
        var svc = WithSeedDelta(0);
        var ok = await TestSupport.OpenOk(svc, path);
        var doc = ok.Document;
        var session = Assert.IsType<AcadSession>(doc.FormatSession);
        var line = doc.Model.ModelSpace.OfType<LineEntity>().First().Handle;
        var objectsBefore = session.Document.Entities.Count();
        var seedBefore = session.Document.Header.HandleSeed;

        Assert.Equal(ErrorCode.DocumentReadOnly, doc.Edit.Stack.Execute(new DeleteCommand([line])).Error);
        Assert.Equal(ErrorCode.DocumentReadOnly, doc.Edit.Stack.Execute(new MoveCommand([line], new Vector2(1, 1))).Error);
        Assert.Equal(ErrorCode.DocumentReadOnly, doc.Edit.Stack.Execute(new CopyCommand(doc.Edit, [line], new Vector2(1, 1))).Error);
        Assert.Equal(ErrorCode.DocumentReadOnly, doc.Edit.Stack.Execute(new AddLineCommand(doc.Edit, new Point2(0, 0), new Point2(1, 1))).Error);
        Assert.Equal(ErrorCode.DocumentReadOnly, doc.Edit.Stack.Execute(new EditTextCommand(line, "x")).Error);
        Assert.Equal(ErrorCode.DocumentReadOnly, doc.Edit.Stack.Execute(new ChangeLayerCommand([line], "0")).Error);
        Assert.Equal(ErrorCode.DocumentReadOnly, doc.Edit.SetCurrentLayer("0").Error);
        Assert.False(doc.Edit.Stack.CanUndo);
        Assert.False(doc.Edit.IsDirty);

        foreach (var request in new[] { TestSupport.Overwrite(path, DwgVersion.AC1032), TestSupport.SaveAs(dir.File("new.dwg"), DwgVersion.AC1032) })
        {
            var save = await svc.SaveAsync(doc, request, CancellationToken.None);
            Assert.Equal(ErrorCode.DocumentReadOnly, Assert.IsType<SaveResult.Failure>(save).Code);
        }

        Assert.Equal(hash, Fixtures.Sha256(path));
        Assert.Equal(time, File.GetLastWriteTimeUtc(path));
        Assert.Single(Directory.GetFiles(dir.Path));
        Assert.Equal(objectsBefore, session.Document.Entities.Count());
        Assert.Equal(seedBefore, session.Document.Header.HandleSeed);
        Assert.Empty(doc.Edit.PendingSaveHandles);
        Assert.Equal(36, doc.Model.ModelSpace.Count);
    }

    [Fact]
    [Trait("AC", "AC-79")]
    public async Task AC79_write_failure_keeps_the_original_and_leaves_no_temporary_file()
    {
        using var dir = new TempDir();
        var path = Make(dir, "work.dwg");
        var hash = Fixtures.Sha256(path);
        var svc = new AcadDrawingFileService(new AdapterOptions { Writer = new FailingWriter { FailTimes = 1 } });
        var ok = await TestSupport.OpenOk(svc, path);
        Assert.True(ok.Document.Edit.Stack.Execute(new AddLineCommand(ok.Document.Edit, new Point2(0, 0), new Point2(9, 9))).IsSuccess);

        var save = await svc.SaveAsync(ok.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);

        Assert.Equal(ErrorCode.SaveFailed, Assert.IsType<SaveResult.Failure>(save).Code);
        Assert.Equal(hash, Fixtures.Sha256(path));
        Assert.Single(Directory.GetFiles(dir.Path));
        Assert.True(ok.Document.Edit.IsDirty);
        Assert.Equal(DwgVersion.AC1032, ok.Document.Source.Version);
    }

    [Fact]
    [Trait("AC", "AC-79")]
    public async Task AC79_a_garbage_temp_file_fails_the_re_read_check_and_the_original_survives()
    {
        using var dir = new TempDir();
        var path = Make(dir, "work.dwg");
        var hash = Fixtures.Sha256(path);
        var svc = new AcadDrawingFileService(new AdapterOptions { Writer = new FailingWriter { FailTimes = 1, WriteGarbage = true } });
        var ok = await TestSupport.OpenOk(svc, path);

        var save = await svc.SaveAsync(ok.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);

        Assert.Equal(ErrorCode.SaveFailed, Assert.IsType<SaveResult.Failure>(save).Code);
        Assert.Equal(hash, Fixtures.Sha256(path));
        Assert.Single(Directory.GetFiles(dir.Path));
    }

    [Fact]
    [Trait("AC", "AC-79")]
    public async Task AC79_a_read_only_target_file_is_reported_as_SaveTargetReadOnly()
    {
        using var dir = new TempDir();
        var path = Make(dir, "work.dwg");
        var ok = await TestSupport.OpenOk(Service, path);
        File.SetAttributes(path, FileAttributes.ReadOnly);
        try
        {
            var save = await Service.SaveAsync(ok.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);

            Assert.Equal(ErrorCode.SaveTargetReadOnly, Assert.IsType<SaveResult.Failure>(save).Code);
        }
        finally
        {
            File.SetAttributes(path, FileAttributes.Normal);
        }
    }

    [Fact]
    [Trait("AC", "AC-80")]
    public async Task AC80_first_overwrite_creates_the_bak_once_and_later_saves_keep_it()
    {
        using var dir = new TempDir();
        var path = Make(dir, "work.dwg");
        var originalBytes = File.ReadAllBytes(path);
        var ok = await TestSupport.OpenOk(Service, path);
        var edit = ok.Document.Edit;
        Assert.True(edit.Stack.Execute(new AddLineCommand(edit, new Point2(0, 0), new Point2(9, 9))).IsSuccess);

        var first = Assert.IsType<SaveResult.Success>(await Service.SaveAsync(ok.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));
        Assert.True(first.BackupCreated);
        Assert.Equal(originalBytes, File.ReadAllBytes(path + ".bak"));
        Assert.True(edit.Stack.Execute(new AddLineCommand(edit, new Point2(1, 1), new Point2(8, 8))).IsSuccess);

        var second = Assert.IsType<SaveResult.Success>(await Service.SaveAsync(ok.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));

        Assert.False(second.BackupCreated);
        Assert.Equal(originalBytes, File.ReadAllBytes(path + ".bak"));
        Assert.Equal(38, (await TestSupport.OpenOk(Service, path)).Document.Model.ModelSpace.Count);
        Assert.Equal(2, Directory.GetFiles(dir.Path).Length);
    }

    [Fact]
    [Trait("AC", "AC-82")]
    public async Task AC82_save_as_leaves_the_original_alone_and_switches_the_document_to_the_new_file()
    {
        using var dir = new TempDir();
        var path = Make(dir, "work.dwg");
        var hash = Fixtures.Sha256(path);
        var ok = await TestSupport.OpenOk(Service, path);
        var edit = ok.Document.Edit;
        Assert.True(edit.Stack.Execute(new AddLineCommand(edit, new Point2(0, 0), new Point2(9, 9))).IsSuccess);
        var target = dir.File("other.dwg");

        var save = Assert.IsType<SaveResult.Success>(await Service.SaveAsync(ok.Document, TestSupport.SaveAs(target, DwgVersion.AC1027), CancellationToken.None));

        Assert.False(save.BackupCreated);
        Assert.Equal(hash, Fixtures.Sha256(path));
        Assert.Equal(Path.GetFullPath(target), ok.Document.Source.FullPath);
        Assert.Equal(DwgVersion.AC1027, ok.Document.Source.Version);
        Assert.Equal(DwgVersion.AC1027, ok.Document.Model.Header.SourceVersion);
        Assert.False(edit.IsDirty);
        Assert.Equal(37, (await TestSupport.OpenOk(Service, target)).Document.Model.ModelSpace.Count);
        Assert.False(File.Exists(path + ".bak"));
        Assert.False(File.Exists(target + ".bak"));
        // 새 파일이 편집 대상이다: 다음 덮어쓰기는 새 파일에 간다
        Assert.True(edit.Stack.Execute(new AddLineCommand(edit, new Point2(2, 2), new Point2(3, 3))).IsSuccess);
        Assert.IsType<SaveResult.Success>(await Service.SaveAsync(ok.Document, TestSupport.Overwrite(ok.Document.Source.FullPath, DwgVersion.AC1027), CancellationToken.None));
        Assert.Equal(hash, Fixtures.Sha256(path));
    }

    [Fact]
    [Trait("AC", "AC-86")]
    public async Task AC86_save_keeps_the_undo_stack()
    {
        using var dir = new TempDir();
        var path = Make(dir, "work.dwg");
        var ok = await TestSupport.OpenOk(Service, path);
        var edit = ok.Document.Edit;
        Assert.True(edit.Stack.Execute(new AddLineCommand(edit, new Point2(0, 0), new Point2(9, 9))).IsSuccess);
        Assert.True(edit.IsDirty);

        Assert.IsType<SaveResult.Success>(await Service.SaveAsync(ok.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));

        Assert.False(edit.IsDirty);
        Assert.True(edit.Stack.CanUndo);
        Assert.Equal(1, edit.Stack.UndoCount);
    }

    [Fact]
    [Trait("AC", "AC-79")]
    public async Task AC79_an_Add_exception_corrupts_the_session_and_every_later_save_is_refused()
    {
        using var dir = new TempDir();
        var path = Make(dir, "work.dwg");
        var hash = Fixtures.Sha256(path);
        var adder = new ThrowingAdder();
        var svc = new AcadDrawingFileService(new AdapterOptions { Adder = adder });
        var ok = await TestSupport.OpenOk(svc, path);
        var edit = ok.Document.Edit;
        Assert.True(edit.Stack.Execute(new AddLineCommand(edit, new Point2(0, 0), new Point2(9, 9))).IsSuccess);

        var first = await svc.SaveAsync(ok.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);
        var second = await svc.SaveAsync(ok.Document, TestSupport.SaveAs(dir.File("other.dwg"), DwgVersion.AC1032), CancellationToken.None);

        Assert.Equal(ErrorCode.SessionCorrupted, Assert.IsType<SaveResult.Failure>(first).Code);
        Assert.Equal(ErrorCode.SessionCorrupted, Assert.IsType<SaveResult.Failure>(second).Code);
        Assert.Equal(1, adder.Calls);
        Assert.Equal(hash, Fixtures.Sha256(path));
        Assert.Single(Directory.GetFiles(dir.Path));
    }

    [Fact]
    [Trait("AC", "AC-81")]
    public void AC81_unknown_entities_are_counted_by_kind_and_listed_as_unread()
    {
        var cad = new CadDocument();
        cad.Entities.Add(new Cad.Line { StartPoint = Xyz.Zero, EndPoint = new Xyz(1, 1, 0) });
        cad.Entities.Add(MakeUnknown("FAKEOBJ"));
        cad.Entities.Add(MakeUnknown("FAKEOBJ"));
        cad.Entities.Add(MakeUnknown("OTHEROBJ"));

        var mapped = ModelMapper.Map(cad, DwgVersion.AC1032, null, CancellationToken.None);

        Assert.Equal(3, mapped.UnreadInfoCount);
        Assert.Equal(2, mapped.Skipped["FAKEOBJ"]);
        Assert.Equal(1, mapped.Skipped["OTHEROBJ"]);
        Assert.Equal(4, mapped.Model.ModelSpace.Count);
    }

    [Fact]
    [Trait("AC", "AC-81")]
    public async Task AC81_overwrite_with_unread_information_asks_first_and_save_as_does_not()
    {
        using var dir = new TempDir();
        var path = Make(dir, "work.dwg");
        var hash = Fixtures.Sha256(path);
        var ok = await TestSupport.OpenOk(Service, path);
        // 열 때 읽지 못한 정보가 3건 있었던 세션을 흉내 낸다(ACadSharp 는 알 수 없는 객체를 쓰지 않으므로 파일로는 만들 수 없다)
        var session = new AcadSession(Assert.IsType<AcadSession>(ok.Document.FormatSession).Document, 3, isReadOnly: false);
        var doc = new DrawingDocument(ok.Document.Model, ok.Document.Source, ok.Document.Edit, session);

        var ask = await Service.SaveAsync(doc, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);
        Assert.Equal(3, Assert.IsType<SaveResult.NeedsConfirmation>(ask).UnreadInfoCount);
        Assert.Equal(hash, Fixtures.Sha256(path));
        Assert.Single(Directory.GetFiles(dir.Path));

        var asAs = await Service.SaveAsync(doc, TestSupport.SaveAs(dir.File("copy.dwg"), DwgVersion.AC1032), CancellationToken.None);
        Assert.IsType<SaveResult.Success>(asAs);

        var accepted = await Service.SaveAsync(
            doc, new SaveRequest(path, DwgVersion.AC1032, IsSaveAs: false, LossWarningAccepted: true), CancellationToken.None);
        Assert.IsType<SaveResult.Success>(accepted);
    }

    [Fact]
    [Trait("AC", "AC-81")]
    public void AC81_the_real_ACadSharp_writer_drops_unknown_entities_so_they_count_as_lost()
    {
        using var dir = new TempDir();
        var path = dir.File("unknown.dwg");
        var cad = new CadDocument();
        cad.Entities.Add(new Cad.Line { StartPoint = Xyz.Zero, EndPoint = new Xyz(1, 1, 0) });
        cad.Entities.Add(MakeUnknown("FAKEOBJ"));

        Fixtures.Write(cad, path);

        var reread = new ACadSharp.IO.DwgReader(path).Read();
        Assert.Single(reread.Entities);
    }

    private static Cad.Entity MakeUnknown(string dxfName)
    {
        var ctor = typeof(Cad.UnknownEntity).GetConstructors(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)[0];
        var classType = ctor.GetParameters()[0].ParameterType;
        var cls = Activator.CreateInstance(classType)!;
        classType.GetProperty("DxfName")!.SetValue(cls, dxfName);
        classType.GetProperty("CppClassName")!.SetValue(cls, "AcDbFake");
        classType.GetProperty("ApplicationName")!.SetValue(cls, "FAKEAPP");
        classType.GetProperty("IsAnEntity")!.SetValue(cls, true);
        return (Cad.Entity)ctor.Invoke([cls]);
    }

    [Fact]
    [Trait("AC", "AC-82")]
    public async Task AC82_hash_of_a_file_is_stable_while_it_is_open()
    {
        using var dir = new TempDir();
        var path = Make(dir, "work.dwg");
        var bytes = File.ReadAllBytes(path);

        _ = await TestSupport.OpenOk(Service, path);

        Assert.Equal(SHA256.HashData(bytes), SHA256.HashData(File.ReadAllBytes(path)));
    }
}
