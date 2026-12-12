using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

public class SaveFlowTests
{
    private static async Task<Harness> OpenedAsync(DwgVersion version = DwgVersion.AC1032, DrawingModel? model = null, bool edit = true)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("저장.dwg", Sample.Doc(model ?? Sample.TwelveKinds(), null, version)));
        Harness.Pump();
        if (edit)
        {
            Edit(h);
        }

        return h;
    }

    /// <summary>선 하나를 옮겨 도면을 "변경됨"으로 만든다.</summary>
    private static void Edit(Harness h)
    {
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Move");
        d.Edit.SubmitPoint(new Point2(0, 0));
        d.Edit.SubmitPoint(new Point2(1, 1));
        Assert.True(d.IsDirty);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-77")]
    public async Task S7_AC77_SaveOriginalAc1021Plus_NoVersionDialog_SameVersion_UndoStackKept()
    {
        using var h = await OpenedAsync(DwgVersion.AC1027);
        var d = h.Vm.Drawing!;
        await h.Vm.SaveCommand.ExecuteAsync(null);
        Assert.Empty(h.Dialogs.SaveVersions);
        var call = Assert.Single(h.Files.SaveCalls);
        Assert.Equal(DwgVersion.AC1027, call.Request.Version);
        Assert.False(call.Request.IsSaveAs);
        Assert.False(d.IsDirty);
        Assert.DoesNotContain("*", h.Window.Title);
        Assert.Equal(Strings.Get("status.saved"), h.Vm.StatusMessage);
        Assert.True(d.Session.Stack.CanUndo); // 저장 성공 뒤에도 실행 취소 스택 유지
        Assert.True(d.Undo());
        Assert.True(d.IsDirty); // 저장 상태와 달라지면 다시 변경됨
    }

    [AvaloniaTheory]
    [Trait("AC", "AC-107")]
    [InlineData(DwgVersion.AC1015)]
    [InlineData(DwgVersion.AC1018)]
    public async Task S7_AC107_LegacyOriginal_ShowsVersionChoice_WritableOnly_NoAc1015OrAc1018Items(DwgVersion original)
    {
        using var h = await OpenedAsync(original);
        var d = h.Vm.Drawing!;
        await h.Vm.SaveCommand.ExecuteAsync(null);
        var dialog = Assert.Single(h.Dialogs.SaveVersions);
        Assert.True(dialog.IsOverwriteVariant);
        Assert.Equal(["AC1032", "AC1027", "AC1024", "AC1021"], dialog.Items.Select(i => i.Code));
        Assert.DoesNotContain(dialog.Items, i => i.Code is "AC1015" or "AC1018");
        Assert.DoesNotContain(dialog.Items, i => i.AutomationId.EndsWith("AC1015", StringComparison.Ordinal) || i.AutomationId.EndsWith("AC1018", StringComparison.Ordinal));
        Assert.Equal(DwgVersion.AC1032, dialog.Selected);
        Assert.Equal(Strings.Get("save.versionUpgradeNotice"), dialog.Notice);
        Assert.NotNull(dialog.BackupNote);

        var call = Assert.Single(h.Files.SaveCalls);
        Assert.Equal(DwgVersion.AC1032, call.Request.Version);
        Assert.Equal(Strings.Format("status.savedUpgraded", ("version", Strings.Get("version.AC1032"))), h.Vm.StatusMessage);
        Assert.Equal(Strings.Get("version.AC1032"), d.VersionText); // 상태 표시줄 형식 갱신(AC-108)

        // 이후 저장은 선택 창 없이 같은 형식.
        Edit(h);
        await h.Vm.SaveCommand.ExecuteAsync(null);
        Assert.Single(h.Dialogs.SaveVersions);
        Assert.Equal(2, h.Files.SaveCalls.Count);
        Assert.Equal(DwgVersion.AC1032, h.Files.SaveCalls[1].Request.Version);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-107")]
    public async Task S7_AC107_VersionChoiceCancel_DoesNothing_StillDirty()
    {
        using var h = await OpenedAsync(DwgVersion.AC1015);
        h.Dialogs.OnSaveVersion = _ => SaveVersionAction.Cancel;
        await h.Vm.SaveCommand.ExecuteAsync(null);
        Assert.Empty(h.Files.SaveCalls);
        Assert.True(h.Vm.Drawing!.IsDirty);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-107")]
    public async Task S7_AC107_VersionChoiceSaveAs_PicksPath_SavesChosenVersion_NoSecondVersionDialog()
    {
        using var h = await OpenedAsync(DwgVersion.AC1018);
        h.Dialogs.OnSaveVersion = m =>
        {
            m.Selected = DwgVersion.AC1024;
            return SaveVersionAction.SaveAs;
        };
        var target = Path.Combine(h.Root, "도면", "다른이름.dwg");
        h.FileDialog.NextSave = target;
        await h.Vm.SaveCommand.ExecuteAsync(null);
        Assert.Single(h.Dialogs.SaveVersions);
        var call = Assert.Single(h.Files.SaveCalls);
        Assert.Equal(target, call.Path);
        Assert.Equal(DwgVersion.AC1024, call.Request.Version);
        Assert.True(call.Request.IsSaveAs);
        Assert.Equal("다른이름.dwg", h.Vm.Drawing!.FileName); // 제목·현재 파일이 새 경로로(AC-82)
        Assert.Contains("다른이름.dwg", h.Window.Title);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-82")]
    public async Task S7_AC82_SaveAs_FromAc1021Plus_NoVersionDialog_AddsDwgExtension_UpdatesRecent()
    {
        using var h = await OpenedAsync(DwgVersion.AC1021);
        h.FileDialog.NextSave = Path.Combine(h.Root, "도면", "복사본");
        await h.Vm.SaveAsCommand.ExecuteAsync(null);
        Assert.Empty(h.Dialogs.SaveVersions);
        var call = Assert.Single(h.Files.SaveCalls);
        Assert.EndsWith("복사본.dwg", call.Path, StringComparison.Ordinal);
        Assert.Equal(DwgVersion.AC1021, call.Request.Version);
        Assert.Contains(h.Vm.RecentFiles, r => r.Path == call.Path);

        h.FileDialog.NextSave = null; // 경로 선택 취소
        await h.Vm.SaveAsCommand.ExecuteAsync(null);
        Assert.Single(h.Files.SaveCalls);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-82")]
    public async Task S7_AC82_SaveAs_FromAc1015_ChoosesPathThenVersionDialogSaveAsVariant_CancelDropsPath()
    {
        using var h = await OpenedAsync(DwgVersion.AC1015);
        h.FileDialog.NextSave = Path.Combine(h.Root, "도면", "신규.dwg");
        h.Dialogs.OnSaveVersion = _ => SaveVersionAction.Cancel;
        await h.Vm.SaveAsCommand.ExecuteAsync(null);
        var dialog = Assert.Single(h.Dialogs.SaveVersions);
        Assert.False(dialog.IsOverwriteVariant);
        Assert.Equal(Strings.Get("save.originalUntouchedNote"), dialog.BackupNote);
        Assert.Empty(h.Files.SaveCalls);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-81")]
    public async Task S7_AC81_LossWarning_ThreeWay_SaveAnywayCancelSaveAs()
    {
        using var h = await OpenedAsync();
        h.Files.OnSave = (_, r) => r.LossWarningAccepted || r.IsSaveAs ? new SaveResult.Success(r.TargetPath, r.Version, true, 0) : new SaveResult.NeedsConfirmation(12);

        // 취소
        h.Dialogs.Answer = m => m.AutomationId == "S7.LossWarning" ? "cancel" : m.Buttons.First(b => b.IsDefault).Id;
        await h.Vm.SaveCommand.ExecuteAsync(null);
        var warn = Assert.Single(h.Dialogs.Messages, m => m.AutomationId == "S7.LossWarning");
        Assert.Equal(Strings.Format("confirm.lossOnSave", ("n", 12)), warn.Lines[0]);
        Assert.Equal("saveAs", warn.Buttons.Single(b => b.IsDefault).Id); // 가장 안전한 쪽이 기본
        Assert.Equal(["S7.LossWarning.SaveAs", "S7.LossWarning.SaveAnyway", "S7.LossWarning.Cancel"], warn.Buttons.Select(b => b.AutomationId));
        Assert.True(h.Vm.Drawing!.IsDirty);

        // 그래도 저장
        h.Dialogs.Answer = m => m.AutomationId == "S7.LossWarning" ? "saveAnyway" : m.Buttons.First(b => b.IsDefault).Id;
        await h.Vm.SaveCommand.ExecuteAsync(null);
        Assert.Equal(3, h.Files.SaveCalls.Count); // 취소 호출 1 + 확인 요청 1 + 수락 후 저장 1
        Assert.True(h.Files.SaveCalls[^1].Request.LossWarningAccepted);
        Assert.False(h.Vm.Drawing!.IsDirty);
        Assert.Equal(Strings.Format("status.savedWithBackup", ("fileName", "저장.dwg")), h.Vm.StatusMessage);

        // 같은 세션에서 건수가 늘지 않으면 다시 묻지 않는다.
        var asked = h.Dialogs.Messages.Count(m => m.AutomationId == "S7.LossWarning");
        Edit(h);
        await h.Vm.SaveCommand.ExecuteAsync(null);
        Assert.Equal(asked, h.Dialogs.Messages.Count(m => m.AutomationId == "S7.LossWarning"));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-81")]
    public async Task S7_AC81_LossWarning_SaveAsChoice_PicksPathAndSavesAsNewFile()
    {
        using var h = await OpenedAsync();
        h.Files.OnSave = (_, r) => r.LossWarningAccepted || r.IsSaveAs ? new SaveResult.Success(r.TargetPath, r.Version, false, 0) : new SaveResult.NeedsConfirmation(3);
        h.Dialogs.Answer = m => m.AutomationId == "S7.LossWarning" ? "saveAs" : m.Buttons.First(b => b.IsDefault).Id;
        h.FileDialog.NextSave = Path.Combine(h.Root, "도면", "손실없음.dwg");
        await h.Vm.SaveCommand.ExecuteAsync(null);
        Assert.True(h.Files.SaveCalls[^1].Request.IsSaveAs);
        Assert.False(h.Files.SaveCalls[^1].Request.LossWarningAccepted);
        Assert.Equal("손실없음.dwg", h.Vm.Drawing!.FileName);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-79")]
    public async Task S7_AC79_SaveTargetReadOnly_OffersSaveAs_SaveFailed_ShowsErrorAndStaysDirty()
    {
        using var h = await OpenedAsync();
        h.Files.OnSave = (_, r) => r.IsSaveAs ? new SaveResult.Success(r.TargetPath, r.Version, false, 0) : new SaveResult.Failure(ErrorCode.SaveTargetReadOnly);
        h.FileDialog.NextSave = Path.Combine(h.Root, "도면", "권한없음.dwg");
        await h.Vm.SaveCommand.ExecuteAsync(null);
        var dlg = Assert.Single(h.Dialogs.Messages, m => m.AutomationId == "S3.Error.SaveTargetReadOnly");
        Assert.Contains(Strings.Get("error.SaveTargetReadOnly"), dlg.Lines);
        Assert.Equal("saveAs", dlg.Buttons.Single(b => b.IsDefault).Id);
        Assert.Equal("권한없음.dwg", h.Vm.Drawing!.FileName); // 기본 버튼 = 다른 이름으로 저장 → 성공

        h.Files.OnSave = (_, _) => new SaveResult.Failure(ErrorCode.SaveFailed);
        Edit(h);
        await h.Vm.SaveCommand.ExecuteAsync(null);
        var failed = Assert.Single(h.Dialogs.Messages, m => m.AutomationId == "S3.Error.SaveFailed");
        Assert.Equal(Strings.Get("error.SaveFailed.title"), failed.Title);
        Assert.True(h.Vm.Drawing.IsDirty);
        Assert.DoesNotContain(failed.Lines, l => l.Contains("Exception", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-79")]
    [Trait("AC", "AC-112")]
    public async Task S7_AC79_SessionCorrupted_BlocksEditAndSave_ShowsBadgeAndTitle_DialogOnlyOnce()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Files.OnSave = (_, _) => new SaveResult.Failure(ErrorCode.SessionCorrupted);
        await h.Vm.SaveCommand.ExecuteAsync(null);
        var dlg = Assert.Single(h.Dialogs.Messages, m => m.AutomationId == "S7.SessionCorrupted");
        Assert.Equal("keep", dlg.Buttons.Single(b => b.IsDefault).Id);
        Assert.Equal(["S7.SessionCorrupted.CloseAndReopen", "S7.SessionCorrupted.KeepViewing"], dlg.Buttons.Select(b => b.AutomationId));
        Assert.True(d.IsSaveBlocked);
        Harness.Pump();
        Assert.Contains(Strings.Get("title.saveBlockedSuffix"), h.Window.Title);
        Assert.StartsWith("*", h.Window.Title); // * 는 유지
        Assert.True(h.IsEffectivelyVisible("S4.Status.SaveBlocked"));
        Assert.False(h.Vm.IsEditEnabled);
        Assert.False(h.Find<Avalonia.Controls.Button>("S4.Toolbar.Save").IsEnabled);
        Assert.False(h.Find<Avalonia.Controls.Button>("S4.EditBar.Move").IsEnabled);
        Assert.StartsWith(Strings.Get("tip.saveBlocked"), (string)Avalonia.Controls.ToolTip.GetTip(h.Find<Avalonia.Controls.Button>("S4.EditBar.Move"))!, StringComparison.Ordinal);

        // 이후 저장·편집 단축키는 상태 표시줄 메시지만(반복 모달 방지).
        var calls = h.Files.SaveCalls.Count;
        await h.Vm.SaveCommand.ExecuteAsync(null);
        h.Vm.StartEditCommand.Execute("Line");
        Assert.Equal(calls, h.Files.SaveCalls.Count);
        Assert.Single(h.Dialogs.Messages, m => m.AutomationId == "S7.SessionCorrupted");
        Assert.False(d.Edit.IsActive);
        Assert.Equal(Strings.Get("status.corruptedSaveBlocked"), h.Vm.StatusMessage);

        // 배지를 누르면 안내를 다시 연다.
        await h.Vm.ShowSaveBlockedCommand.ExecuteAsync(null);
        Assert.Equal(2, h.Dialogs.Messages.Count(m => m.AutomationId == "S7.SessionCorrupted"));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-79")]
    [Trait("AC", "AC-77")]
    public async Task S7_AC79_SessionCorrupted_CloseUsesDiscardDialog_NotSavePrompt_CancelKeepsDrawing()
    {
        using var h = await OpenedAsync();
        h.Files.OnSave = (_, _) => new SaveResult.Failure(ErrorCode.SessionCorrupted);
        await h.Vm.SaveCommand.ExecuteAsync(null);
        await h.Vm.CloseDrawingCommand.ExecuteAsync(null); // 기본 = 취소
        Assert.NotNull(h.Vm.Drawing);
        var dlg = Assert.Single(h.Dialogs.Messages, m => m.AutomationId == "S7.DiscardCorrupted");
        Assert.Equal(["S7.DiscardCorrupted.Discard", "S7.DiscardCorrupted.Cancel"], dlg.Buttons.Select(b => b.AutomationId));
        Assert.DoesNotContain(h.Dialogs.Messages, m => m.AutomationId == "S7.Unsaved");

        h.Dialogs.Answer = m => m.AutomationId == "S7.DiscardCorrupted" ? "discard" : m.Buttons.First(b => b.IsDefault).Id;
        await h.Vm.CloseDrawingCommand.ExecuteAsync(null);
        Assert.Null(h.Vm.Drawing);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-79")]
    public async Task S7_AC79_SessionCorrupted_CloseAndReopen_ReopensSamePath()
    {
        using var h = await OpenedAsync();
        h.Files.OnSave = (_, _) => new SaveResult.Failure(ErrorCode.SessionCorrupted);
        h.Dialogs.Answer = m => m.AutomationId == "S7.SessionCorrupted" ? "reopen" : m.Buttons.First(b => b.IsDefault).Id;
        var opened = h.Files.Opened.Count;
        await h.Vm.SaveCommand.ExecuteAsync(null);
        Assert.Equal(opened + 1, h.Files.Opened.Count);
        Assert.NotNull(h.Vm.Drawing);
        Assert.False(h.Vm.Drawing!.IsSaveBlocked);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-77")]
    public async Task S7_AC77_UnsavedConfirm_OnClose_SaveDontSaveCancel()
    {
        using var h = await OpenedAsync();
        // 취소
        h.Dialogs.Answer = m => m.AutomationId == "S7.Unsaved" ? "cancel" : m.Buttons.First(b => b.IsDefault).Id;
        await h.Vm.CloseDrawingCommand.ExecuteAsync(null);
        Assert.NotNull(h.Vm.Drawing);
        var dlg = Assert.Single(h.Dialogs.Messages, m => m.AutomationId == "S7.Unsaved");
        Assert.Equal("save", dlg.Buttons.Single(b => b.IsDefault).Id);
        Assert.Contains("저장.dwg", dlg.Lines[0], StringComparison.Ordinal);

        // 저장 안 함
        h.Dialogs.Answer = m => m.AutomationId == "S7.Unsaved" ? "discard" : m.Buttons.First(b => b.IsDefault).Id;
        await h.Vm.CloseDrawingCommand.ExecuteAsync(null);
        Assert.Null(h.Vm.Drawing);
        Assert.Empty(h.Files.SaveCalls);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-77")]
    public async Task S7_AC77_UnsavedConfirm_SaveThenClose_AndSaveFailureStopsTheAction()
    {
        using var h = await OpenedAsync();
        await h.Vm.CloseDrawingCommand.ExecuteAsync(null); // 기본 = 저장
        Assert.Single(h.Files.SaveCalls);
        Assert.Null(h.Vm.Drawing);

        using var h2 = await OpenedAsync();
        h2.Files.OnSave = (_, _) => new SaveResult.Failure(ErrorCode.SaveFailed);
        await h2.Vm.CloseDrawingCommand.ExecuteAsync(null);
        Assert.NotNull(h2.Vm.Drawing); // 저장 실패 → 닫기도 멈춘다.
    }

    [AvaloniaFact]
    [Trait("AC", "AC-77")]
    [Trait("AC", "AC-7")]
    public async Task S7_AC77_UnsavedConfirm_OnOpeningAnotherFile_AndNotWhenClean()
    {
        using var h = await OpenedAsync();
        var other = h.OpenFake("다른.dwg", Sample.Doc(Sample.TwelveKinds()));
        h.Dialogs.Answer = m => m.AutomationId == "S7.Unsaved" ? "cancel" : m.Buttons.First(b => b.IsDefault).Id;
        await h.Vm.OpenPathAsync(other);
        Assert.Equal("저장.dwg", h.Vm.Drawing!.FileName);

        h.Dialogs.Answer = m => m.AutomationId == "S7.Unsaved" ? "discard" : m.Buttons.First(b => b.IsDefault).Id;
        await h.Vm.OpenPathAsync(other);
        Assert.Equal("다른.dwg", h.Vm.Drawing!.FileName);

        var asked = h.Dialogs.Messages.Count(m => m.AutomationId == "S7.Unsaved");
        await h.Vm.CloseDrawingCommand.ExecuteAsync(null); // 깨끗한 도면은 확인 없음
        Assert.Equal(asked, h.Dialogs.Messages.Count(m => m.AutomationId == "S7.Unsaved"));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-77")]
    public async Task S7_AC77_WindowClose_AsksOnlyWhenDirtyAndEditable()
    {
        using var h = await OpenedAsync();
        Assert.True(h.Vm.NeedsExitConfirm);
        h.Dialogs.Answer = m => m.AutomationId == "S7.Unsaved" ? "cancel" : m.Buttons.First(b => b.IsDefault).Id;
        Assert.False(await h.Vm.ConfirmExitAsync());
        h.Dialogs.Answer = m => m.AutomationId == "S7.Unsaved" ? "discard" : m.Buttons.First(b => b.IsDefault).Id;
        Assert.True(await h.Vm.ConfirmExitAsync());
    }

    [AvaloniaFact]
    [Trait("AC", "AC-91")]
    public async Task S7_AC91_HandleRemapAfterSave_KeepsSelection_RereadsPropertyPanel()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Vm.StartEditCommand.Execute("Line");
        d.Edit.SubmitPoint(new Point2(0, 100));
        d.Edit.SubmitPoint(new Point2(10, 100));
        d.Edit.Enter();
        var temp = d.Model.ModelSpace.OfType<LineEntity>().Single(l => l.Handle.IsTemporary).Handle;
        d.Session.Selection.Set([temp]);
        d.Properties.Refresh(d.Session.Selection.Handles);
        Assert.Equal(Strings.Get("label.handle.pending"), d.Properties.Rows.Single(r => r.ValueAutomationId == "S4.Props.Handle").Value);

        var real = new Handle(0x7777);
        h.Files.OnSave = (doc, r) =>
        {
            doc.Edit.ApplyHandleRemap(new Dictionary<Handle, Handle> { [temp] = real });
            return new SaveResult.Success(r.TargetPath, r.Version, false, 1);
        };
        await h.Vm.SaveCommand.ExecuteAsync(null);
        Assert.Contains(real, d.Session.Selection.Handles);
        Assert.DoesNotContain(temp, d.Session.Selection.Handles);
        Assert.Equal(real.ToString(), d.Properties.Rows.Single(r => r.ValueAutomationId == "S4.Props.Handle").Value);
        Assert.Contains(d.Display.Items, i => i.Handle == real);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-78")]
    [Trait("AC", "AC-108")]
    public async Task S7_AC78_SaveVersionDialogViewModel_ListsWritableOnly_HidesBackupNoteWhenAlreadyBackedUp()
    {
        var vm = new SaveVersionViewModel(DwgVersion.AC1018, "원본.dwg", true, false, [DwgVersion.AC1015, DwgVersion.AC1018, DwgVersion.AC1021, DwgVersion.AC1032], DwgVersion.AC1032);
        Assert.Equal(["AC1032", "AC1021"], vm.Items.Select(i => i.Code));
        Assert.Null(vm.BackupNote);
        Assert.Contains("원본.dwg", vm.OriginalFormat, StringComparison.Ordinal);
        Assert.Equal(Strings.Get("save.legacyNote"), vm.LegacyNote);
        await Task.CompletedTask;
    }

    [AvaloniaFact]
    [Trait("S", "S-7")]
    [Trait("AC", "AC-86")]
    public async Task S7_B1_WhileSaving_EditUndoRedoSelectionAndCloseAreIgnored_AndNothingIsLostAfterwards()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var gate = new TaskCompletionSource();
        h.Files.SaveGate = () => gate.Task;
        var undoBefore = d.Session.Stack.UndoCount;
        var selectionBefore = d.Session.Selection.Handles.ToList();
        var pendingBefore = d.Session.PendingSaveHandles.ToList();

        var save = h.Vm.SaveCommand.ExecuteAsync(null);

        Assert.True(d.IsSaving);
        Assert.False(d.IsEditAllowed);
        Assert.False(d.CanUndo);
        Assert.False(d.Undo());
        Assert.False(d.Redo());
        Assert.False(d.DeleteSelection());
        Assert.False(d.MoveSelectionToLayer("0"));
        Assert.False(d.SetCurrentLayer("0"));
        Assert.False(d.RequestTextEdit());
        d.Escape();
        d.SelectAll();
        d.Click(new Point2(500, 500), shift: false);
        d.SelectRectangle(new Point2(-1000, -1000), new Point2(1000, 1000), shift: false);
        h.Vm.StartEditCommand.Execute("Move");
        Assert.False(d.Edit.IsActive);
        await h.Vm.CloseDrawingCommand.ExecuteAsync(null); // 닫기 무시
        Assert.NotNull(h.Vm.Drawing);
        Assert.True(h.Vm.NeedsExitConfirm);
        Assert.False(await h.Vm.ConfirmExitAsync());
        Assert.Equal(undoBefore, d.Session.Stack.UndoCount);
        Assert.Equal(0, d.Session.Stack.RedoCount);
        Assert.Equal(selectionBefore, d.Session.Selection.Handles.ToList());
        Assert.Equal(pendingBefore.Count, d.Session.PendingSaveHandles.Count);

        gate.SetResult();
        await save;

        Assert.False(d.IsSaving);
        Assert.False(d.IsDirty);
        Assert.Equal(undoBefore, d.Session.Stack.UndoCount); // 저장 중 편집 기록이 섞이지 않는다
        Assert.True(d.Session.Stack.CanUndo);
        Assert.True(d.IsEditAllowed);
        Assert.True(d.Undo());
        Assert.True(d.IsDirty);
    }

    [AvaloniaFact]
    [Trait("S", "S-7")]
    [Trait("AC", "AC-91")]
    public async Task S7_B1_SaveResultIsAppliedOnTheUiThread_EvenWhenTheWriteFinishesOnAnotherThread()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var uiThread = Environment.CurrentManagedThreadId;
        var applied = new List<int>();
        d.Dirtied += (_, _) => applied.Add(Environment.CurrentManagedThreadId);
        d.Session.Selection.Changed += (_, _) => applied.Add(Environment.CurrentManagedThreadId);
        h.Files.SaveGate = () => Task.Run(() => Thread.Sleep(20));
        h.Files.OnSave = (doc, r) =>
        {
            doc.Edit.Selection.Set([Sample.H(2)]); // 저장 결과 반영 때 선택·속성 패널이 갱신되는 경우
            return new SaveResult.Success(r.TargetPath, r.Version, false, 0);
        };

        await h.Vm.SaveCommand.ExecuteAsync(null);

        Assert.NotEmpty(applied);
        Assert.All(applied, id => Assert.Equal(uiThread, id));
        Assert.False(d.IsSaving);
        Assert.False(d.IsDirty);
    }

    [AvaloniaFact]
    [Trait("S", "S-7")]
    [Trait("AC", "AC-79")]
    public async Task S7_B1_R3_AfterAFailedSave_InputIsAllowedAgain_AndTheSameDocumentCanBeSavedAgain()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var attempts = 0;
        h.Files.OnSave = (_, r) => ++attempts == 1 ? new SaveResult.Failure(ErrorCode.SaveFailed) : new SaveResult.Success(r.TargetPath, r.Version, false, 0);
        h.Dialogs.Answer = m => m.Buttons.First(b => b.IsDefault).Id;

        await h.Vm.SaveCommand.ExecuteAsync(null);

        Assert.False(d.IsSaving);
        Assert.True(d.IsEditAllowed);
        Assert.True(d.IsDirty);
        Assert.True(d.Undo());
        Assert.True(d.Redo());

        await h.Vm.SaveCommand.ExecuteAsync(null);

        Assert.Equal(2, attempts);
        Assert.False(d.IsDirty);
    }
}
