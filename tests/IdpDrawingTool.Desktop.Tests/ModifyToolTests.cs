using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>다듬기 도구의 화면 흐름(F-55~F-58). 가상 도면만 쓴다.</summary>
public partial class ModifyToolTests
{
    private static async Task<Harness> OpenedAsync(ReadOnlyReason? readOnly = null, params Entity[] entities)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("다듬기.dwg", Sample.Doc(Sample.Model(entities), readOnly)));
        Harness.Pump();
        h.Vm.Drawing!.SetSnapEnabled(false);
        return h;
    }

    private static DrawingViewModel Start(Harness h, string tool)
    {
        h.Vm.StartEditCommand.Execute(tool);
        Harness.Pump();
        return h.Vm.Drawing!;
    }

    private static void Press(Harness h, Key key, PhysicalKey physical)
    {
        h.Find<DrawingCanvas>("Canvas.Main").Focus();
        h.Window.KeyPress(key, RawInputModifiers.None, physical, null);
        h.Window.KeyRelease(key, RawInputModifiers.None, physical, null);
        Harness.Pump();
    }

    [AvaloniaFact]
    public async Task AC488_AC489_AC490_Mirror_KeepSource_ToolStays_OneUndo()
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 10, 0, 20, 5), Sample.Line(2, 10, 8, 20, 8, Sample.Locked));
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1), Sample.H(2)]);
        Press(h, Key.V, PhysicalKey.V);
        Assert.Equal(EditStage.MirrorFirst, d.Edit.Stage);
        Assert.Contains("1", d.Edit.WarningText, StringComparison.Ordinal);
        Assert.True(h.Vm.IsBarMirrorActive);
        Assert.True(d.Edit.SubmitPoint(new Point2(0, 0)));
        Assert.False(d.Edit.SubmitPoint(new Point2(0, 0.001)));
        Assert.Equal(Strings.Get("err.mirror.samePoint"), d.Edit.ErrorText);
        Assert.True(d.Edit.SubmitText("@0,1"));
        Assert.Equal(EditStage.MirrorErase, d.Edit.Stage);
        Assert.True(h.IsEffectivelyVisible("S4.Mirror.Question"));
        Assert.Equal(2, d.Model.ModelSpace.Count);
        Assert.False(d.Edit.SubmitText("q"));
        Assert.Equal(Strings.Get("err.mirror.answer"), d.Edit.ErrorText);
        d.Edit.Enter();

        Assert.Equal(3, d.Model.ModelSpace.Count);
        var copy = (LineEntity)d.Model.ModelSpace.Last();
        Assert.Equal(new Point2(-10, 0), copy.Start);
        Assert.Equal(EditTool.Mirror, d.Edit.Tool);
        Assert.Equal(EditStage.SelectObjects, d.Edit.Stage);
        Assert.Equal(0, d.Session.Selection.Count);
        Assert.Equal(1, d.Session.Stack.UndoCount);
        Assert.True(d.Undo());
        Assert.Equal(2, d.Model.ModelSpace.Count);
        Assert.Equal(EditTool.Mirror, d.Edit.Tool);
    }

    [AvaloniaFact]
    public async Task AC490_Mirror_YKey_ErasesSource_SameHandle()
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 10, 0, 20, 5));
        var d = Start(h, "Mirror");
        Assert.Equal(EditStage.SelectObjects, d.Edit.Stage);
        d.Click(new Point2(15, 2.5), shift: false);
        d.Edit.Enter();
        _ = d.Edit.SubmitPoint(new Point2(0, 0));
        _ = d.Edit.SubmitPoint(new Point2(0, 5));
        Press(h, Key.Y, PhysicalKey.Y);
        var line = (LineEntity)Assert.Single(d.Model.ModelSpace);
        Assert.Equal(Sample.H(1), line.Handle);
        Assert.Equal(new Point2(-10, 0), line.Start);
    }

    [AvaloniaFact]
    public async Task AC493_AC498_Mirror_OnlyUnsupported_NoChange_EscEnds()
    {
        using var h = await OpenedAsync(null, new EllipseEntity(Sample.H(1), Sample.Outline, CadColor.ByLayer, "ByLayer", new Point2(0, 0), new Vector2(5, 0), 0.5, 0, 2 * Math.PI));
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        _ = Start(h, "Mirror");
        Assert.Equal(Strings.Get("err.mirror.none"), d.Edit.ErrorText);
        Assert.Equal(0, d.Session.Stack.UndoCount);
        d.Escape();
        Assert.False(d.Edit.IsActive);
    }
}
