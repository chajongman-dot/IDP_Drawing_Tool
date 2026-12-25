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

public partial class ModifyToolTests
{
    [AvaloniaFact]
    public async Task AC461_AC469_Offset_Distance_Validation_ToolStays_OneStepEach()
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 100, 0));
        var d = h.Vm.Drawing!;
        Press(h, Key.F, PhysicalKey.F);
        Assert.Equal(EditStage.OffsetDistance, d.Edit.Stage);
        Assert.Equal(Strings.Get("prompt.offsetDistanceFirst"), d.Edit.PromptText);
        foreach (var (text, key) in new[] { ("0", "err.offset.distance"), ("-1", "err.offset.distance"), ("abc", "err.offset.number"), ("2000000000", "err.offset.tooLarge") })
        {
            Assert.False(d.Edit.SubmitText(text));
            Assert.Equal(Strings.Get(key), d.Edit.ErrorText);
            Assert.Equal(EditStage.OffsetDistance, d.Edit.Stage);
        }

        Assert.True(d.Edit.SubmitText("5"));
        Assert.True(d.Edit.SubmitPoint(new Point2(50, 0)));
        Assert.Equal(Sample.H(1), d.Edit.HighlightHandle);
        d.UpdateCursor(new Point2(50, 30));
        Assert.Equal(PreviewKind.Offset, d.Edit.Preview!.Kind);
        Assert.False(d.Edit.SubmitPoint(new Point2(50, 0)));
        Assert.Equal(Strings.Get("err.offset.onSource"), d.Edit.ErrorText);
        Assert.True(d.Edit.SubmitPoint(new Point2(50, 30)));
        Assert.Equal(5, ((LineEntity)d.Model.ModelSpace.Last()).Start.Y);
        Assert.Equal((EditTool.Offset, EditStage.OffsetPick, 1), (d.Edit.Tool, d.Edit.Stage, d.Session.Stack.UndoCount));
        Assert.True(d.Undo());
        Assert.Equal(EditStage.OffsetPick, d.Edit.Stage);
        d.Edit.Enter();
        Assert.False(d.Edit.IsActive);

        _ = Start(h, "Offset"); // 직전 거리는 Enter로 다시 쓴다.
        d.Edit.Enter();
        Assert.Equal(EditStage.OffsetPick, d.Edit.Stage);
    }

    [AvaloniaFact]
    public async Task AC462_AC471_Offset_ThroughPoint_FKeyCycles_LockedNotPicked()
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 100, 0), Sample.Line(2, 0, 20, 100, 20, Sample.Locked));
        var d = Start(h, "Offset");
        Press(h, Key.F, PhysicalKey.F);
        Assert.Equal(EditStage.OffsetPick, d.Edit.Stage);
        Assert.True(h.IsEffectivelyVisible("S4.DrawMode.Offset.ThroughPoint"));
        Assert.False(d.Edit.SubmitPoint(new Point2(50, 20)));
        Assert.Equal(EditStage.OffsetPick, d.Edit.Stage);
        Assert.True(d.Edit.SubmitPoint(new Point2(50, 0)));
        Assert.True(d.Edit.SubmitText("10,-7"));
        Assert.Equal(-7, ((LineEntity)d.Model.ModelSpace.Last()).Start.Y, 9);
    }

    [AvaloniaFact]
    public async Task AC468_AC470_Offset_UnsupportedObject_Message_SelectionNotProcessed()
    {
        using var h = await OpenedAsync(null, new PointEntity(Sample.H(1), Sample.Outline, CadColor.ByLayer, "ByLayer", new Point2(0, 0)), Sample.Line(2, 0, 50, 100, 50));
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(2)]);
        _ = Start(h, "Offset");
        _ = d.Edit.SubmitText("1");
        Assert.False(d.Edit.SubmitPoint(new Point2(0, 0)));
        Assert.Equal(Strings.Get("err.offset.unsupported"), d.Edit.ErrorText);
        Assert.Equal((2, 0), (d.Model.ModelSpace.Count, d.Session.Stack.UndoCount));
    }
}

public partial class ModifyToolTests
{
    private static Entity Vertical(ulong h, double x, string layer = Sample.Outline) => Sample.Line(h, x, -20, x, 20, layer);

    [AvaloniaFact]
    public async Task AC473_AC484_Trim_LockedBoundary_ToolStays_UndoKeepsTool_PreviewRemoved()
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 100, 0), Vertical(2, 30, Sample.Locked), Vertical(3, 70));
        var d = h.Vm.Drawing!;
        Press(h, Key.X, PhysicalKey.X);
        Assert.Equal(EditStage.TrimPick, d.Edit.Stage);
        d.UpdateCursor(new Point2(50, 0));
        Assert.Equal(PreviewKind.Removed, d.Edit.Preview!.Kind);
        d.Click(new Point2(50, 0), shift: false);
        Assert.Equal(4, d.Model.ModelSpace.Count);
        Assert.Equal((EditTool.Trim, EditStage.TrimPick, 1), (d.Edit.Tool, d.Edit.Stage, d.Session.Stack.UndoCount));
        Assert.True(d.Undo());
        Assert.Equal(3, d.Model.ModelSpace.Count);
        Assert.Equal(EditTool.Trim, d.Edit.Tool);
        d.Edit.Enter();
        Assert.False(d.Edit.IsActive);
    }

    [AvaloniaFact]
    public async Task AC475_AC485_Trim_Errors_DoNotChangeDrawing()
    {
        using var h = await OpenedAsync(
            null,
            Sample.Line(1, 0, 0, 100, 0),
            Sample.Line(2, 0, 40, 100, 40, Sample.Locked),
            new PointEntity(Sample.H(3), Sample.Outline, CadColor.ByLayer, "ByLayer", new Point2(50, 80)));
        var d = Start(h, "Trim");
        foreach (var (at, key) in new[] { (new Point2(50, 0), "err.trim.noBoundary"), (new Point2(50, 40), "err.modify.locked"), (new Point2(50, 80), "err.trim.unsupported") })
        {
            Assert.False(d.Edit.SubmitPoint(at));
            Assert.Equal(Strings.Get(key), d.Edit.ErrorText);
        }

        Assert.Equal((3, 0), (d.Model.ModelSpace.Count, d.Session.Stack.UndoCount));
    }
}

public partial class ModifyToolTests
{
    [AvaloniaFact]
    public async Task AC479_AC482_AC483_Extend_Preview_ShiftTrims()
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 50, 0), Vertical(2, 20), Vertical(3, 80));
        var d = h.Vm.Drawing!;
        Press(h, Key.E, PhysicalKey.E);
        Assert.Equal(Strings.Get("prompt.extend"), d.Edit.PromptText);
        d.UpdateCursor(new Point2(48, 0));
        Assert.Equal(PreviewKind.Extended, d.Edit.Preview!.Kind);
        Assert.Equal(new Point2(80, 0), d.Edit.Preview.Mark);
        d.ShiftHeld = true;
        Assert.Equal(Strings.Get("prompt.trim"), d.Edit.PromptText);
        Assert.Equal(PreviewKind.Removed, d.Edit.Preview!.Kind);
        d.ShiftHeld = false;
        d.Click(new Point2(48, 0), shift: false);
        Assert.Equal(80, ((LineEntity)d.Model.ModelSpace.First()).End.X, 9);
        d.ShiftHeld = true;
        d.Click(new Point2(50, 0), shift: true);
        Assert.Equal(20, ((LineEntity)d.Model.ModelSpace.First()).End.X, 9);
        Assert.Equal((EditTool.Extend, 2), (d.Edit.Tool, d.Session.Stack.UndoCount));
    }

    [AvaloniaFact]
    public async Task AC480_AC481_Extend_Errors_And_TrimShiftExtends()
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 50, 0), new CircleEntity(Sample.H(2), Sample.Outline, CadColor.ByLayer, "ByLayer", new Point2(200, 0), 5), Vertical(3, 80));
        var d = Start(h, "Extend");
        Assert.False(d.Edit.SubmitPoint(new Point2(205, 0)));
        Assert.Equal(Strings.Get("err.extend.closed"), d.Edit.ErrorText);
        Assert.False(d.Edit.SubmitPoint(new Point2(1, 0)));
        Assert.Equal(Strings.Get("err.extend.noBoundary"), d.Edit.ErrorText);
        _ = Start(h, "Trim");
        d.ShiftHeld = true;
        Assert.True(d.Edit.SubmitPoint(new Point2(48, 0)));
        Assert.Equal(80, ((LineEntity)d.Model.ModelSpace.First()).End.X, 9);
    }
}

public partial class ModifyToolTests
{
    private static readonly string[] Tools = ["Mirror", "Offset", "Trim", "Extend"];

    [AvaloniaFact]
    public async Task AC496_AC498_ModifyTools_StartFromBar_PressedState_SwitchAndEsc()
    {
        using var h = await OpenedAsync(null, Sample.Line(1, 0, 0, 50, 0));
        var d = h.Vm.Drawing!;
        foreach (var tool in Tools)
        {
            var button = h.Find<Button>("S4.EditBar." + tool);
            Assert.True(button.IsEffectivelyEnabled);
            button.Command!.Execute(button.CommandParameter);
            Harness.Pump();
            Assert.Equal(tool, d.Edit.Tool.ToString());
            Assert.Contains("active", button.Classes);
        }

        d.Escape();
        Assert.False(d.Edit.IsActive);
        Assert.Equal(0, d.Session.Stack.UndoCount);
    }

    [AvaloniaFact]
    public async Task AC497_ReadOnly_ModifyTools_Disabled_NoChange()
    {
        using var h = await OpenedAsync(ReadOnlyReason.HandleSeedInvalid, Sample.Line(1, 0, 0, 50, 0));
        var d = h.Vm.Drawing!;
        foreach (var tool in Tools)
        {
            Assert.False(h.Find<Button>("S4.EditBar." + tool).IsEffectivelyEnabled);
            _ = Start(h, tool);
            Assert.False(d.Edit.IsActive);
        }

        Assert.Single(d.Model.ModelSpace);
    }

    [AvaloniaFact]
    public async Task AC463_Offset_Preview_FollowsCursorSide()
    {
        using var h = await OpenedAsync(null, new CircleEntity(Sample.H(1), Sample.Outline, CadColor.ByLayer, "ByLayer", new Point2(0, 0), 10));
        var d = Start(h, "Offset");
        _ = d.Edit.SubmitText("2");
        _ = d.Edit.SubmitPoint(new Point2(10, 0));
        d.UpdateCursor(new Point2(20, 0));
        Assert.Equal(12, Assert.Single(d.Edit.Preview!.Curves).Radius);
        d.UpdateCursor(new Point2(1, 0));
        Assert.Equal(8, Assert.Single(d.Edit.Preview!.Curves).Radius);
        Assert.Single(d.Model.ModelSpace);
    }

    [AvaloniaFact]
    public void AC499_ModifyStrings_ExistInBothLanguages()
    {
        using var h = Harness.Create();
        foreach (var key in new[] { "tool.mirror", "menu.edit.offset", "tool.trim", "tool.extend", "prompt.trim", "prompt.extend", "err.extend.closed" })
        {
            var korean = Strings.Get(key);
            _ = h.Localization.Set(AppLanguage.En);
            Harness.Pump();
            Assert.NotEqual(key, Strings.Get(key));
            Assert.NotEqual(korean, Strings.Get(key));
            _ = h.Localization.Set(AppLanguage.Ko);
            Harness.Pump();
        }
    }
}
