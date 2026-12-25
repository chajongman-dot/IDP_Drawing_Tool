using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>직교 모드(F-52, AC-435~442). 가상 도면만.</summary>
public class PrecisionOrthoTests
{
    private static async Task<Harness> OpenedAsync(bool snap = false, bool ortho = true)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("직교.dwg", Sample.Doc(Sample.Model([Sample.Line(1, 200, 200, 300, 200)]))));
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

    private static LineEntity Drawn(DrawingViewModel d) => d.Model.ModelSpace.OfType<LineEntity>().Last(l => l.Handle.IsTemporary);

    [AvaloniaTheory]
    [InlineData(10, 3, 10, 0)]
    [InlineData(3, -10, 0, -10)]
    [Trait("AC", "AC-436")]
    public async Task AC436_Line_ClickAndPreviewAreConstrained(double x, double y, double ex, double ey)
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Line");
        d.Click(new Point2(0, 0), false);
        d.UpdateCursor(new Point2(x, y));
        Assert.Equal(new Point2(ex, ey), d.Edit.Cursor);
        d.Click(new Point2(x, y), false);
        Assert.Equal(new Point2(ex, ey), Drawn(d).End);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-435")]
    [Trait("AC", "AC-442")]
    public async Task AC435_AC442_F8AndShift_ApplyImmediately_KeepCommandAndPoints()
    {
        using var h = await OpenedAsync(ortho: false);
        var d = Start(h, "Line");
        d.Click(new Point2(0, 0), false);
        d.UpdateCursor(new Point2(10, 3));
        d.Edit.InputText = "1";
        h.Window.KeyPress(Key.F8, RawInputModifiers.None, PhysicalKey.F8, null);
        Harness.Pump();
        Assert.True(h.Vm.Drafting.Ortho);
        Assert.Equal(new Point2(10, 0), d.Edit.Cursor);
        Assert.Equal((EditStage.NextPoint, "1"), (d.Edit.Stage, d.Edit.InputText));
        d.ShiftHeld = true;
        Assert.Equal(new Point2(10, 3), d.Edit.Cursor);
        d.ShiftHeld = false;
        Assert.Equal(new Point2(10, 0), d.Edit.Cursor);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-437")]
    [Trait("AC", "AC-439")]
    public async Task AC437_AC439_BasePerStage_RectangleNotConstrained()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Rectangle");
        d.Click(new Point2(0, 0), false);
        Assert.Null(d.Edit.OrthoBase);
        d.UpdateCursor(new Point2(10, 3));
        Assert.Equal(new Point2(10, 3), d.Edit.Cursor);
        d = Start(h, "Arc");
        d.Edit.SetArcMode(ArcMode.CenterStartEnd);
        d.Click(new Point2(0, 0), false);
        d.Click(new Point2(10, 1), false);
        Assert.Equal(new Point2(0, 0), d.Edit.OrthoBase); // 끝점은 중심 기준
        Assert.Equal(new Point2(10, 0), d.Edit.LastPoint);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-447")]
    [Trait("AC", "AC-449")]
    public async Task AC447_AC449_Perpendicular_OnlyAfterFirstPoint_ClickUsesFoot()
    {
        using var h = await OpenedAsync(snap: true, ortho: false);
        h.Vm.Drafting.Perpendicular = true;
        var d = Start(h, "Line");
        d.Viewport.SetSize(800, 600);
        d.ZoomExtents();
        d.UpdateCursor(new Point2(280, 200.05));
        Assert.Null(d.HoverSnap);
        d.Click(new Point2(230, 260), false);
        d.Click(new Point2(280, 200.05), false);
        Assert.Equal(new Point2(230, 200), Drawn(d).End);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-442")]
    public async Task AC442_ShiftKey_HeldAndReleased_TogglesOrtho()
    {
        using var h = await OpenedAsync(ortho: false);
        var d = Start(h, "Line");
        d.Click(new Point2(0, 0), false);
        d.UpdateCursor(new Point2(10, 3));
        h.Window.KeyPress(Key.LeftShift, RawInputModifiers.Shift, PhysicalKey.ShiftLeft, null);
        Harness.Pump();
        Assert.Equal(new Point2(10, 0), d.Edit.Cursor);
        h.Window.KeyRelease(Key.LeftShift, RawInputModifiers.None, PhysicalKey.ShiftLeft, null);
        Harness.Pump();
        Assert.Equal(new Point2(10, 3), d.Edit.Cursor);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-443")]
    [Trait("AC", "AC-458")]
    public async Task AC458_KindsFlyout_EscapeClosesOnlyFlyout_CommandStays()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Line");
        d.Click(new Point2(0, 0), false);
        var button = h.Find<Avalonia.Controls.Button>("S4.Status.SnapKinds");
        var flyout = (Avalonia.Controls.Flyout)button.Flyout!;
        flyout.ShowAt(button);
        Harness.Pump();
        var box = ((Avalonia.Visual)flyout.Content!).GetVisualDescendants().OfType<Avalonia.Controls.CheckBox>()
            .Single(c => Avalonia.Automation.AutomationProperties.GetAutomationId(c) == "S4.SnapKinds.Quadrant");
        box.Focus();
        box.IsChecked = true;
        Harness.Pump();
        Assert.True(h.Vm.Drafting.Quadrant);
        var top = Avalonia.Controls.TopLevel.GetTopLevel(box)!;
        top.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Harness.Pump();
        Assert.False(flyout.IsOpen);
        Assert.Equal((EditTool.Line, EditStage.NextPoint), (d.Edit.Tool, d.Edit.Stage));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-438")]
    public async Task AC438_DragMove_IsConstrainedFromPressPoint()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        Assert.True(d.BeginDragMove(new Point2(250, 200)));
        d.UpdateDragMove(new Point2(253, 240));
        Assert.Equal(new Vector2(0, 40), d.DragDelta);
        Assert.True(d.CommitDragMove());
    }

    [AvaloniaFact]
    [Trait("AC", "AC-440")]
    [Trait("AC", "AC-441")]
    public async Task AC440_AC441_SnapAndTypedCoordinates_IgnoreOrtho()
    {
        using var h = await OpenedAsync(snap: true);
        var d = Start(h, "Line");
        d.Viewport.SetSize(800, 600);
        d.ZoomExtents();
        d.Click(new Point2(0, 0), false);
        d.UpdateCursor(new Point2(200.1, 200.1));
        Assert.Equal(new Point2(200, 200), d.Edit.Cursor);
        Assert.True(h.Vm.SubmitInput("@7,9"));
        Assert.Equal(new Point2(7, 9), Drawn(d).End);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-437")]
    public async Task AC437_MeasureDistance_SecondPointConstrained()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Vm.StartMeasureCommand.Execute("Distance");
        d.Click(new Point2(0, 0), false);
        d.Click(new Point2(10, 3), false);
        Assert.Equal(new Point2(10, 0), d.Measure.Points[1]);
    }
}
