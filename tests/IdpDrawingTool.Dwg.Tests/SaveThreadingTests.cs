using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>코드 리뷰 r1 B1·R2·R3: 저장은 파일 쓰기만 백그라운드, 도면 상태 변경은 호출한 스레드에서만. 쓴 뒤 객체 수 검증.</summary>
public class SaveThreadingTests
{
    private static async Task<(DrawingDocument Doc, string Path)> OpenAsync(AcadDrawingFileService svc, TempDir dir)
    {
        var path = dir.File("work.dwg");
        Fixtures.Write(Fixtures.Basic(), path);
        return ((await TestSupport.OpenOk(svc, path)).Document, path);
    }

    [Fact]
    [Trait("AC", "AC-86")]
    [Trait("AC", "AC-91")]
    public async Task AC91_B1_core_state_changes_after_a_save_happen_on_the_calling_thread_and_only_the_file_write_is_in_background()
    {
        using var dir = new TempDir();
        var writer = new ProbeWriter();
        var svc = new AcadDrawingFileService(new AdapterOptions { Writer = writer });
        var (doc, path) = await OpenAsync(svc, dir);
        var add = new AddLineCommand(doc.Edit, new Point2(1, 1), new Point2(2, 2));
        Assert.True(doc.Edit.Stack.Execute(add).IsSuccess);
        var temp = Assert.Single(doc.Edit.PendingSaveHandles);
        Assert.True(temp.IsTemporary);
        doc.Edit.Selection.Set([temp]);

        using var ui = new SingleThreadContext();
        var changedOn = new List<int>();
        var stackOn = new List<int>();
        doc.Edit.Selection.Changed += (_, _) => changedOn.Add(Environment.CurrentManagedThreadId);
        doc.Edit.Stack.Changed += (_, _) => stackOn.Add(Environment.CurrentManagedThreadId);
        var afterSaveThread = 0;

        var result = await ui.Run(async () =>
        {
            var r = await svc.SaveAsync(doc, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);
            afterSaveThread = Environment.CurrentManagedThreadId;
            return r;
        });

        Assert.IsType<SaveResult.Success>(result);
        Assert.Equal(ui.ThreadId, afterSaveThread);
        Assert.NotEqual(ui.ThreadId, writer.ThreadId); // 파일 쓰기는 백그라운드
        Assert.NotEmpty(changedOn); // 선택 대응표 반영 알림
        Assert.All(changedOn, id => Assert.Equal(ui.ThreadId, id));
        Assert.All(stackOn, id => Assert.Equal(ui.ThreadId, id));
        var real = Assert.Single(doc.Edit.Selection.Handles);
        Assert.False(real.IsTemporary);
        Assert.False(doc.Edit.IsDirty);
        Assert.Empty(doc.Edit.PendingSaveHandles);
        Assert.True(doc.Edit.Stack.CanUndo);
    }

    [Fact]
    [Trait("AC", "AC-79")]
    public async Task AC79_R3_a_save_cancelled_after_the_objects_were_applied_can_be_retried_without_duplicates()
    {
        using var dir = new TempDir();
        using var cts = new CancellationTokenSource();
        var writer = new ProbeWriter { BeforeWrite = cts.Cancel };
        var svc = new AcadDrawingFileService(new AdapterOptions { Writer = writer });
        var (doc, path) = await OpenAsync(svc, dir);
        var hash = Fixtures.Sha256(path);
        Assert.True(doc.Edit.Stack.Execute(new AddLineCommand(doc.Edit, new Point2(1, 1), new Point2(2, 2))).IsSuccess);

        var cancelled = await svc.SaveAsync(doc, TestSupport.Overwrite(path, DwgVersion.AC1032), cts.Token);

        Assert.Equal(ErrorCode.Cancelled, Assert.IsType<SaveResult.Failure>(cancelled).Code);
        Assert.Equal(hash, Fixtures.Sha256(path));
        Assert.True(doc.Edit.IsDirty);

        writer.BeforeWrite = null;
        var retry = await svc.SaveAsync(doc, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);

        Assert.IsType<SaveResult.Success>(retry);
        Assert.Equal(37, doc.Model.ModelSpace.Count);
        Assert.Equal(37, (await TestSupport.OpenOk(new AcadDrawingFileService(), path)).Document.Model.ModelSpace.Count);
        Assert.False(doc.Edit.IsDirty);
    }

    [Fact]
    [Trait("AC", "AC-79")]
    public async Task AC79_R2_objects_that_vanish_after_writing_fail_the_re_read_count_check_and_the_original_survives()
    {
        using var dir = new TempDir();
        var svc = new AcadDrawingFileService(new AdapterOptions { Writer = new DroppingWriter() });
        var (doc, path) = await OpenAsync(svc, dir);
        var hash = Fixtures.Sha256(path);
        Assert.True(doc.Edit.Stack.Execute(new AddLineCommand(doc.Edit, new Point2(1, 1), new Point2(2, 2))).IsSuccess);

        var save = await svc.SaveAsync(doc, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);

        Assert.Equal(ErrorCode.SaveFailed, Assert.IsType<SaveResult.Failure>(save).Code);
        Assert.Equal(hash, Fixtures.Sha256(path));
        Assert.Single(Directory.GetFiles(dir.Path)); // 임시 파일 없음
        Assert.True(doc.Edit.IsDirty);

        var retry = await svc.SaveAsync(doc, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);

        Assert.IsType<SaveResult.Success>(retry);
        Assert.Equal(37, (await TestSupport.OpenOk(new AcadDrawingFileService(), path)).Document.Model.ModelSpace.Count);
    }

    [Fact]
    [Trait("AC", "AC-79")]
    public async Task AC79_R2_a_normal_save_of_an_unchanged_drawing_passes_the_count_check()
    {
        using var dir = new TempDir();
        var svc = new AcadDrawingFileService();
        var (doc, path) = await OpenAsync(svc, dir);

        var save = await svc.SaveAsync(doc, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);

        Assert.IsType<SaveResult.Success>(save);
    }
}
