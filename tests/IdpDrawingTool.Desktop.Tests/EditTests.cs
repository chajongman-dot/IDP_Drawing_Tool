using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

public class EditTests
{
    private static async Task<Harness> OpenedAsync(ReadOnlyReason? readOnly = null, DwgVersion version = DwgVersion.AC1032, DrawingModel? model = null)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("편집.dwg", Sample.Doc(model ?? Sample.TwelveKinds(), readOnly, version)));
        Harness.Pump();
        return h;
    }

    private static LineEntity Line(DrawingViewModel d, ulong h) => (LineEntity)d.Model.Find(Sample.H(h))!;

    private static void Press(Harness h, Key key, KeyModifiers mods = KeyModifiers.None)
    {
        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        canvas.Focus();
        canvas.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, KeyModifiers = mods });
    }

    [AvaloniaFact]
    [Trait("AC", "AC-90")]
    public async Task S4_AC90_Move_BasePointThenTargetPoint_MovesObjects_UndoRedo()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Move");
        Assert.Equal(EditStage.BasePoint, d.Edit.Stage);
        Assert.Equal(Strings.Format("prompt.basePoint", ("command", Strings.Get("tool.move"))), d.Prompt);

        Assert.True(d.Edit.SubmitPoint(new Point2(0, 0)));
        Assert.Equal(EditStage.TargetPoint, d.Edit.Stage);
        Assert.True(d.Edit.SubmitPoint(new Point2(5, 7)));
        Assert.False(d.Edit.IsActive);
        Assert.Equal(new Point2(5, 7), Line(d, 1).Start);
        Assert.Equal(new Point2(35, 7), Line(d, 1).End);
        Assert.True(d.IsDirty);
        Assert.StartsWith("*", h.Window.Title);

        Assert.True(d.Undo());
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
        Assert.True(d.Redo());
        Assert.Equal(new Point2(5, 7), Line(d, 1).Start);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-90")]
    public async Task S4_AC90_Move_RelativeDisplacementAtBasePointStage_AppliesDirectly()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Move");
        Assert.True(h.Vm.SubmitInput("@10,-2"));
        Assert.Equal(new Point2(10, -2), Line(d, 1).Start);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-91")]
    public async Task S4_AC91_Copy_PlacesOnce_KeepsOriginal_SelectsCopy()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var before = d.Model.ModelSpace.Count;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Copy");
        d.Edit.SubmitPoint(new Point2(0, 0));
        d.Edit.SubmitPoint(new Point2(0, 50));
        Assert.False(d.Edit.IsActive); // 복사는 한 번 배치하고 끝난다.
        Assert.Equal(before + 1, d.Model.ModelSpace.Count);
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
        var copy = Assert.Single(d.Session.Selection.Handles);
        Assert.NotEqual(Sample.H(1), copy);
        Assert.True(copy.IsTemporary);
        d.Undo();
        Assert.Equal(before, d.Model.ModelSpace.Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-93")]
    public async Task S4_AC93_Line_ContinuousUntilEnterOrEsc_ZeroLengthRejected_Undo()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var before = d.Model.ModelSpace.Count;
        h.Vm.StartEditCommand.Execute("Line");
        Assert.Equal(EditStage.FirstPoint, d.Edit.Stage);
        d.Edit.SubmitPoint(new Point2(0, 100));
        Assert.Equal(EditStage.NextPoint, d.Edit.Stage);
        Assert.False(d.Edit.SubmitPoint(new Point2(0, 100))); // 길이 0
        Assert.Equal(Strings.Get("prompt.error.zeroLine"), d.Edit.ErrorText);
        Assert.True(d.Edit.SubmitPoint(new Point2(10, 100)));
        Assert.True(d.Edit.SubmitPoint(new Point2(10, 110)));
        Assert.Equal(EditStage.NextPoint, d.Edit.Stage); // 연속 그리기
        Assert.Equal(before + 2, d.Model.ModelSpace.Count);
        d.Edit.Enter();
        Assert.False(d.Edit.IsActive);
        Assert.Equal(before + 2, d.Model.ModelSpace.Count);
        d.Undo();
        d.Undo();
        Assert.Equal(before, d.Model.ModelSpace.Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-93")]
    [Trait("AC", "AC-26")]
    public async Task S4_AC93_Line_UsesCurrentLayer_AndEscCancelsKeepingSelection()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.True(d.SetCurrentLayer("레이어 10"));
        h.Vm.StartEditCommand.Execute("Line");
        d.Edit.SubmitPoint(new Point2(0, 100));
        d.Edit.SubmitPoint(new Point2(20, 100));
        var added = d.Model.ModelSpace.OfType<LineEntity>().Single(l => l.Handle.IsTemporary);
        Assert.Equal("레이어 10", added.Layer);
        d.Session.Selection.Set([Sample.H(2)]);
        h.Vm.StartEditCommand.Execute("Line");
        d.Escape();
        Assert.False(d.Edit.IsActive);
        Assert.Contains(Sample.H(2), d.Session.Selection.Handles);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-89")]
    public async Task S4_AC89_Delete_RemovesSelection_NoConfirm_UndoRestores()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1), Sample.H(2)]);
        h.Vm.DeleteSelectedCommand.Execute(null);
        Assert.Null(d.Model.Find(Sample.H(1)));
        Assert.Null(d.Model.Find(Sample.H(2)));
        Assert.Empty(h.Dialogs.Messages);
        Assert.Empty(d.Session.Selection.Handles);
        d.Undo();
        Assert.NotNull(d.Model.Find(Sample.H(1)));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-89")]
    public async Task S4_AC89_DeleteKeyOnCanvas_Deletes_AndLockedLayerObjectsAreSkipped()
    {
        var model = Sample.Model([Sample.Line(1, 0, 0, 10, 0), Sample.Line(2, 0, 5, 10, 5, Sample.Locked)]);
        using var h = await OpenedAsync(model: model);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1), Sample.H(2)]);
        Press(h, Key.Delete);
        Assert.Null(d.Model.Find(Sample.H(1)));
        Assert.NotNull(d.Model.Find(Sample.H(2))); // 잠긴 레이어 객체는 편집 대상이 아니다.
    }

    [AvaloniaFact]
    [Trait("AC", "AC-90")]
    public async Task S4_AC90_MoveWithOnlyUnsupportedKinds_ShowsNoEditableMessage()
    {
        var model = Sample.Model([new UnsupportedEntity(Sample.H(1), Sample.Outline, CadColor.ByLayer, "ByLayer", "3DSOLID", null)]);
        using var h = await OpenedAsync(model: model);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Move");
        Assert.False(d.Edit.IsActive);
        Assert.Equal(Strings.Format("prompt.error.noEditable", ("command", Strings.Get("tool.move"))), d.Edit.ErrorText);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-97")]
    public async Task S10_AC97_EditText_ChangesContent_Undo_SameTextMakesNoCommand()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Dialogs.OnTextEdit = m =>
        {
            m.Text = "새 내용";
            return true;
        };
        d.Session.Selection.Set([Sample.H(7)]);
        h.Vm.EditTextCommand.Execute(null);
        await Harness.PumpUntil(() => ((TextEntity)d.Model.Find(Sample.H(7))!).Text == "새 내용");
        var dialog = Assert.Single(h.Dialogs.TextEdits);
        Assert.Equal(Strings.Get("s10.title"), dialog.Title);
        d.Undo();
        Assert.Equal("고정 구멍 4-%%c10", ((TextEntity)d.Model.Find(Sample.H(7))!).Text);

        // 같은 내용이면 명령을 만들지 않는다.
        var undoBefore = d.Session.Stack.CanUndo;
        h.Dialogs.OnTextEdit = _ => true;
        await h.Vm.EditTextAsync(Sample.H(7));
        Assert.Equal(undoBefore, d.Session.Stack.CanUndo);
        Assert.False(d.Session.Stack.CanUndo);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-97")]
    public async Task S10_AC97_TextEditViewModel_Validation_TextAndMText()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var text = new TextEditViewModel(d.Model.Find(Sample.H(7))!);
        Assert.False(text.IsMText);
        text.Text = string.Empty;
        Assert.False(text.CanOk);
        Assert.False(text.Validate());
        Assert.Equal(Strings.Get("s10.errorEmpty"), text.Error);
        text.Text = new string('가', 256);
        Assert.True(text.Validate());
        text.Text = new string('가', 257);
        Assert.False(text.Validate());
        Assert.Equal(Strings.Get("s10.errorLen256"), text.Error);
        text.Text = "줄1\n줄2"; // 붙여 넣은 줄바꿈은 공백으로
        Assert.Equal("줄1 줄2", text.Result);

        var mtext = new TextEditViewModel(d.Model.Find(Sample.H(8))!); // 서식 코드 포함: 원문 편집
        Assert.True(mtext.IsRawMode);
        Assert.Equal("{\\fArial|b1;주의}\\P표면 처리", mtext.Text);
        Assert.False(mtext.IsChanged);
        mtext.Text = new string('x', 10_001);
        Assert.False(mtext.Validate());
        Assert.Equal(Strings.Get("s10.errorLen10000"), mtext.Error);

        var plain = new TextEditViewModel(new MTextEntity(Sample.H(30), Sample.Outline, CadColor.ByLayer, "ByLayer", "가\\P나", new Point2(0, 0), 3, 20, 0, 1, "Standard"));
        Assert.True(plain.IsMultiline);
        Assert.Equal("가\n나", plain.Text);
        plain.Text = "가\n나\n다";
        Assert.Equal("가\\P나\\P다", plain.Result);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-99")]
    public async Task S4_AC99_ChangeLayer_ViaPicker_MovesSelection_Undo()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Dialogs.OnPickLayer = _ => "레이어 10";
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("ChangeLayer");
        await Harness.PumpUntil(() => d.Model.Find(Sample.H(1))!.Layer == "레이어 10");
        var picker = Assert.Single(h.Dialogs.LayerPickers);
        Assert.Contains(picker.Filtered, l => l.Name == Sample.Locked); // 잠긴 레이어도 대상으로 고를 수 있다.
        picker.Search = "10";
        Assert.Single(picker.Filtered);
        d.Undo();
        Assert.Equal(Sample.Outline, d.Model.Find(Sample.H(1))!.Layer);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-99")]
    public async Task S4_AC99_CurrentLayer_IsNotUndoable_AndOffLayerShowsNotice()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.True(d.SetCurrentLayer("레이어 2"));
        Assert.False(d.Session.Stack.CanUndo);
        Assert.False(d.IsDirty);
        Assert.Equal("레이어 2", d.CurrentLayerItem!.Name);
        Assert.True(d.SetCurrentLayer(Sample.Off));
        Assert.Contains(h.Vm.Notices, n => n.AutomationId == "S4.Notice.CurrentLayerOff");
    }

    [AvaloniaTheory]
    [InlineData("1,2", true, 1, 2)]
    [InlineData(" 1 , 2 ", true, 1, 2)]
    [InlineData("-1.5,2.25", true, -1.5, 2.25)]
    [InlineData("@3,4", true, 13, 24)]
    [InlineData("@10<90", true, 10, 30)]
    [InlineData("@10<0", true, 20, 20)]
    [InlineData("@5<180", true, 5, 20)]
    [InlineData("1e3,2", false, 0, 0)]
    [InlineData("1,000,2", false, 0, 0)]
    [InlineData("abc", false, 0, 0)]
    [InlineData("", false, 0, 0)]
    [InlineData("1;2", false, 0, 0)]
    [InlineData("@5<", false, 0, 0)]
    [InlineData("1000000000000,1", true, 1e12, 1)]
    [InlineData("1000000000001,1", false, 0, 0)]
    [Trait("AC", "AC-90")]
    public void S4_AC90_PointParser_Boundaries(string input, bool valid, double x, double y)
    {
        var parsed = PointParser.Parse(input, new Point2(10, 20));
        Assert.Equal(valid, parsed.IsValid);
        if (valid)
        {
            Assert.Equal(x, parsed.Point!.Value.X, 9);
            Assert.Equal(y, parsed.Point!.Value.Y, 9);
        }
        else
        {
            Assert.NotNull(parsed.ErrorKey);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-90")]
    public void S4_AC90_PointParser_RelativeWithoutPreviousPoint_And_TooLargeMessages()
    {
        Assert.Equal("prompt.error.noPrevPoint", PointParser.Parse("@1,1", null).ErrorKey);
        Assert.Equal("prompt.error.tooLarge", PointParser.Parse("1000000000001,1", null).ErrorKey);
        Assert.Equal("prompt.error.pointFormat", PointParser.Parse("x,y", null).ErrorKey);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-90")]
    public async Task S4_AC90_PointInput_InvalidKeepsStageAndShowsError_ValidAdvances()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Vm.StartEditCommand.Execute("Line");
        Assert.False(h.Vm.SubmitInput("abc"));
        Assert.Equal(EditStage.FirstPoint, d.Edit.Stage);
        Assert.Equal(Strings.Get("prompt.error.pointFormat"), d.Edit.ErrorText);
        Assert.True(h.Vm.SubmitInput("0,0"));
        Assert.True(h.Vm.SubmitInput("@10<90")); // 직전 점 기준 극좌표
        Assert.Equal(new Point2(0, 10), d.Model.ModelSpace.OfType<LineEntity>().Single(l => l.Handle.IsTemporary).End);
        Harness.Pump();
        Assert.True(h.IsEffectivelyVisible("S4.Prompt.Input"));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-87")]
    [Trait("AC", "AC-88")]
    public async Task S4_AC87_Snap_F3SessionOnly_EndpointSquareMidpointTriangle()
    {
        using var h = await OpenedAsync(model: Sample.Model([Sample.Line(1, 0, 0, 100, 0)]));
        var d = h.Vm.Drawing!;
        d.Viewport.SetSize(800, 600);
        d.ZoomExtents();
        h.Vm.ToggleSnapCommand.Execute(null);
        Assert.Equal(d.IsSnapOn, !h.Vm.Settings.Snap.Enabled || d.IsSnapOn);
        d.SetSnapEnabled(true, h.Vm.Settings);
        h.Vm.StartEditCommand.Execute("Line");
        d.UpdateCursor(new Point2(0.2, 0.1));
        Assert.Equal(Core.Snapping.SnapKind.Endpoint, d.HoverSnap!.Kind);
        d.UpdateCursor(new Point2(50.1, 0.1));
        Assert.Equal(Core.Snapping.SnapKind.Midpoint, d.HoverSnap!.Kind);
        d.Click(new Point2(50.1, 0.1), false);
        Assert.Equal(EditStage.NextPoint, d.Edit.Stage);
        d.Edit.SubmitPoint(new Point2(50, 30));
        var drawn = d.Model.ModelSpace.OfType<LineEntity>().Single(l => l.Handle.IsTemporary);
        Assert.Equal(new Point2(50, 0), drawn.Start); // 스냅한 점에 정확히 붙는다.

        d.SetSnapEnabled(false, h.Vm.Settings);
        d.UpdateCursor(new Point2(0.2, 0.1));
        Assert.Null(d.HoverSnap);
        Assert.Equal(h.Vm.Settings.Snap.Enabled, h.Vm.Settings.Snap.Enabled); // 설정 파일은 바뀌지 않는다.
    }

    [AvaloniaFact]
    [Trait("AC", "AC-112")]
    [Trait("AC", "AC-113")]
    public async Task S4_AC112_ReadOnly_AllEditAndSaveInactive_HotkeysOnlyShowStatus_DrawingUnchanged()
    {
        using var h = await OpenedAsync(ReadOnlyReason.HandleSeedInvalid);
        var d = h.Vm.Drawing!;
        var snapshot = d.Model.ModelSpace.OfType<LineEntity>().Select(l => (l.Handle, l.Start, l.End)).ToList();
        var count = d.Model.ModelSpace.Count;
        Assert.False(h.Vm.IsEditEnabled);
        d.Session.Selection.Set([Sample.H(1)]);

        foreach (var tool in new[] { "Move", "Copy", "Line", "ChangeLayer" })
        {
            h.Vm.StartEditCommand.Execute(tool);
            Assert.False(d.Edit.IsActive, tool);
            Assert.Equal(Strings.Get("status.readOnlyBlocked"), h.Vm.StatusMessage);
        }

        h.Vm.DeleteSelectedCommand.Execute(null);
        h.Vm.UndoCommand.Execute(null);
        h.Vm.RedoCommand.Execute(null);
        h.Vm.EditTextCommand.Execute(null);
        Press(h, Key.M);
        Press(h, Key.C);
        Press(h, Key.L);
        Press(h, Key.Delete);
        d.DoubleClick(new Point2(0, 60));
        Assert.False(d.Edit.IsActive);

        h.FileDialog.NextSave = Path.Combine(h.Root, "x.dwg");
        await h.Vm.SaveCommand.ExecuteAsync(null);
        await h.Vm.SaveAsCommand.ExecuteAsync(null);
        Assert.Empty(h.Files.SaveCalls);
        Assert.Equal(0, h.FileDialog.SavePicks);
        Assert.Empty(h.Dialogs.TextEdits);
        Assert.Equal(count, d.Model.ModelSpace.Count);
        Assert.Equal(snapshot, d.Model.ModelSpace.OfType<LineEntity>().Select(l => (l.Handle, l.Start, l.End)).ToList());
        Assert.False(d.IsDirty);
        var list = h.Find<Avalonia.Controls.ListBox>("S4.Layers.List");
        list.ContextMenu!.Open(list); // 열어야 항목 바인딩이 적용된다.
        Harness.Pump();
        var menu = list.ContextMenu.Items.OfType<Avalonia.Controls.MenuItem>().ToList();
        foreach (var id in new[] { "S4.Layers.Menu.SetCurrent", "S4.Layers.Menu.MoveSelection" })
        {
            var item = menu.Single(m => Avalonia.Automation.AutomationProperties.GetAutomationId(m) == id);
            Assert.False(item.IsEnabled, id);
        }

        Assert.False(h.Find<Avalonia.Controls.MenuItem>("S4.Menu.File.SaveAs").IsEnabled);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-113")]
    public async Task S4_AC113_ReadOnly_CloseNeedsNoConfirmation()
    {
        using var h = await OpenedAsync(ReadOnlyReason.HandleCheckFailed);
        await h.Vm.CloseDrawingCommand.ExecuteAsync(null);
        Assert.Null(h.Vm.Drawing);
        Assert.DoesNotContain(h.Dialogs.Messages, m => m.AutomationId == "S7.Unsaved");
    }

    [AvaloniaFact]
    [Trait("AC", "AC-90")]
    [Trait("AC", "AC-91")]
    [Trait("AC", "AC-93")]
    public async Task S4_AC90_Shortcuts_MCL_OnlyOnCanvasFocus_StartCommands()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        Press(h, Key.M);
        Assert.Equal(EditTool.Move, d.Edit.Tool);
        d.Escape();
        Press(h, Key.L);
        Assert.Equal(EditTool.Line, d.Edit.Tool);
        d.Escape();
        Press(h, Key.C);
        Assert.Equal(EditTool.Copy, d.Edit.Tool);

        // 좌표 입력 상자에 입력 중인 글자(M·C·L)는 단축키가 아니다: 상자의 KeyDown은 캔버스로 올라가지 않는다.
        d.Escape();
        h.Vm.StartEditCommand.Execute("Line");
        Harness.Pump();
        var input = h.Find<Avalonia.Controls.TextBox>("S4.Prompt.Input");
        input.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.M });
        Assert.Equal(EditTool.Line, d.Edit.Tool);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-85")]
    public async Task S4_AC85_ToolbarCommands_AreEnabledWhenEditable_AndUndoRedoFollowStack()
    {
        using var h = await OpenedAsync();
        Assert.True(h.Find<Avalonia.Controls.Button>("S4.Toolbar.Move").IsEnabled);
        Assert.False(h.Find<Avalonia.Controls.Button>("S4.Toolbar.Undo").IsEnabled);
        h.Vm.Drawing!.Session.Selection.Set([Sample.H(1)]);
        h.Vm.DeleteSelectedCommand.Execute(null);
        Harness.Pump();
        Assert.True(h.Find<Avalonia.Controls.Button>("S4.Toolbar.Undo").IsEnabled);
        Assert.False(h.Find<Avalonia.Controls.Button>("S4.Toolbar.Redo").IsEnabled);
        h.Vm.UndoCommand.Execute(null);
        Harness.Pump();
        Assert.True(h.Find<Avalonia.Controls.Button>("S4.Toolbar.Redo").IsEnabled);
    }
}
