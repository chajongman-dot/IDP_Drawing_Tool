using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Core.Symbols;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>그리기 도구 유지(AC-427~AC-431). 가상 도면만 쓴다.</summary>
public class StickyToolTests
{
    private static DrawingModel Base() => Sample.Model([Sample.Line(1, 0, 0, 100, 0), Sample.Line(2, 0, 80, 100, 80)]);

    private static async Task<Harness> OpenedAsync()
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("도구.dwg", Sample.Doc(Base())));
        Harness.Pump();
        h.Vm.Drawing!.SetSnapEnabled(false, new AppSettings());
        return h;
    }

    private static DrawingViewModel Start(Harness h, string tool, DrawModeMemory? modes = null)
    {
        var d = h.Vm.Drawing!;
        if (modes is not null)
        {
            d.DrawModes = modes;
        }

        h.Vm.StartEditCommand.Execute(tool);
        Harness.Pump();
        return d;
    }

    private static void Points(DrawingViewModel d, params (double X, double Y)[] points)
    {
        foreach (var (x, y) in points)
        {
            Assert.True(d.Edit.SubmitPoint(new Point2(x, y)), $"{x},{y}: {d.Edit.ErrorText}");
        }
    }

    private static DrawingCanvas Canvas(Harness h) => h.Find<DrawingCanvas>("Canvas.Main");

    private static TextBox Input(Harness h) => h.Find<TextBox>("S4.Prompt.Input");

    private static void Press(Harness h, Control target, Key key, PhysicalKey physical, RawInputModifiers mods = RawInputModifiers.None)
    {
        target.Focus();
        h.Window.KeyPress(key, mods, physical, null);
        h.Window.KeyRelease(key, mods, physical, null);
        Harness.Pump();
    }

    private static Point Win(Harness h, double x, double y)
    {
        var (sx, sy) = h.Vm.Drawing!.Viewport.ToScreen(new Point2(x, y));
        return Canvas(h).TranslatePoint(new Point(sx, sy), h.Window)!.Value;
    }

    private static void Click(Harness h, Point p)
    {
        h.Window.MouseMove(p);
        h.Window.MouseDown(p, MouseButton.Left);
        h.Window.MouseUp(p, MouseButton.Left);
        Harness.Pump();
    }

    /// <summary>도구·방식, 첫 단계, 객체 하나를 완성하는 점.</summary>
    public static TheoryData<string, CircleMode, ArcMode, EditStage, double[]> Tools => new()
    {
        { "Rectangle", CircleMode.CenterRadius, ArcMode.ThreePoint, EditStage.RectFirst, [10, 10, 20, 20] },
        { "Circle", CircleMode.CenterRadius, ArcMode.ThreePoint, EditStage.CircleCenter, [10, 10, 15, 10] },
        { "Circle", CircleMode.TwoPoint, ArcMode.ThreePoint, EditStage.CircleP1, [10, 10, 20, 10] },
        { "Circle", CircleMode.ThreePoint, ArcMode.ThreePoint, EditStage.CircleP1, [10, 0, 0, 10, -10, 0] },
        { "Arc", CircleMode.CenterRadius, ArcMode.ThreePoint, EditStage.ArcStart, [10, 0, 0, 10, -10, 0] },
        { "Arc", CircleMode.CenterRadius, ArcMode.CenterStartEnd, EditStage.ArcCenter, [0, 0, 10, 0, 0, 10] },
    };

    private static (double X, double Y)[] Pairs(double[] v) => [.. Enumerable.Range(0, v.Length / 2).Select(i => (v[2 * i], v[(2 * i) + 1]))];

    [AvaloniaTheory]
    [MemberData(nameof(Tools))]
    [Trait("AC", "AC-427")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC427_AfterObject_ToolStaysAtFirstPoint(string tool, CircleMode circle, ArcMode arc, EditStage first, double[] pts)
    {
        using var h = await OpenedAsync();
        var before = h.Vm.Drawing!.Model.ModelSpace.Count;
        var d = Start(h, tool, new DrawModeMemory { Circle = circle, Arc = arc });
        for (var n = 1; n <= 2; n++)
        {
            Points(d, Pairs(pts));
            Assert.Equal(before + n, d.Model.ModelSpace.Count);
            Assert.Equal((tool, first), (d.Edit.Tool.ToString(), d.Edit.Stage));
            Assert.Equal(n, d.Session.Stack.UndoCount); // 객체마다 실행 취소 1단계
            Assert.Null(d.Edit.PreviewPath);
            Assert.Null(d.Edit.PreviewCircle);
            Assert.Null(d.Edit.PreviewArc);
        }

        Assert.False(h.Vm.IsBarSelectActive);
        Assert.Equal(Strings.Get("prompt.hint.repeat"), d.Edit.HintText);

        // Enter(점 없음) = 도구 끝내기
        Press(h, Canvas(h), Key.Enter, PhysicalKey.Enter);
        Assert.False(d.Edit.IsActive);
        Assert.Equal(before + 2, d.Model.ModelSpace.Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-428")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC428_Line_EnterEndsChain_SecondEnterEndsTool_InputBoxToo()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Line");
        var before = d.Model.ModelSpace.Count;
        Points(d, (10, 10), (20, 10), (20, 20));
        Press(h, Canvas(h), Key.Enter, PhysicalKey.Enter);
        Assert.Equal((EditTool.Line, EditStage.FirstPoint), (d.Edit.Tool, d.Edit.Stage));
        Assert.Null(d.Edit.PreviewFrom);
        Points(d, (40, 40), (50, 40));
        Press(h, Input(h), Key.Enter, PhysicalKey.Enter); // 빈 입력 상자의 Enter
        Assert.Equal((EditTool.Line, EditStage.FirstPoint), (d.Edit.Tool, d.Edit.Stage));
        Assert.Null(d.Edit.ErrorText);
        Assert.Equal(before + 3, d.Model.ModelSpace.Count);
        Press(h, Input(h), Key.Enter, PhysicalKey.Enter);
        Assert.False(d.Edit.IsActive);
    }

    [AvaloniaTheory]
    [InlineData("Rectangle")]
    [InlineData("Circle")]
    [InlineData("Arc")]
    [InlineData("Polyline")]
    [Trait("AC", "AC-428")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC428_EmptyInputEnterAtFirstPoint_EndsTool(string tool)
    {
        using var h = await OpenedAsync();
        var d = Start(h, tool, new DrawModeMemory());
        Press(h, Input(h), Key.Enter, PhysicalKey.Enter);
        Assert.False(d.Edit.IsActive);
        Assert.Null(d.Edit.ErrorText);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-428")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC428_Polyline_EnterCloseDoubleClick_KeepTool()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Polyline");
        List<PolylineEntity> Polys() => [.. d.Model.ModelSpace.OfType<PolylineEntity>()];
        (EditTool, EditStage) State() => (d.Edit.Tool, d.Edit.Stage);
        var first = (EditTool.Polyline, EditStage.PolylineFirst);

        Points(d, (10, 10), (30, 10));
        Press(h, Canvas(h), Key.Enter, PhysicalKey.Enter);
        Assert.Equal(first, State());

        Points(d, (10, 20), (30, 20), (30, 30));
        Press(h, Canvas(h), Key.C, PhysicalKey.C);
        Assert.Equal(first, State());
        Assert.True(Polys()[^1].IsClosed);

        // 첫 점 다시 클릭(닫기)이 더블클릭의 첫 누름이어도 도구는 꺼지지 않는다.
        Click(h, Win(h, 10, 40));
        Click(h, Win(h, 60, 40));
        Click(h, Win(h, 60, 60));
        var p = Win(h, 10, 40);
        Click(h, p);
        h.Window.MouseDown(p, MouseButton.Left);
        h.Window.MouseUp(p, MouseButton.Left);
        Harness.Pump();
        Assert.Equal(first, State());
        Assert.Equal(3, Polys().Count);

        // 더블클릭으로 끝내기
        Click(h, Win(h, 70, 20));
        var q = Win(h, 90, 20);
        Click(h, q);
        h.Window.MouseDown(q, MouseButton.Left);
        h.Window.MouseUp(q, MouseButton.Left);
        Harness.Pump();
        Assert.Equal(first, State());
        Assert.Equal(4, Polys().Count);

        // 점 1개에서 Enter: 객체 없이 버리고 도구는 유지
        Points(d, (15, 15));
        Press(h, Canvas(h), Key.Enter, PhysicalKey.Enter);
        Assert.Equal(first, State());
        Assert.Null(d.Edit.PendingPath);
        Assert.Equal(4, Polys().Count);
        Assert.Equal(Strings.Get("status.polylineNeedsTwo"), h.Vm.StatusMessage);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-428")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC428_RectangleDrag_TwiceInARow()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Rectangle");
        for (var n = 1; n <= 2; n++)
        {
            var from = Win(h, 10 * n, 10);
            var to = Win(h, (10 * n) + 8, 30);
            h.Window.MouseMove(from);
            h.Window.MouseDown(from, MouseButton.Left);
            h.Window.MouseMove(to, RawInputModifiers.LeftMouseButton);
            h.Window.MouseUp(to, MouseButton.Left);
            Harness.Pump();
            Assert.Equal(n, d.Model.ModelSpace.OfType<PolylineEntity>().Count());
            Assert.Equal((EditTool.Rectangle, EditStage.RectFirst), (d.Edit.Tool, d.Edit.Stage));
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-428")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC428_RelativeInput_UsesLastSpecifiedPoint()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Rectangle");
        Points(d, (10, 10), (30, 30));
        Assert.True(h.Vm.SubmitInput("@1,2")); // 직전 점 = 사각형의 첫 모서리(명령을 다시 시작했을 때와 같은 기존 규칙)
        Assert.True(h.Vm.SubmitInput("@5,5"));
        var second = d.Model.ModelSpace.OfType<PolylineEntity>().Last();
        Assert.Equal(new Point2(11, 12), second.Vertices[0].Point);
    }

    [AvaloniaTheory]
    [InlineData(Key.B, PhysicalKey.B, EditTool.Rectangle)]
    [InlineData(Key.O, PhysicalKey.O, EditTool.Circle)]
    [InlineData(Key.A, PhysicalKey.A, EditTool.Arc)]
    [InlineData(Key.P, PhysicalKey.P, EditTool.Polyline)]
    [InlineData(Key.R, PhysicalKey.R, EditTool.Rotate)]
    [InlineData(Key.M, PhysicalKey.M, EditTool.Move)]
    [InlineData(Key.C, PhysicalKey.C, EditTool.Copy)]
    [Trait("AC", "AC-429")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC429_ShortcutSwitchesTool_DiscardsPendingPoint(Key key, PhysicalKey physical, EditTool expected)
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Line");
        var before = d.Model.ModelSpace.Count;
        Points(d, (10, 10));
        Press(h, Canvas(h), key, physical);
        Assert.Equal(expected, d.Edit.Tool);
        Assert.Null(d.Edit.PreviewFrom);
        Assert.Equal(before, d.Model.ModelSpace.Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-429")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC429_LineKeyFromOtherTool_SameKeyKeepsPoints_TypingNotIntercepted()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Rectangle", new DrawModeMemory());
        Press(h, Canvas(h), Key.L, PhysicalKey.L);
        Assert.Equal(EditTool.Line, d.Edit.Tool);
        Points(d, (10, 10));
        Press(h, Canvas(h), Key.L, PhysicalKey.L); // 같은 도구 키: 찍은 점을 버리지 않는다
        Assert.Equal((EditTool.Line, EditStage.NextPoint), (d.Edit.Tool, d.Edit.Stage));

        Input(h).Focus();
        h.Window.KeyPress(Key.B, RawInputModifiers.None, PhysicalKey.B, "b");
        Harness.Pump();
        Assert.Equal(EditTool.Line, d.Edit.Tool); // 입력 상자의 글자는 단축키가 아니다

        Press(h, Canvas(h), Key.P, PhysicalKey.P);
        Points(d, (20, 20), (30, 20));
        Press(h, Canvas(h), Key.P, PhysicalKey.P);
        Assert.Equal(2, d.Edit.PendingPath!.Count);
        Press(h, Canvas(h), Key.U, PhysicalKey.U); // 폴리선의 U 유지
        Assert.Single(d.Edit.PendingPath!);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-429")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC429_MeasureHandZoomTextSymbolMove_SwitchFromDrawTool()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Line");
        Points(d, (10, 10));
        h.Vm.StartMeasureCommand.Execute("Distance");
        Harness.Pump();
        Assert.False(d.Edit.IsActive);
        Assert.True(d.Measure.IsActive);

        Start(h, "Rectangle");
        Points(d, (10, 10));
        Assert.True(h.Vm.IsZoomWindowEnabled);
        Press(h, Canvas(h), Key.Z, PhysicalKey.Z);
        Assert.False(d.Edit.IsActive);
        Assert.True(d.ZoomTool.IsActive);

        Start(h, "Circle", new DrawModeMemory());
        Press(h, Canvas(h), Key.H, PhysicalKey.H);
        Assert.False(d.Edit.IsActive);
        Assert.True(d.IsHandMode);

        Start(h, "Line");
        h.Vm.StartEditCommand.Execute("Move");
        Assert.Equal(EditTool.Move, d.Edit.Tool);
        Assert.False(h.Vm.IsZoomWindowEnabled); // 이동 등은 기존대로 구역 확대를 막는다(AC-169)

        Start(h, "Line");
        Press(h, Canvas(h), Key.T, PhysicalKey.T);
        Assert.NotEqual(EditTool.Line, d.Edit.Tool);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Tools))]
    [Trait("AC", "AC-430")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC430_UndoAtFirstPoint_RemovesLastObject_KeepsTool(string tool, CircleMode circle, ArcMode arc, EditStage first, double[] pts)
    {
        using var h = await OpenedAsync();
        var before = h.Vm.Drawing!.Model.ModelSpace.Count;
        var d = Start(h, tool, new DrawModeMemory { Circle = circle, Arc = arc });
        Points(d, Pairs(pts));
        Points(d, Pairs(pts));
        Press(h, Canvas(h), Key.Z, PhysicalKey.Z, RawInputModifiers.Control);
        Assert.Equal(before + 1, d.Model.ModelSpace.Count);
        Assert.Equal((tool, first), (d.Edit.Tool.ToString(), d.Edit.Stage));
        Press(h, Input(h), Key.Z, PhysicalKey.Z, RawInputModifiers.Control); // 빈 입력 상자에서도
        Assert.Equal(before, d.Model.ModelSpace.Count);
        Assert.Equal((tool, first), (d.Edit.Tool.ToString(), d.Edit.Stage));
        Press(h, Input(h), Key.Y, PhysicalKey.Y, RawInputModifiers.Control);
        Assert.Equal(before + 1, d.Model.ModelSpace.Count);
        Assert.Equal((tool, first), (d.Edit.Tool.ToString(), d.Edit.Stage));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-430")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC430_UndoMidLine_DiscardsPending_UndoesPrevious_KeepsTool()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Line");
        var before = d.Model.ModelSpace.Count;
        Points(d, (10, 10), (20, 10));
        Assert.True(d.Undo());
        Assert.Equal(before, d.Model.ModelSpace.Count);
        Assert.Equal((EditTool.Line, EditStage.FirstPoint), (d.Edit.Tool, d.Edit.Stage));
    }

    [AvaloniaTheory]
    [MemberData(nameof(Tools))]
    [Trait("AC", "AC-431")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC431_EscSaveReplaceCloseReadOnly_TurnToolOff(string tool, CircleMode circle, ArcMode arc, EditStage first, double[] pts)
    {
        _ = first;
        using var h = await OpenedAsync();
        var d = Start(h, tool, new DrawModeMemory { Circle = circle, Arc = arc });
        Points(d, Pairs(pts));
        Press(h, Canvas(h), Key.Escape, PhysicalKey.Escape);
        Assert.False(d.Edit.IsActive);

        Start(h, tool);
        Points(d, Pairs(pts)[0]);
        await h.Vm.SaveCommand.ExecuteAsync(null);
        Assert.False(d.Edit.IsActive);

        Start(h, tool);
        Points(d, Pairs(pts));
        h.Dialogs.Answer = _ => "discard";
        await h.Vm.OpenPathAsync(h.OpenFake("다른.dwg", Sample.Doc(Base())));
        Harness.Pump();
        Assert.False(h.Vm.Drawing!.Edit.IsActive);

        Start(h, tool);
        await h.Vm.CloseDrawingCommand.ExecuteAsync(null);
        Assert.Null(h.Vm.Drawing);

        await h.Vm.OpenPathAsync(h.OpenFake("읽기전용.dwg", Sample.Doc(Base(), Core.Files.ReadOnlyReason.HandleSeedInvalid)));
        Harness.Pump();
        Start(h, tool);
        Assert.False(h.Vm.Drawing!.Edit.IsActive);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-431")]
    [Trait("Screen", "S-6")]
    public async Task S6_AC431_EnteringCompare_TurnsDrawToolOff()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Line");
        Points(d, (10, 10), (20, 10));
        var a = h.OpenFake("기준.dwg", Sample.Doc(Base()));
        var b = h.OpenFake("대상.dwg", Sample.Doc(Base()));
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        Harness.Pump(6);
        Assert.NotNull(h.Vm.Compare);
        Assert.False(d.Edit.IsActive);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-427")]
    [Trait("Screen", "S-14")]
    public async Task S14_AC427_WorkWindow_ToolStays_AndSaveStaysAvailable()
    {
        using var h = await OpenedAsync();
        var library = new JsonSymbolLibraryStore(h.Paths.SymbolsFile, Serilog.Core.Logger.None);
        var work = new SymbolWorkViewModel(new SymbolLibraryContext(library, h.Dialogs, () => h.Vm.Settings));
        var window = new SymbolWorkWindow(work);
        window.Show();
        Harness.Pump();
        var d = work.Drawing;
        d.SetSnapEnabled(false, new AppSettings());
        work.StartEditCommand.Execute("Rectangle");
        Points(d, (0, 0), (10, 5));
        Assert.Equal((EditTool.Rectangle, EditStage.RectFirst), (d.Edit.Tool, d.Edit.Stage));
        Assert.True(work.CanSave);
        Points(d, (20, 20));
        Assert.False(work.CanSave); // 그리는 중에는 저장 단추가 막힌다
        window.Close();
    }

    private static void DoubleClickAt(Harness h, Point p)
    {
        Click(h, p);
        h.Window.MouseDown(p, MouseButton.Left);
        h.Window.MouseUp(p, MouseButton.Left);
        Harness.Pump();
    }

    [AvaloniaTheory]
    [MemberData(nameof(Tools))]
    [Trait("AC", "AC-428")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC428_DoubleClickOnFinishingPoint_DoesNotStartNextObject(string tool, CircleMode circle, ArcMode arc, EditStage first, double[] pts)
    {
        _ = first;
        using var h = await OpenedAsync();
        var before = h.Vm.Drawing!.Model.ModelSpace.Count;
        var d = Start(h, tool, new DrawModeMemory { Circle = circle, Arc = arc });
        var points = Pairs(pts).Select(q => (X: q.X + 30, Y: q.Y + 30)).ToArray();
        foreach (var (x, y) in points[..^1])
        {
            Click(h, Win(h, x, y));
        }

        DoubleClickAt(h, Win(h, points[^1].X, points[^1].Y));
        Assert.Equal(before + 1, d.Model.ModelSpace.Count);
        EditAsserts.Rearmed(d.Edit, Enum.Parse<EditTool>(tool));
        Assert.Null(d.Edit.ErrorText);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-428")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC428_DoubleClick_OnLineSegmentEnd_Swallowed_FirstCornerKeepsOldBehaviour()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Line");
        Click(h, Win(h, 20, 20));
        DoubleClickAt(h, Win(h, 60, 20));
        Assert.Null(d.Edit.ErrorText);
        Assert.Equal(EditStage.NextPoint, d.Edit.Stage);

        // 객체가 아직 없는 첫 모서리의 두 번 클릭은 기존대로 둘째 점으로 처리된다(폭 0 안내).
        Start(h, "Rectangle");
        DoubleClickAt(h, Win(h, 40, 40));
        Assert.Equal(EditStage.RectSecond, d.Edit.Stage);
        Assert.Equal(Strings.Get("err.RectangleDegenerate"), d.Edit.ErrorText);
    }

    [AvaloniaTheory]
    [InlineData(PhysicalKey.M, EditTool.Move)]
    [InlineData(PhysicalKey.C, EditTool.Copy)]
    [InlineData(PhysicalKey.L, EditTool.Line)]
    [Trait("AC", "AC-429")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC429_HangulIme_McL_UsePhysicalKey(PhysicalKey physical, EditTool expected)
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Rectangle");
        Press(h, Canvas(h), Key.None, physical);
        Assert.Equal(expected, d.Edit.Tool);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-429")]
    [Trait("Screen", "S-4")]
    public async Task S4_AC429_HangulIme_C_ClosesPolylineWithPoints()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Polyline");
        Points(d, (10, 10), (30, 10), (30, 30));
        Press(h, Canvas(h), Key.None, PhysicalKey.C);
        Assert.True(Assert.Single(d.Model.ModelSpace.OfType<PolylineEntity>()).IsClosed);
        Assert.Equal(EditTool.Polyline, d.Edit.Tool);
    }
}
