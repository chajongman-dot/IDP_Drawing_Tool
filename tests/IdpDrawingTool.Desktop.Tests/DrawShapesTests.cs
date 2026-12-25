using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>그리기 확장(F-48~F-51) 화면 시험(test-plan 1.15). 가상 도면만 쓴다.</summary>
public class DrawShapesTests
{
    private static DrawingModel Base() => Sample.Model([Sample.Line(1, 0, 0, 100, 0), Sample.Line(2, 0, 80, 100, 80)]);

    private static async Task<Harness> OpenedAsync(ReadOnlyReason? readOnly = null, DrawingModel? model = null, bool snap = false)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("폴리선.dwg", Sample.Doc(model ?? Base(), readOnly)));
        Harness.Pump();
        if (!snap)
        {
            h.Vm.Drawing!.SetSnapEnabled(false);
        }

        return h;
    }

    private static DrawingViewModel Start(Harness h)
    {
        h.Vm.StartEditCommand.Execute("Polyline");
        Harness.Pump();
        return h.Vm.Drawing!;
    }

    private static void Points(DrawingViewModel d, params (double X, double Y)[] points)
    {
        foreach (var (x, y) in points)
        {
            Assert.True(d.Edit.SubmitPoint(new Point2(x, y)), $"{x},{y}: {d.Edit.ErrorText}");
        }
    }

    private static List<PolylineEntity> Polylines(DrawingViewModel d) => [.. d.Model.ModelSpace.OfType<PolylineEntity>()];

    private static Point Win(Harness h, double x, double y)
    {
        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        var (sx, sy) = h.Vm.Drawing!.Viewport.ToScreen(new Point2(x, y));
        return canvas.TranslatePoint(new Point(sx, sy), h.Window)!.Value;
    }

    private static void Click(Harness h, Point p)
    {
        h.Window.MouseMove(p);
        h.Window.MouseDown(p, MouseButton.Left);
        h.Window.MouseUp(p, MouseButton.Left);
        Harness.Pump();
    }

    private static void Press(Harness h, Control target, Key key, PhysicalKey physical, RawInputModifiers mods = RawInputModifiers.None)
    {
        target.Focus();
        h.Window.KeyPress(key, mods, physical, null);
        h.Window.KeyRelease(key, mods, physical, null);
        Harness.Pump();
    }

    private static DrawingCanvas Canvas(Harness h) => h.Find<DrawingCanvas>("Canvas.Main");

    private static TextBox Input(Harness h) => h.Find<TextBox>("S4.Prompt.Input");

    private static void AssertPoints(PolylineEntity p, params (double X, double Y)[] expected)
    {
        Assert.Equal(expected.Length, p.Vertices.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.True(
                Math.Abs(p.Vertices[i].Point.X - expected[i].X) < 1e-6 && Math.Abs(p.Vertices[i].Point.Y - expected[i].Y) < 1e-6,
                $"{i}: {p.Vertices[i].Point}");
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-390")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC390_Polyline_StartFromBarMenuKey_PromptsAndCoordinateInput()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var button = h.Find<Button>("S4.EditBar.Polyline");
        var menu = h.Find<MenuItem>("S4.Menu.Edit.Polyline");
        Assert.Equal("P", menu.InputGesture!.ToString());
        foreach (var start in new Action[]
        {
            () => button.Command!.Execute(button.CommandParameter),
            () => menu.Command!.Execute(menu.CommandParameter),
            () => Press(h, Canvas(h), Key.P, PhysicalKey.P),
            () => Press(h, Canvas(h), Key.None, PhysicalKey.P), // 한글 입력 상태
        })
        {
            start();
            Harness.Pump();
            Assert.Equal((EditTool.Polyline, EditStage.PolylineFirst), (d.Edit.Tool, d.Edit.Stage));
            Assert.Contains("active", button.Classes);
            Assert.Equal(Strings.Get("prompt.polylineFirst"), d.Prompt);
            d.Escape();
        }

        Start(h);
        Assert.Equal(Strings.Get("prompt.placeholder.point"), d.Edit.InputPlaceholder); // 첫 점(ui-guide S-4 정확히 찍기)
        Assert.False(h.Vm.SubmitInput("abc"));
        Assert.NotNull(d.Edit.ErrorText);
        Assert.Equal(EditStage.PolylineFirst, d.Edit.Stage);
        Assert.True(h.Vm.SubmitInput("1,2"));
        Assert.Equal(Strings.Get("prompt.polylineNext1"), d.Prompt);
        Assert.Equal(Strings.Get("prompt.placeholder.polyline"), d.Edit.InputPlaceholder);
        Assert.True(h.Vm.SubmitInput("@10,0"));
        Assert.Equal(Strings.Get("prompt.polylineNext2"), d.Prompt);
        Assert.True(h.Vm.SubmitInput("@5<90"));
        Assert.Equal(Strings.Get("prompt.polylineNext"), d.Prompt);
        Click(h, Win(h, 40, 40));
        d.Edit.Enter();
        var p = Assert.Single(Polylines(d));
        Assert.Equal(4, p.Vertices.Count);
        Assert.Equal((11.0, 7.0), (Math.Round(p.Vertices[2].Point.X, 6), Math.Round(p.Vertices[2].Point.Y, 6)));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-391")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC391_Enter_FinishesOpenPolyline()
    {
        using var h = await OpenedAsync();
        var d = Start(h);
        var lines = d.Model.ModelSpace.OfType<LineEntity>().Count();
        Points(d, (10, 10), (30, 10), (30, 25));
        Press(h, Canvas(h), Key.Enter, PhysicalKey.Enter);
        var p = Assert.Single(Polylines(d));
        AssertPoints(p, (10, 10), (30, 10), (30, 25));
        Assert.False(p.IsClosed);
        Assert.Equal(lines, d.Model.ModelSpace.OfType<LineEntity>().Count());
        EditAsserts.Rearmed(d.Edit, EditTool.Polyline);
        Assert.Equal(Strings.Format("status.polylineDrawn", ("n", 3)), h.Vm.StatusMessage);

        // 입력 상자가 빈 상태의 Enter도 같다.
        Start(h);
        Points(d, (10, 40), (30, 40));
        Press(h, Input(h), Key.Enter, PhysicalKey.Enter);
        Assert.Equal(2, Polylines(d).Count);
        EditAsserts.Rearmed(d.Edit, EditTool.Polyline);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("AC", "AC-392")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC392_DoubleClick_FinishesWithoutDuplicateVertex(bool onLastPoint)
    {
        var model = Sample.Model(
        [
            Sample.Line(1, 0, 0, 100, 0),
            new TextEntity(Sample.H(7), Sample.Outline, CadColor.ByLayer, "ByLayer", "문자", new Point2(40, 40), 8, 0, 1, 0, "Standard", 0, 0, null),
        ]);
        using var h = await OpenedAsync(model: model);
        var d = h.Vm.Drawing!;
        Handle? edited = null;
        d.TextEditRequested += (_, t) => edited = t;
        Start(h);
        Click(h, Win(h, 10, 20));
        Click(h, Win(h, 60, 20));
        // onLastPoint면 위의 마지막 Click이 더블클릭의 첫 누름이다(직전 점 위치). 아니면 문자 위 새 위치에서 첫 누름을 한다.
        var p = onLastPoint ? Win(h, 60, 20) : Win(h, 42, 43);
        if (!onLastPoint)
        {
            Click(h, p);
        }

        var second = new Point(p.X + 1, p.Y + 1); // 두 번째 누름은 몇 픽셀 어긋나도 점을 더하지 않는다.
        h.Window.MouseDown(second, MouseButton.Left);
        h.Window.MouseUp(second, MouseButton.Left);
        Harness.Pump();
        EditAsserts.Rearmed(d.Edit, EditTool.Polyline);
        Assert.Null(edited);
        var poly = Assert.Single(Polylines(d));
        Assert.Equal(onLastPoint ? 2 : 3, poly.Vertices.Count);
        Assert.False(poly.IsClosed);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-393")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC393_CloseByC_NeedsThreePoints()
    {
        using var h = await OpenedAsync();
        var d = Start(h);
        Points(d, (10, 10));
        Press(h, Canvas(h), Key.C, PhysicalKey.C);
        Assert.Equal((EditTool.Polyline, Strings.Get("err.polyline.closeNeedsThree")), (d.Edit.Tool, d.Edit.ErrorText));
        Points(d, (30, 10));
        Assert.False(h.Vm.SubmitInput("c"));
        Assert.Equal(Strings.Get("err.polyline.closeNeedsThree"), d.Edit.ErrorText);
        Points(d, (30, 25));
        Press(h, Canvas(h), Key.None, PhysicalKey.C); // 한글 입력 상태
        var p = Assert.Single(Polylines(d));
        Assert.True(p.IsClosed);
        AssertPoints(p, (10, 10), (30, 10), (30, 25));
        EditAsserts.Rearmed(d.Edit, EditTool.Polyline);
        Assert.Equal(Strings.Format("status.polylineClosed", ("n", 3)), h.Vm.StatusMessage);

        Start(h);
        Points(d, (10, 40), (30, 40), (30, 55));
        Assert.True(h.Vm.SubmitInput(" C "));
        Assert.True(Polylines(d)[1].IsClosed);
    }

    [AvaloniaTheory]
    [InlineData(0.001, true)]
    [InlineData(0.0011, false)]
    [Trait("AC", "AC-394")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC394_RepickFirstVertex_ClosesOrWarns(double offset, bool closes)
    {
        using var h = await OpenedAsync();
        var d = Start(h);
        Points(d, (10, 10), (30, 10));
        if (closes)
        {
            Assert.False(d.Edit.SubmitPoint(new Point2(10 + offset, 10)));
            Assert.Equal(Strings.Get("err.polyline.closeNeedsThree"), d.Edit.ErrorText);
            Assert.Equal(2, d.Edit.PendingPath!.Count);
        }

        Points(d, (30, 25));
        Assert.True(d.Edit.SubmitPoint(new Point2(10 + offset, 10)));
        if (closes)
        {
            var p = Assert.Single(Polylines(d));
            Assert.True(p.IsClosed);
            Assert.Equal(3, p.Vertices.Count);
        }
        else
        {
            Assert.Empty(Polylines(d));
            Assert.Equal(4, d.Edit.PendingPath!.Count);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-394")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC394_SnapClickAndTypedCoordinateOnFirstVertex_Close()
    {
        using var h = await OpenedAsync(snap: true);
        var d = Start(h);
        Points(d, (10, 10), (50, 10), (50, 40));
        var first = Win(h, 10, 10);
        Click(h, new Point(first.X + 3, first.Y + 2)); // 진행 중 첫 점에 스냅
        Assert.True(Assert.Single(Polylines(d)).IsClosed);

        Start(h);
        Points(d, (10, 50), (50, 50), (50, 70));
        Assert.True(h.Vm.SubmitInput("10,50"));
        Assert.True(Polylines(d)[1].IsClosed);
        Assert.Equal(3, Polylines(d)[1].Vertices.Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-395")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC395_SamePointRejected_CollinearAndCrossingAllowed()
    {
        using var h = await OpenedAsync();
        var d = Start(h);
        Points(d, (5, 0));
        foreach (var x in new[] { 5.0, 5.001 })
        {
            Assert.False(d.Edit.SubmitPoint(new Point2(x, 0)));
            Assert.Equal(Strings.Get("err.polyline.samePoint"), d.Edit.ErrorText);
            Assert.Single(d.Edit.PendingPath!);
        }

        Points(d, (5.0011, 0), (20, 0), (40, 0), (40, 20), (20, -10));
        Assert.Null(d.Edit.ErrorText);
        d.Edit.Enter();
        Assert.Equal(6, Assert.Single(Polylines(d)).Vertices.Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-396")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC396_TooFewPoints_NoEntityNoUndoNoDirty()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var count = d.Model.ModelSpace.Count;
        var before = h.Vm.StatusMessage;
        Start(h);
        d.Edit.Enter();
        Assert.False(d.Edit.IsActive);
        Assert.Equal(before, h.Vm.StatusMessage);

        foreach (var finish in new Action[] { () => d.Edit.Enter(), () => h.Vm.SubmitInput(string.Empty) })
        {
            Start(h);
            Points(d, (10, 10));
            finish();
            EditAsserts.Rearmed(d.Edit, EditTool.Polyline);
            Assert.Equal(Strings.Get("status.polylineNeedsTwo"), h.Vm.StatusMessage);
        }

        Start(h);
        var p = Win(h, 20, 20);
        Click(h, p);
        h.Window.MouseDown(p, MouseButton.Left);
        h.Window.MouseUp(p, MouseButton.Left);
        Harness.Pump();
        EditAsserts.Rearmed(d.Edit, EditTool.Polyline);
        Assert.Equal(count, d.Model.ModelSpace.Count);
        Assert.Equal(0, d.Session.Stack.UndoCount);
        Assert.False(d.IsDirty);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-397")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC397_UndoPoint_ByUBackspaceCtrlZButton_StackUntouched()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Vm.StartEditCommand.Execute("Line");
        d.Edit.SubmitPoint(new Point2(0, 10));
        d.Edit.SubmitPoint(new Point2(10, 10));
        d.Edit.Cancel();
        var count = d.Model.ModelSpace.Count;
        d.Undo();
        d.Redo();
        d.Undo(); // 기존 실행 취소·다시 실행 기록이 있는 상태
        Assert.True(d.CanRedo);

        Start(h);
        for (var i = 1; i <= 8; i++)
        {
            Points(d, (10 * i, 30));
        }

        Assert.True(d.CanUndo);
        Assert.False(d.CanRedo);
        Assert.False(d.Redo());
        var undoButton = h.Find<Button>("S4.EditBar.Undo");
        Assert.True(undoButton.IsEffectivelyEnabled);
        var steps = new Action[]
        {
            () => Press(h, Canvas(h), Key.U, PhysicalKey.U),
            () => Press(h, Canvas(h), Key.Back, PhysicalKey.Backspace),
            () => Press(h, Canvas(h), Key.Z, PhysicalKey.Z, RawInputModifiers.Control),
            () => Press(h, Input(h), Key.Back, PhysicalKey.Backspace),
            () => Press(h, Input(h), Key.Z, PhysicalKey.Z, RawInputModifiers.Control),
            () => Assert.True(h.Vm.SubmitInput("u")),
            () => undoButton.Command!.Execute(null),
        };
        var left = 8;
        foreach (var step in steps)
        {
            step();
            left--;
            Assert.Equal(left, d.Edit.PendingPath!.Count);
            Assert.Equal(EditTool.Polyline, d.Edit.Tool);
        }

        // 상자에 글자가 있으면 Backspace는 글자 편집이다.
        d.Edit.InputText = "12";
        Harness.Pump();
        Input(h).CaretIndex = 2;
        Press(h, Input(h), Key.Back, PhysicalKey.Backspace);
        Assert.Equal("1", d.Edit.InputText);
        Assert.Single(d.Edit.PendingPath!);
        d.Edit.InputText = string.Empty;

        Assert.True(d.Edit.UndoPoint()); // 첫 점까지 빼면 첫 점 단계, @ 기준점은 명령 시작 전 값
        Assert.Equal(EditStage.PolylineFirst, d.Edit.Stage);
        Assert.True(h.Vm.SubmitInput("@0,0"));
        Assert.Equal(new Point2(10, 10), d.Edit.PendingPath![0]);
        d.Escape();
        Assert.Equal(count - 1, d.Model.ModelSpace.Count);
        Assert.True(d.CanRedo);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-398")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC398_EscOtherCommandClose_DiscardPoints()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        var count = d.Model.ModelSpace.Count;
        foreach (var stop in new Action[]
        {
            () => Press(h, Canvas(h), Key.Escape, PhysicalKey.Escape),
            () => Press(h, Input(h), Key.Escape, PhysicalKey.Escape),
            () => h.Vm.StartEditCommand.Execute("Line"),
        })
        {
            Start(h);
            Points(d, (10, 10), (30, 10), (30, 30));
            stop();
            Assert.Null(d.Edit.PendingPath);
            Assert.NotEqual(EditTool.Polyline, d.Edit.Tool);
            Assert.Equal(count, d.Model.ModelSpace.Count);
            Assert.Equal(0, d.Session.Stack.UndoCount);
            Assert.Contains(Sample.H(1), d.Session.Selection.Handles);
            d.Edit.Cancel();
        }

        Start(h);
        Points(d, (10, 10), (30, 10));
        await h.Vm.CloseDrawingCommand.ExecuteAsync(null);
        Harness.Pump();
        Assert.Null(h.Vm.Drawing);
        Assert.Equal(count, d.Model.ModelSpace.Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-399")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC399_Preview_PathRubberBandAndClosingSegment_NotInModel()
    {
        using var h = await OpenedAsync();
        var d = Start(h);
        var count = d.Model.ModelSpace.Count;
        d.UpdateCursor(new Point2(1, 1));
        Assert.Null(d.Edit.PreviewPath);
        Points(d, (10, 10));
        d.UpdateCursor(new Point2(20, 20));
        Assert.Equal([new Point2(10, 10), new Point2(20, 20)], d.Edit.PreviewPath!);
        Points(d, (30, 10));
        Assert.Null(d.Edit.PreviewClosingSegment);
        Points(d, (30, 30));
        Assert.Equal((new Point2(30, 30), new Point2(10, 10)), d.Edit.PreviewClosingSegment);
        d.UpdateCursor(null);
        Assert.Equal(3, d.Edit.PreviewPath!.Count); // 커서가 없어도 확정 구간은 남는다.
        h.Window.CaptureRenderedFrame()?.Dispose();
        Assert.Equal(count, d.Model.ModelSpace.Count);
        Assert.False(d.IsDirty);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-400")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC400_SnapToPendingVertexAndSegmentMidpoint()
    {
        using var h = await OpenedAsync(snap: true);
        var d = Start(h);
        Points(d, (10, 20), (50, 20), (50, 60));
        var mid = Win(h, 30, 20);
        h.Window.MouseMove(new Point(mid.X + 3, mid.Y - 3));
        Harness.Pump();
        Assert.Equal(new Point2(30, 20), d.Edit.Cursor);
        Click(h, new Point(mid.X + 3, mid.Y - 3));
        Assert.Equal(new Point2(30, 20), d.Edit.PendingPath![^1]);
        var end = Win(h, 50, 60);
        Click(h, new Point(end.X - 3, end.Y + 3));
        Assert.Equal(new Point2(50, 60), d.Edit.PendingPath![^1]);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-420")]
    [Trait("AC", "AC-421")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC421_Polyline_OneUndo_DirtySelectModeAndPropertyPanel()
    {
        using var h = await OpenedAsync();
        var d = Start(h);
        var count = d.Model.ModelSpace.Count;
        Points(d, (10, 10), (30, 10), (30, 25), (15, 30), (10, 25));
        d.Edit.Enter();
        var p = Assert.Single(Polylines(d));
        Assert.Empty(d.Session.Selection.Handles); // 새 객체는 자동 선택하지 않는다 [가정]
        Assert.True(d.IsDirty);
        Assert.Equal(1, d.Session.Stack.UndoCount);
        d.Session.Selection.Set([p.Handle]);
        Assert.NotEmpty(d.Properties.Rows);
        d.Undo();
        Assert.Equal(count, d.Model.ModelSpace.Count);
        d.Redo();
        Assert.Equal(p.Handle, Assert.Single(Polylines(d)).Handle);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-422")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC422_LockedHiddenFrozenLayer()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.True(d.Session.SetCurrentLayer(Sample.Locked).IsSuccess);
        Start(h);
        Points(d, (10, 10), (30, 10), (30, 25));
        d.Edit.Enter();
        Assert.Equal(Strings.Get("err.LayerLocked.draw"), d.Edit.ErrorText);
        Assert.Equal((EditStage.PolylineNext, 3), (d.Edit.Stage, d.Edit.PendingPath!.Count));
        Assert.False(d.Edit.ClosePolyline());
        Assert.Empty(Polylines(d));
        d.Escape();

        foreach (var layer in new[] { Sample.Off, Sample.Frozen })
        {
            Assert.True(d.Session.SetCurrentLayer(layer).IsSuccess);
            Start(h);
            Assert.Equal(Strings.Get("prompt.warn.currentLayerHidden"), d.Edit.WarningText);
            Points(d, (10, 10), (30, 10));
            d.Edit.Enter();
            Assert.Equal(layer, Polylines(d)[^1].Layer);
            Assert.Equal(Strings.Format("status.drawnHidden", ("kind", Strings.Get("tool.polyline"))), h.Vm.StatusMessage);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-423")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC423_Blocked_ReadOnlyUnsavableSaving()
    {
        using (var ro = await OpenedAsync(ReadOnlyReason.HandleSeedInvalid))
        {
            var d = ro.Vm.Drawing!;
            Start(ro);
            Press(ro, Canvas(ro), Key.P, PhysicalKey.P);
            Assert.False(d.Edit.IsActive);
            Assert.False(ro.Find<Button>("S4.EditBar.Polyline").IsEffectivelyEnabled);
            Assert.False(ro.Find<MenuItem>("S4.Menu.Edit.Polyline").IsEnabled);
        }

        using var h = await OpenedAsync();
        var drawing = h.Vm.Drawing!;
        var count = drawing.Model.ModelSpace.Count;
        drawing.IsSaveBlocked = true;
        Start(h);
        Assert.False(drawing.Edit.IsActive);
        drawing.IsSaveBlocked = false;
        foreach (var act in new Func<bool>[]
        {
            () => drawing.Edit.SubmitPoint(new Point2(50, 50)),
            () => h.Vm.SubmitInput("50,50"),
            () => h.Vm.SubmitInput(string.Empty),
            () => drawing.Edit.ClosePolyline(),
            () => drawing.Edit.FinishPolyline(),
        })
        {
            Start(h);
            Points(drawing, (10, 10), (30, 10), (30, 25));
            drawing.IsSaving = true;
            _ = act();
            Assert.False(drawing.Edit.IsActive);
            Assert.Null(drawing.Edit.PendingPath);
            drawing.IsSaving = false;
            Assert.Equal(count, drawing.Model.ModelSpace.Count);
            Assert.False(drawing.IsDirty);
        }
    }

    [AvaloniaTheory]
    [InlineData("ko")]
    [InlineData("en")]
    [Trait("AC", "AC-424")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC424_StringsAndIds_BothLanguages(string language)
    {
        using var h = Harness.Create(language: language);
        await h.Vm.OpenPathAsync(h.OpenFake("폴리선.dwg", Sample.Doc(Base())));
        Harness.Pump();
        var button = h.Find<Button>("S4.EditBar.Polyline");
        var name = language == "ko" ? "폴리선" : "Polyline";
        Assert.Equal(name, AutomationProperties.GetName(button));
        Assert.Equal(Strings.Format("tip.editbar.format", ("name", name), ("key", "P")), ToolTip.GetTip(button));
        Assert.Equal(name, h.Find<MenuItem>("S4.Menu.Edit.Polyline").Header);
        foreach (var key in new[]
        {
            "prompt.polylineFirst", "prompt.polylineNext1", "prompt.polylineNext2", "prompt.polylineNext", "prompt.placeholder.polyline",
            "err.polyline.samePoint", "err.polyline.closeNeedsThree", "status.polylineDrawn", "status.polylineClosed", "status.polylineNeedsTwo",
        })
        {
            Assert.NotEqual(key, Strings.Get(key));
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-424")]
    [Trait("Screen", "S-14")]
    public async Task S14_AC424_WorkWindow_DrawsPolyline()
    {
        using var h = await OpenedAsync();
        var library = new JsonSymbolLibraryStore(h.Paths.SymbolsFile, Serilog.Core.Logger.None);
        var work = new SymbolWorkViewModel(new SymbolLibraryContext(library, h.Dialogs, () => h.Vm.Settings));
        var window = new SymbolWorkWindow(work);
        window.Show();
        Harness.Pump();
        var d = work.Drawing;
        d.SetSnapEnabled(false);
        var button = window.GetVisualDescendants().OfType<Button>().Single(b => AutomationProperties.GetAutomationId(b) == "S14.Work.Polyline");
        var canvas = window.GetVisualDescendants().OfType<DrawingCanvas>().Single();
        var input = window.GetVisualDescendants().OfType<TextBox>().Single(b => AutomationProperties.GetAutomationId(b) == "S14.Work.Input");

        void Key_(Control target, Key key, PhysicalKey physical)
        {
            target.Focus();
            window.KeyPress(key, RawInputModifiers.None, physical, null);
            window.KeyRelease(key, RawInputModifiers.None, physical, null);
            Harness.Pump();
        }

        button.Command!.Execute(button.CommandParameter);
        Harness.Pump();
        Assert.True(work.IsPolylineActive);
        Assert.Contains("active", button.Classes);
        Points(d, (0, 0), (10, 0), (10, 10), (0, 10), (-5, 5));
        Assert.True(work.CanUndo);
        Key_(canvas, Key.U, PhysicalKey.U);
        Key_(input, Key.Back, PhysicalKey.Backspace);
        work.UndoCommand.Execute(null);
        Assert.Equal(2, d.Edit.PendingPath!.Count);
        Points(d, (10, 10), (0, 10));
        Key_(canvas, Key.C, PhysicalKey.C);
        Assert.True(Assert.Single(Polylines(d)).IsClosed);
        Assert.True(work.IsPolylineActive); // 닫은 뒤에도 도구 유지
        EditAsserts.Rearmed(d.Edit, EditTool.Polyline);
        Assert.True(work.CanSave);

        Key_(canvas, Key.P, PhysicalKey.P);
        Assert.True(work.IsPolylineActive);
        window.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-401")]
    [Trait("AC", "AC-421")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC401_Rectangle_BarMenuKey_TwoClicks_CreatesClosedPolyline_OneUndo()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var button = h.Find<Button>("S4.EditBar.Rectangle");
        var menu = h.Find<MenuItem>("S4.Menu.Edit.Rectangle");
        Assert.Equal("B", menu.InputGesture!.ToString());
        var background = d.Background;
        foreach (var start in new Action[]
        {
            () => button.Command!.Execute(button.CommandParameter),
            () => menu.Command!.Execute(menu.CommandParameter),
            () => Press(h, Canvas(h), Key.B, PhysicalKey.B),
            () => Press(h, Canvas(h), Key.None, PhysicalKey.B), // 한글 입력 상태
        })
        {
            start();
            Harness.Pump();
            Assert.Equal((EditTool.Rectangle, EditStage.RectFirst), (d.Edit.Tool, d.Edit.Stage));
            Assert.Contains("active", button.Classes);
            Assert.Equal(Strings.Get("prompt.rectFirst"), d.Prompt);
            d.Escape();
        }

        Press(h, Canvas(h), Key.B, PhysicalKey.B, RawInputModifiers.Control); // Ctrl+B는 배경색
        Assert.False(d.Edit.IsActive);
        Assert.NotEqual(background, d.Background);

        var count = d.Model.ModelSpace.Count;
        Press(h, Canvas(h), Key.B, PhysicalKey.B);
        Click(h, Win(h, 10, 20));
        Assert.Equal(Strings.Get("prompt.rectSecond"), d.Prompt);
        Click(h, Win(h, 40, 50));
        var p = Assert.Single(Polylines(d));
        Assert.True(p.IsClosed);
        Assert.Equal(4, p.Vertices.Count);
        Assert.InRange(p.Vertices[0].Point.X, 9.5, 10.5);
        Assert.InRange(p.Vertices[2].Point.Y, 49.5, 50.5);
        EditAsserts.Rearmed(d.Edit, EditTool.Rectangle);
        Assert.True(d.IsDirty);
        Assert.Equal(1, d.Session.Stack.UndoCount);
        d.Undo();
        Assert.Equal(count, d.Model.ModelSpace.Count);
        d.Redo();
        Assert.Equal(p.Handle, Assert.Single(Polylines(d)).Handle);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-402")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC402_RelativeSecondCorner_AndSnap()
    {
        using var h = await OpenedAsync(snap: true);
        var d = h.Vm.Drawing!;
        h.Vm.StartEditCommand.Execute("Rectangle");
        Assert.True(h.Vm.SubmitInput("20,30"));
        Assert.True(h.Vm.SubmitInput("@-10,-5"));
        AssertPoints(Polylines(d)[0], (10, 25), (20, 25), (20, 30), (10, 30));
        Assert.Equal(Strings.Format("status.rectangleDrawn", ("w", "10.000"), ("h", "5.000")), h.Vm.StatusMessage);

        h.Vm.StartEditCommand.Execute("Rectangle");
        var end = Win(h, 0, 0);
        Click(h, new Point(end.X + 3, end.Y - 3)); // 기존 선의 끝점에 스냅
        var far = Win(h, 100, 80);
        Click(h, new Point(far.X - 3, far.Y + 3));
        AssertPoints(Polylines(d)[1], (0, 0), (100, 0), (100, 80), (0, 80));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-404")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC404_Preview_HiddenWhenZeroSize_EscCancels()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Vm.StartEditCommand.Execute("Rectangle");
        Points(d, (10, 10));
        d.UpdateCursor(new Point2(30, 10));
        Assert.Null(d.Edit.PreviewPath);
        d.UpdateCursor(new Point2(30, 20));
        Assert.Equal(5, d.Edit.PreviewPath!.Count);
        d.Escape();
        Assert.False(d.Edit.IsActive);
        Assert.Null(d.Edit.PreviewPath);
        Assert.False(d.IsDirty);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-403")]
    [Trait("AC", "AC-404")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC403_AC404_DegenerateStaysOnSecondCorner_PreviewHidden_EscCancels()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var count = d.Model.ModelSpace.Count;
        h.Vm.StartEditCommand.Execute("Rectangle");
        Assert.True(d.Edit.SubmitPoint(new Point2(10, 10)));
        foreach (var (x, y) in new[] { (10.0, 10.0), (10.001, 30.0), (30.0, 10.001) })
        {
            d.UpdateCursor(new Point2(x, y));
            Assert.Null(d.Edit.PreviewPath);
            Assert.False(d.Edit.SubmitPoint(new Point2(x, y)));
            Assert.Equal(Strings.Get("err.RectangleDegenerate"), d.Edit.ErrorText);
            Assert.Equal(EditStage.RectSecond, d.Edit.Stage);
        }

        d.UpdateCursor(new Point2(30, 20));
        Assert.Equal(
            [new Point2(10, 10), new Point2(30, 10), new Point2(30, 20), new Point2(10, 20), new Point2(10, 10)],
            d.Edit.PreviewPath!);
        Assert.Null(d.Edit.PreviewClosingSegment);
        Press(h, Canvas(h), Key.Escape, PhysicalKey.Escape);
        Assert.False(d.Edit.IsActive);
        Assert.Null(d.Edit.PreviewPath);
        Assert.Equal(count, d.Model.ModelSpace.Count);
        Assert.Equal(0, d.Session.Stack.UndoCount);
        Assert.False(d.IsDirty);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-422")]
    [Trait("AC", "AC-423")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC422_Rectangle_LockedHidden_AndBlockedWhileSaving()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var count = d.Model.ModelSpace.Count;
        Assert.True(d.Session.SetCurrentLayer(Sample.Locked).IsSuccess);
        h.Vm.StartEditCommand.Execute("Rectangle");
        Points(d, (10, 10));
        Assert.False(d.Edit.SubmitPoint(new Point2(30, 30)));
        Assert.Equal(Strings.Get("err.LayerLocked.draw"), d.Edit.ErrorText);
        Assert.Equal(EditStage.RectSecond, d.Edit.Stage);

        Assert.True(d.Session.SetCurrentLayer(Sample.Off).IsSuccess);
        h.Vm.StartEditCommand.Execute("Rectangle");
        Assert.Equal(Strings.Get("prompt.warn.currentLayerHidden"), d.Edit.WarningText);
        Points(d, (10, 10), (30, 30));
        Assert.Equal(Strings.Format("status.drawnHidden", ("kind", Strings.Get("tool.rectangle"))), h.Vm.StatusMessage);

        h.Vm.StartEditCommand.Execute("Rectangle");
        Points(d, (40, 40));
        d.IsSaving = true;
        Assert.False(d.Edit.SubmitPoint(new Point2(50, 50)));
        Assert.False(d.Edit.IsActive);
        h.Vm.StartEditCommand.Execute("Rectangle");
        Assert.False(d.Edit.IsActive);
        d.IsSaving = false;
        Assert.Equal(count + 1, d.Model.ModelSpace.Count);
    }

    [AvaloniaTheory]
    [InlineData("ko")]
    [InlineData("en")]
    [Trait("AC", "AC-424")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC424_Rectangle_StringsAndIds_AndWorkWindow(string language)
    {
        using var h = Harness.Create(language: language);
        await h.Vm.OpenPathAsync(h.OpenFake("사각형.dwg", Sample.Doc(Base())));
        Harness.Pump();
        var name = language == "ko" ? "사각형" : "Rectangle";
        var button = h.Find<Button>("S4.EditBar.Rectangle");
        Assert.Equal(name, AutomationProperties.GetName(button));
        Assert.Equal(Strings.Format("tip.editbar.format", ("name", name), ("key", "B")), ToolTip.GetTip(button));
        Assert.Equal(name, h.Find<MenuItem>("S4.Menu.Edit.Rectangle").Header);
        foreach (var key in new[] { "prompt.rectFirst", "prompt.rectSecond", "err.RectangleDegenerate", "status.rectangleDrawn" })
        {
            Assert.NotEqual(key, Strings.Get(key));
        }

        var library = new JsonSymbolLibraryStore(h.Paths.SymbolsFile, Serilog.Core.Logger.None);
        var work = new SymbolWorkViewModel(new SymbolLibraryContext(library, h.Dialogs, () => h.Vm.Settings));
        var window = new SymbolWorkWindow(work);
        window.Show();
        Harness.Pump();
        var tool = window.GetVisualDescendants().OfType<Button>().Single(b => AutomationProperties.GetAutomationId(b) == "S14.Work.Rectangle");
        Assert.Equal(name, AutomationProperties.GetName(tool));
        tool.Command!.Execute(tool.CommandParameter);
        Harness.Pump();
        Assert.True(work.IsRectangleActive);
        Points(work.Drawing, (0, 0), (10, 5));
        Assert.True(Assert.Single(Polylines(work.Drawing)).IsClosed);
        Assert.True(work.IsRectangleActive);
        EditAsserts.Rearmed(work.Drawing.Edit, EditTool.Rectangle);
        window.Close();
    }

    // ---- 닫힌 폴리선 표시(AC-425)와 사각형 끌어서 그리기(AC-426) ----

    private static PolylineEntity Poly(ulong handle, bool closed, params (double X, double Y, double Bulge)[] v) =>
        new(Sample.H(handle), Sample.Outline, CadColor.ByLayer, "ByLayer",
            [.. v.Select(p => new PolylineVertex(new Point2(p.X, p.Y), p.Bulge))], closed, PolylineSource.LightWeight, 0);

    private static async Task<(int Count, List<Point2> Points)> DrawnOpAsync(DrawingModel model)
    {
        using var h = await OpenedAsync(model: model);
        var display = h.Vm.Drawing!.Display;
        var op = Assert.Single(display.Ops);
        return (op.Points.Length, [.. op.Points.Select(p => new Point2(Math.Round(p.X + display.LocalOrigin.X, 3), Math.Round(p.Y + display.LocalOrigin.Y, 3)))]);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-425")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC425_ClosedPolyline_DrawsClosingSide_OpenUnchanged()
    {
        (double, double, double)[] square = [(0, 0, 0), (10, 0, 0), (10, 5, 0), (0, 5, 0)];
        var closed = await DrawnOpAsync(Sample.Model([Poly(1, true, square)]));
        Assert.Equal([new(0, 0), new(10, 0), new(10, 5), new(0, 5), new(0, 0)], closed.Points);
        var open = await DrawnOpAsync(Sample.Model([Poly(1, false, square)]));
        Assert.Equal([new(0, 0), new(10, 0), new(10, 5), new(0, 5)], open.Points);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-425")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC425_ClosedPolyline_LastBulgeSegment_DrawnToStart()
    {
        var drawn = await DrawnOpAsync(Sample.Model([Poly(1, true, (0, 0, 0), (10, 0, 0), (10, 10, 0), (0, 10, 1))]));
        Assert.Equal(new Point2(0, 0), drawn.Points[^1]);
        Assert.True(drawn.Count > 10);
        Assert.Equal(-5, drawn.Points.Min(p => p.X), 2);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-425")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC425_ClosedPolylineInsideBlock_DrawsClosingSide()
    {
        var block = new BlockDefinition("RECT", new Point2(0, 0), false, false, null,
            new EntityCollection([Poly(0x901, true, (0, 0, 0), (10, 0, 0), (10, 5, 0), (0, 5, 0))]), Sample.H(0x900));
        var insert = new InsertEntity(Sample.H(1), Sample.Outline, CadColor.ByLayer, "ByLayer", "RECT", new Point2(100, 0), new Vector2(1, 1), 0, []);
        var drawn = await DrawnOpAsync(Sample.Model([insert], blocks: [block]));
        Assert.Equal([new(100, 0), new(110, 0), new(110, 5), new(100, 5), new(100, 0)], drawn.Points);
    }

    private static (double X, double Y)[] Corners(PolylineEntity p) =>
        [.. p.Vertices.Select(v => (Math.Round(v.Point.X), Math.Round(v.Point.Y)))];

    private static DrawingViewModel StartRectangle(Harness h)
    {
        h.Vm.StartEditCommand.Execute("Rectangle");
        Harness.Pump();
        return h.Vm.Drawing!;
    }

    private static void Down(Harness h, Point p)
    {
        h.Window.MouseMove(p);
        h.Window.MouseDown(p, MouseButton.Left);
        Harness.Pump();
    }

    private static void Move(Harness h, Point p)
    {
        h.Window.MouseMove(p, RawInputModifiers.LeftMouseButton);
        Harness.Pump();
    }

    private static void Up(Harness h, Point p)
    {
        h.Window.MouseUp(p, MouseButton.Left);
        Harness.Pump();
    }

    private static (Point, Point)? Rubber(Harness h) => Canvas(h).Children.OfType<OverlayLayer>().Single().Rubber;

    private static void LoseCapture(Harness h) =>
        Canvas(h).RaiseEvent(new PointerCaptureLostEventArgs(Canvas(h), new Pointer(0, PointerType.Mouse, true)));

    [AvaloniaFact]
    [Trait("AC", "AC-426")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC426_Rectangle_DragDrawsWithPreview_NoSelectionWindow()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(2)]);
        StartRectangle(h);
        Down(h, Win(h, -5, -5));
        Move(h, Win(h, 50, 10));
        Move(h, Win(h, 105, 20));
        Assert.Null(Rubber(h));
        Assert.Equal(EditStage.RectSecond, d.Edit.Stage);
        Assert.Equal(5, d.Edit.PreviewPath!.Count);
        Up(h, Win(h, 105, 20));
        Assert.Equal([(-5.0, -5.0), (105.0, -5.0), (105.0, 20.0), (-5.0, 20.0)], Corners(Assert.Single(Polylines(d))));
        Assert.Equal([Sample.H(2)], d.Session.Selection.Handles);
        EditAsserts.Rearmed(d.Edit, EditTool.Rectangle);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-426")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC426_Rectangle_SmallJitterIsClick_SecondCornerShakeUsesReleasePoint()
    {
        using var h = await OpenedAsync();
        var d = StartRectangle(h);
        var first = Win(h, 10, 10);
        Down(h, first);
        Move(h, first + new Point(3, 0));
        Assert.Equal(EditStage.RectFirst, d.Edit.Stage);
        Up(h, first);
        Assert.Equal(EditStage.RectSecond, d.Edit.Stage);
        Down(h, Win(h, 40, 30));
        Move(h, Win(h, 60, 50));
        Assert.Null(Rubber(h));
        Up(h, Win(h, 60, 50));
        Assert.Equal([(10.0, 10.0), (60.0, 10.0), (60.0, 50.0), (10.0, 50.0)], Corners(Assert.Single(Polylines(d))));
        Assert.Empty(d.Session.Selection.Handles);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-426")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC426_Rectangle_DragWithZeroHeight_ShowsErrorAndKeepsFirstCorner()
    {
        using var h = await OpenedAsync();
        var d = StartRectangle(h);
        Down(h, Win(h, 10, 10));
        Move(h, Win(h, 60, 10));
        Up(h, Win(h, 60, 10));
        Assert.Equal(EditStage.RectSecond, d.Edit.Stage);
        Assert.Equal(Strings.Get("err.RectangleDegenerate"), d.Edit.ErrorText);
        Assert.Empty(Polylines(d));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-426")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC426_Rectangle_CaptureLostDropsFirstCorner_EscCancels()
    {
        using var h = await OpenedAsync();
        var d = StartRectangle(h);
        Down(h, Win(h, 10, 10));
        Move(h, Win(h, 60, 40));
        LoseCapture(h);
        Assert.Equal((EditTool.Rectangle, EditStage.RectFirst), (d.Edit.Tool, d.Edit.Stage));
        Up(h, Win(h, 60, 40));
        Assert.Equal(EditStage.RectFirst, d.Edit.Stage);

        Down(h, Win(h, 10, 10));
        Move(h, Win(h, 60, 40));
        Press(h, Canvas(h), Key.Escape, PhysicalKey.Escape);
        Up(h, Win(h, 60, 40));
        Assert.False(d.Edit.IsActive);
        Assert.Empty(Polylines(d));
        Assert.Empty(d.Session.Selection.Handles);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-426")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC426_Rectangle_DragSnapsBothCorners()
    {
        using var h = await OpenedAsync(snap: true);
        var d = StartRectangle(h);
        Down(h, Win(h, 0, 0) + new Point(3, -3));
        Move(h, Win(h, 50, 40));
        Up(h, Win(h, 100, 80) + new Point(-3, 3));
        var p = Assert.Single(Polylines(d));
        AssertPoints(p, (0, 0), (100, 0), (100, 80), (0, 80));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-426")]
    [Trait("Screen", "S-14")]
    public async Task S14_AC426_Rectangle_DragInWorkWindow()
    {
        using var h = Harness.Create();
        var library = new JsonSymbolLibraryStore(h.Paths.SymbolsFile, Serilog.Core.Logger.None);
        var work = new SymbolWorkViewModel(new SymbolLibraryContext(library, h.Dialogs, () => h.Vm.Settings));
        var window = new SymbolWorkWindow(work);
        window.Show();
        Harness.Pump();
        work.Drawing.SetSnapEnabled(false);
        var tool = window.GetVisualDescendants().OfType<Button>().Single(b => AutomationProperties.GetAutomationId(b) == "S14.Work.Rectangle");
        tool.Command!.Execute(tool.CommandParameter);
        Harness.Pump();
        var canvas = window.GetVisualDescendants().OfType<DrawingCanvas>().Single();
        var from = canvas.TranslatePoint(new Point(100, 100), window)!.Value;
        var to = from + new Point(80, 60);
        window.MouseMove(from);
        window.MouseDown(from, MouseButton.Left);
        window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        window.MouseUp(to, MouseButton.Left);
        Harness.Pump();
        Assert.True(Assert.Single(Polylines(work.Drawing)).IsClosed);
        window.Close();
    }

    private static List<CircleEntity> Circles(DrawingViewModel d) => [.. d.Model.ModelSpace.OfType<CircleEntity>()];

    private static DrawingViewModel StartCircle(Harness h, CircleMode mode)
    {
        h.Vm.Drawing!.Edit.SetCircleMode(mode);
        h.Vm.StartEditCommand.Execute("Circle");
        Harness.Pump();
        return h.Vm.Drawing!;
    }

    private static void AssertCircle(CircleEntity c, double x, double y, double r)
    {
        Assert.Equal(x, c.Center.X, 6);
        Assert.Equal(y, c.Center.Y, 6);
        Assert.Equal(r, c.Radius, 6);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-405")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC405_CircleMode_PanelKeysAndMemory()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var panel = h.Find<Border>("S4.DrawMode");
        Assert.False(panel.IsEffectivelyVisible);
        h.Vm.StartEditCommand.Execute("Circle");
        Harness.Pump();
        Assert.True(panel.IsEffectivelyVisible);
        RadioButton Radio(string mode) => h.Find<RadioButton>("S4.DrawMode.Circle." + mode);
        Assert.True(Radio("CenterRadius").IsChecked);
        Assert.Equal(Strings.Get("drawMode.circle.twoPoint"), AutomationProperties.GetName(Radio("TwoPoint")));
        Assert.Equal(EditStage.CircleCenter, d.Edit.Stage);

        // O 순환 3단계, 점 지정 뒤에 바꾸면 버린다. Ctrl·Alt 조합은 무시.
        Points(d, (10, 10));
        Press(h, Canvas(h), Key.O, PhysicalKey.O);
        Assert.Equal(EditStage.CircleP1, d.Edit.Stage);
        Assert.True(Radio("TwoPoint").IsChecked);
        Assert.False(Radio("CenterRadius").IsChecked);
        Points(d, (20, 20));
        Press(h, Canvas(h), Key.None, PhysicalKey.O); // 한글 입력 상태
        Assert.Equal((EditStage.CircleP1, true), (d.Edit.Stage, Radio("ThreePoint").IsChecked == true));
        Press(h, Canvas(h), Key.O, PhysicalKey.O, RawInputModifiers.Alt);
        Assert.True(Radio("ThreePoint").IsChecked);
        Press(h, Canvas(h), Key.O, PhysicalKey.O);
        Assert.Equal(EditStage.CircleCenter, d.Edit.Stage);

        // 마우스 선택은 캔버스로 포커스를 돌리고, 키보드(←→)는 패널에 남는다.
        var two = Radio("TwoPoint");
        Click(h, two.TranslatePoint(new Point(8, two.Bounds.Height / 2), h.Window)!.Value);
        Assert.Equal(EditStage.CircleP1, d.Edit.Stage);
        Assert.True(two.IsChecked);
        Assert.True(Canvas(h).IsFocused);
        Press(h, two, Key.Right, PhysicalKey.ArrowRight);
        Assert.True(Radio("ThreePoint").IsChecked);
        Assert.True(Radio("ThreePoint").IsFocused);
        Press(h, Radio("CenterRadius"), Key.Space, PhysicalKey.Space);
        Assert.True(Radio("CenterRadius").IsChecked);
        Press(h, Radio("CenterRadius"), Key.O, PhysicalKey.O);
        Assert.True(Radio("TwoPoint").IsChecked);

        // 막대 단추를 다시 눌러도 순환하지 않고 기억한 방식으로 시작한다.
        d.Escape();
        Harness.Pump();
        Assert.False(panel.IsEffectivelyVisible);
        var button = h.Find<Button>("S4.EditBar.Circle");
        button.Command!.Execute(button.CommandParameter);
        button.Command!.Execute(button.CommandParameter);
        Harness.Pump();
        Assert.Equal(EditStage.CircleP1, d.Edit.Stage);
        Assert.Equal(CircleMode.TwoPoint, d.DrawModes.Circle);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-406")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC406_CenterRadius_DefaultUnchanged()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Vm.StartEditCommand.Execute("Circle");
        Assert.Equal(Strings.Get("prompt.circleCenter"), d.Prompt);
        Points(d, (10, 10));
        Assert.True(h.Vm.SubmitInput("5"));
        AssertCircle(Assert.Single(Circles(d)), 10, 10, 5);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-407")]
    [Trait("AC", "AC-409")]
    [Trait("AC", "AC-421")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC407_TwoAndThreePointCircle_ClickAndInput_OneUndoEach()
    {
        using var h = await OpenedAsync();
        var d = StartCircle(h, CircleMode.TwoPoint);
        Assert.Equal(Strings.Get("prompt.circle2First"), d.Prompt);
        Assert.True(h.Vm.SubmitInput("0,10"));
        Assert.Equal(Strings.Get("prompt.circle2Second"), d.Prompt);
        Assert.True(h.Vm.SubmitInput("@10,0"));
        AssertCircle(Circles(d)[0], 5, 10, 5);
        Assert.Equal(Strings.Format("status.circleDrawn", ("r", "5.000")), h.Vm.StatusMessage);
        EditAsserts.Rearmed(d.Edit, EditTool.Circle);
        Assert.Equal(1, d.Session.Stack.UndoCount);

        StartCircle(h, CircleMode.ThreePoint);
        Assert.Equal(Strings.Get("prompt.circle3First"), d.Prompt);
        Click(h, Win(h, 30, 20));
        Assert.Equal(Strings.Get("prompt.circle3Second"), d.Prompt);
        d.Escape();

        StartCircle(h, CircleMode.ThreePoint);
        Assert.True(h.Vm.SubmitInput("30,20"));
        Assert.True(h.Vm.SubmitInput("@-10,10"));
        Assert.Equal(Strings.Get("prompt.circle3Third"), d.Prompt);
        Assert.True(h.Vm.SubmitInput("@-10,-10")); // 직전 점(20,30) 기준
        AssertCircle(Circles(d)[1], 20, 20, 10);
        Assert.Equal(2, d.Session.Stack.UndoCount);
        d.Undo();
        Assert.Single(Circles(d));
        d.Redo();
        Assert.Equal(2, Circles(d).Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-408")]
    [Trait("AC", "AC-410")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC410_DegenerateRejected_StageKept()
    {
        using var h = await OpenedAsync();
        var d = StartCircle(h, CircleMode.TwoPoint);
        Points(d, (10, 10));
        Assert.False(d.Edit.SubmitPoint(new Point2(10.001, 10)));
        Assert.Equal((Strings.Get("err.circle2.degenerate"), EditStage.CircleP2), (d.Edit.ErrorText, d.Edit.Stage));
        Assert.False(d.Edit.SubmitPoint(new Point2(3e9, 10)));
        Assert.Equal(EditStage.CircleP2, d.Edit.Stage);

        StartCircle(h, CircleMode.ThreePoint);
        Points(d, (10, 10));
        Assert.False(d.Edit.SubmitPoint(new Point2(10.001, 10)));
        Assert.Equal((Strings.Get("err.circle3.samePoint"), EditStage.CircleP2), (d.Edit.ErrorText, d.Edit.Stage));
        Points(d, (30, 10));
        foreach (var p in new[] { new Point2(20, 10), new Point2(10, 10), new Point2(30, 10.0005) })
        {
            Assert.False(d.Edit.SubmitPoint(p));
            Assert.Equal((Strings.Get("err.circle3.degenerate"), EditStage.CircleP3), (d.Edit.ErrorText, d.Edit.Stage));
        }

        Assert.Empty(Circles(d));
        Assert.False(d.IsDirty);
        Points(d, (20, 20));
        Assert.Single(Circles(d));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-411")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC411_CirclePreview_ByStage()
    {
        using var h = await OpenedAsync();
        var d = StartCircle(h, CircleMode.TwoPoint);
        d.UpdateCursor(new Point2(5, 5));
        Assert.Null(d.Edit.PreviewCircle);
        Points(d, (10, 10));
        d.UpdateCursor(new Point2(20, 10));
        Assert.Equal((new Point2(15, 10), 5.0), d.Edit.PreviewCircle);
        Assert.Null(d.Edit.PreviewFrom);
        d.UpdateCursor(new Point2(10, 10));
        Assert.Null(d.Edit.PreviewCircle);

        StartCircle(h, CircleMode.ThreePoint);
        Points(d, (10, 10));
        d.UpdateCursor(new Point2(30, 10));
        Assert.Equal(new Point2(10, 10), d.Edit.PreviewFrom);
        Assert.Null(d.Edit.PreviewCircle);
        Points(d, (30, 10));
        Assert.Null(d.Edit.PreviewFrom);
        d.UpdateCursor(new Point2(20, 20));
        Assert.Equal(10, d.Edit.PreviewCircle!.Value.Radius, 9);
        d.UpdateCursor(new Point2(20, 10));
        Assert.Null(d.Edit.PreviewCircle);
        Assert.Empty(Circles(d));
    }

    [AvaloniaTheory]
    [InlineData(CircleMode.TwoPoint)]
    [InlineData(CircleMode.ThreePoint)]
    [Trait("AC", "AC-412")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC412_MultiPointCircle_RejectsBareNumber(CircleMode mode)
    {
        using var h = await OpenedAsync();
        var d = StartCircle(h, mode);
        Assert.False(h.Vm.SubmitInput("5"));
        Assert.Equal(Strings.Get("prompt.error.pointFormat"), d.Edit.ErrorText);
        Points(d, (10, 10));
        Assert.False(h.Vm.SubmitInput("5"));
        Assert.Equal(EditStage.CircleP2, d.Edit.Stage);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-422")]
    [Trait("AC", "AC-423")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC423_CircleModes_LockedLayerAndSaving()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.True(d.Session.SetCurrentLayer(Sample.Locked).IsSuccess);
        StartCircle(h, CircleMode.TwoPoint);
        Points(d, (10, 10));
        Assert.False(d.Edit.SubmitPoint(new Point2(20, 10)));
        Assert.Equal((Strings.Get("err.LayerLocked.draw"), EditStage.CircleP2), (d.Edit.ErrorText, d.Edit.Stage));

        d.IsSaving = true;
        d.Edit.SetCircleMode(CircleMode.ThreePoint);
        Assert.False(d.Edit.IsActive);
        d.IsSaving = false;
        Assert.Empty(Circles(d));
    }

    [AvaloniaTheory]
    [InlineData("ko")]
    [InlineData("en")]
    [Trait("AC", "AC-424")]
    [Trait("Screen", "S-14")]
    public async Task S14_AC424_CircleModes_StringsAndWorkWindow(string language)
    {
        using var h = Harness.Create(language: language);
        await h.Vm.OpenPathAsync(h.OpenFake("원.dwg", Sample.Doc(Base())));
        Harness.Pump();
        foreach (var key in new[]
        {
            "drawMode.label", "drawMode.circle.centerRadius", "drawMode.circle.twoPoint", "drawMode.circle.threePoint", "drawMode.circle.cycle",
            "prompt.circle2First", "prompt.circle2Second", "prompt.circle3First", "prompt.circle3Second", "prompt.circle3Third",
            "err.circle2.degenerate", "err.circle3.samePoint", "err.circle3.degenerate",
        })
        {
            Assert.NotEqual(key, Strings.Get(key));
        }

        var library = new JsonSymbolLibraryStore(h.Paths.SymbolsFile, Serilog.Core.Logger.None);
        var modes = new DrawModeMemory();
        var work = new SymbolWorkViewModel(new SymbolLibraryContext(library, h.Dialogs, () => h.Vm.Settings) { DrawModes = modes });
        var window = new SymbolWorkWindow(work);
        window.Show();
        Harness.Pump();
        work.StartEditCommand.Execute("Circle");
        Harness.Pump();
        var radio = window.GetVisualDescendants().OfType<RadioButton>().Single(r => AutomationProperties.GetAutomationId(r) == "S14.Work.DrawMode.Circle.TwoPoint");
        Assert.True(radio.IsEffectivelyVisible);
        radio.IsChecked = true;
        Harness.Pump();
        Assert.Equal(CircleMode.TwoPoint, modes.Circle);
        Points(work.Drawing, (0, 0), (10, 0));
        AssertCircle(Assert.Single(Circles(work.Drawing)), 5, 0, 5);
        window.Close();
    }

    private static List<ArcEntity> Arcs(DrawingViewModel d) => [.. d.Model.ModelSpace.OfType<ArcEntity>()];

    private static DrawingViewModel StartArc(Harness h, ArcMode mode)
    {
        h.Vm.Drawing!.Edit.SetArcMode(mode);
        h.Vm.StartEditCommand.Execute("Arc");
        Harness.Pump();
        return h.Vm.Drawing!;
    }

    private static void AssertArc(ArcEntity a, double x, double y, double r, double startDeg, double endDeg)
    {
        Assert.Equal(x, a.Center.X, 6);
        Assert.Equal(y, a.Center.Y, 6);
        Assert.Equal(r, a.Radius, 6);
        Assert.Equal(startDeg, a.StartAngle * 180 / Math.PI, 6);
        Assert.Equal(endDeg, a.EndAngle * 180 / Math.PI, 6);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-413")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC413_ArcMode_DefaultKeysPanelAndMemory()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var panel = h.Find<Border>("S4.DrawMode");
        h.Vm.StartEditCommand.Execute("Arc");
        Harness.Pump();
        Assert.True(panel.IsEffectivelyVisible);
        RadioButton Radio(string mode) => h.Find<RadioButton>("S4.DrawMode.Arc." + mode);
        Assert.True(Radio("ThreePoint").IsChecked);
        Assert.True(Radio("ThreePoint").IsEffectivelyVisible);
        Assert.False(h.Find<RadioButton>("S4.DrawMode.Circle.TwoPoint").IsEffectivelyVisible);
        Assert.Equal(EditStage.ArcStart, d.Edit.Stage);

        Points(d, (10, 10));
        Press(h, Canvas(h), Key.A, PhysicalKey.A);
        Assert.Equal((EditStage.ArcCenter, true), (d.Edit.Stage, Radio("CenterStartEnd").IsChecked == true));
        Press(h, Canvas(h), Key.A, PhysicalKey.A, RawInputModifiers.Control); // Ctrl+A는 모두 선택
        Assert.Equal(ArcMode.CenterStartEnd, d.DrawModes.Arc);
        Press(h, Canvas(h), Key.None, PhysicalKey.A); // 한글 입력 상태
        Assert.Equal(EditStage.ArcStart, d.Edit.Stage);

        var center = Radio("CenterStartEnd");
        Click(h, center.TranslatePoint(new Point(8, center.Bounds.Height / 2), h.Window)!.Value);
        Assert.Equal(EditStage.ArcCenter, d.Edit.Stage);
        Assert.True(Canvas(h).IsFocused);
        Press(h, center, Key.Left, PhysicalKey.ArrowLeft);
        Assert.True(Radio("ThreePoint").IsFocused);
        Assert.Equal(EditStage.ArcStart, d.Edit.Stage);
        Press(h, Radio("ThreePoint"), Key.A, PhysicalKey.A);
        Assert.Equal(EditStage.ArcCenter, d.Edit.Stage);

        // 원 방식 기억과 독립이고, 다시 시작해도 순환하지 않고 기억한 방식이다.
        Assert.Equal(CircleMode.CenterRadius, d.DrawModes.Circle);
        d.Escape();
        h.Vm.StartEditCommand.Execute("Arc");
        h.Vm.StartEditCommand.Execute("Arc");
        Assert.Equal(EditStage.ArcCenter, d.Edit.Stage);
        d.Escape();
        Harness.Pump();
        Assert.False(panel.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-414")]
    [Trait("AC", "AC-416")]
    [Trait("AC", "AC-421")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC414_CenterStartEndArc_ClickAndInput_OneUndo()
    {
        using var h = await OpenedAsync();
        var d = StartArc(h, ArcMode.CenterStartEnd);
        Assert.Equal(Strings.Get("prompt.arcCenter"), d.Prompt);
        Assert.True(h.Vm.SubmitInput("20,20"));
        Assert.Equal(Strings.Get("prompt.arcCenterStart"), d.Prompt);
        Assert.True(h.Vm.SubmitInput("30,20"));
        Assert.Equal(Strings.Get("prompt.arcCenterEnd"), d.Prompt);
        Assert.True(h.Vm.SubmitInput("20,23"));
        AssertArc(Assert.Single(Arcs(d)), 20, 20, 10, 0, 90);
        Assert.Equal(Strings.Format("status.arcDrawn", ("r", "10.000")), h.Vm.StatusMessage);
        EditAsserts.Rearmed(d.Edit, EditTool.Arc);
        Assert.True(d.IsDirty);
        Assert.Equal(1, d.Session.Stack.UndoCount);
        d.Undo();
        Assert.Empty(Arcs(d));
        d.Redo();
        Assert.Single(Arcs(d));

        StartArc(h, ArcMode.CenterStartEnd);
        Click(h, Win(h, 40, 40));
        Click(h, Win(h, 50, 40));
        Click(h, Win(h, 40, 30));
        Assert.Equal(2, Arcs(d).Count);
        Assert.InRange(Arcs(d)[1].EndAngle * 180 / Math.PI, 260, 280);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-417")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC417_RejectsAndKeepsStage()
    {
        using var h = await OpenedAsync();
        var d = StartArc(h, ArcMode.CenterStartEnd);
        Points(d, (10, 10));
        Assert.False(d.Edit.SubmitPoint(new Point2(10.001, 10)));
        Assert.Equal((Strings.Get("err.arcCenter.start"), EditStage.ArcCenterStart), (d.Edit.ErrorText, d.Edit.Stage));
        Points(d, (20, 10));
        foreach (var p in new[] { new Point2(10, 10), new Point2(20, 10), new Point2(50, 10), new Point2(50, 9.9999) })
        {
            Assert.False(d.Edit.SubmitPoint(p));
            Assert.Equal((Strings.Get("err.arcCenter.end"), EditStage.ArcCenterEnd), (d.Edit.ErrorText, d.Edit.Stage));
        }

        Assert.Empty(Arcs(d));
        Assert.False(d.IsDirty);
        Points(d, (10, 20));
        Assert.Single(Arcs(d));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-418")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC418_ArcPreview_RadiusGuideThenCcwArc()
    {
        using var h = await OpenedAsync();
        var d = StartArc(h, ArcMode.CenterStartEnd);
        Points(d, (10, 10));
        d.UpdateCursor(new Point2(20, 10));
        Assert.Equal(new Point2(10, 10), d.Edit.PreviewFrom);
        Assert.Equal((new Point2(10, 10), 10.0), d.Edit.PreviewCircle);
        Assert.Null(d.Edit.PreviewArc);
        Points(d, (20, 10));
        d.UpdateCursor(new Point2(10, 0));
        Assert.Null(d.Edit.PreviewCircle);
        Assert.Equal(new Point2(10, 10), d.Edit.PreviewFrom);
        Assert.Equal(1.5 * Math.PI, d.Edit.PreviewArc!.Value.EndAngle, 9);
        d.UpdateCursor(new Point2(30, 10));
        Assert.Null(d.Edit.PreviewArc);
        Assert.False(d.Edit.ArcImpossible); // 3점 방식의 경고 문구는 쓰지 않는다.
        Assert.Empty(Arcs(d));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-419")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC419_RelativeInputBase_CenterThenStart()
    {
        using var h = await OpenedAsync();
        var d = StartArc(h, ArcMode.CenterStartEnd);
        Assert.True(h.Vm.SubmitInput("20,20"));
        Assert.True(h.Vm.SubmitInput("@10,0"));   // 중심 기준 → (30,20)
        Assert.True(h.Vm.SubmitInput("@-10,10")); // 시작점 기준 → (20,30)
        AssertArc(Assert.Single(Arcs(d)), 20, 20, 10, 0, 90);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-422")]
    [Trait("AC", "AC-423")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC423_CenterArc_LockedHiddenAndSaving()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.True(d.Session.SetCurrentLayer(Sample.Locked).IsSuccess);
        StartArc(h, ArcMode.CenterStartEnd);
        Points(d, (10, 10), (20, 10));
        Assert.False(d.Edit.SubmitPoint(new Point2(10, 20)));
        Assert.Equal((Strings.Get("err.LayerLocked.draw"), EditStage.ArcCenterEnd), (d.Edit.ErrorText, d.Edit.Stage));

        d.IsSaving = true;
        d.Edit.SetArcMode(ArcMode.ThreePoint);
        Assert.False(d.Edit.IsActive);
        d.IsSaving = false;
        Assert.Empty(Arcs(d));

        Assert.True(d.Session.SetCurrentLayer(Sample.Off).IsSuccess);
        StartArc(h, ArcMode.CenterStartEnd);
        Points(d, (10, 10), (20, 10), (10, 20));
        Assert.Equal(Strings.Format("status.drawnHidden", ("kind", Strings.Get("tool.arc"))), h.Vm.StatusMessage);
    }

    [AvaloniaTheory]
    [InlineData("ko")]
    [InlineData("en")]
    [Trait("AC", "AC-424")]
    [Trait("Screen", "S-14")]
    public async Task S14_AC424_ArcModes_StringsAndWorkWindow(string language)
    {
        using var h = Harness.Create(language: language);
        await h.Vm.OpenPathAsync(h.OpenFake("호.dwg", Sample.Doc(Base())));
        Harness.Pump();
        foreach (var key in new[]
        {
            "drawMode.arc.threePoint", "drawMode.arc.centerStartEnd", "drawMode.arc.cycle",
            "prompt.arcCenter", "prompt.arcCenterStart", "prompt.arcCenterEnd", "err.arcCenter.start", "err.arcCenter.end",
        })
        {
            Assert.NotEqual(key, Strings.Get(key));
        }

        var library = new JsonSymbolLibraryStore(h.Paths.SymbolsFile, Serilog.Core.Logger.None);
        var modes = new DrawModeMemory();
        var work = new SymbolWorkViewModel(new SymbolLibraryContext(library, h.Dialogs, () => h.Vm.Settings) { DrawModes = modes });
        var window = new SymbolWorkWindow(work);
        window.Show();
        Harness.Pump();
        work.StartEditCommand.Execute("Arc");
        Harness.Pump();
        var radio = window.GetVisualDescendants().OfType<RadioButton>().Single(r => AutomationProperties.GetAutomationId(r) == "S14.Work.DrawMode.Arc.CenterStartEnd");
        Assert.True(radio.IsEffectivelyVisible);
        radio.IsChecked = true;
        Harness.Pump();
        Assert.Equal(ArcMode.CenterStartEnd, modes.Arc);
        Points(work.Drawing, (0, 0), (10, 0), (0, 10));
        AssertArc(Assert.Single(Arcs(work.Drawing)), 0, 0, 10, 0, 90);
        window.Close();
    }

    // ---- QA 보강(test-plan 1.15 실행): 저장·읽기 전용·도면 교체·방식 전환·실행 취소 경계 ----------------

    [AvaloniaTheory]
    [InlineData("Polyline")]
    [InlineData("Rectangle")]
    [InlineData("Circle")]
    [InlineData("Arc")]
    [Trait("AC", "AC-423")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC423_ReadOnly_ButtonMenuKeyModeSelector_AllBlocked(string tool)
    {
        using var h = await OpenedAsync(ReadOnlyReason.HandleSeedInvalid);
        var d = h.Vm.Drawing!;
        var count = d.Model.ModelSpace.Count;
        var (key, physical) = tool switch
        {
            "Polyline" => (Key.P, PhysicalKey.P),
            "Rectangle" => (Key.B, PhysicalKey.B),
            "Circle" => (Key.O, PhysicalKey.O),
            _ => (Key.A, PhysicalKey.A),
        };

        Assert.False(h.Find<Button>("S4.EditBar." + tool).IsEffectivelyEnabled);
        Assert.False(h.Find<MenuItem>("S4.Menu.Edit." + tool).IsEnabled);
        h.Vm.StartEditCommand.Execute(tool);
        Press(h, Canvas(h), key, physical);
        d.Edit.SetCircleMode(CircleMode.TwoPoint);
        d.Edit.SetArcMode(ArcMode.CenterStartEnd);
        Harness.Pump();

        Assert.False(d.Edit.IsActive);
        Assert.False(h.Find<Border>("S4.DrawMode").IsEffectivelyVisible);
        Assert.False(d.Edit.SubmitPoint(new Point2(1, 1)));
        Assert.Equal(count, d.Model.ModelSpace.Count);
        Assert.False(d.IsDirty);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-423")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC423_PendingPointsNotSaved_SaveDiscardsThemAndBlocksDrawing()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Vm.StartEditCommand.Execute("Rectangle");
        Points(d, (10, 10), (20, 20));
        var count = d.Model.ModelSpace.Count;
        Start(h);
        Points(d, (30, 30), (40, 30), (40, 40));

        var gate = new TaskCompletionSource();
        var savedCount = -1;
        h.Files.SaveGate = () => gate.Task;
        h.Files.OnSave = (doc, request) =>
        {
            savedCount = doc.Model.ModelSpace.Count;
            return new SaveResult.Success(request.TargetPath, request.Version, false, 0);
        };
        var saving = h.Vm.SaveCommand.ExecuteAsync(null);
        Harness.Pump();

        Assert.True(d.IsSaving);
        Assert.Null(d.Edit.PendingPath);
        Assert.False(d.Edit.IsActive);
        foreach (var tool in new[] { "Polyline", "Rectangle", "Circle", "Arc" })
        {
            h.Vm.StartEditCommand.Execute(tool);
            Assert.False(d.Edit.IsActive);
        }

        Assert.False(d.Undo());
        gate.SetResult();
        await saving;
        Harness.Pump();

        Assert.Equal(count, savedCount);
        Assert.Equal(count, d.Model.ModelSpace.Count);
        Assert.False(d.IsDirty);
    }

    [AvaloniaTheory]
    [InlineData("Polyline")]
    [InlineData("Rectangle")]
    [InlineData("Circle")]
    [InlineData("Arc")]
    [Trait("AC", "AC-398")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC398_OpenAnotherDrawing_DiscardsPoints(string tool)
    {
        using var h = await OpenedAsync();
        var first = h.Vm.Drawing!;
        var count = first.Model.ModelSpace.Count;
        h.Vm.StartEditCommand.Execute(tool);
        Points(first, (10, 10));

        await h.Vm.OpenPathAsync(h.OpenFake("다른.dwg", Sample.Doc(Base())));
        Harness.Pump();
        var second = h.Vm.Drawing!;

        Assert.NotSame(first, second);
        Assert.False(second.Edit.IsActive);
        Assert.Null(second.Edit.PendingPath);
        Assert.Null(second.Edit.PreviewPath);
        Assert.Equal(count, first.Model.ModelSpace.Count);
        Assert.Equal(count, second.Model.ModelSpace.Count);
        Assert.False(h.Find<Border>("S4.DrawMode").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-397")]
    [Trait("AC", "AC-421")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC397_Boundary_PointUndoThenNormalUndo()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Vm.StartEditCommand.Execute("Rectangle");
        Points(d, (10, 10), (20, 20));
        Start(h);
        Points(d, (30, 30), (40, 30));

        Press(h, Canvas(h), Key.Y, PhysicalKey.Y, RawInputModifiers.Control); // 점을 찍는 중 다시 실행은 아무것도 안 한다
        Assert.Equal(2, d.Edit.PendingPath!.Count);
        for (var left = 1; left >= 0; left--)
        {
            Press(h, Canvas(h), Key.Z, PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Equal(left, d.Edit.PendingPath?.Count ?? 0);
            Assert.Equal((1, 0), (d.Session.Stack.UndoCount, d.Session.Stack.RedoCount));
            Assert.Single(Polylines(d));
        }

        // 남은 점이 없으면 일반 실행 취소: 직전 객체를 되돌리고 도구는 켜 둔다(AC-430).
        Press(h, Canvas(h), Key.Z, PhysicalKey.Z, RawInputModifiers.Control);
        EditAsserts.Rearmed(d.Edit, EditTool.Polyline);
        Assert.Empty(Polylines(d));
        Assert.Equal((0, 1), (d.Session.Stack.UndoCount, d.Session.Stack.RedoCount));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-393")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC393_CtrlC_DoesNotClose()
    {
        using var h = await OpenedAsync();
        var d = Start(h);
        Points(d, (10, 10), (30, 10), (30, 25));
        Press(h, Canvas(h), Key.C, PhysicalKey.C, RawInputModifiers.Control);
        Assert.Empty(Polylines(d));
        Assert.Equal(3, d.Edit.PendingPath!.Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-405")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC405_ModeSwitchMidway_DropsAllPoints_AndRememberedAcrossDrawings()
    {
        using var h = await OpenedAsync();
        var d = StartCircle(h, CircleMode.ThreePoint);
        Points(d, (100, 100), (120, 100));
        Assert.False(d.Edit.SubmitPoint(new Point2(110, 100))); // 오류가 남은 상태에서 전환

        d.Edit.SetCircleMode(CircleMode.TwoPoint);
        Assert.Equal((EditStage.CircleP1, null), (d.Edit.Stage, d.Edit.ErrorText));
        d.UpdateCursor(new Point2(5, 5));
        Assert.Null(d.Edit.PreviewCircle);
        Assert.Null(d.Edit.PreviewFrom);
        Points(d, (10, 10), (20, 10));
        AssertCircle(Assert.Single(Circles(d)), 15, 10, 5);
        Assert.Equal(1, d.Session.Stack.UndoCount);

        d.Undo();
        await h.Vm.OpenPathAsync(h.OpenFake("다른.dwg", Sample.Doc(Base())));
        Harness.Pump();
        h.Vm.StartEditCommand.Execute("Circle");
        Assert.Equal(EditStage.CircleP1, h.Vm.Drawing!.Edit.Stage);
        Assert.Equal(CircleMode.TwoPoint, h.Vm.Drawing!.DrawModes.Circle);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-420")]
    [Trait("AC", "AC-421")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC421_EachShape_OneUndo_SameHandleAndGeometry_PropertyPanel()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var shapes = new (string Tool, Action Mode, (double X, double Y)[] Input)[]
        {
            ("Rectangle", () => { }, [(10, 10), (20, 20)]),
            ("Circle", () => d.Edit.SetCircleMode(CircleMode.TwoPoint), [(30, 10), (40, 10)]),
            ("Circle", () => d.Edit.SetCircleMode(CircleMode.ThreePoint), [(60, 10), (50, 20), (40, 10)]),
            ("Arc", () => d.Edit.SetArcMode(ArcMode.CenterStartEnd), [(70, 10), (80, 10), (70, 20)]),
        };

        foreach (var (tool, mode, input) in shapes)
        {
            var count = d.Model.ModelSpace.Count;
            var undo = d.Session.Stack.UndoCount;
            mode();
            h.Vm.StartEditCommand.Execute(tool);
            Points(d, input);
            var made = d.Model.ModelSpace[^1];
            EditAsserts.Rearmed(d.Edit, Enum.Parse<EditTool>(tool));
            Assert.True(d.IsDirty);
            Assert.Equal(undo + 1, d.Session.Stack.UndoCount);
            Assert.Empty(d.Session.Selection.Handles);
            d.Session.Selection.Set([made.Handle]);
            Assert.NotEmpty(d.Properties.Rows);
            d.Session.Selection.Clear();
            d.Undo();
            Assert.Equal(count, d.Model.ModelSpace.Count);
            d.Redo();
            var again = d.Model.ModelSpace[^1];
            Assert.Equal(made.Handle, again.Handle);
            Assert.Equal(made.GetType(), again.GetType());
            Assert.Equal(made.Layer, again.Layer);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-424")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC424_LanguageSwitch_UpdatesOpenModePanel()
    {
        using var h = await OpenedAsync();
        StartCircle(h, CircleMode.CenterRadius);
        var radio = h.Find<RadioButton>("S4.DrawMode.Circle.ThreePoint");
        var korean = AutomationProperties.GetName(radio);
        var prompt = h.Vm.Drawing!.Prompt;

        _ = h.Localization.Set(AppLanguage.En);
        Harness.Pump();

        Assert.NotEqual(korean, AutomationProperties.GetName(radio));
        Assert.Equal(Strings.Get("drawMode.circle.threePoint"), AutomationProperties.GetName(radio));
        Assert.NotEqual(prompt, h.Vm.Drawing!.Prompt);
    }

    [AvaloniaTheory]
    [InlineData("Circle")]
    [InlineData("Arc")]
    [Trait("AC", "AC-405")]
    [Trait("AC", "AC-413")]
    [Trait("Screen", "S-14")]
    public async Task S14_AC405_AC413_OpeningWorkWindow_CancelsCircleArc_SoModeChangeCannotMixStages(string tool)
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Edit.SetCircleMode(CircleMode.ThreePoint);
        h.Vm.StartEditCommand.Execute(tool);
        Points(d, (10, 10));
        var count = d.Model.ModelSpace.Count;
        h.Dialogs.OnSymbolWork = work =>
        {
            work.StartEditCommand.Execute(tool);
            work.Drawing.Edit.SetCircleMode(CircleMode.TwoPoint);
            work.Drawing.Edit.SetArcMode(ArcMode.CenterStartEnd);
            return Task.CompletedTask;
        };

        await h.Vm.RunDrawSymbolAsync();

        Assert.False(d.Edit.IsActive);
        Assert.False(d.Edit.SubmitPoint(new Point2(30, 10)));
        Assert.Equal(count, d.Model.ModelSpace.Count);
    }
}
