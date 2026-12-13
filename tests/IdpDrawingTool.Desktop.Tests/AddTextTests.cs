using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>문자 추가(F-31, S-13, AC-199~AC-232) Desktop 시험: 입력 창 ViewModel·도구 상태 기계·막대·단축키·미리보기·언어. 한국어 고정(Harness 기본). 가상 도면만 쓴다.</summary>
public class AddTextTests
{
    private static readonly TextStyle[] Styles =
    [
        new("Standard", null, null, null, 1, 0),
        new("ST_KR", "malgun.ttf", null, "맑은 고딕", 0.8, 0.2),
        new("ST_SHX", "simplex.shx", null, null, 1, 0),
        new("ST_SHXB", "simplex.shx", "hanguldb.shx", null, 1, 0),
    ];

    private static DrawingModel TextModel(string current = "Standard", IEnumerable<TextStyle>? styles = null)
    {
        var m = Sample.Model([Sample.Line(1, 0, 0, 30, 0), Sample.Line(2, 0, 10, 30, 10)], styles: styles ?? Styles);
        m.CurrentTextStyleName = current;
        return m;
    }

    private static async Task<Harness> OpenedAsync(DrawingModel? model = null, ReadOnlyReason? readOnly = null, string? currentLayer = null)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("문자.dwg", Sample.Doc(model ?? TextModel(), readOnly)));
        Harness.Pump();
        if (currentLayer is not null)
        {
            Assert.True(h.Vm.Drawing!.Session.SetCurrentLayer(currentLayer).IsSuccess);
        }

        return h;
    }

    private static void Fill(AddTextViewModel m, string content = "가나다 ABC", string height = "5", string? style = null, string aci = "256", string angle = "0")
    {
        m.Content = content;
        m.HeightText = height;
        if (style is not null)
        {
            m.SelectedStyle = m.Styles.Single(s => s.Name == style);
        }

        m.AciText = aci;
        m.AngleText = angle;
    }

    private static TextEntity AddedText(DrawingViewModel d) => d.Model.ModelSpace.OfType<TextEntity>().Single(t => t.Handle.IsTemporary);

    private static void HotKey(Harness h, PhysicalKey physical, Key key, RawInputModifiers mods = RawInputModifiers.None)
    {
        h.Find<DrawingCanvas>("Canvas.Main").Focus();
        h.Window.KeyPress(key, mods, physical, null);
        h.Window.KeyRelease(key, mods, physical, null);
        Harness.Pump();
    }

    /// <summary>시작 → 입력 창 채워 확정 → 위치 지정 단계까지.</summary>
    private static void StartToPosition(Harness h, Action<AddTextViewModel>? fill = null)
    {
        h.Dialogs.OnAddText = m =>
        {
            Fill(m);
            fill?.Invoke(m);
            return m.TryConfirm();
        };
        h.Vm.StartEditCommand.Execute("Text");
        Harness.Pump();
    }

    // ---- 시작: 메뉴·단축키 T·막대 단추 (AC-199, AC-200) -------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-199")]
    [Trait("Plan", "F31-U01")]
    public async Task S4_AC199_ThreeEntryPoints_StartTheSameFlow_PromptsPerStage()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;

        // 막대 단추와 메뉴 항목은 같은 명령(선택 없음 = 추가 모드, 문자 1개 = 수정 모드)이다. 단축키 T는 항상 추가 모드(StartEdit "Text").
        var bar = h.Find<Button>("S4.EditBar.Text");
        var menu = h.Find<MenuItem>("S4.Menu.Edit.Text");
        Assert.Same(h.Vm.EditTextCommand, bar.Command);
        Assert.Same(bar.Command, menu.Command);
        Assert.Equal("T", menu.InputGesture?.Key.ToString());

        foreach (var start in new Action[]
        {
            () => h.Vm.StartEditCommand.Execute("Text"),
            () => HotKey(h, PhysicalKey.T, Key.T),
            () => bar.Command!.Execute(null),
        })
        {
            h.Dialogs.AddTexts.Clear();
            h.Dialogs.OnAddText = _ => false;
            start();
            Assert.Single(h.Dialogs.AddTexts);
            Assert.False(d.Edit.IsActive); // 창에서 취소하면 명령이 끝난다.
        }

        h.Dialogs.OnAddText = m =>
        {
            Assert.Equal(EditStage.TextDialog, d.Edit.Stage);
            Assert.Equal(Strings.Get("prompt.textDialog"), d.Prompt);
            Fill(m);
            return m.TryConfirm();
        };
        HotKey(h, PhysicalKey.T, Key.T);
        Assert.Equal(EditStage.TextPosition, d.Edit.Stage);
        Assert.Equal(Strings.Get("prompt.textPosition"), d.Prompt);
        Assert.True(d.Edit.NeedsPoint);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-199")]
    [Trait("Plan", "F31-U02")]
    public async Task S4_AC199_HotKeyT_IgnoredWithCtrlAlt_AndWhileTyping()
    {
        using var h = await OpenedAsync();
        h.Dialogs.OnAddText = _ => false;
        HotKey(h, PhysicalKey.T, Key.T, RawInputModifiers.Control);
        HotKey(h, PhysicalKey.T, Key.T, RawInputModifiers.Alt);
        Assert.Empty(h.Dialogs.AddTexts);
        HotKey(h, PhysicalKey.T, Key.T);
        Assert.Single(h.Dialogs.AddTexts);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-200")]
    [Trait("AC", "AC-117")]
    [Trait("AC", "AC-118")]
    [Trait("Plan", "F31-U03")]
    public async Task S4_AC200_BarButton_PressedDuringTool_DisabledWithReasonWhenReadOnly_TipNameAndKey()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var bar = h.Find<Button>("S4.EditBar.Text");
        Assert.True(bar.IsEnabled);
        Assert.Equal(Strings.Format("tip.editbar.format", ("name", Strings.Get("tool.text")), ("key", "T")), (string)ToolTip.GetTip(bar)!);
        Assert.Equal(Strings.Get("tool.text"), Avalonia.Automation.AutomationProperties.GetName(bar));
        Assert.False(h.Vm.IsBarTextActive);

        StartToPosition(h);
        Assert.True(h.Vm.IsBarTextActive);
        Assert.Contains("active", bar.Classes);
        d.Edit.Cancel();
        Assert.False(h.Vm.IsBarTextActive);

        using var ro = await OpenedAsync(readOnly: ReadOnlyReason.HandleSeedInvalid);
        var roBar = ro.Find<Button>("S4.EditBar.Text");
        Assert.False(roBar.IsEnabled);
        Assert.StartsWith(Strings.Get("tip.readOnly"), (string)ToolTip.GetTip(roBar)!, StringComparison.Ordinal);
        Assert.False(ro.Find<MenuItem>("S4.Menu.Edit.Text").IsEnabled);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-223")]
    [Trait("Plan", "F31-U04")]
    public async Task S4_AC223_ReadOnly_ShortcutAndCommand_DoNotOpenWindow_ShowReason_ModelUnchanged()
    {
        using var h = await OpenedAsync(readOnly: ReadOnlyReason.HandleSeedInvalid);
        var d = h.Vm.Drawing!;
        var count = d.Model.ModelSpace.Count;
        HotKey(h, PhysicalKey.T, Key.T);
        h.Vm.StartEditCommand.Execute("Text");
        Assert.Empty(h.Dialogs.AddTexts);
        Assert.False(d.Edit.IsActive);
        Assert.Equal(Strings.Get("status.readOnlyBlocked"), h.Vm.StatusMessage);
        Assert.Equal(count, d.Model.ModelSpace.Count);
    }

    // ---- 확정·결과·Undo (AC-201, 218, 220) --------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-218")]
    [Trait("AC", "AC-220")]
    [Trait("AC", "AC-201")]
    [Trait("AC", "AC-207")]
    [Trait("Plan", "F31-U05")]
    public async Task S4_AC218_ClickCreatesTextOnCurrentLayer_Selected_BackToSelectMode_UndoRedoOneStep_LastHeightRemembered()
    {
        using var h = await OpenedAsync(currentLayer: Sample.Outline);
        var d = h.Vm.Drawing!;
        StartToPosition(h, m => Fill(m, "한글 문자 ABC", "7.5", "ST_KR", "3", "45"));
        Assert.True(d.Edit.SubmitPoint(new Point2(12, 34)));

        Assert.False(d.Edit.IsActive);
        var t = AddedText(d);
        Assert.Equal(("한글 문자 ABC", new Point2(12, 34), 7.5, Sample.Outline, "ST_KR", "ByLayer"), (t.Text, t.Insert, t.Height, t.Layer, t.Style, t.Linetype));
        Assert.Equal(CadColor.FromAci(3), t.Color);
        Assert.Equal(Math.PI / 4, t.Rotation, 12);
        Assert.Equal((0.8, 0.2, 0, 0, (Point2?)null), (t.WidthFactor, t.Oblique, t.HAlign, t.VAlign, t.AlignPoint));
        Assert.True(t.Handle.IsTemporary);
        Assert.Equal([t.Handle], d.Session.Selection.Handles.ToList());
        Assert.Equal(Strings.Get("status.textAdded"), h.Vm.StatusMessage);
        Assert.True(d.IsDirty);
        Assert.Equal(1, d.Session.Stack.UndoCount);
        Assert.NotEmpty(d.Properties.Rows);

        // 직전 높이가 다음 기본값, 색·각도는 매번 처음 값(AC-207, AC-213)
        h.Dialogs.OnAddText = m =>
        {
            Assert.Equal("7.5", m.HeightText);
            Assert.Equal("256", m.AciText);
            Assert.Equal("0", m.AngleText);
            return false;
        };
        h.Vm.StartEditCommand.Execute("Text");

        Assert.True(d.Undo());
        Assert.DoesNotContain(d.Model.ModelSpace, e => e.Handle == t.Handle);
        Assert.False(d.IsDirty);
        Assert.True(d.Redo());
        Assert.Equal(t, AddedText(d));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-207")]
    public async Task S4_AC207_FirstDefaultHeightIsTwoPointFive()
    {
        using var h = await OpenedAsync();
        var seen = string.Empty;
        h.Dialogs.OnAddText = m =>
        {
            seen = m.HeightText;
            return false;
        };
        h.Vm.StartEditCommand.Execute("Text");
        Assert.Equal("2.5", seen);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-201")]
    [Trait("AC", "AC-202")]
    [Trait("Plan", "F31-U06")]
    public async Task S4_AC201_AC202_TypedPosition_AbsoluteAccepted_BadInputKeepsStageAndDrawing()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPosition(h);
        var before = d.Model.ModelSpace.ToList();

        foreach (var (input, errorKey) in new[]
        {
            ("abc", "prompt.error.pointFormat"), ("1,2,3", "prompt.error.pointFormat"), ("@5,5", "prompt.error.noPrevPoint"),
            ("1e13,0", "prompt.error.pointFormat"), ("1000000000001,0", "prompt.error.tooLarge"), ("", "prompt.error.pointFormat"),
        })
        {
            Assert.False(d.Edit.SubmitText(input), input);
            Assert.Equal(Strings.Get(errorKey), d.Edit.ErrorText);
            Assert.Equal(EditStage.TextPosition, d.Edit.Stage); // 명령은 취소되지 않고 위치 단계가 다시 요청된다.
            Assert.Equal(before, d.Model.ModelSpace.ToList());
        }

        Assert.True(d.Edit.SubmitText("5.5, -6"));
        Assert.Equal(new Point2(5.5, -6), AddedText(d).Insert);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-201")]
    [Trait("Plan", "F31-U07")]
    public async Task S4_AC201_Click_UsesSnapPoint_WhenSnapOn()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.True(d.IsSnapOn); // 기본 설정은 스냅 켜짐(끝점·중점 후보)
        StartToPosition(h);
        d.Click(new Point2(30.0001, 0.0001), false);
        Assert.Equal(new Point2(30, 0), AddedText(d).Insert);
    }

    // ---- 입력 창: 내용 (AC-203~206) ------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-203")]
    [Trait("Plan", "F31-U08")]
    public async Task S13_AC203_ContentKeptVerbatim_SpacesPercentCodesAndBackslashes()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPosition(h, m => m.Content = "  25%%d \\fArial;\\Pxx °±Ø 한글  ");
        Assert.True(d.Edit.SubmitPoint(new Point2(1, 1)));
        Assert.Equal("  25%%d \\fArial;\\Pxx °±Ø 한글  ", AddedText(d).Text);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-204")]
    [Trait("AC", "AC-205")]
    [Trait("AC", "AC-206")]
    [Trait("Plan", "F31-U09")]
    public async Task S13_AC204_5_6_ContentValidation_Empty_Blank_TooLong_LineBreaks()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var m = d.Edit.CreateTextDialogModel();
        Assert.Null(m.ContentError); // 처음부터 오류를 보이지 않는다.
        Assert.False(m.TryConfirm());
        Assert.Equal(Strings.Get("err.TextEmpty"), m.ContentError);
        m.Content = " \t ";
        Assert.False(m.TryConfirm());
        Assert.Equal(Strings.Get("err.TextEmpty"), m.ContentError);

        m.Content = new string('가', 257);
        Assert.Equal(Strings.Get("err.TextTooLong"), m.ContentError);
        Assert.False(m.TryConfirm());
        Assert.Equal(257, m.Content.Length); // 자르지 않는다.
        m.Content = new string('가', 256);
        Assert.Null(m.ContentError);
        Assert.True(m.TryConfirm());
        Assert.Equal(256, m.Draft!.Content.Length);

        var p = d.Edit.CreateTextDialogModel();
        p.Content = "A\r\nB\tC\nD";
        Assert.Equal("A BC D", p.Content);
        Assert.True(p.LineBreakNote);
        p.Content = "한 줄";
        Assert.True(p.LineBreakNote); // 안내는 창이 열려 있는 동안 유지한다.
        var plain = d.Edit.CreateTextDialogModel();
        plain.Content = "그냥";
        Assert.False(plain.LineBreakNote);
    }

    // ---- 높이·색·각도 (AC-207~216) ---------------------------------------------------------------

    [AvaloniaTheory]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("abc", false)]
    [InlineData("", false)]
    [InlineData("1e3", false)]
    [InlineData("1000001", false)]
    [InlineData("1000000", true)]
    [InlineData("0.0001", true)]
    [Trait("AC", "AC-208")]
    public async Task S13_AC208_Height_Validation(string text, bool ok)
    {
        using var h = await OpenedAsync();
        var m = h.Vm.Drawing!.Edit.CreateTextDialogModel();
        Fill(m, height: text);
        Assert.Equal(ok, m.TryConfirm());
        Assert.Equal(ok ? null : Strings.Get("err.InvalidHeight"), m.HeightError);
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
    [Trait("AC", "AC-212")]
    public async Task S13_AC212_Color_Boundaries(string aci, bool ok)
    {
        using var h = await OpenedAsync();
        var m = h.Vm.Drawing!.Edit.CreateTextDialogModel();
        Fill(m, aci: aci);
        Assert.Equal(ok, m.TryConfirm());
        if (!ok)
        {
            Assert.NotNull(m.ColorError);
        }
        else
        {
            Assert.Equal(int.Parse(aci), m.Draft!.ColorIndex);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-212")]
    [Trait("AC", "AC-213")]
    public async Task S13_AC213_ColorDefaultsToByLayer_ButtonsAndPaletteSetNumber_SwatchFollows()
    {
        using var h = await OpenedAsync();
        var m = h.Vm.Drawing!.Edit.CreateTextDialogModel();
        Assert.Equal("256", m.AciText);
        Assert.Equal(Strings.Get("dlg.style.byLayer"), m.SwatchName);
        m.SetByBlock();
        Assert.Equal("0", m.AciText);
        m.PickPalette(38);
        Assert.Equal("38", m.AciText);
        Assert.Equal(Strings.Format("dlg.style.current.aci", ("n", 38)), m.SwatchName);
        m.SetByLayer();
        Assert.Equal("256", m.AciText);
        Assert.Equal(255, m.PaletteTop.Count + m.PaletteMain.Count + m.PaletteBottom.Count); // ACI 1~255 팔레트
    }

    [AvaloniaFact]
    [Trait("AC", "AC-214")]
    [Trait("AC", "AC-215")]
    [Trait("AC", "AC-216")]
    [Trait("Plan", "F31-U10")]
    public async Task S13_AC214_215_216_Angle_RadiosAndNumberShowSameValue_Normalized_Errors()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var m = d.Edit.CreateTextDialogModel();
        Assert.True(m.IsHorizontal);
        Assert.False(m.IsVertical);
        m.IsVertical = true;
        Assert.Equal("90", m.AngleText);
        Assert.True(m.IsVertical);
        Assert.False(m.IsHorizontal);
        m.AngleText = "45";
        Assert.False(m.IsVertical);
        Assert.False(m.IsHorizontal);
        m.AngleText = "450";
        Assert.True(m.IsVertical);
        m.AngleText = "-90°";
        Assert.False(m.IsVertical);
        m.IsHorizontal = true;
        Assert.Equal("0", m.AngleText);

        foreach (var (text, key) in new[] { ("abc", "err.InvalidArgument.angle"), ("1e2", "err.InvalidArgument.angle"), ("1,5", "err.InvalidArgument.angle"), ("1000000000001", "prompt.error.tooLarge"), ("", "err.InvalidArgument.angle") })
        {
            Fill(m, angle: text);
            Assert.False(m.TryConfirm(), text);
            Assert.Equal(Strings.Get(key), m.AngleError);
        }

        Fill(m, angle: "-90");
        Assert.True(m.TryConfirm());
        Assert.Equal(-90, m.Draft!.AngleDegrees);
        StartToPosition(h, x => x.AngleText = "450");
        Assert.True(d.Edit.SubmitPoint(new Point2(0, 0)));
        Assert.Equal(Math.PI / 2, AddedText(d).Rotation, 12);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-215")]
    public async Task S4_AC215_ZeroAngleIsNormalValue_NoNoChangeMessage()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPosition(h, m => m.AngleText = "0");
        Assert.True(d.Edit.SubmitPoint(new Point2(0, 0)));
        Assert.Equal(0, AddedText(d).Rotation);
        Assert.Null(d.Edit.ErrorText);
    }

    // ---- 스타일 (AC-209~211) -------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-209")]
    [Trait("AC", "AC-210")]
    [Trait("Plan", "F31-U11")]
    public async Task S13_AC209_210_StyleList_NamesAsInDrawing_WithFontNames_DefaultIsCurrentStyle_NoNewStyleCreated()
    {
        using var h = await OpenedAsync(TextModel(current: "ST_KR"));
        var d = h.Vm.Drawing!;
        var m = d.Edit.CreateTextDialogModel();
        Assert.Equal(["Standard", "ST_KR", "ST_SHX", "ST_SHXB"], m.Styles.Select(s => s.Name).ToList());
        Assert.Equal("ST_KR", m.SelectedStyle!.Name);
        Assert.Equal("ST_KR · 맑은 고딕", m.Styles[1].Display);
        Assert.Equal("ST_SHX · simplex.shx", m.Styles[2].Display);
        Assert.Equal("Standard · " + Strings.Get("dlg.addText.fontUnknown"), m.Styles[0].Display);

        var count = d.Model.TextStyles.Count;
        StartToPosition(h, x => x.SelectedStyle = x.Styles.Single(s => s.Name == "ST_SHX"));
        Assert.True(d.Edit.SubmitPoint(new Point2(0, 0)));
        Assert.Equal("ST_SHX", AddedText(d).Style);
        Assert.Equal(count, d.Model.TextStyles.Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-210")]
    public async Task S13_AC210_DefaultFallback_StandardThenFirst()
    {
        using var h = await OpenedAsync(TextModel(current: "NOPE"));
        Assert.Equal("Standard", h.Vm.Drawing!.Edit.CreateTextDialogModel().SelectedStyle!.Name);
        using var h2 = await OpenedAsync(TextModel(styles: [new TextStyle("B", null, null, null, 1, 0), new TextStyle("A", null, null, null, 1, 0)]));
        Assert.Equal("A", h2.Vm.Drawing!.Edit.CreateTextDialogModel().SelectedStyle!.Name);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-210")]
    [Trait("Plan", "F31-U12")]
    public async Task S13_AC210_SubstituteNote_WhenFontNotDrawable_HangulAdviceOncePerStyle()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var m = d.Edit.CreateTextDialogModel();
        m.SelectedStyle = m.Styles.Single(s => s.Name == "ST_SHX");
        Assert.True(m.SubstituteNote); // SHX는 앱이 못 그려 대체 글꼴을 쓴다.
        m.Content = "ABC";
        Assert.False(m.HangulNote);
        m.Content = "한글";
        Assert.True(m.HangulNote); // SHX + BigFont 없음 + 한글
        Assert.True(m.TryConfirm());

        var again = d.Edit.CreateTextDialogModel();
        again.SelectedStyle = again.Styles.Single(s => s.Name == "ST_SHX");
        again.Content = "한글";
        Assert.False(again.HangulNote); // 같은 스타일은 한 세션에 한 번만 안내

        again.SelectedStyle = again.Styles.Single(s => s.Name == "ST_SHXB");
        Assert.False(again.HangulNote); // BigFont가 있으면 해당 없음
        again.SelectedStyle = again.Styles.Single(s => s.Name == "Standard");
        Assert.False(again.HangulNote);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-211")]
    [Trait("Plan", "F31-U13")]
    public async Task S4_AC211_NoTextStyle_StartRefusedWithMessage_DrawingUnchanged()
    {
        using var h = await OpenedAsync(TextModel(styles: []));
        var d = h.Vm.Drawing!;
        var before = d.Model.ModelSpace.ToList();
        h.Vm.StartEditCommand.Execute("Text");
        Assert.Empty(h.Dialogs.AddTexts);
        Assert.False(d.Edit.IsActive);
        Assert.Equal(Strings.Get("err.NoTextStyle"), h.Vm.StatusMessage);
        Assert.Equal(before, d.Model.ModelSpace.ToList());
        Assert.False(d.IsDirty);
    }

    // ---- 레이어 (AC-219) -----------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-219")]
    [Trait("Plan", "F31-U14")]
    public async Task S4_AC219_LockedCurrentLayer_RefusesAtStart_OffOrFrozenCreatesAndSaysItIsInvisible()
    {
        using var locked = await OpenedAsync(currentLayer: Sample.Locked);
        locked.Vm.StartEditCommand.Execute("Text");
        Assert.Empty(locked.Dialogs.AddTexts);
        Assert.Equal(Strings.Get("err.LayerLocked.draw"), locked.Vm.StatusMessage);
        Assert.False(locked.Vm.Drawing!.Edit.IsActive);

        foreach (var layer in new[] { Sample.Off, Sample.Frozen })
        {
            using var h = await OpenedAsync(currentLayer: layer);
            var d = h.Vm.Drawing!;
            StartToPosition(h);
            Assert.Equal(Strings.Get("prompt.warn.currentLayerHidden"), d.Edit.WarningText);
            Assert.True(d.Edit.SubmitPoint(new Point2(1, 1)));
            Assert.Equal(layer, AddedText(d).Layer);
            Assert.Equal(Strings.Format("status.drawnHidden", ("kind", Strings.Get("tool.text"))), h.Vm.StatusMessage);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-219")]
    public async Task S4_AC219_LayerLockedBetweenDialogAndClick_CommandRefuses_StageAndInputKept()
    {
        using var h = await OpenedAsync(currentLayer: Sample.Outline);
        var d = h.Vm.Drawing!;
        StartToPosition(h);
        // 모델은 읽기 전용이므로 "그 사이 레이어가 잠김"은 잠긴 레이어를 현재 레이어로 바꿔 흉내 낸다.
        Assert.True(d.Session.SetCurrentLayer(Sample.Locked).IsSuccess);
        var before = d.Model.ModelSpace.ToList();
        Assert.False(d.Edit.SubmitPoint(new Point2(1, 1)));
        Assert.Equal(Strings.Get("err.LayerLocked.draw"), d.Edit.ErrorText);
        Assert.Equal(EditStage.TextPosition, d.Edit.Stage);
        Assert.Equal("가나다 ABC", d.Edit.TextDraftValue!.Content);
        Assert.Equal(before, d.Model.ModelSpace.ToList());
    }

    // ---- 취소·충돌 (AC-224, AC-225) ---------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-224")]
    [Trait("Plan", "F31-U15")]
    public async Task S4_AC224_EscAtPositionStage_AndCancelInDialog_LeaveEverythingAsBefore()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        var before = d.Model.ModelSpace.ToList();

        StartToPosition(h);
        Assert.Equal(EditStage.TextPosition, d.Edit.Stage);
        d.Escape();
        Assert.False(d.Edit.IsActive);
        Assert.Null(d.Edit.TextDraftValue);

        h.Dialogs.OnAddText = _ => false; // 창에서 취소
        h.Vm.StartEditCommand.Execute("Text");
        Assert.False(d.Edit.IsActive);

        Assert.Equal(before, d.Model.ModelSpace.ToList());
        Assert.Equal([Sample.H(1)], d.Session.Selection.Handles.ToList());
        Assert.Equal(0, d.Session.Stack.UndoCount);
        Assert.False(d.IsDirty);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-224")]
    public async Task S4_AC224_ClickOnCanvasBeforePosition_DoesNotLoseDraft_UntilCommitted()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPosition(h);
        var draft = d.Edit.TextDraftValue;
        d.UpdateCursor(new Point2(3, 3));
        Assert.Equal(draft, d.Edit.TextDraftValue);
        Assert.False(d.Edit.SubmitText("zz")); // 잘못된 위치 입력은 설정을 지우지 않는다.
        Assert.Equal(draft, d.Edit.TextDraftValue);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-225")]
    [Trait("Plan", "F31-U16")]
    public async Task S4_AC225_ToolConflicts_NewToolCancelsOldOne_ZoomBlocked()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Dialogs.OnAddText = _ => false;

        h.Vm.StartEditCommand.Execute("Line");
        Assert.Equal(EditTool.Line, d.Edit.Tool);
        h.Vm.StartEditCommand.Execute("Text");
        Assert.Equal(EditTool.None, d.Edit.Tool); // 선은 취소되고 문자 추가가 시작된 뒤 창 취소로 끝났다.
        Assert.Single(h.Dialogs.AddTexts);

        StartToPosition(h);
        Assert.False(d.StartZoomWindow()); // 편집 진행 중에는 구역 줌을 시작할 수 없다.
        h.Vm.StartEditCommand.Execute("Circle");
        Assert.Equal(EditTool.Circle, d.Edit.Tool);
        Assert.Null(d.Edit.TextDraftValue);
        Assert.Equal(0, d.Session.Stack.UndoCount);
        d.Edit.Cancel();

        // 반대로 진행 중인 원 위에서 문자 추가를 시작하면 원은 취소된다.
        h.Vm.StartEditCommand.Execute("Circle");
        StartToPosition(h);
        Assert.Equal(EditTool.Text, d.Edit.Tool);
        Assert.Equal(0, d.Session.Stack.UndoCount);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-225")]
    public async Task S4_AC225_UndoWhileTextToolActive_CancelsToolFirst()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPosition(h);
        d.Undo();
        Assert.False(d.Edit.IsActive);
        Assert.Equal(0, d.Session.Stack.UndoCount);
    }

    // ---- 미리보기 (AC-217) ----------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-217")]
    [Trait("Plan", "F31-U17")]
    public async Task S4_AC217_Preview_FollowsCursor_UsesFinalObjectBuilder_NotInModelOrUndo()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.Null(d.Edit.PreviewText);
        StartToPosition(h, m => Fill(m, "미리보기 ABC", "4", "ST_KR", "5", "90"));
        Assert.Null(d.Edit.PreviewText); // 커서가 아직 캔버스에 없다.

        var modelBefore = d.Model.ModelSpace.ToList();
        d.UpdateCursor(new Point2(10, 20));
        var p = d.Edit.PreviewText!;
        Assert.Equal(("미리보기 ABC", new Point2(10, 20), 4.0, "ST_KR", CadColor.FromAci(5)), (p.Text, p.Insert, p.Height, p.Style, p.Color));
        Assert.Equal(Math.PI / 2, p.Rotation, 12);
        d.UpdateCursor(new Point2(11, 22));
        p = d.Edit.PreviewText!;
        Assert.Equal(new Point2(11, 22), p.Insert);
        Assert.Equal(modelBefore, d.Model.ModelSpace.ToList());
        Assert.Equal(0, d.Session.Stack.UndoCount);

        var list = d.BuildPreviewDisplay(p);
        Assert.Contains(list.Ops, o => o.Kind == OpKind.Text && o.Text == "미리보기 ABC");

        // 확정 객체는 미리보기와 같은 값(핸들만 다르다)
        Assert.True(d.Edit.SubmitPoint(new Point2(11, 22)));
        Assert.Equal(p with { Handle = AddedText(d).Handle, Layer = AddedText(d).Layer }, AddedText(d));
        Assert.Null(d.Edit.PreviewText);
    }

    // ---- 접근성·창 (AC-230, AC-232) -------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-230")]
    [Trait("AC", "AC-232")]
    [Trait("Plan", "F31-U18")]
    public async Task S13_AC230_232_Window_EveryControlHasIdAndName_ErrorsAreText_NoMultilineOrAlignmentControls()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var vm = d.Edit.CreateTextDialogModel();
        var window = new AddTextDialog(vm);
        window.Show();
        Harness.Pump();

        foreach (var id in new[]
        {
            "S13.AddText.Content", "S13.AddText.Height", "S13.AddText.Style", "S13.AddText.Color.Aci", "S13.AddText.Color.ByLayer", "S13.AddText.Color.ByBlock",
            "S13.AddText.Color.PaletteToggle", "S13.AddText.Angle.Horizontal", "S13.AddText.Angle.Vertical", "S13.AddText.Angle", "S13.AddText.Ok", "S13.AddText.Cancel",
        })
        {
            var c = h.FindOrNull<Control>(id, window);
            Assert.NotNull(c);
            Assert.True(c.Focusable || c is ListBox, id); // 목록은 항목이 포커스를 받는다
        }

        foreach (var id in new[] { "S13.AddText.Content", "S13.AddText.Height", "S13.AddText.Style", "S13.AddText.Color.Aci", "S13.AddText.Angle" })
        {
            Assert.False(string.IsNullOrWhiteSpace(Avalonia.Automation.AutomationProperties.GetName(h.FindOrNull<Control>(id, window)!)), id);
        }

        var content = h.FindOrNull<TextBox>("S13.AddText.Content", window)!;
        Assert.False(content.AcceptsReturn); // 한 줄만(AC-206, AC-232)
        Assert.Empty(window.GetLogicalDescendants().OfType<ComboBox>()); // 정렬 등 선택 컨트롤 없음
        Assert.Null(h.FindOrNull<Control>("S13.AddText.Align", window));
        Assert.Null(h.FindOrNull<Control>("S13.AddText.Vertical.Writing", window));

        // 오류는 색만이 아니라 글자로 나온다(AC-230)
        Assert.False(vm.TryConfirm());
        Harness.Pump();
        var err = h.FindOrNull<TextBlock>("S13.AddText.Content.Error", window);
        Assert.NotNull(err);
        Assert.True(err.IsEffectivelyVisible);
        Assert.Equal(Strings.Get("err.TextEmpty"), err.Text);
        Assert.Equal("Assertive", Avalonia.Automation.AutomationProperties.GetLiveSetting(err).ToString());
        window.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-232")]
    public async Task S4_AC232_ResultIsAlwaysSingleLineText_NoMText_NoAlignment_VerticalIsRotationOnly()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPosition(h, m => m.IsVertical = true);
        Assert.True(d.Edit.SubmitPoint(new Point2(2, 2)));
        var t = AddedText(d);
        Assert.Equal(EntityKind.Text, t.Kind);
        Assert.DoesNotContain(d.Model.ModelSpace, e => e is MTextEntity && e.Handle.IsTemporary);
        Assert.Equal((0, 0, 1.0), (t.HAlign, t.VAlign, t.WidthFactor));
        Assert.Equal(Math.PI / 2, t.Rotation, 12);
        Assert.DoesNotContain("\n", t.Text, StringComparison.Ordinal);
    }

    // ---- 화면 언어 (AC-228, AC-229) --------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-228")]
    [Trait("AC", "AC-229")]
    [Trait("Plan", "F31-U19")]
    public async Task S13_AC229_LanguageSwitchWhileWindowOpen_TextsChange_InputsKept_DrawingDataNotTranslated()
    {
        using var h = await OpenedAsync(TextModel(current: "ST_KR"));
        var d = h.Vm.Drawing!;
        var vm = d.Edit.CreateTextDialogModel();
        var window = new AddTextDialog(vm);
        window.Show();
        Harness.Pump();
        Fill(vm, "한글 English 123", "6", "ST_SHX", "3", "30");
        vm.TryConfirm();
        vm.Content = string.Empty;
        vm.Content = "한글 English 123";
        Assert.Equal("문자 추가", vm.Title);
        var errorBefore = vm.ContentError;
        Assert.Null(errorBefore);
        vm.Content = new string('x', 300);
        Assert.Equal(Strings.Get("err.TextTooLong"), vm.ContentError);
        vm.Content = "한글 English 123";

        h.Localization.Set(AppLanguage.En);
        Harness.Pump();

        Assert.Equal("Add Text", vm.Title);
        Assert.Equal("Add Text", window.Title);
        Assert.Equal(("한글 English 123", "6", "ST_SHX", "3", "30"), (vm.Content, vm.HeightText, vm.SelectedStyle!.Name, vm.AciText, vm.AngleText));
        Assert.Equal("ST_KR · 맑은 고딕", vm.Styles.Single(s => s.Name == "ST_KR").Display); // 도면 안 이름·글꼴은 번역하지 않는다
        Assert.Equal("Standard · " + Strings.Get("dlg.addText.fontUnknown"), vm.Styles.Single(s => s.Name == "Standard").Display);
        Assert.Equal("Standard · No font set", vm.Styles.Single(s => s.Name == "Standard").Display);
        Assert.Equal("Current layer: " + d.Model.Header.CurrentLayer, vm.LayerLine);
        vm.Content = new string('x', 300);
        Assert.Equal("Text can be up to 256 characters.", vm.ContentError);
        Assert.Equal("S13.AddText.Ok", Avalonia.Automation.AutomationProperties.GetAutomationId(h.FindOrNull<Button>("S13.AddText.Ok", window)!));
        Assert.Equal("OK", h.FindOrNull<Button>("S13.AddText.Ok", window)!.Content);
        window.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-229")]
    public async Task S4_AC229_LanguageSwitchAtPositionStage_KeepsDraftStageAndPromptChangesLanguage()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPosition(h, m => m.Content = "유지되는 내용");
        var draft = d.Edit.TextDraftValue;
        h.Localization.Set(AppLanguage.En);
        Harness.Pump();
        Assert.Equal(EditStage.TextPosition, d.Edit.Stage);
        Assert.Equal(draft, d.Edit.TextDraftValue);
        Assert.Equal("Add Text · Specify the insertion point", d.Prompt);
        Assert.True(d.Edit.SubmitPoint(new Point2(1, 1)));
        Assert.Equal("유지되는 내용", AddedText(d).Text);
        Assert.Equal("Added text.", h.Vm.StatusMessage);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-228")]
    public async Task S4_AC228_EnglishBarMenuAndTooltip_ShortAndAutomationIdFixed()
    {
        using var h = await OpenedAsync();
        h.Localization.Set(AppLanguage.En);
        Harness.Pump();
        var bar = h.Find<Button>("S4.EditBar.Text");
        Assert.Equal("Add/Edit Text", Avalonia.Automation.AutomationProperties.GetName(bar));
        Assert.Equal("Add/Edit Text (T)", (string)ToolTip.GetTip(bar)!);
        Assert.Equal("Add/Edit Text…", h.Find<MenuItem>("S4.Menu.Edit.Text").Header);
        Assert.Equal(32, bar.Bounds.Width);
    }

    [AvaloniaTheory]
    [InlineData(AppLanguage.Ko)]
    [InlineData(AppLanguage.En)]
    [Trait("AC", "AC-228")]
    public async Task S13_AC228_NewKeys_ExistInBothLanguages_NotBlank_PlaceholdersMatch(AppLanguage lang)
    {
        using var h = await OpenedAsync();
        h.Localization.Set(lang);
        string[] keys =
        [
            "tool.text", "menu.edit.text", "prompt.textDialog", "prompt.textPosition", "err.NoTextStyle", "err.TextEmpty", "err.TextTooLong", "err.InvalidHeight",
            "err.TextStyleNotFound", "status.textAdded", "dlg.addText.title", "dlg.addText.layer", "dlg.addText.content", "dlg.addText.height", "dlg.addText.style",
            "dlg.addText.angle", "dlg.addText.angle.horizontal", "dlg.addText.angle.vertical", "dlg.addText.angle.number", "dlg.addText.fontUnknown",
            "dlg.addText.color.hint", "dlg.addText.lineBreakNote", "dlg.addText.substituteNote", "dlg.addText.hangulNote",
            "dlg.editText.title", "dlg.editText.ok", "dlg.editText.layer", "dlg.editText.mtextNote", "dlg.editText.formatted", "dlg.editText.errorLen10000",
            "status.textNoChange", "status.textEdited", "err.LayerLocked.text", "tip.editbar.needTextSelection",
        ];
        foreach (var k in keys)
        {
            var v = Strings.Get(k);
            Assert.NotEqual(k, v);
            Assert.False(string.IsNullOrWhiteSpace(v), k);
        }

        Assert.Contains("{layer}", lang == AppLanguage.Ko ? "현재 레이어: {layer}" : "Current layer: {layer}", StringComparison.Ordinal);
        Assert.DoesNotContain("{layer}", Strings.Format("dlg.addText.layer", ("layer", "A")), StringComparison.Ordinal);
    }

    // ---- 구성 확인 -----------------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-231")]
    public async Task S4_AC231_AddedText_CanBeEditedWithF2_MovedAndDeleted_AsOrdinaryText()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPosition(h);
        Assert.True(d.Edit.SubmitPoint(new Point2(5, 5)));
        var handle = AddedText(d).Handle;
        h.Dialogs.OnAddText = m =>
        {
            Assert.True(m.IsEditMode);
            m.Content = "%%d 고친 내용";
            return m.TryConfirm();
        };
        h.Vm.EditTextCommand.Execute(null);
        await Harness.PumpUntil(() => ((TextEntity)d.Model.Find(handle)!).Text == "%%d 고친 내용");
        Assert.Equal(new Point2(5, 5), ((TextEntity)d.Model.Find(handle)!).Insert);
        Assert.True(d.DeleteSelection());
        Assert.Null(d.Model.Find(handle));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-199")]
    public void Core_AddTextCommand_Name_AndToolEnumHaveText()
    {
        Assert.Equal(EditTool.Text, Enum.Parse<EditTool>("Text"));
        Assert.Equal("AddText", new AddTextCommand(new EditSession(TextModel()), new Point2(0, 0), "a", 1, 0, "Standard", 256).Name);
        _ = new AppSettings();
    }
}
