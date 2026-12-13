using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>끌어서 이동(F-41, AC-243~AC-256). 마우스는 Headless 창 좌표로 시뮬레이션한다.</summary>
public class DragMoveTests
{
    private static async Task<Harness> OpenedAsync(IEnumerable<Entity>? entities = null, ReadOnlyReason? readOnly = null)
    {
        var h = Harness.Create();
        var model = Sample.Model(entities ?? [Sample.Line(1, 0, 0, 100, 0), Sample.Line(2, 0, 50, 100, 50), Sample.Line(3, 0, 80, 100, 80)]);
        await h.Vm.OpenPathAsync(h.OpenFake("끌기.dwg", Sample.Doc(model, readOnly)));
        Harness.Pump();
        h.Vm.Drawing!.SetSnapEnabled(false, new AppSettings());
        return h;
    }

    private static LineEntity Line(DrawingViewModel d, ulong h) => (LineEntity)d.Model.Find(Sample.H(h))!;

    private static Point Win(Harness h, Point2 w)
    {
        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        var (x, y) = h.Vm.Drawing!.Viewport.ToScreen(w);
        return canvas.TranslatePoint(new Point(x, y), h.Window)!.Value;
    }

    private static void Down(Harness h, Point p)
    {
        h.Window.MouseMove(p);
        h.Window.MouseDown(p, MouseButton.Left);
    }

    private static void Drag(Harness h, Point from, Point to, bool release = true)
    {
        Down(h, from);
        h.Window.MouseMove(new Point((from.X + to.X) / 2, (from.Y + to.Y) / 2));
        h.Window.MouseMove(to);
        if (release)
        {
            h.Window.MouseUp(to, MouseButton.Left);
        }

        Harness.Pump();
    }

    private static Point Off(Point p, double dx, double dy) => new(p.X + dx, p.Y + dy);

    [AvaloniaFact]
    [Trait("AC", "AC-243")]
    [Trait("AC", "AC-253")]
    public async Task S4_AC243_DragOnSelected_Moves_DragOnUnselectedOrEmpty_StaysWindowSelection()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        var from = Win(h, new Point2(50, 0));
        Drag(h, from, Off(from, 40, 0), release: false);
        Assert.True(d.IsDragMoving);
        h.Window.MouseUp(Off(from, 40, 0), MouseButton.Left);
        Harness.Pump();
        Assert.False(d.IsDragMoving);
        Assert.NotEqual(0, Line(d, 1).Start.X);

        // 선택 안 된 객체(2) 위에서 끌기 = 기존 창·교차 선택(AC-24·25).
        d.Session.Selection.Clear();
        var before = Line(d, 2).Start;
        var on2 = Win(h, new Point2(50, 50));
        Drag(h, on2, Off(on2, 30, 30));
        Assert.Equal(before, Line(d, 2).Start);
        Assert.False(d.IsDragMoving);

        // 빈 곳에서 끌기: 선택된 객체가 있어도 이동 아님.
        d.Session.Selection.Set([Sample.H(3)]);
        var empty = Win(h, new Point2(-30, 20));
        Drag(h, empty, Off(empty, -20, -20));
        Assert.Equal(new Point2(0, 80), Line(d, 3).Start);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-244")]
    public async Task S4_AC244_UnderThreshold_IsClick_ReturnToStartKeepsDragButZeroDeltaNoChange()
    {
        var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        var p = Win(h, new Point2(50, 0));
        Drag(h, p, Off(p, 3, 0));
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
        Assert.False(d.IsDirty);
        Assert.False(d.CanUndo);

        // 시작 뒤 시작점으로 돌아와 놓으면 변위 0: 변경 없음, 실행 취소 단계 없음(새 창: 연속 누르기의 두 번 클릭 판정 회피).
        using var h2 = await OpenedAsync();
        h = h2;
        d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        p = Win(h, new Point2(50, 0));
        Down(h, p);
        h.Window.MouseMove(Off(p, 30, 0));
        Assert.True(d.IsDragMoving);
        h.Window.MouseMove(p);
        h.Window.MouseUp(p, MouseButton.Left);
        Harness.Pump();
        Assert.False(d.IsDirty);
        Assert.False(d.CanUndo);

        // 선택된 객체 위 짧은 클릭 + Shift = 빼기(AC-26 규칙 유지).
        d.Session.Selection.Set([Sample.H(1)]);
        d.Click(new Point2(50, 0), true);
        Assert.Empty(d.Session.Selection.Handles);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-245")]
    public async Task S4_AC245_Preview_ShowsDelta_DoesNotChangeDrawing_PromptShowsDisplacement()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1), Sample.H(2)]);
        var p = Win(h, new Point2(50, 0));
        var q = Off(p, 20, -10);
        Drag(h, p, q, release: false);
        Assert.True(d.IsDragMoving);
        Assert.Equal(2, d.DragTargets.Count);
        var scale = d.Viewport.PixelsPerUnit;
        Assert.Equal(20 / scale, d.DragDelta.X, 6);
        Assert.Equal(10 / scale, d.DragDelta.Y, 6);
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
        Assert.Equal(Strings.Format("prompt.dragMove", ("dx", d.FormatNumber(d.DragDelta.X)), ("dy", d.FormatNumber(d.DragDelta.Y))), d.Prompt);
        Assert.False(d.CanUndo);
        h.Window.MouseUp(q, MouseButton.Left);
        Harness.Pump();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-246")]
    [Trait("AC", "AC-247")]
    public async Task S4_AC246_Release_MovesAllSelected_OneUndoStep_SelectionKept()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1), Sample.H(2)]);
        var p = Win(h, new Point2(50, 0));
        Drag(h, p, Off(p, 40, 20));
        var dx = 40 / d.Viewport.PixelsPerUnit;
        var dy = -20 / d.Viewport.PixelsPerUnit;
        Assert.Equal(dx, Line(d, 1).Start.X, 6);
        Assert.Equal(dy, Line(d, 1).Start.Y, 6);
        Assert.Equal(dx, Line(d, 2).Start.X, 6);
        Assert.Equal(new Point2(0, 80), Line(d, 3).Start);
        Assert.True(d.IsDirty);
        Assert.Equal(2, d.Session.Selection.Count);

        Assert.True(d.Undo());
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
        Assert.Equal(new Point2(0, 50), Line(d, 2).Start);
        Assert.True(d.Redo());
        Assert.Equal(dx, Line(d, 2).Start.X, 6);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-248")]
    public async Task S4_AC248_Escape_CancelsDrag_NothingChanges_ReleaseDoesNotStartWindowSelect()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        var p = Win(h, new Point2(50, 0));
        var q = Off(p, 40, 40);
        Drag(h, p, q, release: false);
        Assert.True(d.IsDragMoving);
        h.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Assert.False(d.IsDragMoving);
        h.Window.MouseUp(q, MouseButton.Left);
        Harness.Pump();
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
        Assert.False(d.CanUndo);
        Assert.Equal([Sample.H(1)], d.Session.Selection.Handles.ToList());
    }

    [AvaloniaFact]
    [Trait("AC", "AC-248")]
    public async Task S4_AC248_CaptureLost_CancelsDrag()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        var p = Win(h, new Point2(50, 0));
        Drag(h, p, Off(p, 40, 0), release: false);
        Assert.True(d.IsDragMoving);
        h.Find<DrawingCanvas>("Canvas.Main").RaiseEvent(new PointerCaptureLostEventArgs(h.Find<DrawingCanvas>("Canvas.Main"), new Pointer(0, PointerType.Mouse, true)));
        Assert.False(d.IsDragMoving);
        h.Window.MouseUp(Off(p, 40, 0), MouseButton.Left);
        Harness.Pump();
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
        Assert.False(d.CanUndo);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-249")]
    public async Task S4_AC249_Wheel_IgnoredWhileDragging_DeltaUsesWorldUnits()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        var p = Win(h, new Point2(50, 0));
        Drag(h, p, Off(p, 40, 0), release: false);
        var scale = d.Viewport.PixelsPerUnit;
        h.Window.MouseWheel(Off(p, 40, 0), new Vector(0, 1));
        Assert.Equal(scale, d.Viewport.PixelsPerUnit);
        Assert.True(d.IsDragMoving);
        h.Window.MouseUp(Off(p, 40, 0), MouseButton.Left);
        Harness.Pump();

        Assert.Equal(40 / scale, Line(d, 1).Start.X, 6);

    }

    [AvaloniaFact]
    [Trait("AC", "AC-249")]
    public async Task S4_AC249_AfterZoom_SameScreenDistanceMovesSmallerWorldDistance()
    {
        using var h2 = await OpenedAsync();
        var d2 = h2.Vm.Drawing!;
        var (zx, zy) = d2.Viewport.ToScreen(new Point2(62, 0));
        d2.Viewport.ZoomAt(zx, zy, 2);
        d2.Session.Selection.Set([Sample.H(1)]);
        Harness.Pump();
        var p2 = Win(h2, new Point2(62, 0));
        Drag(h2, p2, Off(p2, 40, 0));
        Assert.Equal(40 / d2.Viewport.PixelsPerUnit, Line(d2, 1).Start.X, 6);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-250")]
    public async Task S4_AC250_Snap_AppliesToTargetOnly_NotToPressPoint()
    {
        using var h = await OpenedAsync([Sample.Line(1, 0, 0, 100, 0), Sample.Line(2, 0, 50, 100, 50)]);
        var d = h.Vm.Drawing!;
        d.SetSnapEnabled(true, new AppSettings());
        d.Session.Selection.Set([Sample.H(1)]);
        var press = new Point2(30, 0); // 선 위, 끝점이 아님(스냅 범위 밖이어야 한다)
        var p = Win(h, press);
        var near = Off(Win(h, new Point2(100, 50)), 2, 1); // 2번 선의 끝점 가까이
        Drag(h, p, near);
        // 변위 = 끝점(100,50) − 누른 점(30,0) = (70,50): 1번 선 시작점 (0,0) → (70,50)
        Assert.Equal(70, Line(d, 1).Start.X, 6);
        Assert.Equal(50, Line(d, 1).Start.Y, 6);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-251")]
    public async Task S4_AC251_ReadOnly_NoDragMove_StatusShown_SavingBlocked()
    {
        using var h = await OpenedAsync(readOnly: ReadOnlyReason.HandleSeedInvalid);
        var d = h.Vm.Drawing!;
        string? status = null;
        d.StatusRequested += (_, m) => status = m.ToString();
        d.Session.Selection.Set([Sample.H(1)]);
        var p = Win(h, new Point2(50, 0));
        Drag(h, p, Off(p, 40, 0));
        Assert.False(d.IsDragMoving);
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
        Assert.Equal(Strings.Get("status.readOnlyBlocked"), status);

        using var h2 = await OpenedAsync();
        var d2 = h2.Vm.Drawing!;
        d2.Session.Selection.Set([Sample.H(1)]);
        d2.IsSaving = true;
        string? status2 = null;
        d2.StatusRequested += (_, m) => status2 = m.ToString();
        Harness.Pump();
        var p2 = Win(h2, new Point2(50, 0));
        Drag(h2, p2, Off(p2, 40, 0));
        Assert.Equal(new Point2(0, 0), Line(d2, 1).Start);
        Assert.False(d2.IsDragMoving);
        Assert.Equal(Strings.Get("status.saving"), status2);
    }

    [Fact]
    [Trait("AC", "AC-251")]
    public void S6_AC251_CompareScreen_HasNoDragMove_OnlyDrawingCanvasDoes()
    {
        // 비교 화면(S-6)은 DrawingCanvas를 쓰지 않고 끌기 이동 API도 없다.
        Assert.False(typeof(DrawingCanvas).IsAssignableFrom(typeof(CompareCanvas)));
        foreach (var t in new[] { typeof(CompareCanvas), typeof(CompareSideViewModel), typeof(CompareWorkspaceViewModel) })
        {
            Assert.DoesNotContain(t.GetMembers(), m => m.Name.Contains("DragMove", StringComparison.Ordinal));
        }

        Assert.Contains(typeof(DrawingViewModel).GetMembers(), m => m.Name == "BeginDragMove");
    }

    [AvaloniaFact]
    [Trait("AC", "AC-252")]
    public async Task S4_AC252_LockedAfterSelection_ExcludedAndReported()
    {
        using var h = await OpenedAsync([Sample.Line(1, 0, 0, 100, 0), Sample.Line(2, 0, 50, 100, 50, Sample.Locked)]);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1), Sample.H(2)]);
        string? status = null;
        d.StatusRequested += (_, m) => status = m.ToString();
        var p = Win(h, new Point2(50, 0));
        Drag(h, p, Off(p, 40, 0));
        Assert.NotEqual(0, Line(d, 1).Start.X);
        Assert.Equal(new Point2(0, 50), Line(d, 2).Start);
        Assert.Equal(Strings.Format("status.dragMoveSkipped", ("n", 1), ("m", 1)), status);

        // 잠긴 레이어 객체 위에서 누르면 끌기 대상이 아니다(선택 불가).
        Assert.Equal(DrawingViewModel.DragStart.None, d.CheckDragStart(new Point2(50, 50)));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-252")]
    public async Task S4_AC252_AllSelectedLocked_NoMove_LockedNoticeOnly()
    {
        using var h = await OpenedAsync([Sample.Line(1, 0, 0, 100, 0), Sample.Line(2, 0, 50, 100, 50, Sample.Locked)]);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(2)]);
        string? status = null;
        d.StatusRequested += (_, m) => status = m.ToString();
        Assert.False(d.BeginDragMove(new Point2(50, 50)));
        Assert.False(d.IsDragMoving);
        Assert.Equal(Strings.Format("err.EmptyTarget.locked", ("command", Strings.Get("tool.move"))), status);
        Assert.Equal(new Point2(0, 50), Line(d, 2).Start);
        Assert.False(d.CanUndo);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-253")]
    public async Task S4_AC253_DoubleClickOnText_IsTextEdit_NotDrag()
    {
        using var h = await OpenedAsync([Sample.Line(1, 0, 0, 100, 0), new TextEntity(Sample.H(7), Sample.Outline, CadColor.ByLayer, "ByLayer", "문자", new Point2(0, 60), 4, 0, 1, 0, "Standard", 0, 0, null)]);
        var d = h.Vm.Drawing!;
        Handle? edited = null;
        d.TextEditRequested += (_, t) => edited = t;
        d.Session.Selection.Set([Sample.H(7)]);
        var p = Win(h, new Point2(0.5, 61));
        h.Window.MouseMove(p);
        h.Window.MouseDown(p, MouseButton.Left);
        h.Window.MouseUp(p, MouseButton.Left);
        h.Window.MouseDown(p, MouseButton.Left);
        Assert.Equal(Sample.H(7), edited);
        h.Window.MouseMove(Off(p, 40, 0));
        h.Window.MouseUp(Off(p, 40, 0), MouseButton.Left);
        Harness.Pump();
        Assert.False(d.IsDragMoving);
        Assert.Equal(new Point2(0, 60), ((TextEntity)d.Model.Find(Sample.H(7))!).Insert);
        Assert.False(d.CanUndo);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-253")]
    public async Task S4_AC253_ShiftDragOnSelected_NoMove_And_WindowCrossingSelectStillWork()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        var p = Win(h, new Point2(50, 0));
        h.Window.MouseMove(p);
        h.Window.MouseDown(p, MouseButton.Left, RawInputModifiers.Shift);
        h.Window.MouseMove(Off(p, 20, 0));
        h.Window.MouseMove(Off(p, 40, 0));
        Assert.False(d.IsDragMoving);
        h.Window.MouseUp(Off(p, 40, 0), MouseButton.Left, RawInputModifiers.Shift);
        Harness.Pump();
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
        Assert.False(d.CanUndo);

        // 빈 곳에서 시작한 창 선택(왼쪽→오른쪽)과 교차 선택(오른쪽→왼쪽)은 기존대로 선택만 바꾼다.
        d.Session.Selection.Clear();
        var a = Win(h, new Point2(-5, -5));
        var b = Win(h, new Point2(105, 60));
        Drag(h, a, b);
        Assert.Equal([Sample.H(1), Sample.H(2)], d.Session.Selection.Handles.OrderBy(x => x.Value).ToList());
        d.Session.Selection.Clear();
        Drag(h, b, a);
        Assert.Equal([Sample.H(1), Sample.H(2)], d.Session.Selection.Handles.OrderBy(x => x.Value).ToList());
        Assert.False(d.CanUndo);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-248")]
    public async Task S4_AC248_WhileDragging_UndoDeleteCommandKeysF2Ignored_OnlyEscCancels()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        var p = Win(h, new Point2(50, 0));
        Drag(h, p, Off(p, 40, 0));
        Assert.True(d.CanUndo);
        d.Session.Selection.Set([Sample.H(2)]);
        var q = Win(h, new Point2(50, 50));
        Drag(h, q, Off(q, 40, 0), release: false);
        Assert.True(d.IsDragMoving);
        var count = d.Model.ModelSpace.Count();
        foreach (var (k, pk) in new[] { (Key.Delete, PhysicalKey.Delete), (Key.M, PhysicalKey.M), (Key.L, PhysicalKey.L), (Key.C, PhysicalKey.C), (Key.O, PhysicalKey.O), (Key.A, PhysicalKey.A), (Key.R, PhysicalKey.R), (Key.T, PhysicalKey.T), (Key.Z, PhysicalKey.Z), (Key.F2, PhysicalKey.F2) })
        {
            h.Window.KeyPress(k, RawInputModifiers.None, pk, null);
        }

        h.Window.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, null);
        h.Window.KeyPress(Key.Y, RawInputModifiers.Control, PhysicalKey.Y, null);
        Assert.False(d.Undo());
        Assert.False(d.Redo());
        Assert.False(d.DeleteSelection());
        Assert.False(d.Edit.IsActive);
        Assert.False(d.ZoomTool.IsActive);
        Assert.True(d.IsDragMoving);
        Assert.Equal(count, d.Model.ModelSpace.Count());
        Assert.NotEqual(0, Line(d, 1).Start.X); // 앞서 확정한 이동이 되돌려지지 않았다.
        Assert.Equal(new Point2(0, 50), Line(d, 2).Start);

        h.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Assert.False(d.IsDragMoving);
        Assert.True(d.Undo()); // 끌기가 끝나면 다시 동작한다.
    }

    [AvaloniaFact]
    [Trait("AC", "AC-248")]
    public async Task S4_AC248_DrawingReplaced_ResetsDragAndCursor()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        d.Session.Selection.Set([Sample.H(1)]);
        var p = Win(h, new Point2(50, 0));
        Drag(h, p, Off(p, 40, 0), release: false);
        Assert.True(d.IsDragMoving);
        Assert.True(canvas.ShowsMoveCursor);
        canvas.Drawing = null;
        Assert.False(d.IsDragMoving);
        Assert.False(canvas.ShowsMoveCursor);
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-253")]
    public async Task S4_AC253_OtherCommandActive_NoDrag_EndsInSelectMode()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Line");
        Assert.Equal(DrawingViewModel.DragStart.None, d.CheckDragStart(new Point2(50, 0)));
        d.Edit.Cancel();

        var p = Win(h, new Point2(50, 0));
        Drag(h, p, Off(p, 40, 0));
        Assert.False(d.Edit.IsActive);
        Assert.Equal(Strings.Get("prompt.idle"), d.Prompt);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-254")]
    public async Task S4_AC254_MoveCursorOnlyOverSelectedAndEditable()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        d.Session.Selection.Set([Sample.H(1)]);
        h.Window.MouseMove(Win(h, new Point2(50, 0)));
        Harness.Pump();
        Assert.True(canvas.ShowsMoveCursor);
        h.Window.MouseMove(Win(h, new Point2(50, 50)));
        Harness.Pump();
        Assert.False(canvas.ShowsMoveCursor);
        d.IsSaving = true;
        h.Window.MouseMove(Win(h, new Point2(50, 0)));
        Assert.False(canvas.ShowsMoveCursor);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-255")]
    public async Task S4_AC255_Over1000_PreviewUsesBoxBranch_At1000FullOutlines_ResultSame()
    {
        var lines = Enumerable.Range(1, 1500).Select(i => Sample.Line((ulong)i, i % 100, i / 100, (i % 100) + 5, i / 100)).ToList();
        using var h = await OpenedAsync(lines);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set(lines.Take(DrawingViewModel.DragPreviewFullLimit).Select(l => l.Handle));
        Assert.True(d.BeginDragMove(new Point2(0, 0)));
        Assert.False(d.DragPreviewIsBox); // 정확히 1,000개는 전체 외곽선
        d.CancelDragMove();

        d.Session.Selection.Set(lines.Select(l => l.Handle));
        Assert.True(d.BeginDragMove(new Point2(0, 0)));
        d.UpdateDragMove(new Point2(10, 5));
        Assert.True(d.DragPreviewIsBox); // 1,000개 초과는 상자(CanvasLayers가 이 값으로 분기)
        Assert.True(d.CommitDragMove());
        Assert.Equal(10, ((LineEntity)d.Model.Find(Sample.H(1))!).Start.X - 1, 6);
        Assert.Equal(1500, d.Session.Selection.Count);
        Assert.False(d.DragPreviewIsBox);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-255")]
    public async Task S4_AC255_Move10000Objects_CommitUnderFiveSeconds()
    {
        var lines = Enumerable.Range(1, 10000).Select(i => Sample.Line((ulong)i, i % 100, i / 100, (i % 100) + 5, i / 100)).ToList();
        using var h = await OpenedAsync(lines);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set(lines.Select(l => l.Handle));
        Assert.True(d.BeginDragMove(new Point2(0, 0)));
        d.UpdateDragMove(new Point2(10, 5));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Assert.True(d.CommitDragMove());
        sw.Stop();
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(5), $"이동 확정 {sw.Elapsed.TotalSeconds:F2}초");
        Assert.Equal(11, ((LineEntity)d.Model.Find(Sample.H(1))!).Start.X, 6);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-256")]
    public async Task S4_AC256_LanguageSwitch_CancelsDrag_NewKeysInBothDictionaries()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        var p = Win(h, new Point2(50, 0));
        Drag(h, p, Off(p, 40, 0), release: false);
        Assert.True(d.IsDragMoving);
        h.Vm.SelectLanguage(AppLanguage.En);
        Assert.False(d.IsDragMoving);
        h.Window.MouseUp(Off(p, 40, 0), MouseButton.Left);
        Harness.Pump();
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
        Assert.Contains("Moving:", Strings.Format("prompt.dragMove", ("dx", "1"), ("dy", "2")), StringComparison.Ordinal);
        h.Vm.SelectLanguage(AppLanguage.Ko);
    }
}
