using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Snapping;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>정확히 찍기의 화면 간 동작(F-52~F-54): 비교 화면 F8, 작업 도면 창, 입력 상자, 단계별 직교 기준. 가상 도면만.</summary>
public class PrecisionIntegrationTests
{
    private static DrawingModel Model() => Sample.Model([Sample.Line(1, 200, 200, 300, 200)]);

    private static async Task<Harness> OpenedAsync(bool snap = false, bool ortho = true)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("통합.dwg", Sample.Doc(Model())));
        Harness.Pump();
        h.Vm.Drafting.SnapEnabled = snap;
        h.Vm.Drafting.Ortho = ortho;
        return h;
    }

    private static DrawingViewModel Start(Harness h, string tool)
    {
        h.Vm.StartEditCommand.Execute(tool);
        Harness.Pump();
        return h.Vm.Drawing!;
    }

    private static void F8(Window w)
    {
        w.KeyPress(Key.F8, RawInputModifiers.None, PhysicalKey.F8, null);
        w.KeyRelease(Key.F8, RawInputModifiers.None, PhysicalKey.F8, null);
        Harness.Pump();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-435")]
    [Trait("AC", "AC-70")]
    [Trait("Screen", "S-6")]
    public async Task S6_AC435_F8_OnCompare_GoesToNextDiff_OrthoUnchanged()
    {
        using var h = await OpenedAsync(ortho: false);
        var a = h.OpenFake("기준.dwg", Sample.Doc(Model()));
        var b = h.OpenFake("대상.dwg", Sample.Doc(Sample.Model([Sample.Line(1, 200, 200, 310, 200), Sample.Line(2, 0, 0, 5, 0)])));
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        Harness.Pump(6);
        var compare = h.Vm.Compare!;
        var before = compare.SelectedRow;
        F8(h.Window);
        Assert.NotEqual(before, compare.SelectedRow);
        Assert.False(h.Vm.Drafting.Ortho);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-435")]
    public async Task AC435_F8_WithInputBoxFocused_KeepsTextAndCommand()
    {
        using var h = await OpenedAsync(ortho: false);
        var d = Start(h, "Line");
        d.Click(new Point2(0, 0), false);
        var box = h.Find<TextBox>("S4.Prompt.Input");
        box.Focus();
        d.Edit.InputText = "12";
        F8(h.Window);
        Assert.True(h.Vm.Drafting.Ortho);
        Assert.True(box.IsFocused);
        Assert.Equal((EditTool.Line, EditStage.NextPoint, "12"), (d.Edit.Tool, d.Edit.Stage, d.Edit.InputText));
    }

    [AvaloniaTheory]
    [InlineData("10<45")]
    [InlineData("@10<45")]
    [Trait("AC", "AC-441")]
    [Trait("AC", "AC-453")]
    public async Task AC441_TypedPolar_IgnoresOrtho(string text)
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Line");
        d.Click(new Point2(0, 0), false);
        Assert.True(h.Vm.SubmitInput(text));
        var end = d.Model.ModelSpace.OfType<LineEntity>().Single(l => l.Handle.IsTemporary).End;
        Assert.Equal(10 / Math.Sqrt(2), end.X, 6);
        Assert.Equal(10 / Math.Sqrt(2), end.Y, 6);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-437")]
    [Trait("AC", "AC-438")]
    public async Task AC437_OrthoBase_PerStage_FirstAndBasePointsFree()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Polyline");
        Assert.Null(d.Edit.OrthoBase);
        d.Click(new Point2(1, 2), false);
        d.Click(new Point2(11, 4), false);
        Assert.Equal(new Point2(11, 2), d.Edit.OrthoBase);

        d = Start(h, "Circle");
        d.Click(new Point2(0, 0), false);
        d.Click(new Point2(10, 3), false);
        Assert.Equal(10, d.Model.ModelSpace.OfType<CircleEntity>().Single().Radius);

        d.Session.Selection.Set([Sample.H(1)]);
        d = Start(h, "Move");
        Assert.Null(d.Edit.OrthoBase);
        d.Click(new Point2(3, 7), false);
        Assert.Equal(new Point2(3, 7), d.Edit.OrthoBase);
        d.UpdateCursor(new Point2(13, 9));
        Assert.Equal(new Point2(13, 7), d.Edit.Cursor);

        d.Session.Selection.Set([Sample.H(1)]);
        d = Start(h, "Rotate");
        d.Click(new Point2(5, 5), false);
        Assert.Equal(new Point2(5, 5), d.Edit.OrthoBase);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-438")]
    [Trait("AC", "AC-442")]
    public async Task AC438_AC442_Shift_DuringDragMove_InvertsAndReturns()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        Assert.True(d.BeginDragMove(new Point2(250, 200)));
        d.UpdateDragMove(new Point2(253, 240));
        d.ShiftHeld = true;
        Assert.Equal(new Vector2(3, 40), d.DragDelta);
        d.ShiftHeld = false;
        Assert.Equal(new Vector2(0, 40), d.DragDelta);
        Assert.True(d.CommitDragMove());
    }

    [AvaloniaFact]
    [Trait("AC", "AC-440")]
    [Trait("AC", "AC-443")]
    public async Task AC440_AC443_KindToggledMidCommand_SnapDropsAndOrthoReturns()
    {
        using var h = await OpenedAsync(snap: true);
        var d = Start(h, "Line");
        d.Viewport.SetSize(800, 600);
        d.ZoomExtents();
        d.Click(new Point2(0, 0), false);
        d.UpdateCursor(new Point2(200.1, 200.1));
        Assert.Equal(new Point2(200, 200), d.Edit.Cursor);
        h.Vm.Drafting.Endpoint = false;
        Harness.Pump();
        Assert.Null(d.HoverSnap);
        Assert.Equal(new Point2(200.1, 0), d.Edit.Cursor);
        Assert.Equal((EditTool.Line, EditStage.NextPoint), (d.Edit.Tool, d.Edit.Stage));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-454")]
    public async Task AC454_DirectDistance_TowardSnappedPoint()
    {
        using var h = await OpenedAsync(snap: true);
        var d = Start(h, "Line");
        d.Viewport.SetSize(800, 600);
        d.ZoomExtents();
        d.Click(new Point2(200, 100), false);
        d.UpdateCursor(new Point2(200.2, 199.9)); // (200,200) 끝점에 스냅
        Assert.True(h.Vm.SubmitInput("40"));
        Assert.Equal(new Point2(200, 140), d.Model.ModelSpace.OfType<LineEntity>().Single(l => l.Handle.IsTemporary).End);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-452")]
    [Trait("AC", "AC-459")]
    [Trait("Screen", "S-14")]
    public async Task S14_AC452_WorkWindow_F8ShiftAndDirectDistance_ShareSettings()
    {
        using var h = await OpenedAsync(ortho: false);
        var library = new JsonSymbolLibraryStore(h.Paths.SymbolsFile, Serilog.Core.Logger.None);
        var work = new SymbolWorkViewModel(new SymbolLibraryContext(library, h.Dialogs, () => h.Vm.Settings) { Drafting = h.Vm.Drafting });
        var window = new SymbolWorkWindow(work);
        window.Show();
        Harness.Pump();
        var d = work.Drawing;
        work.StartEditCommand.Execute("Line");
        d.Click(new Point2(0, 0), false);
        d.UpdateCursor(new Point2(10, 3));
        F8(window);
        Assert.True(h.Vm.Drafting.Ortho);
        Assert.Equal(new Point2(10, 0), d.Edit.Cursor);
        window.KeyPress(Key.LeftShift, RawInputModifiers.Shift, PhysicalKey.ShiftLeft, null);
        Harness.Pump();
        Assert.Equal(new Point2(10, 3), d.Edit.Cursor);
        window.KeyRelease(Key.LeftShift, RawInputModifiers.None, PhysicalKey.ShiftLeft, null);
        Harness.Pump();
        Assert.True(work.SubmitInput("25"));
        Assert.Equal(new Point2(25, 0), d.Model.ModelSpace.OfType<LineEntity>().Single().End);
        window.Close();
    }
}
