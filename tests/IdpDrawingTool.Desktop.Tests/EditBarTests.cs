using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>F-38 편집 도구 막대(S-4, AC-115~AC-120). 가상 도면만 쓴다.</summary>
public class EditBarTests
{
    private static readonly string[] Order = ["Select", "Hand", "Line", "Polyline", "Rectangle", "Circle", "Arc", "Text", "Move", "Copy", "Rotate", "Delete", "ChangeLayer", "Style", "Undo", "Redo", "ZoomWindow", "Snap"];

    private static async Task<Harness> OpenedAsync(ReadOnlyReason? readOnly = null, DwgVersion version = DwgVersion.AC1032)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("막대.dwg", Sample.Doc(Sample.TwelveKinds(), readOnly, version)));
        Harness.Pump();
        return h;
    }

    private static ContentControl Btn(Harness h, string name) => h.Find<ContentControl>("S4.EditBar." + name);

    private static void Click(Harness h, Control c)
    {
        var p = c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), h.Window)!.Value;
        h.Window.MouseMove(p);
        h.Window.MouseDown(p, MouseButton.Left);
        h.Window.MouseUp(p, MouseButton.Left);
        Harness.Pump();
    }

    private static string Tip(Control c) => (string)ToolTip.GetTip(c)!;

    [AvaloniaFact]
    [Trait("AC", "AC-115")]
    [Trait("AC", "AC-173")]
    [Trait("Plan", "N-U01")]
    public async Task S4_AC115_Bar_IsBetweenCanvasAndPropertyPanel_Width76_ButtonsInDesignOrderTwoColumns()
    {
        using var h = await OpenedAsync();
        var bar = h.Find<Border>("S4.EditBar");
        Assert.True(bar.IsEffectivelyVisible);
        Assert.Equal(76, bar.Bounds.Width);
        Assert.Equal(Strings.Get("editbar.title"), Avalonia.Automation.AutomationProperties.GetName(bar));
        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        var props = h.Find<Border>("S4.Props");
        double X(Control c) => c.TranslatePoint(default, h.Window)!.Value.X;
        Assert.True(X(canvas) + canvas.Bounds.Width <= X(bar) + 0.5);
        Assert.True(X(bar) + bar.Bounds.Width <= X(props) + 4.5);

        // 읽는 순서(위→아래, 같은 줄은 왼쪽→오른쪽)가 설계 순서와 같다(AC-432).
        var at = Order.Select(n => Btn(h, n).TranslatePoint(default, h.Window)!.Value).ToList();
        Assert.Equal(at.OrderBy(p => p.Y).ThenBy(p => p.X), at);
        Assert.Equal(Order.Length, at.Distinct().Count());
        Assert.Equal(2, at.Select(p => p.X).Distinct().Count());
        Assert.All(Order, n => Assert.Equal(32, Btn(h, n).Bounds.Height));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-115")]
    public async Task S4_AC115_Bar_HiddenOnStartScreen_AndInCompareS6_ShownAgainAfterClose()
    {
        using var h = Harness.Create();
        Assert.False(h.IsEffectivelyVisible("S4.EditBar"));
        await h.Vm.OpenPathAsync(h.OpenFake("막대.dwg", Sample.Doc(Sample.TwelveKinds())));
        Harness.Pump();
        Assert.True(h.IsEffectivelyVisible("S4.EditBar"));

        var a = h.OpenFake("A.dwg", Sample.Doc(Sample.TwelveKinds()));
        var b = h.OpenFake("B.dwg", Sample.Doc(Sample.TwelveKinds()));
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        Harness.Pump();
        Assert.False(h.IsEffectivelyVisible("S4.EditBar"));
        h.Vm.CloseCompareCommand.Execute(null);
        Harness.Pump();
        Assert.True(h.IsEffectivelyVisible("S4.EditBar"));

        h.Vm.CloseDrawingCommand.Execute(null);
        await Task.Delay(50);
        Harness.Pump();
        Assert.False(h.IsEffectivelyVisible("S4.EditBar"));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-115")]
    public async Task S4_AC115_Bar_StaysWhenWidthBelow1280_PropertyPanelAutoCollapses()
    {
        using var h = await OpenedAsync();
        h.Vm.SetWindowWidth(1100);
        Harness.Pump();
        Assert.False(h.Vm.IsPropertyPanelVisible);
        Assert.True(h.IsEffectivelyVisible("S4.EditBar"));
        Assert.True(h.Find<Border>("S4.EditBar").Bounds.Width > 0);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-116")]
    public async Task S4_AC116_Buttons_ShareTheSameCommandObjectsAsMenuAndShortcuts()
    {
        using var h = await OpenedAsync();
        Assert.Same(h.Vm.StartEditCommand, ((Button)Btn(h, "Move")).Command);
        Assert.Same(h.Vm.StartEditCommand, ((Button)Btn(h, "Copy")).Command);
        Assert.Same(h.Vm.StartEditCommand, ((Button)Btn(h, "Line")).Command);
        Assert.Same(h.Vm.StartEditCommand, ((Button)Btn(h, "ChangeLayer")).Command);
        Assert.Same(h.Vm.DeleteSelectedCommand, ((Button)Btn(h, "Delete")).Command);
        Assert.Same(h.Vm.EditTextCommand, ((Button)Btn(h, "Text")).Command); // 문자 추가·수정 단일 단추(AC-200)
        Assert.Same(h.Vm.UndoCommand, ((Button)Btn(h, "Undo")).Command);
        Assert.Same(h.Vm.RedoCommand, ((Button)Btn(h, "Redo")).Command);
        Assert.Same(h.Vm.ToggleSnapCommand, ((ToggleButton)Btn(h, "Snap")).Command);
        Assert.Equal("Move", ((Button)Btn(h, "Move")).CommandParameter);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-116")]
    public async Task S4_AC116_MouseClick_Move_StartsSameCommandAsShortcut_AndFocusReturnsToCanvas()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        Click(h, Btn(h, "Move"));
        Assert.Equal(EditTool.Move, d.Edit.Tool);
        Assert.Equal(EditStage.BasePoint, d.Edit.Stage);
        Assert.True(h.Find<DrawingCanvas>("Canvas.Main").IsFocused);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-116")]
    public async Task S4_AC116_MouseClick_Delete_UndoRedo_RunOnce_ThenSnapMatchesState()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        Click(h, Btn(h, "Delete"));
        Assert.Null(d.Model.Find(Sample.H(1)));
        Assert.True(d.Session.Stack.CanUndo);
        Click(h, Btn(h, "Undo"));
        Assert.NotNull(d.Model.Find(Sample.H(1)));
        Assert.False(d.CanUndo);
        Click(h, Btn(h, "Redo"));
        Assert.Null(d.Model.Find(Sample.H(1)));

        var before = d.IsSnapOn;
        Click(h, Btn(h, "Snap"));
        Assert.NotEqual(before, d.IsSnapOn);
        Assert.Equal(d.IsSnapOn, ((ToggleButton)Btn(h, "Snap")).IsChecked);
        h.Vm.ToggleSnapCommand.Execute(null); // F3·메뉴와 같은 명령
        Harness.Pump();
        Assert.Equal(before, d.IsSnapOn);
        Assert.Equal(d.IsSnapOn, ((ToggleButton)Btn(h, "Snap")).IsChecked);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-116")]
    [Trait("AC", "AC-233")]
    public async Task S4_AC233_TextButton_OpensEditModeDialogOnce_ForSingleTextSelection()
    {
        using var h = await OpenedAsync();
        h.Vm.Drawing!.Session.Selection.Set([Sample.H(7)]);
        Click(h, Btn(h, "Text"));
        await Harness.PumpUntil(() => h.Dialogs.AddTexts.Count > 0);
        var dialog = Assert.Single(h.Dialogs.AddTexts);
        Assert.True(dialog.IsEditMode);
        Assert.Equal(Strings.Get("dlg.editText.title"), dialog.Title);
        Assert.Equal(Strings.Get("dlg.editText.ok"), dialog.ConfirmLabel);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-117")]
    public async Task S4_AC117_SelectionConditions_DeleteAndText_WithReasonTooltips()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.False(Btn(h, "Delete").IsEnabled);
        Assert.StartsWith(Strings.Get("tip.editbar.needSelection"), Tip(Btn(h, "Delete")), StringComparison.Ordinal);
        Assert.True(Btn(h, "Text").IsEnabled); // 선택 없음 = 추가 모드(AC-233)

        d.Session.Selection.Set([Sample.H(1)]);
        Harness.Pump();
        Assert.True(Btn(h, "Delete").IsEnabled);
        Assert.Equal(Strings.Format("tip.editbar.format", ("name", Strings.Get("tool.delete")), ("key", "Delete")), Tip(Btn(h, "Delete")));
        Assert.False(Btn(h, "Text").IsEnabled); // 선(LINE)은 문자가 아니다(AC-237)
        Assert.StartsWith(Strings.Get("tip.editbar.needTextSelection"), Tip(Btn(h, "Text")), StringComparison.Ordinal);

        d.Session.Selection.Set([Sample.H(7), Sample.H(8)]);
        Harness.Pump();
        Assert.False(Btn(h, "Text").IsEnabled); // 2개

        d.Session.Selection.Set([Sample.H(8)]);
        Harness.Pump();
        Assert.True(Btn(h, "Text").IsEnabled); // MTEXT 1개(내용만 수정, AC-238)
    }

    [AvaloniaFact]
    [Trait("AC", "AC-117")]
    public async Task S4_AC117_ReadOnly_DisablesEditButtons_KeepsSelectAndSnap_TooltipShowsReason()
    {
        using var h = await OpenedAsync(ReadOnlyReason.HandleSeedInvalid);
        h.Vm.Drawing!.Session.Selection.Set([Sample.H(7)]);
        Harness.Pump();
        foreach (var n in new[] { "Line", "Move", "Copy", "Delete", "ChangeLayer", "Undo", "Redo" })
        {
            Assert.False(Btn(h, n).IsEnabled, n);
            Assert.StartsWith(Strings.Get("tip.readOnly"), Tip(Btn(h, n)), StringComparison.Ordinal);
            Assert.True(ToolTip.GetShowOnDisabled(Btn(h, n)), n);
        }

        Assert.True(Btn(h, "Select").IsEnabled);
        Assert.True(Btn(h, "Snap").IsEnabled);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-117")]
    public async Task S4_AC117_SaveBlocked_And_Saving_DisableEditButtons_WithMatchingReason()
    {
        using var h = await OpenedAsync(version: DwgVersion.AC1032);
        var d = h.Vm.Drawing!;
        d.IsSaving = true;
        Harness.Pump();
        Assert.False(Btn(h, "Move").IsEnabled);
        Assert.StartsWith(Strings.Get("status.saving"), Tip(Btn(h, "Move")), StringComparison.Ordinal);
        Assert.False(Btn(h, "Undo").IsEnabled);
        d.IsSaving = false;
        Harness.Pump();
        Assert.True(Btn(h, "Move").IsEnabled);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-117")]
    public async Task S4_AC117_UndoRedo_FollowStack_NoReasonLineWhenEmpty()
    {
        using var h = await OpenedAsync();
        Assert.False(Btn(h, "Undo").IsEnabled);
        Assert.Equal(Strings.Format("tip.editbar.format", ("name", Strings.Get("tool.undo")), ("key", "Ctrl+Z")), Tip(Btn(h, "Undo")));
        h.Vm.Drawing!.Session.Selection.Set([Sample.H(1)]);
        h.Vm.DeleteSelectedCommand.Execute(null);
        Harness.Pump();
        Assert.True(Btn(h, "Undo").IsEnabled);
        Assert.False(Btn(h, "Redo").IsEnabled);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-118")]
    public async Task S4_AC118_Pressed_SelectWhenIdle_FollowsActiveCommand_AndEscReleases()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        Harness.Pump();
        Assert.Equal(["Select"], Active(h));

        h.Vm.StartEditCommand.Execute("Line");
        Harness.Pump();
        Assert.Equal(["Line"], Active(h));
        d.Escape();
        Harness.Pump();
        Assert.Equal(["Select"], Active(h));

        h.Vm.StartEditCommand.Execute("Move");
        Harness.Pump();
        Assert.Equal(["Move"], Active(h));
        h.Vm.StartEditCommand.Execute("Copy");
        Harness.Pump();
        Assert.Equal(["Copy"], Active(h));
        d.Escape();
        d.Session.Selection.Clear(); // 선택이 있으면 레이어 고르기 창이 바로 열려 명령이 끝난다
        h.Vm.StartEditCommand.Execute("ChangeLayer");
        Harness.Pump();
        Assert.Equal(["ChangeLayer"], Active(h));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-118")]
    public async Task S4_AC118_SelectButton_CancelsCommand_KeepsSelection_IdleClickDoesNothing()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Move");
        Click(h, Btn(h, "Select"));
        Assert.False(d.Edit.IsActive);
        Assert.Equal(1, d.Session.Selection.Count);
        Assert.Equal(["Select"], Active(h));
        Click(h, Btn(h, "Select"));
        Assert.Equal(1, d.Session.Selection.Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-118")]
    public async Task S4_AC118_Snap_PressedMirrorsSnapState_IndependentOfCommand()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var snap = (ToggleButton)Btn(h, "Snap");
        d.SetSnapEnabled(true, h.Vm.Settings);
        h.Vm.StartEditCommand.Execute("Line");
        Harness.Pump();
        Assert.True(snap.IsChecked);
        Assert.Equal(["Line"], Active(h));
        d.SetSnapEnabled(false, h.Vm.Settings);
        Harness.Pump();
        Assert.False(snap.IsChecked);
        Assert.Equal(["Line"], Active(h));
    }

    /// <summary>눌림 표시된 명령 단추(스냅은 별개 토글이라 제외).</summary>
    private static List<string> Active(Harness h) =>
        Order.Where(n => n != "Snap" && Btn(h, n).Classes.Contains("active")).ToList();

    [AvaloniaFact]
    [Trait("AC", "AC-119")]
    [Trait("AC", "AC-175")]
    [Trait("Plan", "N-U06")]
    public async Task S4_AC119_Tooltips_NameWithShortcut_AutomationNamesAndIds()
    {
        using var h = await OpenedAsync();
        h.Vm.Drawing!.Session.Selection.Set([Sample.H(7)]);
        Harness.Pump();
        var expected = new Dictionary<string, (string Name, string Key)>
        {
            ["Select"] = ("tool.select", "Esc"),
            ["Hand"] = ("tool.hand", "H"),
            ["Line"] = ("tool.line", "L"),
            ["Polyline"] = ("tool.polyline", "P"),
            ["Rectangle"] = ("tool.rectangle", "B"),
            ["Circle"] = ("tool.circle", "O"),
            ["Arc"] = ("tool.arc", "A"),
            ["Text"] = ("tool.text", "T"),
            ["Rotate"] = ("tool.rotate", "R"),
            ["Style"] = ("tool.style", "Ctrl+Shift+L"),
            ["ZoomWindow"] = ("tool.zoomWindow", "Z"),
            ["Move"] = ("tool.move", "M"),
            ["Copy"] = ("tool.copy", "C"),
            ["Delete"] = ("tool.delete", "Delete"),
            ["ChangeLayer"] = ("tool.changeLayer", "Ctrl+L"),
            ["Undo"] = ("tool.undo", "Ctrl+Z"),
            ["Redo"] = ("tool.redo", "Ctrl+Y"),
            ["Snap"] = ("menu.tools.snap", "F3"),
        };
        foreach (var n in Order)
        {
            var b = Btn(h, n);
            var (nameKey, key) = expected[n];
            Assert.True(ToolTip.GetShowOnDisabled(b), n);
            Assert.EndsWith(Strings.Format("tip.editbar.format", ("name", Strings.Get(nameKey)), ("key", key)), Tip(b), StringComparison.Ordinal);
            Assert.Equal(Strings.Get(nameKey), Avalonia.Automation.AutomationProperties.GetName(b));
            Assert.Equal("S4.EditBar." + n, Avalonia.Automation.AutomationProperties.GetAutomationId(b));
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-119")]
    public async Task S4_AC119_Keyboard_TabEntersBarOnce_AllButtonsFocusable()
    {
        using var h = await OpenedAsync();
        var panel = Btn(h, "Select").GetVisualAncestors().OfType<StackPanel>().First(p => p.Name == "EditBarPanel");
        Assert.Equal(KeyboardNavigationMode.Once, KeyboardNavigation.GetTabNavigation(panel));
        Assert.All(Order, n => Assert.True(Btn(h, n).Focusable, n));
        Btn(h, "Select").Focus();
        Assert.True(Btn(h, "Select").IsFocused);
        void Arrow(Key key, PhysicalKey physical, string expected)
        {
            h.Window.KeyPress(key, RawInputModifiers.None, physical, null);
            Harness.Pump();
            Assert.True(Btn(h, expected).IsFocused, expected);
        }

        Arrow(Key.Right, PhysicalKey.ArrowRight, "Hand");
        Arrow(Key.Down, PhysicalKey.ArrowDown, "Polyline");
        Arrow(Key.Left, PhysicalKey.ArrowLeft, "Line");
        Arrow(Key.Up, PhysicalKey.ArrowUp, "Select");
        h.Window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
        Harness.Pump();
        Assert.DoesNotContain(Order, n => Btn(h, n).IsFocused); // Tab 한 번으로 막대를 벗어난다
    }

    [AvaloniaFact]
    [Trait("AC", "AC-119")]
    public async Task S4_AC119_MouseClick_ReturnsFocusToCanvas()
    {
        using var h = await OpenedAsync();
        Click(h, Btn(h, "Snap"));
        Harness.Pump();
        Assert.True(h.Window.FindDescendantOfType<DrawingCanvas>()!.IsFocused);
    }

    [AvaloniaTheory]
    [InlineData(Key.Space, PhysicalKey.Space)]
    [InlineData(Key.Enter, PhysicalKey.Enter)]
    [Trait("AC", "AC-119")]
    public async Task S4_AC119_KeyboardActivation_KeepsFocusOnBar(Key key, PhysicalKey physical)
    {
        using var h = await OpenedAsync();
        var snap = Btn(h, "Snap");
        snap.Focus();
        Assert.True(snap.IsFocused);
        h.Window.KeyPress(key, RawInputModifiers.None, physical, null);
        h.Window.KeyRelease(key, RawInputModifiers.None, physical, null);
        Harness.Pump();
        Assert.True(snap.IsFocused);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-120")]
    public async Task S4_AC120_TopToolbar_HasNoEditButtons_KeepsOthers_MenuAndShortcutsStillWork()
    {
        using var h = await OpenedAsync();
        foreach (var n in new[] { "Delete", "Move", "Copy", "Line", "Text", "ChangeLayer", "Undo", "Redo" })
        {
            Assert.Null(h.FindOrNull<Control>("S4.Toolbar." + n));
        }

        foreach (var n in new[] { "Open", "Save", "CurrentLayer", "Snap", "Measure", "ZoomExtents", "Background" })
        {
            Assert.NotNull(h.FindOrNull<Control>("S4.Toolbar." + n));
        }

        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        var menuDelete = h.Window.GetLogicalDescendants().OfType<MenuItem>().First(m => m.Command == h.Vm.DeleteSelectedCommand);
        Assert.True(menuDelete.IsEnabled);
        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        canvas.Focus();
        h.Window.KeyPress(Key.M, RawInputModifiers.None, PhysicalKey.M, "m");
        Assert.Equal(EditTool.Move, d.Edit.Tool);
    }
}
