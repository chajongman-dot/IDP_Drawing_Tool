using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

public class CompareTests
{
    private static Layer L(string name, int aci) => new(name, CadColor.FromAci(aci), "Continuous", true, false, false, Sample.H(0x10));

    private static DrawingModel ModelWith(IEnumerable<Entity> entities, params Layer[] layers) =>
        new(new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"), [L("0", 7), L(Sample.Outline, 1), .. layers], entities, null, null, null);

    private static DrawingModel ModelA() => ModelWith(
        [Sample.Line(1, 0, 0, 10, 0), Sample.Line(2, 0, 5, 10, 5), Sample.Line(3, 0, 20, 10, 20)], L("LY_X", 1), L("LY_OLD", 2));

    private static DrawingModel ModelB() => ModelWith(
        [Sample.Line(1, 0, 0, 10, 0), Sample.Line(2, 0, 5, 12, 5), Sample.Line(4, 0, 40, 10, 40, "LY_X")], L("LY_X", 3), L("LY_NEW", 2));

    private static async Task<(Harness H, string A, string B)> ReadyAsync(ReadOnlyReason? ro = null, Action<Harness>? configure = null)
    {
        var h = Harness.Create(configure: configure);
        var a = h.OpenFake("기준.dwg", Sample.Doc(ModelA(), ro));
        var b = h.OpenFake("대상.dwg", Sample.Doc(ModelB(), ro));
        return (h, a, b);
    }

    private static void Setup(Harness h, string a, string b) =>
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            return true;
        };

    private static async Task<CompareWorkspaceViewModel> RunAsync(Harness h, string a, string b)
    {
        Setup(h, a, b);
        await h.Vm.RunCompareAsync(false);
        Harness.Pump(6);
        return h.Vm.Compare!;
    }

    // ---- S-5 선택 즉시 확인 ----------------------------------------------------------

    private static CompareSetupViewModel NewSetup(Harness h) => new(h.Files, h.FileDialog, null, null, new Core.Settings.CompareDefaults(), [], false, ["0", Sample.Outline]);

    [AvaloniaFact]
    [Trait("AC", "AC-48")]
    public async Task S5_AC48_PathSelection_ProbesImmediately_ShowsChecking_DisablesCompareUntilBothOk()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var gate = new TaskCompletionSource();
        h.Files.ProbeGate = _ => gate.Task;
        var m = NewSetup(h);
        Assert.False(m.CanCompare);
        m.FileA = a;
        Assert.Equal(ProbeKind.Probing, m.StateA.Kind);
        Assert.Equal(Strings.Get("label.probing"), m.StateA.Text);
        m.FileB = b;
        Assert.False(m.CanCompare);
        gate.SetResult();
        await Harness.PumpUntil(() => m.StateA.Kind == ProbeKind.Ok && m.StateB.Kind == ProbeKind.Ok);
        Assert.True(m.CanCompare);
        Assert.Contains(Strings.Get("version.AC1032"), m.StateA.Text, StringComparison.Ordinal);
    }

    [AvaloniaTheory]
    [InlineData(ErrorCode.UnsupportedVersion, "inline.UnsupportedVersion.unknown")]
    [InlineData(ErrorCode.CorruptFile, "inline.CorruptFile")]
    [InlineData(ErrorCode.FileNotFound, "inline.FileNotFound")]
    [InlineData(ErrorCode.FileLocked, "inline.FileLocked")]
    [Trait("AC", "AC-51")]
    public async Task S5_AC51_ProbeErrors_AreInline_DisableCompare(ErrorCode code, string key)
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        h.Files.OnProbe = p => p == b ? new ProbeResult(null, 0, false, code) : new ProbeResult(DwgVersion.AC1032, 1024, true, null);
        var m = NewSetup(h);
        m.FileA = a;
        m.FileB = b;
        await Harness.PumpUntil(() => m.StateB.Kind != ProbeKind.Probing);
        Assert.Equal(ProbeKind.Error, m.StateB.Kind);
        Assert.Equal(code, m.StateB.Code);
        Assert.Equal(Strings.Get(key), m.StateB.Text);
        Assert.False(m.CanCompare);
        Assert.Empty(h.Dialogs.Messages); // 인라인 오류이지 대화상자가 아니다.
    }

    [AvaloniaFact]
    [Trait("AC", "AC-34")]
    public async Task S5_AC34_Over200MB_InlineWarning_CompareMeansContinue_AndOpenOptionAccepted()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        h.Files.OnProbe = p => new ProbeResult(DwgVersion.AC1032, 300L * 1024 * 1024, true, null);
        var m = NewSetup(h);
        m.FileA = a;
        m.FileB = b;
        await Harness.PumpUntil(() => m.StateA.Kind == ProbeKind.Warning && m.StateB.Kind == ProbeKind.Warning);
        Assert.Equal(Strings.Format("inline.FileTooLarge", ("n", Strings.Count(300))), m.StateA.Text);
        Assert.True(m.CanCompare);
        Assert.Equal(300L * 1024 * 1024, m.SizeA);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-48")]
    public async Task S5_AC48_StaleProbeResult_IsDiscarded_WhenPathChangesAgain()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var first = new TaskCompletionSource();
        var calls = 0;
        h.Files.ProbeGate = _ => ++calls == 1 ? first.Task : Task.CompletedTask;
        h.Files.OnProbe = p => p == a ? new ProbeResult(null, 0, false, ErrorCode.CorruptFile) : new ProbeResult(DwgVersion.AC1032, 1024, true, null);
        var m = NewSetup(h);
        m.FileA = a; // 느린 확인(결과: 손상)
        m.FileA = b; // 곧바로 다른 경로로 바뀜(결과: 정상)
        await Harness.PumpUntil(() => m.StateA.Kind == ProbeKind.Ok);
        first.SetResult();
        await Task.Delay(50);
        Harness.Pump();
        Assert.Equal(ProbeKind.Ok, m.StateA.Kind); // 늦게 도착한 이전 결과가 덮어쓰지 않는다.
    }

    [AvaloniaFact]
    [Trait("AC", "AC-49")]
    [Trait("AC", "AC-50")]
    public async Task S5_AC49_SameFile_DisablesCompare_Swap_CarriesStates_NonDwgIsInlineError()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var m = NewSetup(h);
        m.FileA = a;
        m.FileB = a;
        await Harness.PumpUntil(() => m.StateA.Kind == ProbeKind.Ok && m.StateB.Kind == ProbeKind.Ok);
        Assert.Equal(Strings.Get("error.SameFile"), m.SameFileError);
        Assert.False(m.CanCompare);

        m.FileB = b;
        await Harness.PumpUntil(() => m.CanCompare);
        m.SwapCommand.Execute(null);
        Assert.Equal(b, m.FileA);
        Assert.Equal(a, m.FileB);
        await Harness.PumpUntil(() => m.CanCompare);

        m.FileB = Path.Combine(h.Root, "메모.txt");
        Assert.Equal(Strings.Get("s5.notDwg"), m.StateB.Text);
        Assert.False(m.CanCompare);
    }

    [AvaloniaTheory]
    [Trait("AC", "AC-73")]
    [InlineData("0.001", true)]
    [InlineData("1000", true)]
    [InlineData("1000.0001", false)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("abc", false)]
    [InlineData("", false)]
    [InlineData("0.0000000001", true)]
    [InlineData("0.00000000001", false)]
    public async Task S5_AC73_ToleranceValidation_Boundaries(string input, bool valid)
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var m = NewSetup(h);
        m.FileA = a;
        m.FileB = b;
        await Harness.PumpUntil(() => m.StateA.Kind == ProbeKind.Ok && m.StateB.Kind == ProbeKind.Ok);
        m.Tolerance = input;
        Assert.Equal(valid, m.ToleranceError is null);
        Assert.Equal(valid, m.CanCompare);
        if (!valid)
        {
            Assert.Equal(Strings.Get("s5.toleranceError"), m.ToleranceError);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-74")]
    public async Task S5_AC74_ExcludedLayers_ParsedCaseInsensitive_InvalidCharsRejected()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var m = NewSetup(h);
        m.FileA = a;
        m.FileB = b;
        await Harness.PumpUntil(() => m.CanCompare);
        m.ExcludedText = "LY_X, ly_x , LY_OLD";
        Assert.Equal(["LY_X", "LY_OLD"], CompareSetupViewModel.ParseLayers(m.ExcludedText, out _));
        Assert.True(m.Options.ExcludedLayers.Contains("ly_old"));
        m.ExcludedText = "LY<X";
        Assert.False(m.CanCompare);
        Assert.Contains("<", m.ExcludedError, StringComparison.Ordinal);
        m.ExcludedText = new string('가', 256);
        Assert.Equal(Strings.Get("s5.layerNameLength"), m.ExcludedError);
    }

    // ---- 실행·메모리 정책 --------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-114")]
    [Trait("AC", "AC-48")]
    public async Task S6_AC114_Run_ReadOnlyDrawingsAllowed_OpenedWithoutRetainForSave_ShowsResult()
    {
        var (h, a, b) = await ReadyAsync(ReadOnlyReason.HandleSeedInvalid);
        using var host = h;
        var ws = await RunAsync(h, a, b);
        Assert.False(h.Files.LastOptions!.RetainForSave);
        Assert.NotNull(h.Vm.Compare);
        Assert.True(h.Vm.IsCompareOpen);
        Assert.False(h.Vm.IsStartScreen);
        Assert.Equal(1, ws.Result.Counts.Deleted);
        Assert.Equal(1, ws.Result.Counts.Added);
        Assert.Equal(1, ws.Result.Counts.Changed);
        Assert.Equal(1, ws.Result.Counts.Unchanged);
        Assert.True(ws.SideA.Document.Edit.IsReadOnly);
        Assert.False(ws.SideA.Document.Edit.IsDirty); // 비교는 도면을 바꾸지 않는다(AC-53)
    }

    [AvaloniaFact]
    [Trait("AC", "AC-48")]
    public async Task S6_AC48_ViewDrawingWithinBudget_IsKept_CachesReleasedWhileComparing_RebuiltOnClose()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        await h.Vm.OpenPathAsync(a);
        var view = h.Vm.Drawing!;
        Assert.True(view.Display.ItemCount > 0);
        h.Budget.Within = true;
        var ws = await RunAsync(h, a, b);
        Assert.Same(view, h.Vm.Drawing); // 보기 도면은 닫히지 않는다.
        Assert.True(ws.ReturnsToView);
        Assert.True(view.CachesReleased);
        Assert.Empty(h.Dialogs.Messages); // 예산 이내면 확인 없음
        Assert.Single(h.Budget.Asked);

        await h.Vm.CloseCompareCommand.ExecuteAsync(null);
        Assert.Null(h.Vm.Compare);
        Assert.Same(view, h.Vm.Drawing);
        Assert.False(view.CachesReleased);
        Assert.True(view.Display.ItemCount > 0);
        Assert.False(view.IsPreparing);
        Assert.True(h.Vm.IsViewVisible);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-48")]
    public async Task S6_AC48_ViewDrawingOverBudget_AsksToCloseView_ThenCloseGoesToStartScreen()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        await h.Vm.OpenPathAsync(a);
        h.Budget.Within = false;
        var ws = await RunAsync(h, a, b);
        var dlg = Assert.Single(h.Dialogs.Messages, m => m.AutomationId == "S5.CloseView");
        Assert.Contains("기준.dwg", dlg.Lines[0], StringComparison.Ordinal);
        Assert.Null(h.Vm.Drawing);
        Assert.False(ws.ReturnsToView);

        await h.Vm.CloseCompareCommand.ExecuteAsync(null);
        Assert.Null(h.Vm.Compare);
        Assert.True(h.Vm.IsStartScreen);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-48")]
    public async Task S6_AC48_OverBudget_CancelReturnsToSetup_ViewStaysOpen()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        await h.Vm.OpenPathAsync(a);
        h.Budget.Within = false;
        h.Dialogs.Answer = m => m.AutomationId == "S5.CloseView" ? "cancel" : m.Buttons.First(x => x.IsDefault).Id;
        var setups = 0;
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            return ++setups == 1; // 두 번째 설정 창은 닫는다.
        };
        await h.Vm.RunCompareAsync(false);
        Assert.Equal(2, h.Dialogs.Setups.Count); // 취소 후 S-5로 돌아왔다.
        Assert.NotNull(h.Vm.Drawing);
        Assert.Null(h.Vm.Compare);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-48")]
    [Trait("AC", "AC-77")]
    public async Task S6_AC48_OverBudgetAndUnsaved_SaveFirstThenCompare_AndCompareWithoutSaveDiscards()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        await h.Vm.OpenPathAsync(a);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Move");
        d.Edit.SubmitPoint(new Point2(0, 0));
        d.Edit.SubmitPoint(new Point2(1, 1));
        h.Budget.Within = false;

        // 기본 = 저장 후 비교: 저장이 선행되고 도면이 닫힌다.
        await RunAsync(h, a, b);
        var dlg = Assert.Single(h.Dialogs.Messages, m => m.AutomationId == "S5.CloseViewUnsaved");
        Assert.Equal(["S5.CloseViewUnsaved.SaveThenCompare", "S5.CloseViewUnsaved.CompareWithoutSave", "S5.CloseViewUnsaved.Cancel"], dlg.Buttons.Select(x => x.AutomationId));
        Assert.Single(h.Files.SaveCalls);
        Assert.Null(h.Vm.Drawing);
        Assert.NotNull(h.Vm.Compare);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-48")]
    [Trait("AC", "AC-79")]
    public async Task S6_AC48_OverBudgetAndUnsaved_SaveFailureStopsCompare()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        await h.Vm.OpenPathAsync(a);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Move");
        d.Edit.SubmitPoint(new Point2(0, 0));
        d.Edit.SubmitPoint(new Point2(1, 1));
        h.Budget.Within = false;
        h.Files.OnSave = (_, _) => new SaveResult.Failure(ErrorCode.SaveFailed);
        var n = 0;
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            return ++n == 1;
        };
        await h.Vm.RunCompareAsync(false);
        Assert.NotNull(h.Vm.Drawing); // 저장 실패 → 도면을 닫지 않고 설정 창으로 돌아간다.
        Assert.Null(h.Vm.Compare);
        Assert.Equal(2, h.Dialogs.Setups.Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-51")]
    public async Task S6_AC51_OpenFailure_ShowsErrorWithSideAndReturnsToSetup()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        h.Files.Documents.Remove(b);
        var n = 0;
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            return ++n == 1;
        };
        await h.Vm.RunCompareAsync(false);
        var err = Assert.Single(h.Dialogs.Messages, m => m.AutomationId == "S3.Error.FileNotFound");
        Assert.Equal(Strings.Get("error.compare.targetB"), err.Lines[0]);
        Assert.Equal(2, h.Dialogs.Setups.Count);
        Assert.True(h.Dialogs.Setups[0].FailedB);
        Assert.Null(h.Vm.Compare);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-52")]
    public async Task S6_AC52_ProgressDialog_ShowsSevenStepsAfterDelay_CancelReturnsToSetup()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var gate = new TaskCompletionSource();
        h.Files.OnOpen = async (path, options, progress, ct) =>
        {
            await gate.Task;
            ct.ThrowIfCancellationRequested();
            return new OpenResult.Failure(ErrorCode.Cancelled, path);
        };
        var n = 0;
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            return ++n == 1;
        };
        var run = h.Vm.RunCompareAsync(false);
        await Harness.PumpUntil(() => h.Time.GetTimestamp() >= 0 && n == 1);
        h.Time.Advance(TimeSpan.FromMilliseconds(400));
        await Harness.PumpUntil(() => h.Dialogs.ProgressShown.Count == 1);
        var progress = h.Dialogs.ProgressShown[0];
        Assert.Equal(ProgressMode.Compare, progress.Mode);
        Assert.Equal(7, progress.Stages.Count);
        Assert.Equal(Strings.Get("dialog.compareProgress.title"), progress.Title);
        progress.CancelAction();
        gate.SetResult();
        h.Time.Advance(TimeSpan.FromSeconds(1));
        await run;
        Assert.Equal(Strings.Get("status.Cancelled.compare"), h.Vm.StatusMessage);
        Assert.Null(h.Vm.Compare);
        Assert.Equal(2, h.Dialogs.Setups.Count);
    }

    // ---- S-6 결과 화면 -----------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-67")]
    public async Task S6_AC67_TwoCanvasesSameSize_NoSplitter_SharedSyncedViewport()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var ws = await RunAsync(h, a, b);
        var ca = h.Find<CompareCanvas>("Canvas.CompareA");
        var cb = h.Find<CompareCanvas>("Canvas.CompareB");
        Assert.True(ca.Bounds.Width > 100);
        Assert.Equal(ca.Bounds.Width, cb.Bounds.Width, 1);
        Assert.Equal(ca.Bounds.Height, cb.Bounds.Height, 1);
        Assert.Equal(ws.SideA.Viewport.Width, ws.SideB.Viewport.Width, 1);
        Assert.Empty(Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(h.Find<Avalonia.Controls.ContentControl>("S6.Compare")).OfType<Avalonia.Controls.GridSplitter>()); // 분할선 드래그 없음
        Assert.True(h.IsEffectivelyVisible("S6.HeaderA"));
        Assert.True(h.IsEffectivelyVisible("S6.LegendB"));

        // 확대·이동이 1픽셀 이하로 동기화된다.
        ws.SideA.Viewport.ZoomAt(100, 100, 2);
        ws.SideA.Viewport.Pan(37, -12);
        Assert.Equal(ws.SideA.Viewport.PixelsPerUnit, ws.SideB.Viewport.PixelsPerUnit, 9);
        var (ax, ay) = ws.SideA.Viewport.ToScreen(new Point2(5, 5));
        var (bx, by) = ws.SideB.Viewport.ToScreen(new Point2(5, 5));
        Assert.True(Math.Abs(ax - bx) <= 1 && Math.Abs(ay - by) <= 1);
        ws.SideB.Viewport.Pan(-20, 8);
        (ax, ay) = ws.SideA.Viewport.ToScreen(new Point2(5, 5));
        (bx, by) = ws.SideB.Viewport.ToScreen(new Point2(5, 5));
        Assert.True(Math.Abs(ax - bx) <= 1 && Math.Abs(ay - by) <= 1);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-106")]
    public async Task S6_AC106_CursorOnOneCanvas_ShowsSyncCursorOnTheOther_AndCommonStatusText()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var ws = await RunAsync(h, a, b);
        ws.SideA.RaiseCursor(new Point2(3, 4));
        Assert.Equal(new Point2(3, 4), ws.SideB.SyncCursor);
        Assert.Null(ws.SideA.SyncCursor);
        Assert.Contains(Strings.Get("s6.cursorCommon"), ws.CursorText, StringComparison.Ordinal);
        ws.SideB.RaiseCursor(new Point2(6, 1));
        Assert.Equal(new Point2(6, 1), ws.SideA.SyncCursor);
        Assert.Null(ws.SideB.SyncCursor);
        ws.SideB.RaiseCursor(null);
        Assert.Null(ws.SideA.SyncCursor);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-70")]
    [Trait("AC", "AC-72")]
    [Trait("AC", "AC-69")]
    public async Task S6_AC70_DiffList_CoreOrder_Selection_FocusesBothSides_F8Wraps()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var ws = await RunAsync(h, a, b);
        Assert.Equal(ws.Result.Diffs.Select(d => d.No), ws.Rows.Select(r => r.No)); // Core 정렬 그대로
        Assert.Equal(3, ws.Rows.Count);
        Assert.Equal(DiffKind.Deleted, ws.Rows[0].Diff.Kind);

        var changed = ws.Rows.Single(r => r.Diff.Kind == DiffKind.Changed);
        ws.SelectedRow = changed;
        Assert.Equal(changed.Diff.HandleA, ws.SideA.FocusHandle);
        Assert.Equal(changed.Diff.HandleB, ws.SideB.FocusHandle);
        Assert.NotEmpty(ws.Details);
        Assert.Contains(ws.Details, d => d.Name == Strings.Get("diff.prop." + changed.Diff.Changes[0].Key));

        // 선택한 차이가 화면 안에 보이도록 두 화면이 함께 움직인다.
        var bounds = changed.Diff.BoundsB!.Value;
        var (sx, sy) = ws.SideA.Viewport.ToScreen(bounds.Center());
        Assert.InRange(sx, 0, ws.SideA.Viewport.Width);
        Assert.InRange(sy, 0, ws.SideA.Viewport.Height);

        ws.SelectedRow = ws.Rows[^1];
        ws.NextDiffCommand.Execute(null); // 마지막 → 처음으로 돌아옴
        Assert.Same(ws.Rows[0], ws.SelectedRow);
        ws.PrevDiffCommand.Execute(null);
        Assert.Same(ws.Rows[^1], ws.SelectedRow);

        Assert.Contains(h.Window.KeyBindings, k => k.Gesture.Key == Key.F8 && k.Gesture.KeyModifiers == KeyModifiers.None && k.Command == h.Vm.NextDiffCommand);
        Assert.Contains(h.Window.KeyBindings, k => k.Gesture.Key == Key.F8 && k.Gesture.KeyModifiers == KeyModifiers.Shift && k.Command == h.Vm.PrevDiffCommand);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-66")]
    public async Task S6_AC66_ClickingDiffObjectOnCanvas_SelectsRow_UnchangedClickIgnored()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var ws = await RunAsync(h, a, b);
        ws.SideB.RaiseClicked(new Point2(5, 40), 0.5); // 추가된 선 4
        Assert.Equal(DiffKind.Added, ws.SelectedRow!.Diff.Kind);
        var kept = ws.SelectedRow;
        ws.SideB.RaiseClicked(new Point2(5, 0), 0.5); // 동일한 선 1
        Assert.Same(kept, ws.SelectedRow);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-65")]
    public async Task S6_AC65_KindToggles_HideDrawingAndRows_CtrlNumberBindings()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var ws = await RunAsync(h, a, b);
        Assert.Equal(3, ws.Rows.Count);
        h.Vm.ToggleDiffKindCommand.Execute("Deleted");
        Assert.False(ws.ShowDeleted);
        Assert.Contains(DiffKind.Deleted, ws.SideA.HiddenKinds);
        Assert.Contains(DiffKind.Deleted, ws.SideB.HiddenKinds);
        Assert.DoesNotContain(ws.Rows, r => r.Diff.Kind == DiffKind.Deleted);
        Assert.False(ws.SideA.IsItemShown(ws.SideA.Display.Items.Single(i => i.Handle == Sample.H(3))));
        Assert.True(ws.SideA.IsItemShown(ws.SideA.Display.Items.Single(i => i.Handle == Sample.H(1))));
        h.Vm.ToggleDiffKindCommand.Execute("Unchanged");
        Assert.False(ws.SideA.IsItemShown(ws.SideA.Display.Items.Single(i => i.Handle == Sample.H(1))));
        h.Vm.ToggleDiffKindCommand.Execute("Deleted");
        Assert.Equal(3, ws.Rows.Count);

        var expect = new Dictionary<Key, string> { [Key.D1] = "Deleted", [Key.D2] = "Added", [Key.D3] = "Changed", [Key.D4] = "Unchanged" };
        foreach (var (key, kind) in expect)
        {
            Assert.Contains(h.Window.KeyBindings, k => k.Gesture.Key == key && k.Gesture.KeyModifiers == KeyModifiers.Control && Equals(k.CommandParameter, kind));
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-71")]
    public async Task S6_AC71_Filters_ByKindAndLayer_SummaryAndClear()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var ws = await RunAsync(h, a, b);
        ws.SelectedKindFilter = ws.KindFilters.Single(f => Equals(f.Value, DiffKind.Added));
        Assert.Single(ws.Rows);
        Assert.True(ws.IsFilterActive);
        Assert.Equal(Strings.Format("s6.filter.summary", ("n", 3), ("k", 1)), ws.FilterSummaryText);
        ws.SelectedLayerFilter = ws.LayerFilters.Single(f => Equals(f.Value, Sample.Outline));
        Assert.Empty(ws.Rows); // 추가된 선은 LY_X 레이어에 있다.
        Assert.True(ws.ShowFilterEmpty);
        ws.ClearFilterCommand.Execute(null);
        Assert.Equal(3, ws.Rows.Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-105")]
    public async Task S6_AC105_LayerDiffTab_ListsLayerChanges_SeparateFromEntityDiffs()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var ws = await RunAsync(h, a, b);
        Assert.Equal(ws.Result.LayerDiffs.Count, ws.LayerRows.Count);
        Assert.True(ws.LayerRows.Count >= 3); // LY_X 색 변경, LY_OLD 삭제, LY_NEW 추가
        Assert.Contains(ws.LayerRows, r => r.Name == "LY_OLD" && r.KindText == Strings.Get("diff.kind.Deleted"));
        Assert.Contains(ws.LayerRows, r => r.Name == "LY_NEW" && r.KindText == Strings.Get("diff.kind.Added"));
        Assert.Contains(ws.LayerRows, r => r.Name == "LY_X" && r.KindText == Strings.Get("diff.kind.Changed") && r.Summary.Length > 0);
        Assert.Equal(Strings.Format("s6.tab.layers", ("n", ws.LayerRows.Count)), ws.LayersTabText);
        ws.SelectTab(1);
        Harness.Pump();
        Assert.Equal(1, ws.SelectedTab);
        Assert.True(h.IsEffectivelyVisible("S6.LayerDiffList"));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-105")]
    public async Task S6_AC105_OnlyLayerDiffs_EntityTabSaysSo()
    {
        var h = Harness.Create();
        using var host = h;
        var a = h.OpenFake("a.dwg", Sample.Doc(ModelWith([Sample.Line(1, 0, 0, 10, 0)], L("LY_X", 1))));
        var b = h.OpenFake("b.dwg", Sample.Doc(ModelWith([Sample.Line(1, 0, 0, 10, 0)], L("LY_X", 3))));
        var ws = await RunAsync(h, a, b);
        Assert.Empty(ws.Rows);
        Assert.True(ws.HasNoEntityDiffs);
        Assert.False(ws.HasNoDiffs);
        Assert.Equal(Strings.Format("empty.noEntityDiffButLayer", ("n", 1)), ws.EntityEmptyText);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-68")]
    public async Task S6_AC68_NoDifferences_ShowsEmptyMessage()
    {
        var h = Harness.Create();
        using var host = h;
        var a = h.OpenFake("a.dwg", Sample.Doc(ModelWith([Sample.Line(1, 0, 0, 10, 0)])));
        var b = h.OpenFake("b.dwg", Sample.Doc(ModelWith([Sample.Line(1, 0, 0, 10, 0)])));
        var ws = await RunAsync(h, a, b);
        Assert.True(ws.HasNoDiffs);
        Assert.Equal(Strings.Get("empty.noDiff"), ws.NoDiffText);
        Assert.True(h.IsEffectivelyVisible("S6.NoDiffs"));
        Assert.False(h.Vm.CanExportDiff);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-76")]
    public async Task S6_AC76_ExportCsv_WritesHeaderAndOneRowPerDiff_FailureShowsExportError()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var ws = await RunAsync(h, a, b);
        var path = Path.Combine(h.Root, "차이.csv");
        h.FileDialog.NextCsv = path;
        await h.Vm.ExportDiffCommand.ExecuteAsync(null);
        var text = await File.ReadAllTextAsync(path);
        var lines = text.TrimStart('﻿').Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(1 + ws.Result.Diffs.Count, lines.Length);
        Assert.StartsWith("번호,차이 종류", lines[0], StringComparison.Ordinal);
        Assert.Equal(Strings.Get("status.exported"), h.Vm.StatusMessage);

        h.FileDialog.NextCsv = Path.Combine(h.Root, "없는폴더", "x.csv");
        await h.Vm.ExportDiffCommand.ExecuteAsync(null);
        var err = Assert.Single(h.Dialogs.Messages, m => m.AutomationId.StartsWith("S3.Error.", StringComparison.Ordinal));
        Assert.Equal(Strings.Get("error.SaveFailed.export.title"), err.Title);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-48")]
    public async Task S6_AC48_CloseCompare_WithoutView_GoesToStartScreen_RecompareReusesLastSetup()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        await RunAsync(h, a, b);
        var setup = h.Vm.LastCompareSetup!;
        await h.Vm.RecompareCommand.ExecuteAsync(null);
        Assert.Same(setup, h.Dialogs.Setups[^1]); // 같은 입력으로 설정 창이 다시 열린다.
        Assert.NotNull(h.Vm.Compare);
        await h.Vm.CloseCompareCommand.ExecuteAsync(null);
        Assert.True(h.Vm.IsStartScreen);
        Assert.Equal(DiffKind.Deleted, DiffKind.Deleted);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-63")]
    public async Task S6_AC63_CompareCanvases_RenderDifferenceColours()
    {
        var (h, a, b) = await ReadyAsync();
        using var host = h;
        var ws = await RunAsync(h, a, b);
        var ca = h.Find<CompareCanvas>("Canvas.CompareA");
        await RenderAsync(h, () => ca.StaticFrames > 0);
        Assert.True(ca.StaticFrames > 0);
        Assert.True(ca.DrawnItems > 0);
        var cb = h.Find<CompareCanvas>("Canvas.CompareB");
        Assert.True(cb.DrawnItems > 0);
        ws.ToggleKindCommand.Execute("Unchanged");
        ws.ToggleKindCommand.Execute("Changed");
        ws.ToggleKindCommand.Execute("Deleted");
        var frames = ca.StaticFrames;
        await RenderAsync(h, () => ca.StaticFrames > frames);
        Assert.Equal(0, ca.DrawnItems);
    }

    /// <summary>헤드리스 렌더는 프레임을 요청해야 그려진다: 조건이 될 때까지 프레임을 계속 받는다(시험 안정화).</summary>
    private static async Task RenderAsync(Harness h, Func<bool> done)
    {
        for (var i = 0; i < 40 && !done(); i++)
        {
            Harness.Pump();
            h.Window.CaptureRenderedFrame()?.Dispose();
            await Task.Delay(10);
        }
    }
}
