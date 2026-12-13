using Avalonia;
using Avalonia.Controls;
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

/// <summary>손 도구(F-42, AC-257~AC-282). 마우스는 Headless 창 좌표로 시뮬레이션한다. 가상 도면만 쓴다.</summary>
public class HandToolTests
{
    private static async Task<Harness> OpenedAsync(ReadOnlyReason? readOnly = null)
    {
        var h = Harness.Create();
        var model = Sample.Model([Sample.Line(1, 0, 0, 100, 0), Sample.Line(2, 0, 50, 100, 50), Sample.Line(3, 0, 80, 100, 80)]);
        await h.Vm.OpenPathAsync(h.OpenFake("손.dwg", Sample.Doc(model, readOnly)));
        Harness.Pump();
        h.Vm.Drawing!.SetSnapEnabled(false, new AppSettings());
        return h;
    }

    private static DrawingCanvas Canvas(Harness h) => h.Find<DrawingCanvas>("Canvas.Main");

    private static Point Win(Harness h, Point2 w)
    {
        var (x, y) = h.Vm.Drawing!.Viewport.ToScreen(w);
        return Canvas(h).TranslatePoint(new Point(x, y), h.Window)!.Value;
    }

    private static Point Off(Point p, double dx, double dy) => new(p.X + dx, p.Y + dy);

    private static void Key(Harness h, Key key, PhysicalKey physical, string? symbol = null)
    {
        Canvas(h).Focus();
        h.Window.KeyPress(key, RawInputModifiers.None, physical, symbol);
        Harness.Pump();
    }

    private static void PressH(Harness h) => Key(h, Avalonia.Input.Key.H, PhysicalKey.H, "h");

    private static void PressEsc(Harness h) => Key(h, Avalonia.Input.Key.Escape, PhysicalKey.Escape);

    private static void Drag(Harness h, Point from, Point to, bool release = true)
    {
        h.Window.MouseMove(from);
        h.Window.MouseDown(from, MouseButton.Left);
        h.Window.MouseMove(new Point((from.X + to.X) / 2, (from.Y + to.Y) / 2));
        h.Window.MouseMove(to);
        if (release)
        {
            h.Window.MouseUp(to, MouseButton.Left);
        }

        Harness.Pump();
    }

    private static Button HandButton(Harness h) => h.Find<Button>("S4.EditBar.Hand");

    [AvaloniaFact]
    [Trait("AC", "AC-257")]
    [Trait("AC", "AC-258")]
    [Trait("AC", "AC-275")]
    public async Task S4_AC257_BarButtonMenuAndHKey_ToggleSameState_ButtonHasNameTooltipId()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var btn = HandButton(h);
        Assert.Equal("손 도구", Avalonia.Automation.AutomationProperties.GetName(btn));
        Assert.Equal("손 도구 (H)", (string)ToolTip.GetTip(btn)!);
        Assert.True(btn.Focusable);

        h.Vm.ToggleHandCommand.Execute(null);
        Harness.Pump();
        Assert.True(d.IsHandMode);
        Assert.True(h.Vm.IsHandActive);
        PressH(h);
        Assert.False(d.IsHandMode);
        PressH(h);
        Assert.True(d.IsHandMode);
        h.Vm.ToggleHandCommand.Execute(null);
        Assert.False(d.IsHandMode);

        // Tab 포커스 뒤 Enter로도 켜진다(AC-275).
        btn.Focus();
        h.Window.KeyPress(Avalonia.Input.Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        h.Window.KeyRelease(Avalonia.Input.Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Harness.Pump();
        Assert.True(d.IsHandMode);

        var menu = h.Find<MenuItem>("S4.Menu.View.Hand");
        Assert.True(menu.IsEnabled);
        Assert.True(menu.IsChecked);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-259")]
    public async Task S4_AC259_EnabledWhenReadOnlyAndSaving_DisabledOnStartScreen_HIgnoredThere()
    {
        using var h = Harness.Create();
        Assert.False(h.Vm.IsHandEnabled);
        Assert.False(h.Find<MenuItem>("S4.Menu.View.Hand").IsEnabled);
        h.Vm.ToggleHandCommand.Execute(null);
        Assert.False(h.Vm.IsHandActive);

        await h.Vm.OpenPathAsync(h.OpenFake("읽기.dwg", Sample.Doc(Sample.Model([Sample.Line(1, 0, 0, 10, 0)]), ReadOnlyReason.HandleSeedInvalid)));
        Harness.Pump();
        Assert.True(h.Vm.Drawing!.IsReadOnly);
        Assert.True(HandButton(h).IsEnabled);
        PressH(h);
        Assert.True(h.Vm.Drawing.IsHandMode);
        var before = Win(h, new Point2(0, 0));
        Drag(h, Off(before, 100, 100), Off(before, 160, 130));
        Assert.NotEqual(before, Win(h, new Point2(0, 0)));
        h.Vm.Drawing.IsSaving = true;
        Assert.True(h.Vm.IsHandEnabled);
        h.Vm.Drawing.IsSaving = false;
    }

    [AvaloniaFact]
    [Trait("AC", "AC-260")]
    public async Task S4_AC260_On_PressedMark_SelectUnpressed_StatusGuidance()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.True(h.Vm.IsBarSelectActive);
        PressH(h);
        Assert.False(h.Vm.IsBarSelectActive);
        Assert.Contains("active", HandButton(h).Classes);
        Assert.Equal("손 도구: 끌어서 화면 이동 (Esc 또는 H로 끝내기)", d.Prompt);
        PressH(h);
        Assert.True(h.Vm.IsBarSelectActive);
        Assert.DoesNotContain("active", HandButton(h).Classes);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-261")]
    [Trait("AC", "AC-264")]
    [Trait("AC", "AC-265")]
    [Trait("AC", "AC-269")]
    [Trait("AC", "AC-270")]
    [Trait("AC", "AC-278")]
    public async Task S4_AC261_Drag_PansFollowingCursor_NoSelectNoMove_SelectionKept_NoDirty()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        PressH(h);
        var scale = d.Viewport.PixelsPerUnit;
        var from = Win(h, new Point2(50, 0)); // 선택된 객체 1 위
        var to = Off(from, 40, 25);
        Drag(h, from, to, release: false);
        Assert.False(d.IsDragMoving);
        Assert.True(Canvas(h).ShowsGrabCursor);
        h.Window.MouseUp(to, MouseButton.Left);
        Harness.Pump();
        Assert.True(Canvas(h).ShowsHandCursor);

        var after = Win(h, new Point2(50, 0));
        Assert.Equal(to.X, after.X, 0.5);
        Assert.Equal(to.Y, after.Y, 0.5);
        Assert.Equal(scale, d.Viewport.PixelsPerUnit);
        Assert.Equal(0, ((LineEntity)d.Model.Find(Sample.H(1))!).Start.X);
        Assert.Equal([Sample.H(1)], d.Session.Selection.Handles.ToList());
        Assert.False(d.IsDirty);
        Assert.False(d.CanUndo);
        Assert.NotNull(d.CursorWorld);

        // 빈 곳·다른 객체 클릭과 두 번 클릭은 선택·화면·도면을 바꾸지 않는다.
        var other = Win(h, new Point2(50, 50));
        h.Window.MouseMove(other);
        h.Window.MouseDown(other, MouseButton.Left);
        h.Window.MouseUp(other, MouseButton.Left);
        h.Window.MouseDown(other, MouseButton.Left);
        h.Window.MouseUp(other, MouseButton.Left);
        Harness.Pump();
        Assert.Equal([Sample.H(1)], d.Session.Selection.Handles.ToList());
        Assert.Equal(other, Win(h, new Point2(50, 50)));

        // 창 선택으로 보일 끌기도 선택을 바꾸지 않는다. 끈 뒤에는 선택 모드로 돌아온다(AC-278).
        Drag(h, Off(other, -60, -60), Off(other, 60, 60));
        Assert.Equal([Sample.H(1)], d.Session.Selection.Handles.ToList());
        PressH(h);
        var c = Win(h, new Point2(50, 50));
        h.Window.MouseMove(c);
        h.Window.MouseDown(c, MouseButton.Left);
        h.Window.MouseUp(c, MouseButton.Left);
        Harness.Pump();
        Assert.Contains(Sample.H(2), d.Session.Selection.Handles);
        Assert.False(Canvas(h).ShowsHandCursor);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-263")]
    [Trait("AC", "AC-265")]
    [Trait("AC", "AC-276")]
    [Trait("AC", "AC-278")]
    public async Task S4_AC263_EscSelectButtonCommandAndDelete_TurnItOff_CommandProceeds()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);

        PressH(h);
        PressEsc(h);
        Assert.False(d.IsHandMode);
        Assert.Equal(1, d.Session.Selection.Count); // Esc는 손 도구만 끈다(선택 유지)

        PressH(h);
        h.Find<Button>("S4.EditBar.Select").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Harness.Pump();
        Assert.False(d.IsHandMode);

        PressH(h);
        Key(h, Avalonia.Input.Key.L, PhysicalKey.L, "l");
        Assert.False(d.IsHandMode);
        Assert.Equal(EditTool.Line, d.Edit.Tool);

        // 명령 진행 중 H: 진행 중 명령을 취소하고 켠다(AC-276).
        PressH(h);
        Assert.True(d.IsHandMode);
        Assert.False(d.Edit.IsActive);

        // Delete: 손 도구를 끄고 평소 규칙대로 삭제(AC-265).
        Key(h, Avalonia.Input.Key.Delete, PhysicalKey.Delete);
        Assert.False(d.IsHandMode);
        Assert.Null(d.Model.Find(Sample.H(1)));

        // 구역 확대 시작·측정 시작도 끈다.
        PressH(h);
        _ = d.StartZoomWindow();
        Assert.False(d.IsHandMode);
        d.ZoomTool.Cancel();
        PressH(h);
        h.Vm.StartMeasureCommand.Execute("Distance");
        Assert.False(d.IsHandMode);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-266")]
    public async Task S4_AC266_EscDuringDrag_KeepsMovedPosition_TurnsOff()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        PressH(h);
        var from = Win(h, new Point2(50, 0));
        var to = Off(from, 30, 20);
        Drag(h, from, to, release: false);
        PressEsc(h);
        Assert.False(d.IsHandMode);
        var moved = Win(h, new Point2(50, 0));
        Assert.Equal(to.X, moved.X, 0.5);
        h.Window.MouseMove(Off(to, 50, 50));
        h.Window.MouseUp(Off(to, 50, 50), MouseButton.Left);
        Harness.Pump();
        Assert.Equal(moved.X, Win(h, new Point2(50, 0)).X, 0.5);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-267")]
    [Trait("AC", "AC-281")]
    public async Task S4_AC267_WheelZoom_MiddleButtonPan_StillWork_WhileHandOn()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        PressH(h);
        var scale = d.Viewport.PixelsPerUnit;
        var p = Win(h, new Point2(50, 0));
        h.Window.MouseMove(p);
        h.Window.MouseWheel(p, new Vector(0, 1));
        Harness.Pump();
        Assert.True(d.Viewport.PixelsPerUnit > scale);
        Assert.True(d.IsHandMode);

        var q = Win(h, new Point2(50, 0));
        h.Window.MouseMove(q);
        h.Window.MouseDown(q, MouseButton.Middle);
        h.Window.MouseMove(Off(q, 30, 10));
        h.Window.MouseUp(Off(q, 30, 10), MouseButton.Middle);
        Harness.Pump();
        Assert.Equal(q.X + 30, Win(h, new Point2(50, 0)).X, 0.5);
        Assert.True(d.IsHandMode);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-263")]
    [Trait("AC", "AC-282")]
    [Trait("AC", "AC-253")]
    public async Task S4_AC282_AfterToggle_DragMoveAndWindowSelectionBehaveAsBefore()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        PressH(h);
        PressH(h);
        d.Session.Selection.Set([Sample.H(1)]);
        var from = Win(h, new Point2(50, 0));
        Drag(h, from, Off(from, 40, 0));
        Assert.NotEqual(0, ((LineEntity)d.Model.Find(Sample.H(1))!).Start.X);
        Assert.True(d.CanUndo);

        d.Session.Selection.Clear();
        var a = Win(h, new Point2(-1, 85));
        var b = Win(h, new Point2(101, 45));
        Drag(h, a, b);
        Assert.Equal(2, d.Session.Selection.Count); // 창 안에 완전히 든 객체 2·3
        Assert.Contains(Sample.H(3), d.Session.Selection.Handles);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-274")]
    public async Task S4_AC274_LanguageSwitch_KeepsHandState_TextChanges()
    {
        using var h = await OpenedAsync();
        PressH(h);
        h.Vm.IsEnglish = true;
        Harness.Pump();
        Assert.True(h.Vm.Drawing!.IsHandMode);
        Assert.Equal("Hand (H)", (string)ToolTip.GetTip(HandButton(h))!);
        Assert.Equal("Hand: drag to pan (Esc or H to exit)", h.Vm.Drawing.Prompt);
    }

    // ---- S-6 -----------------------------------------------------------------------------

    private static DrawingModel CompareModel(params Entity[] entities) =>
        new(new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
            [new Layer("0", CadColor.FromAci(7), "Continuous", true, false, false, Sample.H(0x10)), new Layer(Sample.Outline, CadColor.FromAci(1), "Continuous", true, false, false, Sample.H(0x10))],
            entities, null, null, null);

    private static async Task<Harness> CompareAsync()
    {
        var h = Harness.Create();
        var a = h.OpenFake("기준.dwg", Sample.Doc(CompareModel(Sample.Line(1, 0, 0, 10, 0), Sample.Line(2, 0, 5, 10, 5))));
        var b = h.OpenFake("대상.dwg", Sample.Doc(CompareModel(Sample.Line(1, 0, 0, 10, 0), Sample.Line(2, 0, 5, 12, 5))));
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        Harness.Pump(6);
        return h;
    }

    [AvaloniaFact]
    [Trait("AC", "AC-271")]
    [Trait("AC", "AC-272")]
    [Trait("AC", "AC-273")]
    public async Task S6_AC271_HandInCompare_DragEitherPanelMovesBoth_NoPick_EscAndCloseTurnOff()
    {
        using var h = await CompareAsync();
        var ws = h.Vm.Compare!;
        Assert.True(h.Vm.IsHandEnabled);
        var canvasB = h.Find<CompareCanvas>("Canvas.CompareB");
        var canvasA = h.Find<CompareCanvas>("Canvas.CompareA");
        canvasB.Focus();
        h.Window.KeyPress(Avalonia.Input.Key.H, RawInputModifiers.None, PhysicalKey.H, "h");
        Harness.Pump();
        Assert.True(ws.IsHandMode);
        Assert.True(h.Vm.IsHandActive);
        Assert.True(h.Find<MenuItem>("S4.Menu.View.Hand").IsChecked);

        var selected = ws.SelectedRow;
        var ax = ws.SideA.Viewport.ToScreen(new Point2(0, 0));
        var bx = ws.SideB.Viewport.ToScreen(new Point2(0, 0));
        var o = canvasB.TranslatePoint(default, h.Window)!.Value;
        var from = new Point(o.X + 100, o.Y + 80);
        var to = new Point(o.X + 140, o.Y + 110);
        h.Window.MouseMove(from);
        h.Window.MouseDown(from, MouseButton.Left);
        h.Window.MouseMove(to);
        h.Window.MouseUp(to, MouseButton.Left);
        Harness.Pump();
        Assert.Same(selected, ws.SelectedRow);
        Assert.Equal(ax.X + 40, ws.SideA.Viewport.ToScreen(new Point2(0, 0)).X, 0.5);
        Assert.Equal(bx.X + 40, ws.SideB.Viewport.ToScreen(new Point2(0, 0)).X, 0.5);
        Assert.Equal(ws.SideA.Viewport.PixelsPerUnit, ws.SideB.Viewport.PixelsPerUnit, 9);
        Assert.NotNull(canvasA);

        h.Window.KeyPress(Avalonia.Input.Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Harness.Pump();
        Assert.False(ws.IsHandMode);

        h.Vm.ToggleHandCommand.Execute(null);
        Assert.True(ws.IsHandMode);
        h.Vm.CloseCompareCommand.Execute(null);
        Harness.Pump(4);
        Assert.False(h.Vm.IsHandActive);
        Assert.False(h.Vm.Drawing?.IsHandMode ?? false);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-263")]
    [Trait("AC", "AC-270")]
    public async Task S4_AC263_EnteringCompare_TurnsDrawingHandOff()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        PressH(h);
        Assert.True(d.IsHandMode);
        var a = h.OpenFake("a.dwg", Sample.Doc(CompareModel(Sample.Line(1, 0, 0, 10, 0))));
        var b = h.OpenFake("b.dwg", Sample.Doc(CompareModel(Sample.Line(1, 0, 0, 12, 0))));
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        Harness.Pump(6);
        Assert.False(d.IsHandMode);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-264")]
    public async Task S4_AC264_ClickAndDoubleClick_KeepSelection_NoTextEditWindow()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var textEdits = 0;
        d.TextEditRequested += (_, _) => textEdits++;
        d.Session.Selection.Set([Sample.H(1)]);
        PressH(h);
        var p = Win(h, new Point2(50, 0));
        for (var i = 0; i < 2; i++)
        {
            h.Window.MouseMove(p);
            h.Window.MouseDown(p, MouseButton.Left);
            h.Window.MouseUp(p, MouseButton.Left);
        }

        Harness.Pump();
        Assert.Equal([Sample.H(1)], d.Session.Selection.Handles.ToList());
        Assert.Equal(0, textEdits);
        Assert.True(d.IsHandMode);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-265")]
    public async Task S4_AC265_ShiftClickAndWindowSelect_Blocked_WhileHandOn()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        PressH(h);
        var p = Win(h, new Point2(50, 50));
        h.Window.MouseMove(p);
        h.Window.MouseDown(p, MouseButton.Left, RawInputModifiers.Shift);
        h.Window.MouseUp(p, MouseButton.Left, RawInputModifiers.Shift);
        Harness.Pump();
        Assert.Equal([Sample.H(1)], d.Session.Selection.Handles.ToList());
        Drag(h, Off(p, -80, -80), Off(p, 80, 80));
        Assert.Equal([Sample.H(1)], d.Session.Selection.Handles.ToList());
        Assert.True(d.IsHandMode);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-266")]
    public async Task S4_AC266_CaptureLostDuringDrag_KeepsHandOn()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        PressH(h);
        var from = Win(h, new Point2(50, 0));
        var to = Off(from, 30, 20);
        Drag(h, from, to, release: false);
        var canvas = Canvas(h);
        canvas.RaiseEvent(new PointerCaptureLostEventArgs(canvas, new Pointer(0, PointerType.Mouse, true)));
        Harness.Pump();
        Assert.True(d.IsHandMode);
        Assert.Equal(to.X, Win(h, new Point2(50, 0)).X, 0.5);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-270")]
    public async Task S4_AC270_PanAndToggle_DoNotChangeUndoStepsOrDirty()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        PressH(h);
        var from = Win(h, new Point2(50, 0));
        Drag(h, from, Off(from, 40, 30));
        PressH(h);
        Assert.False(d.CanUndo);
        Assert.False(d.CanRedo);
        Assert.False(d.IsDirty);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-276")]
    public async Task S4_AC276_HandCancelsRunningCommand_ThenTurnsOn()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Key(h, Avalonia.Input.Key.L, PhysicalKey.L, "l");
        Assert.True(d.Edit.IsActive);
        PressH(h);
        Assert.False(d.Edit.IsActive);
        Assert.True(d.IsHandMode);
        Assert.False(d.CanUndo);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-263")]
    [Trait("AC", "AC-265")]
    public async Task S4_AC263_CommandsThatCannotStart_KeepHandOn()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        PressH(h);
        Assert.False(d.DeleteSelection()); // 선택 없음
        Assert.True(d.IsHandMode);
        Assert.False(d.MoveSelectionToLayer("0"));
        Assert.True(d.IsHandMode);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-263")]
    [Trait("AC", "AC-271")]
    public async Task S6_AC263_ClosingCompareWithHandOn_LeavesNoHandPrompt()
    {
        using var h = await CompareAsync();
        h.Vm.ToggleHandCommand.Execute(null);
        Assert.Equal(Strings.Get("prompt.hand"), h.Vm.StatusMessage);
        h.Vm.CloseCompareCommand.Execute(null);
        Harness.Pump(4);
        Assert.NotEqual(Strings.Get("prompt.hand"), h.Vm.StatusMessage);
    }
}
