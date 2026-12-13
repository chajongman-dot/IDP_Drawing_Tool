using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Symbols;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>심볼 삽입·수정(F-43, S-14, AC-283~AC-308) Desktop 시험: 막대·메뉴·단축키 I, 심볼 창 ViewModel, 연속 배치 상태 기계, 수정 모드, 언어·접근성. 가상 도면만 쓴다.</summary>
public class SymbolTests
{
    private static InsertEntity PlainInsert => new(Sample.H(0x50), Sample.Outline, CadColor.ByLayer, "ByLayer", "DOOR", new Point2(20, 20), new Vector2(2, 2), 0.5, []);

    private static DrawingModel SymbolModel(params Entity[] extra)
    {
        var door = new BlockDefinition("DOOR", new Point2(0, 0), false, false, null, new EntityCollection([Sample.Line(0x901, 0, 0, 10, 0)]), Sample.H(0x900));
        var m = Sample.Model([Sample.Line(1, 0, 0, 30, 0), Sample.Line(2, 0, 10, 30, 10), .. extra], blocks: [door]);
        m.CurrentTextStyleName = "Standard";
        return m;
    }

    private static async Task<Harness> OpenedAsync(DrawingModel? model = null, ReadOnlyReason? readOnly = null, string? currentLayer = Sample.Outline)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("심볼.dwg", Sample.Doc(model ?? SymbolModel(), readOnly)));
        Harness.Pump();
        if (currentLayer is not null && readOnly is null)
        {
            Assert.True(h.Vm.Drawing!.Session.SetCurrentLayer(currentLayer).IsSuccess);
        }

        return h;
    }

    private static void HotKey(Harness h, PhysicalKey physical, Key key, RawInputModifiers mods = RawInputModifiers.None)
    {
        h.Find<DrawingCanvas>("Canvas.Main").Focus();
        h.Window.KeyPress(key, mods, physical, null);
        h.Window.KeyRelease(key, mods, physical, null);
        Harness.Pump();
    }

    private static IReadOnlyList<InsertEntity> Symbols(DrawingViewModel d) =>
        [.. d.Model.ModelSpace.OfType<InsertEntity>().Where(i => i.BlockName.StartsWith("IDP_SYM_", StringComparison.Ordinal))];

    private static void Pick(SymbolViewModel m, string code, string scale = "1", string angle = "0", string? layer = null)
    {
        m.SelectedItem = m.Items.Single(i => i.Id == code);
        m.ScaleText = scale;
        m.AngleText = angle;
        if (layer is not null)
        {
            m.SelectedLayer = layer;
        }
    }

    /// <summary>추가 모드 시작 → 창 채워 확정 → 연속 배치 단계까지.</summary>
    private static void StartToPlacing(Harness h, string code = "ARROW", string scale = "1", string angle = "0", string? layer = null)
    {
        h.Dialogs.OnSymbol = m =>
        {
            Pick(m, code, scale, angle, layer);
            return m.TryConfirm();
        };
        h.Vm.StartEditCommand.Execute("Symbol");
        Harness.Pump();
    }

    // ---- 진입점 (AC-284·AC-285·AC-286) ---------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-284")]
    [Trait("AC", "AC-285")]
    [Trait("AC", "AC-305")]
    public async Task S4_AC284_ThreeEntryPoints_StartTheSameFlow_CancelLeavesDrawingUntouched()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var bar = h.Find<Button>("S4.EditBar.Symbol");
        var menu = h.Find<MenuItem>("S4.Menu.Edit.Symbol");
        Assert.Same(bar.Command, menu.Command);
        Assert.Equal("Symbol", bar.CommandParameter);
        Assert.Equal("I", menu.InputGesture?.Key.ToString());

        foreach (var start in new Action[]
        {
            () => bar.Command!.Execute("Symbol"),
            () => menu.Command!.Execute("Symbol"),
            () => HotKey(h, PhysicalKey.I, Key.I),
        })
        {
            h.Dialogs.Symbols.Clear();
            h.Dialogs.OnSymbol = _ => false;
            start();
            await Harness.PumpUntil(() => h.Dialogs.Symbols.Count == 1);
            Assert.False(h.Dialogs.Symbols[0].IsEditMode);
            Assert.False(d.Edit.IsActive); // 취소하면 명령이 끝난다
            Assert.Equal(0, d.Session.Stack.UndoCount);
            Assert.False(d.IsDirty);
            Assert.Empty(Symbols(d));
            Assert.DoesNotContain(d.Model.Blocks.Keys, k => k.StartsWith("IDP_SYM_", StringComparison.Ordinal));
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-285")]
    public async Task S4_AC285_HotKeyI_IgnoredWithCtrlAlt()
    {
        using var h = await OpenedAsync();
        h.Dialogs.OnSymbol = _ => false;
        HotKey(h, PhysicalKey.I, Key.I, RawInputModifiers.Control);
        HotKey(h, PhysicalKey.I, Key.I, RawInputModifiers.Alt);
        Assert.Empty(h.Dialogs.Symbols);
        HotKey(h, PhysicalKey.I, Key.I);
        await Harness.PumpUntil(() => h.Dialogs.Symbols.Count == 1);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-286")]
    [Trait("AC", "AC-307")]
    public async Task S4_AC286_BarButton_Tip_AutomationName_Pressed_DisabledForMultiSelectionAndReadOnly()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var bar = h.Find<Button>("S4.EditBar.Symbol");
        Assert.Equal(Strings.Get("tool.symbol"), Avalonia.Automation.AutomationProperties.GetName(bar));
        Assert.Equal(Strings.Format("tip.editbar.format", ("name", Strings.Get("tool.symbol")), ("key", "I")), (string)ToolTip.GetTip(bar)!);
        Assert.True(bar.IsEnabled);
        Assert.False(h.Vm.IsBarSymbolActive);

        StartToPlacing(h);
        Assert.True(h.Vm.IsBarSymbolActive);
        d.Edit.Cancel();
        Assert.False(h.Vm.IsBarSymbolActive);

        d.Session.Selection.Set([Sample.H(1), Sample.H(2)]);
        Harness.Pump();
        Assert.False(bar.IsEnabled);
        Assert.Contains(Strings.Get("tip.editbar.needInsertSelection"), (string)ToolTip.GetTip(bar)!);
        Assert.False(h.Find<MenuItem>("S4.Menu.Edit.Symbol").IsEnabled);

        d.Session.Selection.Set([Sample.H(1)]); // 선 하나: 블록 참조가 아님
        Harness.Pump();
        Assert.False(bar.IsEnabled);

        // 선택이 둘 이상일 때 단축키로 시작해도 시작되지 않고 안내만(AC-301)
        d.Session.Selection.Set([Sample.H(1), Sample.H(2)]);
        h.Dialogs.Symbols.Clear();
        HotKey(h, PhysicalKey.I, Key.I);
        Assert.Empty(h.Dialogs.Symbols);
        Assert.Equal(Strings.Get("status.selectOneInsert"), h.Vm.StatusMessage);
        Assert.False(d.Edit.IsActive);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-284")]
    [Trait("AC", "AC-304")]
    public async Task S4_AC304_ReadOnly_ButtonDisabledWithReason_StartIsBlockedWithStatus()
    {
        using var h = await OpenedAsync(readOnly: ReadOnlyReason.HandleSeedInvalid);
        var d = h.Vm.Drawing!;
        var bar = h.Find<Button>("S4.EditBar.Symbol");
        Assert.False(bar.IsEnabled);
        Assert.StartsWith(Strings.Get("tip.readOnly"), (string)ToolTip.GetTip(bar)!, StringComparison.Ordinal);
        Assert.False(h.Find<MenuItem>("S4.Menu.Edit.Symbol").IsEnabled);
        HotKey(h, PhysicalKey.I, Key.I);
        Assert.Empty(h.Dialogs.Symbols);
        Assert.False(d.Edit.IsActive);
    }

    // ---- 심볼 창 (AC-287·AC-292~AC-294·AC-306) -----------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-287")]
    [Trait("AC", "AC-306")]
    public async Task S14_AC287_Dialog_ListsTenBuiltin_FirstSelected_Defaults_AnglePresets_PreviewFollowsSelection()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var m = d.Edit.CreateSymbolDialogModel();
        Assert.Equal(10, m.Items.Count);
        Assert.Equal("ARROW", m.SelectedItem!.Id);
        Assert.Equal(["화살표", "방위 표시", "십자 표식", "기준점", "경고 삼각", "체크 표시", "네모 X", "접지", "저항", "기준고 표시"], m.Items.Select(i => i.Display));
        Assert.All(m.Items, i => Assert.Equal("내장", i.SourceLabel));
        Assert.Equal(("1", "0", Sample.Outline), (m.ScaleText, m.AngleText, m.SelectedLayer));
        Assert.True(m.HasPreview);
        Assert.True(m.IsHorizontal);
        Assert.False(m.IsVertical);
        var arrow = m.PreviewGeometry;
        m.SelectedItem = m.Items.Single(i => i.Id == "GROUND");
        Assert.NotSame(arrow, m.PreviewGeometry);
        Assert.Equal("접지", m.PreviewName);
        m.IsVertical = true;
        Assert.Equal("90", m.AngleText);
        m.IsHorizontal = true;
        Assert.Equal("0", m.AngleText);
        Assert.Contains(Sample.Locked, m.Layers);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-287")]
    public async Task S14_AC287_PreviousSettingsBecomeDefaults_ForTheSessionOnly()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPlacing(h, "TARGET", "2.5", "45", "레이어 2");
        d.Edit.Cancel();
        var again = d.Edit.CreateSymbolDialogModel();
        Assert.Equal(("TARGET", "2.5", "45", "레이어 2"), (again.SelectedItem!.Id, again.ScaleText, again.AngleText, again.SelectedLayer));
    }

    [AvaloniaTheory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("1000.5")]
    [InlineData("0.0005")]
    [Trait("AC", "AC-292")]
    public async Task S14_AC292_InvalidScale_RejectsConfirm_ShowsMessage_KeepsInput(string text)
    {
        using var h = await OpenedAsync();
        var m = h.Vm.Drawing!.Edit.CreateSymbolDialogModel();
        m.ScaleText = text;
        Assert.False(m.TryConfirm());
        Assert.Equal("배율은 0.001~1000 사이의 양수여야 합니다", m.ScaleError);
        Assert.Equal(text, m.ScaleText);
        Assert.False(m.Accepted);
        Assert.Null(m.Draft);
        m.ScaleText = "0.001";
        Assert.True(m.TryConfirm());
        Assert.Null(m.ScaleError);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-293")]
    public async Task S14_AC293_Angle_NormalizedAtPlacement_NonNumberRejected()
    {
        using var h = await OpenedAsync();
        var m = h.Vm.Drawing!.Edit.CreateSymbolDialogModel();
        m.AngleText = "가";
        Assert.False(m.TryConfirm());
        Assert.Equal(Strings.Get("err.InvalidArgument.angle"), m.AngleError);
        m.AngleText = "450";
        Assert.True(m.TryConfirm());
        Assert.Equal(450, m.Draft!.AngleDegrees);
        Assert.Equal(90 * Math.PI / 180, TextInputRules.NormalizeAngleRad(m.Draft.AngleDegrees), 9);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-294")]
    public async Task S14_AC294_LockedLayerRefusesConfirm_HiddenLayerShowsNote()
    {
        using var h = await OpenedAsync();
        var m = h.Vm.Drawing!.Edit.CreateSymbolDialogModel();
        m.SelectedLayer = Sample.Locked;
        Assert.False(m.TryConfirm());
        Assert.Equal("잠긴 레이어에는 심볼을 넣을 수 없습니다", m.LayerError);
        m.SelectedLayer = Sample.Off;
        Assert.True(m.LayerHiddenNote);
        Assert.Null(m.LayerError);
        Assert.True(m.TryConfirm());
        m.SelectedLayer = Sample.Frozen;
        Assert.True(m.LayerHiddenNote);
        m.SelectedLayer = Sample.Outline;
        Assert.False(m.LayerHiddenNote);
    }

    // ---- 배치 흐름 (AC-288~AC-291·AC-295·AC-296) -----------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-288")]
    [Trait("AC", "AC-291")]
    [Trait("AC", "AC-296")]
    public async Task S4_AC291_ContinuousPlacement_SameSettings_OneUndoStepEach_OneDefinition_EscKeepsThem()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPlacing(h, "ARROW", "2", "90");
        Assert.Equal(EditStage.SymbolPosition, d.Edit.Stage);
        Assert.Equal(Strings.Get("prompt.symbolPosition"), d.Prompt);
        Assert.Equal("심볼 삽입 위치를 지정하세요 (좌표 입력, Esc로 끝내기)", d.Prompt);
        Assert.True(d.Edit.NeedsPoint);
        Assert.Null(d.Edit.PreviewSymbol); // 커서가 아직 없다
        d.Edit.Cursor = new Point2(5, 5);
        Assert.NotEmpty(d.Edit.PreviewSymbol!);

        Assert.True(d.Edit.SubmitPoint(new Point2(10, 20)));
        Assert.True(d.Edit.SubmitPoint(new Point2(30, 40)));
        Assert.Equal(EditStage.SymbolPosition, d.Edit.Stage); // 명령은 끝나지 않는다
        var syms = Symbols(d);
        Assert.Equal(2, syms.Count);
        Assert.All(syms, s => Assert.Equal(("IDP_SYM_ARROW", Sample.Outline, new Vector2(2, 2)), (s.BlockName, s.Layer, s.Scale)));
        Assert.All(syms, s => Assert.Equal(Math.PI / 2, s.Rotation, 9));
        Assert.Equal([new Point2(10, 20), new Point2(30, 40)], syms.Select(s => s.Insert));
        Assert.Single(d.Model.Blocks.Keys, k => k == "IDP_SYM_ARROW");
        Assert.Equal(2, d.Session.Stack.UndoCount);
        Assert.Equal(Strings.Get("status.symbolAdded"), h.Vm.StatusMessage);
        Assert.True(d.IsDirty);

        d.Escape();
        Assert.False(d.Edit.IsActive);
        Assert.Equal(2, Symbols(d).Count); // 만들어 둔 것은 남는다
        Assert.True(d.Undo());
        Assert.Single(Symbols(d));
        Assert.True(d.Model.Blocks.ContainsKey("IDP_SYM_ARROW")); // 첫 배치가 정의를 쓰므로 남는다
        Assert.True(d.Undo());
        Assert.Empty(Symbols(d));
        Assert.False(d.Model.Blocks.ContainsKey("IDP_SYM_ARROW")); // 정의를 만든 단계를 취소하면 정의도 사라진다
        Assert.True(d.Redo());
        Assert.True(d.Model.Blocks.ContainsKey("IDP_SYM_ARROW"));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-291")]
    public async Task S4_AC291_CtrlZWhilePlacing_UndoesLastPlacement_KeepsPlacingState()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPlacing(h);
        Assert.True(d.Edit.SubmitPoint(new Point2(1, 1)));
        Assert.True(d.Edit.SubmitPoint(new Point2(2, 2)));
        Assert.True(d.Undo());
        Assert.Single(Symbols(d));
        Assert.True(d.Edit.IsSymbolPlacing);
        Assert.True(d.Edit.SubmitPoint(new Point2(3, 3)));
        Assert.Equal(2, Symbols(d).Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-291")]
    public async Task S4_AC291_PressingButtonAgain_ReopensDialog_OtherToolEndsPlacing()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPlacing(h, "CROSS");
        Assert.True(d.Edit.SubmitPoint(new Point2(1, 1)));
        h.Dialogs.OnSymbol = m =>
        {
            Assert.Equal("CROSS", m.SelectedItem!.Id); // 직전 설정이 기본값
            Pick(m, "BOXX", "3");
            return m.TryConfirm();
        };
        h.Vm.StartEditCommand.Execute("Symbol");
        Harness.Pump();
        Assert.Equal(EditStage.SymbolPosition, d.Edit.Stage);
        Assert.Equal("BOXX", d.Edit.SymbolDraftValue!.Definition.Id);
        Assert.True(d.Edit.SubmitPoint(new Point2(9, 9)));
        Assert.Equal("IDP_SYM_BOXX", Symbols(d).Last().BlockName);

        h.Vm.StartEditCommand.Execute("Line");
        Assert.Equal(EditTool.Line, d.Edit.Tool);
        Assert.Null(d.Edit.SymbolDraftValue);
        Assert.Equal(2, Symbols(d).Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-289")]
    [Trait("AC", "AC-290")]
    public async Task S4_AC290_CoordinateInput_PlacesRelativeAndAbsolute_BadInputShowsMessageAndKeepsStage()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPlacing(h);
        Assert.True(d.Edit.SubmitText("10,20"));
        Assert.Equal(new Point2(10, 20), Symbols(d).Single().Insert);
        Assert.True(d.Edit.SubmitText("@5,5"));
        Assert.Equal(new Point2(15, 25), Symbols(d).Last().Insert);

        Assert.False(d.Edit.SubmitText("abc"));
        Assert.False(string.IsNullOrEmpty(d.Edit.ErrorText));
        Assert.Equal(2, Symbols(d).Count);
        Assert.Equal(EditStage.SymbolPosition, d.Edit.Stage);
        Assert.False(d.Edit.SubmitText("1e15,0"));
        Assert.Equal(2, Symbols(d).Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-294")]
    public async Task S4_AC294_HiddenLayerPlacement_WarnsWhenPlacingStarts_SymbolIsStillCreatedOnThatLayer()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPlacing(h, layer: Sample.Off);
        Assert.Equal(Strings.Get("prompt.warn.symbolLayerHidden"), d.Edit.WarningText);
        Assert.Equal("선택한 레이어가 꺼져 있어 심볼이 보이지 않습니다", d.Edit.WarningText);
        Assert.True(d.Edit.SubmitPoint(new Point2(1, 1)));
        Assert.Equal(Sample.Off, Symbols(d).Single().Layer);
        d.Edit.Cancel();

        StartToPlacing(h, layer: Sample.Outline);
        Assert.Null(d.Edit.WarningText);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-295")]
    public async Task S4_AC295_ExistingUserBlockWithSameName_SymbolUsesSuffix2_UserBlockUntouched()
    {
        var user = new BlockDefinition("IDP_SYM_CROSS", new Point2(0, 0), false, false, null, new EntityCollection([Sample.Line(0x911, 0, 0, 7, 7)]), Sample.H(0x910));
        var m = Sample.Model([Sample.Line(1, 0, 0, 30, 0)], blocks: [user]);
        using var h = await OpenedAsync(m);
        var d = h.Vm.Drawing!;
        StartToPlacing(h, "CROSS");
        Assert.True(d.Edit.SubmitPoint(new Point2(4, 4)));
        Assert.Equal("IDP_SYM_CROSS_2", Symbols(d).Single().BlockName);
        Assert.Same(user, d.Model.Blocks["IDP_SYM_CROSS"]);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-304")]
    public async Task S4_AC304_SaveStartsWhilePlacing_InputIsBlocked_PlacingEnds()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPlacing(h);
        Assert.True(d.Edit.SubmitPoint(new Point2(1, 1)));
        d.IsSaving = true;
        Assert.False(d.Edit.SubmitPoint(new Point2(2, 2)));
        Assert.False(d.Edit.IsActive);
        Assert.Single(Symbols(d));
        d.IsSaving = false;
    }

    // ---- 수정 모드 (AC-301~AC-303) ----------------------------------------------------------------

    private static async Task<Harness> WithInsertAsync(InsertEntity? insert = null) => await OpenedAsync(SymbolModel(insert ?? PlainInsert));

    /// <summary>선택한 INSERT로 수정 모드를 시작해 창에 넘어간 ViewModel을 잡는다(창은 취소로 닫는다).</summary>
    private static SymbolViewModel CaptureEditModel(Harness h, DrawingViewModel d)
    {
        SymbolViewModel? captured = null;
        h.Dialogs.OnSymbol = m =>
        {
            captured = m;
            return false;
        };
        Assert.True(d.Edit.Start(EditTool.Symbol));
        Harness.Pump();
        return captured ?? throw new InvalidOperationException("symbol dialog was not shown");
    }

    [AvaloniaFact]
    [Trait("AC", "AC-301")]
    [Trait("AC", "AC-302")]
    public async Task S14_AC301_SelectedInsert_OpensEditMode_FilledWithCurrentValues_BlockNameReadOnly()
    {
        using var h = await WithInsertAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(0x50)]);
        Harness.Pump();
        Assert.True(h.Find<Button>("S4.EditBar.Symbol").IsEnabled);
        SymbolViewModel? seen = null;
        h.Dialogs.OnSymbol = m =>
        {
            seen = m;
            return false;
        };
        HotKey(h, PhysicalKey.I, Key.I);
        await Harness.PumpUntil(() => seen is not null);
        Assert.True(seen!.IsEditMode);
        Assert.False(seen.ShowList);
        Assert.Equal(("2", "28.6479", Sample.Outline), (seen.ScaleText, seen.AngleText, seen.SelectedLayer));
        Assert.Equal("블록 이름: DOOR", seen.BlockLine);
        Assert.False(seen.HasPreview); // 앱 심볼이 아니라 미리보기 없음
        Assert.True(seen.ScaleEnabled);
        Assert.False(d.Edit.IsActive);
        Assert.Equal(0, d.Session.Stack.UndoCount);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-301")]
    [Trait("AC", "AC-303")]
    public async Task S14_AC303_EditApplies_OneUndoStep_InsertPointKept_SelectionKept()
    {
        using var h = await WithInsertAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(0x50)]);
        h.Dialogs.OnSymbol = m =>
        {
            m.ScaleText = "4";
            m.AngleText = "450";
            m.SelectedLayer = "레이어 2";
            return m.TryConfirm();
        };
        h.Vm.StartEditCommand.Execute("Symbol");
        await Harness.PumpUntil(() => d.Session.Stack.UndoCount == 1);
        var ins = (InsertEntity)d.Model.Find(Sample.H(0x50))!;
        Assert.Equal((new Vector2(4, 4), new Point2(20, 20), "DOOR", "레이어 2"), (ins.Scale, ins.Insert, ins.BlockName, ins.Layer));
        Assert.Equal(90 * Math.PI / 180, ins.Rotation, 9);
        Assert.Equal([Sample.H(0x50)], d.Session.Selection.Handles.ToList());
        Assert.Equal(Strings.Get("status.symbolEdited"), h.Vm.StatusMessage);
        Assert.False(d.Edit.IsActive);
        Assert.True(d.Undo());
        Assert.Equal(new Vector2(2, 2), ((InsertEntity)d.Model.Find(Sample.H(0x50))!).Scale);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-303")]
    public async Task S14_AC303_ConfirmWithoutChanges_NoUndoStep_NoDirty()
    {
        using var h = await WithInsertAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(0x50)]);
        h.Dialogs.OnSymbol = m => m.TryConfirm();
        h.Vm.StartEditCommand.Execute("Symbol");
        await Harness.PumpUntil(() => h.Dialogs.Symbols.Count == 1);
        Harness.Pump();
        Assert.Equal(0, d.Session.Stack.UndoCount);
        Assert.False(d.IsDirty);
        Assert.Equal(Strings.Get("status.symbolNoChange"), h.Vm.StatusMessage);
        Assert.False(h.Dialogs.Symbols[0].Change!.HasChanges);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-302")]
    public async Task S14_AC302_NonUniformScale_DisablesScale_AllowsAngleAndLayer()
    {
        var odd = PlainInsert with { Scale = new Vector2(2, 0.5) };
        using var h = await WithInsertAsync(odd);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(0x50)]);
        var m = CaptureEditModel(h, d);
        Assert.False(m.ScaleEnabled);
        Assert.True(m.NonUniformNote);
        Assert.True(m.AngleEnabled);
        m.ScaleText = "9";
        m.AngleText = "10";
        Assert.True(m.TryConfirm());
        Assert.Null(m.Change!.Scale);
        Assert.Equal(10, m.Change.AngleDegrees);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-302")]
    public async Task S14_AC302_InsertWithAttributes_OnlyLayerEditable()
    {
        var attr = new AttributeRef("TAG", "값", new TextEntity(Sample.H(0x51), Sample.Outline, CadColor.ByLayer, "ByLayer", "값", new Point2(20, 20), 2, 0, 1, 0, "Standard", 0, 0, null));
        using var h = await WithInsertAsync(PlainInsert with { Attributes = [attr] });
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(0x50)]);
        var m = CaptureEditModel(h, d);
        Assert.False(m.ScaleEnabled);
        Assert.False(m.AngleEnabled);
        Assert.True(m.AttributesNote);
        m.SelectedLayer = "레이어 2";
        Assert.True(m.TryConfirm());
        Assert.Equal(new SymbolEditChange(null, null, "레이어 2"), m.Change);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-302")]
    public async Task S14_AC302_AppSymbolInsert_EditModeShowsItsPreviewAndName()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPlacing(h, "WARN");
        Assert.True(d.Edit.SubmitPoint(new Point2(3, 3)));
        d.Edit.Cancel();
        d.Session.Selection.Set(Symbols(d).Select(s => s.Handle));
        var m = CaptureEditModel(h, d);
        Assert.True(m.IsEditMode);
        Assert.True(m.HasPreview);
        Assert.Equal("경고 삼각", m.PreviewName);
        Assert.Equal("블록 이름: IDP_SYM_WARN", m.BlockLine);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-301")]
    public async Task S4_AC301_DoubleClickOnInsert_OpensEditMode_SelectsIt_ReadOnlyBlocks()
    {
        using var h = await OpenedAsync(Sample.Doc(Sample.TwelveKinds()).Model);
        var d = h.Vm.Drawing!;
        h.Dialogs.OnSymbol = _ => false;
        d.DoubleClick(new Point2(74.78, 41.48)); // TwelveKinds의 INSERT(H9) 위
        await Harness.PumpUntil(() => h.Dialogs.Symbols.Count == 1);
        Assert.True(h.Dialogs.Symbols[0].IsEditMode);
        Assert.Equal([Sample.H(9)], d.Session.Selection.Handles.ToList());

        using var ro = await OpenedAsync(Sample.Doc(Sample.TwelveKinds()).Model, readOnly: ReadOnlyReason.HandleSeedInvalid);
        ro.Vm.Drawing!.DoubleClick(new Point2(74.78, 41.48));
        Harness.Pump();
        Assert.Empty(ro.Dialogs.Symbols);
    }

    // ---- 비교·저장 화면 규칙 (AC-300·AC-304) ---------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-304")]
    public async Task S4_AC304_ClosingOrReplacingDrawing_CancelsPlacing_KeepsPlacedSymbols()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        StartToPlacing(h);
        Assert.True(d.Edit.SubmitPoint(new Point2(5, 5)));
        Assert.True(d.Edit.IsActive);
        d.Edit.Cancel(); // 도면 닫기·교체 때 호출되는 같은 경로(MainWindowViewModel.Save/Compare가 Edit.Cancel을 부른다)
        Assert.False(d.Edit.IsActive);
        Assert.Single(Symbols(d));
    }

    // ---- 언어·접근성 (AC-306·AC-307) -----------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-306")]
    public async Task S14_AC306_LanguageSwitch_KeepsSelectionAndInput_ChangesNamesAndMessages()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var m = d.Edit.CreateSymbolDialogModel();
        Pick(m, "NORTH", "3.5", "45");
        m.ScaleText = "0";
        Assert.False(m.TryConfirm());
        h.Localization.Set(AppLanguage.En);
        Harness.Pump();
        Assert.Equal("NORTH", m.SelectedItem!.Id);
        Assert.Equal("North arrow", m.SelectedItem.Display);
        Assert.Equal("0", m.ScaleText);
        Assert.Equal("45", m.AngleText);
        Assert.Equal("Scale must be a positive number from 0.001 to 1000.", m.ScaleError);
        Assert.Equal("Built-in", m.SelectedItem.SourceLabel);
        Assert.Equal("Insert Symbol", m.Title);
        Assert.Equal("North arrow", m.PreviewName);
        Assert.Equal(["Arrow", "North arrow", "Cross mark", "Target point", "Warning triangle", "Check mark", "Boxed X", "Ground", "Resistor", "Level mark"], m.Items.Select(i => i.Display));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-306")]
    public async Task S0_AC306_DictionaryHasSymbolNamesAndDialogKeys_BothLanguages()
    {
        using var h = await OpenedAsync();
        foreach (var lang in new[] { AppLanguage.Ko, AppLanguage.En })
        {
            h.Localization.Set(lang);
            foreach (var s in BuiltinSymbols.All)
            {
                Assert.NotEqual(s.NameKey, Strings.Get(s.NameKey!));
            }

            foreach (var key in new[] { "tool.symbol", "menu.edit.symbol", "prompt.symbolDialog", "prompt.symbolPosition", "dlg.symbol.title", "dlg.symbol.editTitle", "err.InvalidScale", "err.SymbolLayerLocked", "status.symbolAdded", "dlg.symbol.source.user" })
            {
                Assert.NotEqual(key, Strings.Get(key));
            }
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-307")]
    public async Task S14_AC307_DialogControls_HaveAutomationIdsAndNames_KeyboardOnlyConfirm()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var model = d.Edit.CreateSymbolDialogModel();
        var window = new SymbolDialog(model);
        window.Show();
        Harness.Pump();
        var ids = window.GetVisualDescendants().Cast<object>().Concat(window.GetLogicalDescendants().Cast<object>())
            .OfType<Control>().Select(Avalonia.Automation.AutomationProperties.GetAutomationId).OfType<string>().Where(i => i.Length > 0).ToHashSet();
        foreach (var id in new[]
        {
            "S14.Symbol.List", "S14.Symbol.List.Item.ARROW", "S14.Symbol.Preview", "S14.Symbol.Scale", "S14.Symbol.Angle",
            "S14.Symbol.Angle.Horizontal", "S14.Symbol.Angle.Vertical", "S14.Symbol.Layer", "S14.Symbol.Ok", "S14.Symbol.Cancel",
        })
        {
            Assert.True(ids.Contains(id), id + " not in " + string.Join(",", ids.Where(i => i.StartsWith("S14", StringComparison.Ordinal))));
        }

        Assert.Equal("S14.Symbol", Avalonia.Automation.AutomationProperties.GetAutomationId(window));
        var list = window.GetVisualDescendants().OfType<ListBox>().Single();
        Assert.Equal(Strings.Get("dlg.symbol.list"), Avalonia.Automation.AutomationProperties.GetName(list));
        var preview = window.GetVisualDescendants().OfType<Border>().Single(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "S14.Symbol.Preview");
        Assert.Equal("화살표", Avalonia.Automation.AutomationProperties.GetName(preview)); // 대체 텍스트 = 심볼 이름
        Assert.All(window.GetVisualDescendants().OfType<TextBox>().Where(t => Avalonia.Automation.AutomationProperties.GetAutomationId(t)?.StartsWith("S14.", StringComparison.Ordinal) == true), t => Assert.False(string.IsNullOrEmpty(Avalonia.Automation.AutomationProperties.GetName(t))));

        // 키보드만: 목록에서 ↓로 심볼을 바꾸고 Enter(기본 단추)로 확정
        (list.ContainerFromIndex(0) as Control ?? list).Focus();
        Harness.Pump();
        window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
        window.KeyRelease(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
        Harness.Pump();
        Assert.Equal("NORTH", model.SelectedItem!.Id);
        Assert.True(model.TryConfirm());
        window.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-286")]
    public async Task S4_AC286_Bar_SymbolButton_AtMinimumWindow1024x680_ReachableByScroll_English()
    {
        using var h = await OpenedAsync();
        h.Localization.Set(AppLanguage.En);
        h.Window.Width = 1024;
        h.Window.Height = 680;
        Harness.Pump();
        var scroll = h.Find<ScrollViewer>("S4.EditBar.Scroll");
        var bar = h.Find<Button>("S4.EditBar.Symbol");
        Assert.Equal("Insert Symbol", Avalonia.Automation.AutomationProperties.GetName(bar));
        Assert.Equal("Insert Symbol (I)", (string)ToolTip.GetTip(bar)!);
        scroll.ScrollToEnd();
        Harness.Pump();
        var last = h.Find<ToggleButton>("S4.EditBar.Snap");
        Assert.InRange(last.TranslatePoint(new Point(0, last.Bounds.Height), scroll)!.Value.Y, 0, scroll.Viewport.Height + 0.5);
    }

    // ---- 비회귀 (AC-308) -----------------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-308")]
    public async Task S4_AC308_NothingUsed_NoDefinitionsNoPendingBlocksNoDirty_ExistingBlockSelectionStillWorks()
    {
        using var h = await OpenedAsync(Sample.TwelveKinds());
        var d = h.Vm.Drawing!;
        Assert.Empty(d.Session.PendingBlocks);
        Assert.False(d.IsDirty);
        d.Session.Selection.Set([Sample.H(9)]);
        h.Vm.StartEditCommand.Execute("Move");
        Assert.Equal(EditStage.BasePoint, d.Edit.Stage);
        Assert.True(d.Edit.SubmitPoint(new Point2(0, 0)));
        Assert.True(d.Edit.SubmitPoint(new Point2(5, 0)));
        Assert.Equal(new Point2(75, 40), ((InsertEntity)d.Model.Find(Sample.H(9))!).Insert);
        Assert.Empty(d.Session.PendingBlocks);
    }
}
