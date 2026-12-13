using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>색·선종류 창(S-12, F-33, AC-148~AC-160). test-plan 1.7.5 N-U09~N-U17 중 창에 해당하는 시험. 가상 도면만 쓴다.</summary>
public class StyleDialogTests
{
    private static LineEntity L(ulong h, string layer = Sample.Outline) => (LineEntity)Sample.Line(h, 0, h * 10.0, 30, h * 10.0, layer);

    private static DrawingModel StyleModel()
    {
        var m = Sample.Model(
        [
            L(1),
            L(2),
            new CircleEntity(Sample.H(3), Sample.Outline, CadColor.FromAci(1), "ByLayer", new Point2(0, 0), 5),
            new CircleEntity(Sample.H(4), Sample.Outline, CadColor.FromAci(1), "ByLayer", new Point2(9, 0), 5),
            L(5) with { Color = CadColor.FromRgb(255, 128, 0) },
            L(6) with { Linetype = "DASHED" },
            L(7, Sample.Locked),
            L(8) with { Color = CadColor.FromAci(2) },
            L(9) with { Color = CadColor.FromAci(3) },
        ]);
        m.Linetypes = ["DASHED", "CENTER"];
        return m;
    }

    private static async Task<Harness> OpenedAsync(DrawingModel? model = null, ReadOnlyReason? readOnly = null)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("스타일.dwg", Sample.Doc(model ?? StyleModel(), readOnly)));
        Harness.Pump();
        return h;
    }

    private static Entity Find(DrawingViewModel d, ulong h) => d.Model.Find(Sample.H(h))!;

    private static async Task OpenStyleAsync(Harness h) => await h.Vm.ShowStyleCommand.ExecuteAsync(null);

    // ---- 열기·요약·현재 값 (N-U09) ------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-148")]
    [Trait("Plan", "N-U09")]
    public async Task S12_AC148_NotOpenedWithoutSelection_StatusHint_MenuDisabled()
    {
        using var h = await OpenedAsync();
        var item = h.Find<MenuItem>("S4.Menu.Edit.Style");
        Assert.Equal("Ctrl+Shift+L", item.InputGesture?.ToString());
        Assert.False(item.IsEnabled);
        await OpenStyleAsync(h);
        Assert.Empty(h.Dialogs.Styles);
        Assert.Equal(Strings.Get("tip.editbar.needSelection"), h.Vm.StatusMessage);

        h.Vm.Drawing!.Session.Selection.Set([Sample.H(1)]);
        Harness.Pump();
        Assert.True(item.IsEnabled);
        Assert.Same(h.Vm.ShowStyleCommand, item.Command);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-148")]
    [Trait("Plan", "N-U09")]
    public async Task S12_AC148_ShortcutCtrlShiftL_OpensWindow_DistinctFromCtrlL()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Window.KeyPress(Key.L, RawInputModifiers.Control | RawInputModifiers.Shift, PhysicalKey.L, null);
        Harness.Pump(6);
        Assert.Single(h.Dialogs.Styles);
        Assert.False(d.Edit.IsActive); // Ctrl+L(레이어 변경)이 아니다.
        h.Window.KeyPress(Key.L, RawInputModifiers.Control, PhysicalKey.L, null);
        Harness.Pump(6);
        Assert.Single(h.Dialogs.LayerPickers); // Ctrl+L은 레이어 고르기
        Assert.Single(h.Dialogs.Styles);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-158")]
    [Trait("Plan", "N-U09")]
    public async Task S12_AC158_ReadOnlyOrSaving_DoesNotOpen_ShowsReason()
    {
        using var ro = await OpenedAsync(readOnly: ReadOnlyReason.HandleSeedInvalid);
        ro.Vm.Drawing!.Session.Selection.Set([Sample.H(1)]);
        await OpenStyleAsync(ro);
        Assert.Empty(ro.Dialogs.Styles);
        Assert.Equal(Strings.Get("status.readOnlyBlocked"), ro.Vm.StatusMessage);
        Assert.False(ro.Vm.IsBarStyleEnabled);

        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        d.IsSaving = true;
        await OpenStyleAsync(h);
        Assert.Empty(h.Dialogs.Styles);
        Assert.Equal(Strings.Get("status.saving"), h.Vm.StatusMessage);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-148")]
    [Trait("Plan", "N-U09")]
    public async Task S12_AC148_SelectionSummary_CurrentValues_SameAndMixed_InputsEmpty()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StyleDialogViewModel? seen = null;
        h.Dialogs.OnStyle = m =>
        {
            seen = m;
            return false;
        };

        d.Session.Selection.Set([Sample.H(1), Sample.H(2), Sample.H(3)]);
        await OpenStyleAsync(h);
        Assert.Equal("선택한 객체 3개 (선 2 · 원 1)", seen!.SelectionText);
        Assert.Equal("현재: 여러 값 (BYLAYER 2개, ACI 1 1개)", seen.ColorCurrent);
        Assert.Equal("현재: BYLAYER", seen.LinetypeCurrent);
        Assert.Equal(string.Empty, seen.AciText);
        Assert.Null(seen.SelectedLinetype);
        Assert.False(seen.IsColorSet);
        Assert.False(seen.IsLinetypeSet);

        d.Session.Selection.Set([Sample.H(3), Sample.H(4)]);
        await OpenStyleAsync(h);
        Assert.Equal("현재: ACI 1 (빨강)", h.Dialogs.Styles[^1].ColorCurrent);

        // 4종 이상은 많은 순 3개 + "외 k종".
        d.Session.Selection.Set([Sample.H(1), Sample.H(2), Sample.H(3), Sample.H(8), Sample.H(9)]);
        await OpenStyleAsync(h);
        Assert.Equal("현재: 여러 값 (BYLAYER 2개, ACI 1 1개, ACI 2 1개, 외 1종)", h.Dialogs.Styles[^1].ColorCurrent);

        d.Session.Selection.Set([Sample.H(1), Sample.H(6)]);
        await OpenStyleAsync(h);
        Assert.Equal("현재: 여러 값 (BYLAYER 1개, DASHED 1개)", h.Dialogs.Styles[^1].LinetypeCurrent);
    }

    // ---- 색 (N-U10) ---------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-149")]
    [Trait("AC", "AC-150")]
    [Trait("Plan", "N-U10")]
    public async Task S12_AC149_ColorInput_UpdatesSwatch_Buttons_Palette_ApplyRefreshesPropertyPanel()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Dialogs.OnStyle = m =>
        {
            m.AciText = "1";
            Assert.Equal("ACI 1 (빨강)", m.SwatchName);
            Assert.True(m.IsColorSet); // 값을 건드리면 자동 "지정"
            m.SetByLayer();
            Assert.Equal("256", m.AciText);
            Assert.Equal("BYLAYER", m.SwatchName);
            m.SetByBlock();
            Assert.Equal("0", m.AciText);
            Assert.Equal("BYBLOCK", m.SwatchName);
            m.PickPalette(38);
            Assert.Equal("38", m.AciText);
            Assert.False(m.IsPaletteOpen);
            Assert.Equal("ACI 38", m.SwatchName);
            m.AciText = "7"; // 7은 반 흰색·반 검정
            Assert.NotEqual(m.SwatchLeft, m.SwatchRight);
            m.AciText = "3";
            return m.TryApply();
        };
        await OpenStyleAsync(h);
        Assert.Equal(CadColor.FromAci(3), Find(d, 1).Color);
        Assert.Contains(d.Properties.Rows, r => r.Name == Strings.Get("prop.color") && r.Value == "3");
        Assert.Equal(1, d.Session.Stack.UndoCount);
        Assert.Equal(Strings.Format("status.styleChanged.color", ("n", 1)), h.Vm.StatusMessage);
    }

    [AvaloniaTheory]
    [InlineData("0", true)]
    [InlineData("1", true)]
    [InlineData("255", true)]
    [InlineData("256", true)]
    [InlineData("-1", false)]
    [InlineData("257", false)]
    [InlineData("1.5", false)]
    [InlineData("abc", false)]
    [InlineData("", false)]
    [InlineData("99999999999", false)]
    [Trait("AC", "AC-150")]
    [Trait("Plan", "N-U10")]
    public async Task S12_AC150_AciValidation_InlineError_WindowStaysOpen(string text, bool valid)
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(8)]);
        h.Dialogs.OnStyle = m =>
        {
            m.IsColorSet = true;
            m.AciText = text;
            m.IsColorSet = true;
            var ok = m.TryApply();
            Assert.Equal(valid, ok);
            if (!valid)
            {
                Assert.Equal(Strings.Get(text.Length == 0 ? "err.aciRequired" : "err.InvalidArgument.aci"), m.ColorError);
                Assert.False(m.Applied);
            }

            return ok;
        };
        await OpenStyleAsync(h);
        Assert.Equal(valid ? 1 : 0, d.Session.Stack.UndoCount);
    }

    // ---- 변경 안 함/지정 (N-U11) ---------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-154")]
    [Trait("Plan", "N-U11")]
    public async Task S12_AC154_NoChangeSet_ApplyDisabledUntilTouched_NoChangeRadioIgnoresInput_OnlyOneSide()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Dialogs.OnStyle = m =>
        {
            Assert.False(m.CanApply);
            Assert.Equal(Strings.Get("tip.style.needChange"), m.ApplyTip);
            Assert.False(m.TryApply());
            m.AciText = "5";
            Assert.True(m.CanApply);
            Assert.True(m.IsColorSet);
            m.IsColorNoChange = true; // 되돌리면 입력값이 남아 있어도 적용되지 않는다.
            Assert.False(m.CanApply);
            m.SelectedLinetype = m.Linetypes.First(i => i.Name == "DASHED");
            Assert.True(m.IsLinetypeSet);
            return m.TryApply();
        };
        await OpenStyleAsync(h);
        var e = Find(d, 1);
        Assert.Equal("DASHED", e.Linetype);
        Assert.Equal(CadColor.ByLayer, e.Color); // 색은 건드리지 않았다.
        Assert.Equal(Strings.Format("status.styleChanged.linetype", ("n", 1)), h.Vm.StatusMessage);
    }

    // ---- 선종류 목록 (N-U12) -------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-151")]
    [Trait("Plan", "N-U12")]
    public async Task S12_AC151_LinetypeList_TopThreeThenModelDefinedNaturalSorted_CoreNames_RequiredWhenSet()
    {
        var model = StyleModel();
        model.Linetypes = ["DASH10", "DASH2", "CENTER", "Continuous"];
        using var h = await OpenedAsync(model);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Dialogs.OnStyle = m =>
        {
            Assert.Equal(["ByLayer", "ByBlock", "Continuous", "CENTER", "DASH2", "DASH10"], m.Linetypes.Select(i => i.Name));
            Assert.Equal(Strings.Get("dlg.style.lt.byLayer"), m.Linetypes[0].Display);
            Assert.Equal(Strings.Get("dlg.style.lt.byBlock"), m.Linetypes[1].Display);
            Assert.Equal(Strings.Get("dlg.style.lt.continuous"), m.Linetypes[2].Display);
            m.IsLinetypeSet = true;
            Assert.False(m.TryApply());
            Assert.Equal(Strings.Get("err.linetypeRequired"), m.LinetypeError);
            m.SelectedLinetype = m.Linetypes[1];
            return m.TryApply();
        };
        await OpenStyleAsync(h);
        Assert.Equal("ByBlock", Find(d, 1).Linetype); // 저장되는 이름은 Core 표기
    }

    // ---- 실선 안내 (N-U13) ---------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-152")]
    [Trait("Plan", "N-U13")]
    public async Task S12_AC152_LinetypeNote_AlwaysVisibleInWindow_StatusEightSecondsForLinetype_FiveForColor()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);

        var vm = new StyleDialogViewModel(d.Model, [Sample.H(1)], (_, _) => throw new InvalidOperationException());
        var window = new StyleDialog(vm);
        window.Show();
        Harness.Pump();
        var note = h.FindOrNull<TextBlock>("S12.Style.Linetype.Note", window);
        Assert.NotNull(note);
        Assert.True(note.IsEffectivelyVisible); // 선종류 "변경 안 함"이어도 보인다.
        Assert.Equal(Strings.Get("dlg.style.linetypeNote"), note.Text);
        window.Close();

        h.Dialogs.OnStyle = m =>
        {
            m.SelectedLinetype = m.Linetypes[2];
            return m.TryApply();
        };
        await OpenStyleAsync(h);
        Assert.Equal(Strings.Format("status.styleChanged.linetype", ("n", 1)), h.Vm.StatusMessage);
        h.Time.Advance(TimeSpan.FromSeconds(6));
        Harness.Pump();
        Assert.Equal(Strings.Format("status.styleChanged.linetype", ("n", 1)), h.Vm.StatusMessage); // 8초 동안 유지
        h.Time.Advance(TimeSpan.FromSeconds(3));
        await Harness.PumpUntil(() => h.Vm.StatusMessage == Strings.Get("status.ready"));

        d.Session.Selection.Set([Sample.H(2)]);
        h.Dialogs.OnStyle = m =>
        {
            m.AciText = "4";
            m.SelectedLinetype = m.Linetypes[1];
            return m.TryApply();
        };
        await OpenStyleAsync(h);
        Assert.Equal(Strings.Format("status.styleChanged.both", ("n", 1)), h.Vm.StatusMessage);

        d.Session.Selection.Set([Sample.H(8)]);
        h.Dialogs.OnStyle = m =>
        {
            m.AciText = "1";
            return m.TryApply();
        };
        await OpenStyleAsync(h);
        Assert.Equal(Strings.Format("status.styleChanged.color", ("n", 1)), h.Vm.StatusMessage);
        h.Time.Advance(TimeSpan.FromSeconds(6));
        await Harness.PumpUntil(() => h.Vm.StatusMessage == Strings.Get("status.ready")); // 색만이면 5초
    }

    // ---- 트루컬러·치수 (N-U14) -----------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-157")]
    [Trait("Plan", "N-U14")]
    public async Task S12_AC157_TrueColorWarningAndDimensionNote_ShownOnlyWhenRelevant()
    {
        using var h = await OpenedAsync(Sample.TwelveKinds());
        var d = h.Vm.Drawing!;
        var plain = new StyleDialogViewModel(d.Model, [Sample.H(1)], (_, _) => throw new InvalidOperationException());
        Assert.False(plain.HasTrueColor);
        Assert.False(plain.HasDimension);

        var dim = new StyleDialogViewModel(d.Model, [Sample.H(1), Sample.H(11)], (_, _) => throw new InvalidOperationException());
        Assert.True(dim.HasDimension);
        Assert.Equal(Strings.Format("dlg.style.dimNote", ("n", 1)), dim.DimNote);
        Assert.False(dim.NoApplicableTarget);

        var excluded = new StyleDialogViewModel(d.Model, [Sample.H(11)], (_, _) => throw new InvalidOperationException(), styleSupportsDimension: false);
        Assert.Equal(Strings.Format("dlg.style.dimExcluded", ("n", 1)), excluded.DimNote);
        Assert.True(excluded.NoApplicableTarget);
        excluded.AciText = "1";
        Assert.False(excluded.CanApply); // 치수뿐이면 [적용] 비활성
        Assert.Equal(Strings.Get("err.styleNoTarget"), excluded.ApplyTip);

        using var h2 = await OpenedAsync();
        var d2 = h2.Vm.Drawing!;
        var tc = new StyleDialogViewModel(d2.Model, [Sample.H(1), Sample.H(5)], (_, _) => throw new InvalidOperationException());
        Assert.True(tc.HasTrueColor);
        Assert.Equal(Strings.Format("dlg.style.trueColorNote", ("n", 1)), tc.TrueColorNote);
        Assert.False(tc.TrueColorNoteEmphasis);
        tc.AciText = "1";
        Assert.True(tc.TrueColorNoteEmphasis); // 색 "지정"이면 강조
        Assert.Contains("트루컬러", tc.ColorCurrent, StringComparison.Ordinal);
        var single = new StyleDialogViewModel(d2.Model, [Sample.H(5)], (_, _) => throw new InvalidOperationException());
        Assert.Equal("현재: 트루컬러 (R 255 G 128 B 0)", single.ColorCurrent);
    }

    // ---- 적용 오류 (N-U15) ---------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-156")]
    [Trait("AC", "AC-155")]
    [Trait("AC", "AC-153")]
    [Trait("Plan", "N-U15")]
    public async Task S12_AC156_ApplyErrors_StayInlineInOpenWindow_ClearOnChange_NoStackChange()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(8)]);
        h.Dialogs.OnStyle = m =>
        {
            m.AciText = "2"; // 이미 같은 값
            Assert.False(m.TryApply());
            Assert.Equal(Strings.Get("err.NoChange.style"), m.ErrorText);
            Assert.False(m.Applied);
            m.AciText = "2 "; // 값을 건드리면 오류 줄이 지워진다.
            Assert.Null(m.ErrorText);
            return false;
        };
        await OpenStyleAsync(h);
        Assert.Equal(0, d.Session.Stack.UndoCount);
        Assert.False(d.IsDirty);

        // 모두 잠김
        d.Session.Selection.Set([Sample.H(7)]);
        h.Dialogs.OnStyle = m =>
        {
            m.AciText = "1";
            Assert.False(m.TryApply());
            Assert.Equal(Strings.Get("err.EmptyTarget.locked.style"), m.ErrorText);
            return false;
        };
        await OpenStyleAsync(h);

        // 잠긴 레이어 제외는 상태 표시줄에 이어 붙인다.
        d.Session.Selection.Set([Sample.H(1), Sample.H(7)]);
        h.Dialogs.OnStyle = m =>
        {
            m.AciText = "1";
            return m.TryApply();
        };
        await OpenStyleAsync(h);
        Assert.Equal(Strings.Format("status.styleChanged.color", ("n", 1)) + " " + Strings.Format("status.skippedLocked", ("n", 1)), h.Vm.StatusMessage);
    }

    [AvaloniaTheory]
    [InlineData(ErrorCode.LinetypeNotFound, "err.LinetypeNotFound")]
    [InlineData(ErrorCode.SaveFailed, "prompt.error.editFailed")] // R2: 저장 실패는 선종류 없음이 아니다
    [InlineData(ErrorCode.DocumentReadOnly, "error.DocumentReadOnly")]
    [InlineData(ErrorCode.InvalidArgument, "err.InvalidArgument.aci")]
    [InlineData(ErrorCode.InvalidTarget, "err.styleNoTarget")]
    [InlineData(ErrorCode.NoChange, "err.NoChange.style")]
    [Trait("AC", "AC-153")]
    [Trait("AC", "AC-158")]
    [Trait("Plan", "N-U15")]
    public async Task S12_AC153_RejectionCodes_MapToUserMessages_WindowStaysOpen(ErrorCode code, string key)
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var vm = new StyleDialogViewModel(d.Model, [Sample.H(1)], (_, _) => new StyleApplyResult(code, 0, 0, new Dictionary<string, int>()));
        vm.AciText = "1";
        Assert.False(vm.TryApply());
        Assert.Equal(Strings.Get(key), vm.ErrorText);
        Assert.False(vm.Applied);
    }

    // ---- 취소·되돌리기 (N-U16) -----------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-159")]
    [Trait("Plan", "N-U16")]
    public async Task S12_AC159_CancelLeavesDrawing_ApplyIsOneUndoStep_UndoRedoRestoresColor()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1), Sample.H(2)]);
        h.Dialogs.OnStyle = m =>
        {
            m.AciText = "5";
            return false; // 취소
        };
        await OpenStyleAsync(h);
        Assert.False(d.IsDirty);
        Assert.Equal(CadColor.ByLayer, Find(d, 1).Color);
        Assert.Equal([Sample.H(1), Sample.H(2)], d.Session.Selection.Handles.OrderBy(x => x.Value));

        h.Dialogs.OnStyle = m =>
        {
            m.AciText = "5";
            return m.TryApply();
        };
        await OpenStyleAsync(h);
        Assert.Equal(CadColor.FromAci(5), Find(d, 1).Color);
        Assert.Equal(CadColor.FromAci(5), Find(d, 2).Color);
        Assert.Equal(1, d.Session.Stack.UndoCount);
        Assert.True(d.IsDirty);
        d.Undo();
        Assert.Equal(CadColor.ByLayer, Find(d, 1).Color);
        d.Redo();
        Assert.Equal(CadColor.FromAci(5), Find(d, 2).Color);
    }

    // ---- 초점·접근성 (N-U17) -------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-148")]
    [Trait("AC", "AC-175")]
    [Trait("Plan", "N-U17")]
    public async Task S12_AC148_Window_FocusAciOnOpen_AllAutomationIdsExist_Width560()
    {
        using var h = await OpenedAsync(Sample.TwelveKinds());
        var d = h.Vm.Drawing!;
        var vm = new StyleDialogViewModel(d.Model, [Sample.H(1), Sample.H(5), Sample.H(11)], (_, _) => throw new InvalidOperationException());
        var window = new StyleDialog(vm);
        window.Show();
        Harness.Pump();
        Assert.Equal(560, window.Width);
        Assert.Equal("S12.Style", Avalonia.Automation.AutomationProperties.GetAutomationId(window));
        var ids = new[]
        {
            "S12.Style.Selection", "S12.Style.Color.Current", "S12.Style.Color.NoChange", "S12.Style.Color.Set", "S12.Style.Color.Aci",
            "S12.Style.Color.Swatch", "S12.Style.Color.ByLayer", "S12.Style.Color.ByBlock", "S12.Style.Color.PaletteToggle",
            "S12.Style.Linetype.Current", "S12.Style.Linetype.NoChange", "S12.Style.Linetype.Set", "S12.Style.Linetype.List",
            "S12.Style.Linetype.Note", "S12.Style.DimNote", "S12.Style.Apply", "S12.Style.Cancel",
            "S12.Style.Linetype.Item.ByLayer", "S12.Style.Linetype.Item.Continuous",
        };
        foreach (var id in ids)
        {
            Assert.True(h.FindOrNull<Control>(id, window) is not null, id);
        }

        // 선택에 치수가 없으면 DimNote는 숨김, 트루컬러 안내 줄은 TrueColorNote.
        Assert.True(h.FindOrNull<Control>("S12.Style.Color.TrueColorNote", window) is not null);
        Assert.False(h.FindOrNull<Control>("S12.Style.Apply", window) is { IsEnabled: true });
        Assert.True(h.FindOrNull<TextBox>("S12.Style.Color.Aci", window)!.IsFocused);
        Assert.Equal("polite", Avalonia.Automation.AutomationProperties.GetLiveSetting(h.FindOrNull<Control>("S12.Style.Color.Current", window)!).ToString()?.ToLowerInvariant());

        // 팔레트는 번호 칸 255개(1~9 / 10~249 / 250~255).
        Assert.Equal(255, vm.PaletteTop.Count + vm.PaletteMain.Count + vm.PaletteBottom.Count);
        Assert.Equal("ACI 38", vm.PaletteMain.First(p => p.Aci == 38).Name);
        window.Close();
    }
}
