using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

public class OpenFlowTests
{
    [AvaloniaFact]
    [Trait("AC", "AC-1")]
    public async Task S1_AC1_OpenSuccess_CanvasHasItems_ViewportReadable()
    {
        using var h = Harness.Create();
        var path = h.OpenFake("샘플-브래킷.dwg", Sample.Doc(Sample.TwelveKinds()));
        await h.Vm.OpenPathAsync(path);
        Harness.Pump();

        var drawing = h.Vm.Drawing;
        Assert.NotNull(drawing);
        Assert.Equal(11, drawing.Display.ItemCount);
        Assert.True(drawing.Viewport.PixelsPerUnit > 0 && double.IsFinite(drawing.Viewport.PixelsPerUnit));
        Assert.Equal("샘플-브래킷.dwg — " + Strings.Get("app.name"), h.Window.Title);
        Assert.Equal("DWG 2018", h.Find<Avalonia.Controls.TextBlock>("S4.Status.Version").Text);
        Assert.Single(h.Files.Opened);
        Assert.Equal(path, h.Vm.RecentFiles[0].Path);
        Assert.False(h.Vm.IsStartScreen);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-3")]
    public async Task S2_AC3_ProgressDialog_AppearsOnlyAfter300ms_StaysAtLeast500ms()
    {
        using var h = Harness.Create();
        var gate = new TaskCompletionSource<OpenResult>();
        var doc = Sample.Doc(Sample.TwelveKinds());
        h.Files.OnOpen = (_, _, progress, _) =>
        {
            progress.Report(new ProgressInfo(ProgressStage.Read, null));
            return gate.Task;
        };
        var open = h.Vm.OpenPathAsync(Path.Combine(h.Root, "느림.dwg"));
        Harness.Pump();

        h.Time.Advance(TimeSpan.FromMilliseconds(299));
        Harness.Pump();
        Assert.Empty(h.Dialogs.ProgressShown);

        h.Time.Advance(TimeSpan.FromMilliseconds(2));
        Harness.Pump();
        var model = Assert.Single(h.Dialogs.ProgressShown);
        Assert.Contains(model.Stages, s => s.Mark == "●" && s.Name.Contains(Strings.Get("label.progress.read"), StringComparison.Ordinal));
        Assert.Equal(Strings.Get("label.progress.reading"), model.StageText);

        gate.SetResult(new OpenResult.Success(doc, new LoadReport(DwgVersion.AC1032, new Dictionary<string, int>(), [], 0, [], null)));
        for (var i = 0; i < 20; i++)
        {
            Harness.Pump();
            await Task.Delay(10);
        }

        Assert.Equal(0, h.Dialogs.ProgressClosed); // 최소 500ms 유지
        h.Time.Advance(TimeSpan.FromMilliseconds(500));
        await open;
        Assert.Equal(1, h.Dialogs.ProgressClosed);
        Assert.NotNull(h.Vm.Drawing);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-4")]
    public async Task S2_AC4_CancelOpen_FromStart_ReturnsToS1_ShowsStatus()
    {
        using var h = Harness.Create();
        h.Files.OnOpen = async (_, _, _, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return null!;
        };
        var open = h.Vm.OpenPathAsync(Path.Combine(h.Root, "취소.dwg"));
        h.Time.Advance(TimeSpan.FromMilliseconds(301));
        Harness.Pump();
        var model = Assert.Single(h.Dialogs.ProgressShown);
        model.RequestCancel();
        Assert.True(model.IsCanceling);
        Assert.Equal(Strings.Get("label.progress.canceling"), model.CancelText);
        h.Time.Advance(TimeSpan.FromMilliseconds(600));
        await open;
        Assert.Null(h.Vm.Drawing);
        Assert.True(h.Vm.IsStartScreen);
        Assert.Equal(Strings.Get("status.Cancelled.open"), h.Vm.StatusMessage);
        Assert.Empty(h.Vm.RecentFiles);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-4")]
    public async Task S2_AC4_CancelOpen_WithPreviousDrawing_KeepsPrevious()
    {
        using var h = Harness.Create();
        var first = h.OpenFake("첫번째.dwg", Sample.Doc(Sample.TwelveKinds()));
        await h.Vm.OpenPathAsync(first);
        var previous = h.Vm.Drawing;
        h.Files.OnOpen = (_, _, _, _) => Task.FromResult<OpenResult>(new OpenResult.Failure(ErrorCode.Cancelled, null));
        await h.Vm.OpenPathAsync(Path.Combine(h.Root, "두번째.dwg"));
        Assert.Same(previous, h.Vm.Drawing);
        Assert.Equal(Strings.Get("status.Cancelled.open"), h.Vm.StatusMessage);
    }

    [AvaloniaTheory]
    [Trait("AC", "AC-36")]
    [InlineData(ErrorCode.CorruptFile, "error.CorruptFile")]
    [InlineData(ErrorCode.FileLocked, "error.FileLocked.open")]
    [InlineData(ErrorCode.OpenTimeout, "error.OpenTimeout")]
    [InlineData(ErrorCode.OutOfMemoryGuard, "error.OutOfMemoryGuard")]
    [InlineData(ErrorCode.FileNotFound, "error.FileNotFound")]
    [InlineData(ErrorCode.Unexpected, "error.Unexpected")]
    [InlineData(ErrorCode.UnsupportedVersion, "error.UnsupportedVersion.unknown")]
    public async Task S3_AC36_ErrorDialog_UsesCodeMessage_NoPathOrException_HasLogFolderButton(ErrorCode code, string bodyKey)
    {
        using var h = Harness.Create();
        h.Files.OnOpen = (_, _, _, _) => Task.FromResult<OpenResult>(new OpenResult.Failure(code, "샘플.dwg"));
        var path = Path.Combine(h.Root, "비밀폴더", "샘플.dwg");
        await h.Vm.OpenPathAsync(path);
        var m = Assert.Single(h.Dialogs.Messages);
        Assert.Equal(MessageIcon.Error, m.Icon);
        Assert.StartsWith("S3.Error.", m.AutomationId, StringComparison.Ordinal);
        Assert.True(m.ShowLogFolderButton);
        Assert.Equal(Strings.Get("common.logHint"), m.LogHint);
        var all = string.Join('\n', m.Lines.Append(m.Title).Append(m.FileLine));
        Assert.DoesNotContain(h.Root, all, StringComparison.Ordinal);
        Assert.DoesNotContain("Exception", all, StringComparison.Ordinal);
        Assert.Contains(Strings.Format(bodyKey, ("fileName", "샘플.dwg")), m.Lines[0], StringComparison.Ordinal);
        Assert.Equal("파일: 샘플.dwg", m.FileLine);
        Assert.Null(h.Vm.Drawing);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-36")]
    public async Task S3_AC36_UnexpectedException_ShowsGeneralMessage_LogsWithoutFullPath()
    {
        using var h = Harness.Create();
        h.Files.OnOpen = (path, _, _, _) => throw new InvalidOperationException("내부 오류 " + path);
        var path = Path.Combine(h.Root, "깊은", "폴더", "샘플.dwg");
        await h.Vm.OpenPathAsync(path);
        var m = Assert.Single(h.Dialogs.Messages);
        Assert.Equal(Strings.Get("error.Unexpected"), m.Lines[0]);
        Assert.DoesNotContain("내부 오류", string.Join('\n', m.Lines), StringComparison.Ordinal);
        h.Services.Dispose();
        var log = string.Join('\n', Directory.GetFiles(h.Paths.LogDirectory).Select(File.ReadAllText));
        Assert.Contains("Unexpected", log, StringComparison.Ordinal);
        Assert.Contains("샘플.dwg", log, StringComparison.Ordinal);
        Assert.DoesNotContain(h.Root, log, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-36")]
    public void S3_AC36_ErrorDialogWindow_LogFolderButton_OpensLogFolder()
    {
        using var h = Harness.Create();
        var opened = 0;
        var dialog = new IdpDrawingTool.Desktop.Views.MessageDialog(ErrorPresenter.Error(ErrorCode.CorruptFile, "샘플.dwg"), () => opened++);
        dialog.Show();
        Harness.Pump();
        var log = h.FindOrNull<Avalonia.Controls.Button>("S3.Error.OpenLogFolder", dialog);
        Assert.NotNull(log);
        Assert.True(log.IsEffectivelyVisible);
        log.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
        Assert.Equal(1, opened);
        Assert.NotNull(h.FindOrNull<Avalonia.Controls.Button>("S3.Error.Ok", dialog));
        dialog.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-31")]
    public async Task S3_AC31_UnsupportedVersion_Probe_ShowsLegacyVersionName()
    {
        using var h = Harness.Create();
        var path = Path.Combine(h.Root, "구형.dwg");
        await File.WriteAllBytesAsync(path, "AC1014\0\0\0\0"u8.ToArray());
        h.Files.OnProbe = _ => new ProbeResult(null, 10, false, ErrorCode.UnsupportedVersion);
        await h.Vm.OpenPathAsync(path);
        var m = Assert.Single(h.Dialogs.Messages);
        Assert.Contains("R14", m.Lines[0], StringComparison.Ordinal);
        Assert.Contains("DWG 2000 ~ DWG 2018", m.Lines[0], StringComparison.Ordinal);
        Assert.Empty(h.Files.Opened);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-34")]
    public async Task S3_AC34_LargeFile_DefaultIsCancel_ContinueOpensWithAccepted()
    {
        using var h = Harness.Create();
        var path = h.OpenFake("큰파일.dwg", Sample.Doc(Sample.TwelveKinds()));
        h.Files.OnProbe = _ => new ProbeResult(DwgVersion.AC1032, 245L * 1024 * 1024, true, null);

        await h.Vm.OpenPathAsync(path);
        var m = Assert.Single(h.Dialogs.Messages);
        Assert.Contains("245MB", m.Lines[0], StringComparison.Ordinal);
        Assert.True(m.Buttons.Single(b => b.IsDefault).IsCancel);
        Assert.Empty(h.Files.Opened);
        Assert.Null(h.Vm.Drawing);

        h.Dialogs.Answer = _ => "continue";
        await h.Vm.OpenPathAsync(path);
        Assert.True(h.Files.LastOptions!.SizeWarningAccepted);
        Assert.NotNull(h.Vm.Drawing);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-111")]
    [Trait("AC", "AC-110")]
    [Trait("AC", "AC-112")]
    public async Task S4_AC111_ReadOnly_TitleBadgeNoticeOnce_DisabledEditTools_ReasonDialog()
    {
        using var h = Harness.Create();
        var path = h.OpenFake("읽기전용.dwg", Sample.Doc(Sample.TwelveKinds(), ReadOnlyReason.HandleSeedInvalid));
        await h.Vm.OpenPathAsync(path);
        Harness.Pump();

        Assert.Equal("읽기전용.dwg [읽기 전용] — 도면 도구", h.Window.Title);
        Assert.True(h.IsEffectivelyVisible("S4.Status.ReadOnly"));
        Assert.False(h.IsEffectivelyVisible("S4.Status.SaveBlocked"));
        var notice = Assert.Single(h.Vm.Notices, n => n.AutomationId == "S4.Notice.ReadOnly");
        Assert.Equal(Strings.Get("notice.readOnly.HandleSeedInvalid"), notice.Text);
        Assert.NotNull(h.FindOrNull<Avalonia.Controls.Button>("S4.Notice.ReadOnly.Details"));
        foreach (var id in new[] { "Save", "Delete", "Move", "Copy", "Line", "EditText", "ChangeLayer", "Undo", "Redo", "CurrentLayer" })
        {
            var c = h.Find<Avalonia.Controls.Control>((id is "Save" or "CurrentLayer" ? "S4.Toolbar." : "S4.EditBar.") + id);
            Assert.False(c.IsEnabled, id);
            var tip = (string)Avalonia.Controls.ToolTip.GetTip(c)!;
            Assert.StartsWith(Strings.Get("tip.readOnly"), tip, StringComparison.Ordinal);
        }

        Assert.False(h.Find<Avalonia.Controls.MenuItem>("S4.Menu.File.Save").IsEnabled);
        Assert.False(h.Vm.Drawing!.Session.IsDirty);

        // 닫아도 배지는 남고, 사유 대화상자는 배지로 연다.
        notice.Close();
        Assert.DoesNotContain(h.Vm.Notices, n => n.AutomationId == "S4.Notice.ReadOnly");
        Assert.True(h.IsEffectivelyVisible("S4.Status.ReadOnly"));
        await h.Vm.ShowReadOnlyReasonCommand.ExecuteAsync(null);
        var dialog = Assert.Single(h.Dialogs.Messages);
        Assert.Equal("S3.ReadOnlyReason", dialog.AutomationId);
        Assert.Equal(Strings.Get("notice.readOnly.HandleSeedInvalid"), dialog.EmphasisLine);
        Assert.Contains(Strings.Get("dialog.readOnly.body"), dialog.Lines);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-110")]
    [Trait("AC", "AC-111")]
    public async Task S4_AC110_HandleCheckFailed_UsesItsOwnWording()
    {
        using var h = Harness.Create();
        var path = h.OpenFake("확인실패.dwg", Sample.Doc(Sample.TwelveKinds(), ReadOnlyReason.HandleCheckFailed));
        await h.Vm.OpenPathAsync(path);
        Assert.Equal(Strings.Get("notice.readOnly.HandleCheckFailed"), h.Vm.Notices.Single(n => n.AutomationId == "S4.Notice.ReadOnly").Text);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-111")]
    public async Task S4_AC111_NormalDrawing_NoReadOnlyBadge_TitleHasNoSuffix()
    {
        using var h = Harness.Create();
        var path = h.OpenFake("보통.dwg", Sample.Doc(Sample.TwelveKinds()));
        await h.Vm.OpenPathAsync(path);
        Harness.Pump();
        Assert.False(h.IsEffectivelyVisible("S4.Status.ReadOnly"));
        Assert.DoesNotContain("[읽기 전용]", h.Window.Title, StringComparison.Ordinal);
        Assert.DoesNotContain(h.Vm.Notices, n => n.AutomationId == "S4.Notice.ReadOnly");
    }

    [AvaloniaFact]
    [Trait("AC", "AC-33")]
    [Trait("AC", "AC-37")]
    public async Task S4_AC33_AC37_NoticeBar_SkippedKinds_Xref_AndNewOpenClearsOld()
    {
        using var h = Harness.Create();
        h.Files.OnOpen = (path, _, _, _) =>
        {
            var doc = Sample.Doc(Sample.TwelveKinds(), path: path);
            return Task.FromResult<OpenResult>(new OpenResult.Success(
                doc,
                new LoadReport(DwgVersion.AC1032, new Dictionary<string, int> { ["3D 솔리드"] = 4, ["OLE"] = 1 }, ["가상-배경.dwg", "가상-표제.dwg", "가상-셋째.dwg"], 0, [], null)));
        };
        await h.Vm.OpenPathAsync(Path.Combine(h.Root, "a.dwg"));
        var skipped = h.Vm.Notices.Single(n => n.AutomationId == "S4.Notice.Skipped");
        Assert.Contains("5", skipped.Text, StringComparison.Ordinal);
        Assert.Contains("3D 솔리드 4", skipped.Text, StringComparison.Ordinal);
        var xref = h.Vm.Notices.Single(n => n.AutomationId == "S4.Notice.Xref");
        Assert.Contains("가상-배경.dwg", xref.Text, StringComparison.Ordinal);
        Assert.Contains("외 1개", xref.Text, StringComparison.Ordinal);
        skipped.Invoke();
        Harness.Pump();
        Assert.Contains(h.Dialogs.Messages, m => m.AutomationId == "S3.Details");
        skipped.Close();
        Assert.DoesNotContain(skipped, h.Vm.Notices);

        h.Files.OnOpen = null;
        h.Files.Documents[Path.Combine(h.Root, "b.dwg")] = Sample.Doc(Sample.TwelveKinds());
        await h.Vm.OpenPathAsync(Path.Combine(h.Root, "b.dwg"));
        Assert.DoesNotContain(h.Vm.Notices, n => n.AutomationId == "S4.Notice.Xref");
    }

    [AvaloniaFact]
    [Trait("AC", "AC-2")]
    public async Task S4_AC2_Drop_MultipleOpensFirst_NonDwgIgnored()
    {
        using var h = Harness.Create();
        var a = h.OpenFake("a.dwg", Sample.Doc(Sample.TwelveKinds()));
        var b = h.OpenFake("b.dwg", Sample.Doc(Sample.TwelveKinds()));
        await h.Vm.HandleDropAsync([a, b]);
        Assert.Equal([a], h.Files.Opened);
        Assert.Contains(h.Vm.Notices, n => n.Text == Strings.Get("notice.multiDrop"));

        await h.Vm.HandleDropAsync([Path.Combine(h.Root, "메모.txt")]);
        Assert.Single(h.Files.Opened);
        Assert.Contains(h.Vm.Notices, n => n.Text == Strings.Get("notice.nonDwgDrop"));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-1")]
    public async Task S1_AC1_OpenCommand_UsesFileDialog_AndCloseReturnsToStart()
    {
        using var h = Harness.Create();
        h.FileDialog.Next = h.OpenFake("대화상자.dwg", Sample.Doc(Sample.TwelveKinds()));
        await h.Vm.OpenCommand.ExecuteAsync(null);
        Assert.NotNull(h.Vm.Drawing);
        h.Vm.CloseDrawingCommand.Execute(null);
        Assert.Null(h.Vm.Drawing);
        Assert.Equal("도면 도구", h.Window.Title);
    }
}
