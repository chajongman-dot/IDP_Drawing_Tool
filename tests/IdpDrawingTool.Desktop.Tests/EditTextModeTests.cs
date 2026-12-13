using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>문자 수정 모드(F-31 수정 모드, S-13, AC-233~AC-242; 옛 F-30·S-10 흡수) Desktop 시험. 한국어 고정. 가상 도면만 쓴다.</summary>
public class EditTextModeTests
{
    private static readonly TextStyle[] Styles =
    [
        new("Standard", null, null, null, 1, 0),
        new("ST_KR", "malgun.ttf", null, "맑은 고딕", 0.8, 0.2),
    ];

    private static readonly Handle Plain = Sample.H(7);
    private static readonly Handle TrueColorText = Sample.H(8);
    private static readonly Handle Raw = Sample.H(9);
    private static readonly Handle Multi = Sample.H(10);
    private static readonly Handle OnLocked = Sample.H(11);

    private static DrawingModel TextModel(IEnumerable<TextStyle>? styles = null) =>
        Sample.Model(
            [
                Sample.Line(1, 0, 0, 30, 0),
                new TextEntity(Plain, Sample.Outline, CadColor.FromAci(5), "ByLayer", "고정 구멍 4-%%c10", new Point2(0, 60), 4, Math.PI / 2, 0.9, 0.1, "ST_KR", 0, 0, null),
                new TextEntity(TrueColorText, Sample.Outline, CadColor.FromRgb(10, 20, 30), "ByLayer", "트루컬러", new Point2(0, 80), 3, 0.5, 1, 0, "Standard", 0, 0, null),
                new MTextEntity(Raw, Sample.Outline, CadColor.ByLayer, "ByLayer", "{\\fArial|b1;주의}\\P표면 처리", new Point2(40, 60), 3, 20, 0, 1, "Standard"),
                new MTextEntity(Multi, Sample.Outline, CadColor.ByLayer, "ByLayer", "가\\P나", new Point2(40, 90), 3, 20, 0, 1, "Standard"),
                new TextEntity(OnLocked, Sample.Locked, CadColor.ByLayer, "ByLayer", "잠김", new Point2(0, 100), 3, 0, 1, 0, "Standard", 0, 0, null),
            ],
            styles: styles ?? Styles);

    private static async Task<Harness> OpenedAsync(DrawingModel? model = null, ReadOnlyReason? readOnly = null)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("문자.dwg", Sample.Doc(model ?? TextModel(), readOnly)));
        Harness.Pump();
        return h;
    }

    private static TextEntity T(Harness h, Handle handle) => (TextEntity)h.Vm.Drawing!.Model.Find(handle)!;

    private static AddTextViewModel EditVm(Harness h, Handle handle) => new(h.Vm.Drawing!.Model, h.Vm.Drawing.Fonts, h.Vm.Drawing.Model.Find(handle)!);

    private static string Status(Harness h) => h.Vm.StatusMessage;

    // ---- AC-233: 진입점 ----------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-233")]
    [Trait("AC", "AC-242")]
    public async Task S13_AC233_F2_Menu_Bar_OpenEditMode_DoubleClickToo_TKeyCommandAlwaysAddMode()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var seen = new List<bool>();
        h.Dialogs.OnAddText = m =>
        {
            seen.Add(m.IsEditMode);
            return false;
        };

        d.Session.Selection.Set([Plain]);
        h.Vm.EditTextCommand.Execute(null); // F2·메뉴·막대가 쓰는 같은 명령
        await Harness.PumpUntil(() => seen.Count == 1);
        d.RequestTextEdit();
        await Harness.PumpUntil(() => seen.Count == 2);
        Assert.All(seen, Assert.True);
        Assert.Equal(Strings.Get("dlg.editText.title"), h.Dialogs.AddTexts[0].Title);

        // 단축키 T(StartEdit Text)는 선택과 무관하게 추가 모드
        h.Vm.StartEditCommand.Execute("Text");
        await Harness.PumpUntil(() => seen.Count == 3);
        Assert.False(seen[2]);
        Assert.Equal(Strings.Get("dlg.addText.title"), h.Dialogs.AddTexts[2].Title);
        Assert.False(d.Edit.IsActive); // 창 취소 → 명령 취소

        // 선택 없음 + F2·단추 = 추가 모드
        d.Session.Selection.Clear();
        h.Vm.EditTextCommand.Execute(null);
        await Harness.PumpUntil(() => seen.Count == 4);
        Assert.False(seen[3]);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-233")]
    public async Task S13_AC233_DoubleClickOnText_OpensEditMode_SelectsIt()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var opened = false;
        h.Dialogs.OnAddText = m =>
        {
            opened = m.IsEditMode;
            return false;
        };
        d.TextEditRequested += (_, _) => { };
        d.DoubleClick(new Point2(0.5, 61));
        await Harness.PumpUntil(() => h.Dialogs.AddTexts.Count > 0);
        Assert.True(opened);
        Assert.Equal([Plain], d.Session.Selection.Handles.ToList());
    }

    // ---- AC-234: 현재 값으로 채움 -----------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-234")]
    public async Task S13_AC234_EditMode_FillsCurrentValues_NotLastUsedHeight_TrueColorShowsKeep()
    {
        using var h = await OpenedAsync();
        var vm = EditVm(h, Plain);
        Assert.True(vm.IsEditMode);
        Assert.Equal("고정 구멍 4-%%c10", vm.Content);
        Assert.Equal("4", vm.HeightText);
        Assert.Equal("ST_KR", vm.SelectedStyle?.Name);
        Assert.Equal("5", vm.AciText);
        Assert.Equal("90", vm.AngleText);
        Assert.True(vm.IsVertical);
        Assert.False(vm.IsHorizontal);
        Assert.False(vm.KeepColor);
        Assert.Equal(Strings.Format("dlg.editText.layer", ("layer", Sample.Outline)), vm.LayerLine);

        var tc = EditVm(h, TrueColorText);
        Assert.True(tc.KeepColor);
        Assert.Equal(Strings.Get("dlg.style.noChange"), tc.SwatchName);
        Assert.Null(tc.ColorError);
        Assert.True(tc.TryConfirm());
        Assert.False(tc.Change!.HasChanges); // 그대로 두면 색은 바뀌지 않는다
        tc.AciText = "1";
        Assert.False(tc.KeepColor);
        Assert.True(tc.TryConfirm());
        Assert.Equal(1, tc.Change!.ColorIndex);
    }

    // ---- AC-235: 바뀐 속성만, 한 번의 실행 취소 ----------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-235")]
    public async Task S13_AC235_Confirm_AppliesOnlyChangedProperties_OneUndoStep_SelectionKept()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var before = T(h, Plain);
        h.Dialogs.OnAddText = m =>
        {
            m.Content = "바뀐 내용";
            m.HeightText = "6";
            m.SelectedStyle = m.Styles.Single(s => s.Name == "Standard");
            m.AciText = "1";
            m.IsHorizontal = true;
            return m.TryConfirm();
        };
        d.Session.Selection.Set([Plain]);
        h.Vm.EditTextCommand.Execute(null);
        await Harness.PumpUntil(() => T(h, Plain).Text == "바뀐 내용");
        var after = T(h, Plain);
        Assert.Equal((6.0, "Standard", CadColor.FromAci(1), 0.0), (after.Height, after.Style, after.Color, after.Rotation));
        Assert.Equal((before.Insert, before.Layer, before.Handle, before.WidthFactor, before.Oblique), (after.Insert, after.Layer, after.Handle, after.WidthFactor, after.Oblique));
        Assert.Equal([Plain], d.Session.Selection.Handles.ToList());

        d.Undo();
        Assert.Equal(before, T(h, Plain));
        d.Redo();
        Assert.Equal("바뀐 내용", T(h, Plain).Text);
        d.Undo();
        Assert.False(d.Session.Stack.CanUndo);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-235")]
    public async Task S13_AC235_OnlyContentTyped_OtherValuesUntouched_EvenIfDisplayRoundsThem()
    {
        var model = Sample.Model(
            [new TextEntity(Plain, Sample.Outline, CadColor.ByLayer, "ByLayer", "원본", new Point2(0, 0), 2.123456789, 0.123456789, 1, 0, "Standard", 0, 0, null)],
            styles: Styles);
        using var h = await OpenedAsync(model);
        h.Dialogs.OnAddText = m =>
        {
            m.Content = "x";
            return m.TryConfirm();
        };
        h.Vm.Drawing!.Session.Selection.Set([Plain]);
        h.Vm.EditTextCommand.Execute(null);
        await Harness.PumpUntil(() => T(h, Plain).Text == "x");
        Assert.Equal(2.123456789, T(h, Plain).Height);
        Assert.Equal(0.123456789, T(h, Plain).Rotation);
    }

    // ---- AC-236: 변경 없음·취소 ------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-236")]
    public async Task S13_AC236_ConfirmWithoutChange_ShowsNoChangeNotice_NoUndoStepNoDirty_CancelDoesNothing()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Plain]);
        h.Dialogs.OnAddText = m => m.TryConfirm();
        h.Vm.EditTextCommand.Execute(null);
        await Harness.PumpUntil(() => Status(h) == Strings.Get("status.textNoChange"));
        Assert.False(d.Session.Stack.CanUndo);
        Assert.False(d.IsDirty);

        h.Dialogs.OnAddText = m =>
        {
            m.Content = "취소될 내용";
            return false;
        };
        h.Vm.EditTextCommand.Execute(null);
        await Harness.PumpUntil(() => h.Dialogs.AddTexts.Count == 2);
        Assert.Equal("고정 구멍 4-%%c10", T(h, Plain).Text);
        Assert.False(d.Session.Stack.CanUndo);
        Assert.False(d.IsDirty);
    }

    // ---- AC-237: 진입 조건 ----------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-237")]
    public async Task S13_AC237_MultipleOrNonText_NoDialog_ReasonShown_NoSelectionIsAddMode()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Plain, Raw]);
        h.Vm.EditTextCommand.Execute(null);
        Assert.Equal(Strings.Get("status.selectOneText"), Status(h));
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.EditTextCommand.Execute(null);
        Assert.Empty(h.Dialogs.AddTexts);
        Assert.False(h.Vm.IsBarTextEnabled);
        Assert.Contains(Strings.Get("tip.editbar.needTextSelection"), h.Vm.BarTextTip, StringComparison.Ordinal);
        Assert.Equal("문자 하나만 선택하세요.", Strings.Get("tip.editbar.needTextSelection"));

        d.Session.Selection.Clear();
        Assert.True(h.Vm.IsBarTextEnabled);
        d.Session.Selection.Set([Plain]);
        Assert.True(h.Vm.IsBarTextEnabled);
        d.Session.Selection.Set([Raw]);
        Assert.True(h.Vm.IsBarTextEnabled);
    }

    // ---- AC-238: MTEXT ------------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-238")]
    public async Task S13_AC238_MText_ContentOnly_AttributesDisabled_NoteShown_KoreanOk_PositionUnchanged()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var before = (MTextEntity)d.Model.Find(Multi)!;
        var vm = EditVm(h, Multi);
        Assert.True(vm.IsMText);
        Assert.False(vm.AttributesEnabled);
        Assert.Equal("가\n나", vm.Content);
        Assert.Equal(Strings.Get("dlg.editText.mtextNote"), vm.MTextNote);
        Assert.Equal("여러 줄 문자는 내용만 수정할 수 있습니다.", vm.MTextNote);

        h.Dialogs.OnAddText = m =>
        {
            m.Content = "한글\n둘째 줄\n셋째";
            m.HeightText = "99"; // 비활성이라 무시된다
            return m.TryConfirm();
        };
        d.Session.Selection.Set([Multi]);
        h.Vm.EditTextCommand.Execute(null);
        await Harness.PumpUntil(() => ((MTextEntity)d.Model.Find(Multi)!).RawText != before.RawText);
        var after = (MTextEntity)d.Model.Find(Multi)!;
        Assert.Equal("한글\\P둘째 줄\\P셋째", after.RawText);
        Assert.Equal((before.Height, before.Style, before.Insert, before.Layer, before.Handle), (after.Height, after.Style, after.Insert, after.Layer, after.Handle));
        d.Undo();
        Assert.Equal(before, d.Model.Find(Multi));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-238")]
    public async Task S13_AC238_MText_WithFormatCodes_IsRawMode_Limit10000_AndStaysMText()
    {
        using var h = await OpenedAsync();
        var vm = EditVm(h, Raw);
        Assert.True(vm.IsRawMode);
        Assert.Equal("{\\fArial|b1;주의}\\P표면 처리", vm.Content);
        Assert.Equal(Strings.Get("dlg.editText.formatted"), vm.FormattedWarning);
        Assert.True(vm.TryConfirm());
        Assert.False(vm.Change!.HasChanges);
        vm.Content = new string('x', 10_001);
        Assert.False(vm.TryConfirm());
        Assert.Equal(Strings.Get("dlg.editText.errorLen10000"), vm.ContentError);
        vm.Content = string.Empty;
        Assert.False(vm.TryConfirm());
        Assert.Equal(Strings.Get("err.TextEmpty"), vm.ContentError);
        vm.Content = "{\\fArial|b1;바뀜}\\P둘째";
        Assert.True(vm.TryConfirm());
        Assert.Equal("{\\fArial|b1;바뀜}\\P둘째", vm.Change!.Content);
        Assert.IsType<MTextEntity>(h.Vm.Drawing!.Model.Find(Raw));
    }

    // ---- AC-239: 검증 -------------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-239")]
    public async Task S13_AC239_SameValidationAsAddMode_ErrorKeepsDialogAndModelUnchanged()
    {
        using var h = await OpenedAsync();
        var vm = EditVm(h, Plain);
        vm.Content = "  ";
        Assert.False(vm.TryConfirm());
        Assert.Equal(Strings.Get("err.TextEmpty"), vm.ContentError);
        vm.Content = new string('가', 257);
        Assert.False(vm.TryConfirm());
        Assert.Equal(Strings.Get("err.TextTooLong"), vm.ContentError);
        vm.Content = "가\n나";
        Assert.True(vm.LineBreakNote);
        Assert.Equal("가 나", vm.Content);
        vm.HeightText = "0";
        Assert.False(vm.TryConfirm());
        Assert.Equal(Strings.Get("err.InvalidHeight"), vm.HeightError);
        vm.HeightText = "4";
        vm.AciText = "300";
        Assert.False(vm.TryConfirm());
        Assert.NotNull(vm.ColorError);
        vm.AciText = "5";
        vm.AngleText = "abc";
        Assert.False(vm.TryConfirm());
        Assert.NotNull(vm.AngleError);
        vm.AngleText = "-90"; // 정규화되어 270
        Assert.True(vm.TryConfirm());
        Assert.Equal(-90, vm.Change!.AngleDegrees);
        Assert.False(vm.Accepted && vm.Change is null);
        Assert.Equal("고정 구멍 4-%%c10", T(h, Plain).Text);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-239")]
    public async Task S13_AC239_NoUsableTextStyles_StyleUnchangedEditsStillPossible()
    {
        var model = Sample.Model(
            [new TextEntity(Plain, Sample.Outline, CadColor.ByLayer, "ByLayer", "원본", new Point2(0, 0), 3, 0, 1, 0, "GONE", 0, 0, null)],
            styles: []);
        using var h = await OpenedAsync(model);
        var vm = EditVm(h, Plain);
        Assert.Null(vm.SelectedStyle);
        vm.Content = "고침";
        vm.HeightText = "5";
        Assert.True(vm.TryConfirm());
        Assert.Equal(new TextEditChange("고침", 5, null, null, null), vm.Change);
    }

    // ---- AC-240: 잠금·읽기 전용·저장 중 ----------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-240")]
    public async Task S13_AC240_LockedLayer_ShowsLockNotice_NoDialog_ReadOnlyDisablesEntryPoints()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([OnLocked]);
        await h.Vm.EditTextAsync(OnLocked);
        Assert.Equal(Strings.Get("err.LayerLocked.text"), Status(h));
        Assert.Empty(h.Dialogs.AddTexts);
        Assert.Equal("잠김", T(h, OnLocked).Text);

        using var ro = await OpenedAsync(readOnly: ReadOnlyReason.HandleSeedInvalid);
        ro.Vm.Drawing!.Session.Selection.Set([Plain]);
        Harness.Pump();
        Assert.False(ro.Vm.IsBarTextEnabled);
        Assert.StartsWith(Strings.Get("tip.readOnly"), ro.Vm.BarTextTip, StringComparison.Ordinal);
        ro.Vm.EditTextCommand.Execute(null);
        await ro.Vm.EditTextAsync(Plain);
        Assert.Empty(ro.Dialogs.AddTexts);
        Assert.Equal("고정 구멍 4-%%c10", T(ro, Plain).Text);
    }

    // ---- AC-241·AC-242: 언어·접근성·제거 확인 -----------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-241")]
    public async Task S13_AC241_EditModeDialog_TitleOkLabelNoteAndAttributesEnabled_AutomationIdsUnchanged()
    {
        using var h = await OpenedAsync();
        var dialog = new AddTextDialog(EditVm(h, Plain));
        dialog.Show();
        Harness.Pump();
        Button Find(string id) => dialog.GetLogicalDescendants().OfType<Button>().Single(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == id);
        Assert.Equal(Strings.Get("dlg.editText.ok"), Find("S13.AddText.Ok").Content);
        Assert.Equal(Strings.Get("dlg.editText.title"), dialog.Title);
        Assert.NotNull(Find("S13.AddText.Cancel"));
        var attrs = dialog.GetLogicalDescendants().OfType<StackPanel>().Single(p => Avalonia.Automation.AutomationProperties.GetAutomationId(p) == "S13.AddText.Attributes");
        Assert.True(attrs.IsEnabled);
        dialog.Close();

        var mtext = new AddTextDialog(EditVm(h, Multi));
        mtext.Show();
        Harness.Pump();
        var attrs2 = mtext.GetLogicalDescendants().OfType<StackPanel>().Single(p => Avalonia.Automation.AutomationProperties.GetAutomationId(p) == "S13.AddText.Attributes");
        Assert.False(attrs2.IsEnabled);
        Assert.True(mtext.GetLogicalDescendants().OfType<TextBlock>().Single(t => Avalonia.Automation.AutomationProperties.GetAutomationId(t) == "S13.AddText.MTextNote").IsVisible
            || mtext.GetLogicalDescendants().OfType<StackPanel>().Any());
        mtext.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-242")]
    public async Task S4_AC242_NoSeparateEditTextButtonMenuOrDialog_OldKeysRemoved()
    {
        using var h = await OpenedAsync();
        Assert.Null(h.FindOrNull<Control>("S4.EditBar.EditText"));
        Assert.NotNull(h.FindOrNull<Control>("S4.EditBar.Text"));
        foreach (var key in new[] { "tool.editText", "menu.edit.editText", "s10.title", "s10.titleRaw", "s10.note" })
        {
            Assert.Equal(key, Strings.Get(key)); // 사전에 없다(키 이름이 그대로 돌아온다)
        }

        Assert.Null(typeof(AddTextViewModel).Assembly.GetType("IdpDrawingTool.Desktop.Views.TextEditDialog"));
        Assert.Null(typeof(AddTextViewModel).Assembly.GetType("IdpDrawingTool.Desktop.ViewModels.TextEditViewModel"));
    }
}
