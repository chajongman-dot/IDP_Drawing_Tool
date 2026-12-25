using Avalonia.Headless.XUnit;
using Avalonia.Input;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>다듬기 도구의 레이어 상태·도구 유지/전환·거부 조건(QA 보강). 가상 도면만 쓴다.</summary>
public partial class ModifyToolTests
{
    private static Point2 P(double x, double y) => new(x, y);

    [AvaloniaTheory]
    [InlineData(Sample.Off)]
    [InlineData(Sample.Frozen)]
    [InlineData("panel")]
    public async Task AC471_AC473_HiddenLayers_AreNeitherTargetNorBoundary(string hidden)
    {
        var layer = hidden == "panel" ? "레이어 2" : hidden;
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 100, 0), Vertical(2, 30, layer), Sample.Line(3, 0, 50, 100, 50, layer), Vertical(4, 120, layer));
        var d = h.Vm.Drawing!;
        if (hidden == "panel")
        {
            d.Layers.Single(l => l.Name == layer).IsShown = false;
        }

        _ = Start(h, "Trim");
        Assert.False(d.Edit.SubmitPoint(P(60, 0)));
        Assert.Equal(Strings.Get("err.trim.noBoundary"), d.Edit.ErrorText);
        Assert.False(d.Edit.SubmitPoint(P(60, 50)));
        _ = Start(h, "Extend");
        Assert.False(d.Edit.SubmitPoint(P(99, 0)));
        Assert.Equal(Strings.Get("err.extend.noBoundary"), d.Edit.ErrorText);
        _ = Start(h, "Offset");
        _ = d.Edit.SubmitText("1");
        Assert.False(d.Edit.SubmitPoint(P(60, 50)));
        Assert.Equal(EditStage.OffsetPick, d.Edit.Stage);
        Assert.Equal((4, 0), (d.Model.ModelSpace.Count, d.Session.Stack.UndoCount));
    }

    [AvaloniaFact]
    public async Task AC485_2DAndWidthPolyline_AreBoundaries_NotTargets()
    {
        Entity Pl(ulong id, double x, PolylineSource source, bool width) => new PolylineEntity(
            Sample.H(id), Sample.Outline, CadColor.ByLayer, "ByLayer",
            [new PolylineVertex(P(x, -20), 0), new PolylineVertex(P(x, 20), 0)], false, source, 0)
        { HasWidth = width };
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 100, 0), Pl(2, 30, PolylineSource.Polyline2D, false), Pl(3, 70, PolylineSource.LightWeight, true));
        var d = Start(h, "Trim");
        foreach (var x in new[] { 30d, 70d })
        {
            Assert.False(d.Edit.SubmitPoint(P(x, 10)));
            Assert.Equal(Strings.Get("err.trim.unsupported"), d.Edit.ErrorText);
        }

        Assert.True(d.Edit.SubmitPoint(P(50, 0)));
        Assert.Equal(4, d.Model.ModelSpace.Count);
    }

    [AvaloniaFact]
    public async Task AC484_Trim_ResultIsNextBoundary_CtrlZ_CtrlY_KeepTool()
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 100, 0), Vertical(2, 30), Vertical(3, 70));
        var d = Start(h, "Trim");
        Assert.True(d.Edit.SubmitPoint(P(50, 0))); // 선 1이 두 조각
        Assert.True(d.Edit.SubmitPoint(P(30, 10))); // 왼쪽 조각의 끝(30,0)이 경계
        Assert.Equal(2, d.Session.Stack.UndoCount);
        Assert.Equal(0, ((LineEntity)d.Model.Find(Sample.H(2))!).End.Y, 9);
        Assert.True(d.Undo());
        Assert.True(d.Undo());
        Assert.Equal(3, d.Model.ModelSpace.Count);
        Assert.True(d.Redo());
        Assert.Equal(4, d.Model.ModelSpace.Count);
        Assert.Equal((EditTool.Trim, EditStage.TrimPick), (d.Edit.Tool, d.Edit.Stage));
    }

    [AvaloniaFact]
    public async Task AC496_SwitchingMidInput_DiscardsIt_And_OtherToolsEndModify()
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 100, 0));
        var d = Start(h, "Offset");
        _ = d.Edit.SubmitText("3");
        _ = d.Edit.SubmitPoint(P(50, 0));
        _ = Start(h, "Trim");
        Assert.Equal((EditTool.Trim, EditStage.TrimPick), (d.Edit.Tool, d.Edit.Stage));
        Assert.Null(d.Edit.HighlightHandle);

        d.Session.Selection.Set([Sample.H(1)]);
        _ = Start(h, "Mirror");
        _ = d.Edit.SubmitPoint(P(0, 10));
        _ = Start(h, "Line");
        Assert.Equal(EditTool.Line, d.Edit.Tool);
        Assert.Null(d.Edit.MirrorAxis);
        _ = Start(h, "Extend");
        Assert.Equal(EditTool.Extend, d.Edit.Tool);

        h.Vm.StartMeasureCommand.Execute("Distance");
        Harness.Pump();
        Assert.False(d.Edit.IsActive);
        _ = Start(h, "Trim");
        Press(h, Key.Z, PhysicalKey.Z);
        Assert.False(d.Edit.IsActive);
        _ = Start(h, "Offset");
        Press(h, Key.H, PhysicalKey.H);
        Assert.False(d.Edit.IsActive);
        Assert.Equal((1, 0), (d.Model.ModelSpace.Count, d.Session.Stack.UndoCount));
    }

    [AvaloniaTheory]
    [InlineData("Mirror")]
    [InlineData("Offset")]
    [InlineData("Trim")]
    [InlineData("Extend")]
    public async Task AC497_Saving_BlocksInput_AndStart(string tool)
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 100, 0), Vertical(2, 30), Vertical(3, 150));
        var d = Start(h, tool);
        d.IsSaving = true;
        Assert.False(d.Edit.SubmitPoint(P(tool == "Extend" ? 99 : 60, 0)));
        Assert.False(d.Edit.IsActive);
        _ = Start(h, tool);
        Assert.False(d.Edit.IsActive);
        d.IsSaving = false;
        Assert.Equal((3, 0), (d.Model.ModelSpace.Count, d.Session.Stack.UndoCount));
    }

    [AvaloniaFact]
    public async Task AC497_EnteringCompare_TurnsModifyToolOff()
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 100, 0));
        var d = Start(h, "Trim");
        var a = h.OpenFake("기준.dwg", Sample.Doc(Sample.Model([Sample.Line(1, 0, 0, 1, 1)])));
        var b = h.OpenFake("대상.dwg", Sample.Doc(Sample.Model([Sample.Line(1, 0, 0, 1, 1)])));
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
    public async Task AC497_SymbolWorkDrawing_ModifyToolsUsable()
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 100, 0));
        var library = new JsonSymbolLibraryStore(h.Paths.SymbolsFile, Serilog.Core.Logger.None);
        var work = new SymbolWorkViewModel(new SymbolLibraryContext(library, h.Dialogs, () => h.Vm.Settings));
        var window = new SymbolWorkWindow(work);
        window.Show();
        Harness.Pump();
        var d = work.Drawing;
        d.SetSnapEnabled(false);
        work.StartEditCommand.Execute("Line");
        foreach (var (from, to) in new[] { (P(0, 0), P(10, 0)) })
        {
            _ = d.Edit.SubmitPoint(from);
            _ = d.Edit.SubmitPoint(to);
        }

        work.StartEditCommand.Execute("Offset");
        Assert.True(work.CanSave); // 첫 단계에서는 저장할 수 있다
        _ = d.Edit.SubmitText("2");
        Assert.True(d.Edit.SubmitPoint(P(5, 0)));
        Assert.False(work.CanSave);
        Assert.True(d.Edit.SubmitPoint(P(5, 5)));
        Assert.Equal(2, d.Model.ModelSpace.Count);
        Assert.True(work.CanSave);
        window.Close();
    }

    [AvaloniaFact]
    public async Task AC498_Esc_MidInput_NoChange_AppliedResultsRemain()
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 100, 0));
        var d = Start(h, "Offset");
        _ = d.Edit.SubmitText("2");
        _ = d.Edit.SubmitPoint(P(50, 0));
        _ = d.Edit.SubmitPoint(P(50, 9));
        _ = d.Edit.SubmitPoint(P(50, 0));
        Press(h, Key.Escape, PhysicalKey.Escape);
        Assert.False(d.Edit.IsActive);
        Assert.Equal(2, d.Model.ModelSpace.Count);

        d.Session.Selection.Set([Sample.H(1)]);
        _ = Start(h, "Mirror");
        _ = d.Edit.SubmitPoint(P(0, 10));
        _ = d.Edit.SubmitPoint(P(10, 10));
        Assert.Equal(EditStage.MirrorErase, d.Edit.Stage);
        Press(h, Key.Escape, PhysicalKey.Escape);
        Assert.False(d.Edit.IsActive);
        Assert.Equal((2, 1), (d.Model.ModelSpace.Count, d.Session.Stack.UndoCount));
    }

    [AvaloniaFact]
    public async Task AC494_Mirror_ManyObjectsEraseSource_OneUndo_LockedAndUnsupportedCounted()
    {
        var ellipse = new EllipseEntity(Sample.H(4), Sample.Outline, CadColor.ByLayer, "ByLayer", P(0, 0), new Vector2(5, 0), 0.5, 0, 2 * Math.PI);
        using var h = await OpenedAsync(null, Sample.Line(1, 10, 0, 20, 0), Sample.Line(2, 10, 5, 20, 5), Sample.Line(3, 10, 9, 20, 9, Sample.Locked), ellipse);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1), Sample.H(2), Sample.H(3), Sample.H(4)]);
        _ = Start(h, "Mirror");
        Assert.Equal(Strings.Format("status.mirrorLocked", ("n", 1)) + " " + Strings.Format("status.mirrorSkipped", ("n", 1)), d.Edit.WarningText);
        _ = d.Edit.SubmitPoint(P(0, 0));
        _ = d.Edit.SubmitPoint(P(0, 1));
        Assert.True(d.Edit.SubmitText("Y"));
        Assert.Equal((4, 1), (d.Model.ModelSpace.Count, d.Session.Stack.UndoCount));
        Assert.Equal(-10, ((LineEntity)d.Model.Find(Sample.H(2))!).Start.X);
        Assert.Equal(10, ((LineEntity)d.Model.Find(Sample.H(3))!).Start.X);
        Assert.True(d.Undo());
        Assert.Equal(10, ((LineEntity)d.Model.Find(Sample.H(1))!).Start.X);
        Assert.Equal(10, ((LineEntity)d.Model.Find(Sample.H(2))!).Start.X);
    }

    [AvaloniaFact]
    public async Task AC464_AC466_Offset_Impossible_Message_StaysAtSideStage()
    {
        using var h = await OpenedAsync(null, new CircleEntity(Sample.H(1), Sample.Outline, CadColor.ByLayer, "ByLayer", P(0, 0), 10));
        var d = Start(h, "Offset");
        _ = d.Edit.SubmitText("10");
        _ = d.Edit.SubmitPoint(P(10, 0));
        Assert.False(d.Edit.SubmitPoint(P(1, 0)));
        Assert.Equal(Strings.Get("err.offset.impossible"), d.Edit.ErrorText);
        Assert.Equal(EditStage.OffsetSide, d.Edit.Stage);
        d.UpdateCursor(P(1, 0));
        Assert.Null(d.Edit.Preview);
        Assert.True(d.Edit.SubmitPoint(P(30, 0))); // 바깥쪽은 된다
        Assert.Equal(20, ((CircleEntity)d.Model.ModelSpace.Last()).Radius);
    }

    [AvaloniaFact]
    public async Task AC477_Trim_SelectedCircle_BecomesArc_SelectionCleaned()
    {
        using var h = await OpenedAsync(null, new CircleEntity(Sample.H(1), Sample.Outline, CadColor.ByLayer, "ByLayer", P(0, 0), 10), Vertical(2, 5));
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        _ = Start(h, "Trim");
        Assert.True(d.Edit.SubmitPoint(P(10, 0)));
        Assert.Equal(0, d.Session.Selection.Count);
        Assert.Contains(d.Model.ModelSpace, e => e is ArcEntity);
        Assert.Null(d.Model.Find(Sample.H(1)));
    }
}
