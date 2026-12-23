using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>레이어 패널 필터(F-47, S-4): 이름 검색·모두 켜기/끄기·고른 레이어만 남기기. 모두 화면 표시용이다.</summary>
public class LayerFilterTests
{
    private const string Search = "S4.Layers.Search";

    private static Layer L(string name, bool on = true, bool frozen = false, bool locked = false) =>
        new(name, CadColor.FromAci(3), "Continuous", on, frozen, locked, Sample.H(0x10));

    /// <summary>가상 도면: 레이어마다 선 하나. 이름에 특수문자·한글·잠금·꺼짐·동결을 둔다.</summary>
    private static DrawingModel Build()
    {
        string[] names = ["WALL", "Wall-Ext", "A_wall", "DOOR", "A*B", "한글 [1]", "LY_LOCK", "LY_OFF", "LY_FRZ"];
        var layers = new List<Layer> { L("0") };
        layers.AddRange(names.Select(n => L(n, on: n != "LY_OFF", frozen: n == "LY_FRZ", locked: n == "LY_LOCK")));
        var entities = names.Select((n, i) => Sample.Line((ulong)(i + 1), 0, i * 3, 10, i * 3, n)).ToList<Entity>();
        return new DrawingModel(
            new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
            layers, entities, null, null, null);
    }

    private static async Task<Harness> OpenedAsync(DrawingModel? model = null, ReadOnlyReason? ro = null, string file = "필터.dwg")
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake(file, Sample.Doc(model ?? Build(), ro)));
        Harness.Pump();
        return h;
    }

    private static LayerFilterViewModel F(Harness h) => h.Vm.Drawing!.LayerFilter;

    private static LayerItemViewModel Item(Harness h, string name) => h.Vm.Drawing!.Layers.Single(l => l.Name == name);

    private static List<string> Visible(Harness h) => F(h).VisibleLayers.Select(l => l.Name).ToList();

    private static bool Shown(Harness h, string name) => Item(h, name).IsShown;

    private static void Type(Harness h, string text)
    {
        h.Find<TextBox>(Search).Text = text;
        Harness.Pump();
    }

    private static void Press(Harness h, string id)
    {
        var b = h.Find<Button>(id);
        Assert.True(b.IsEffectivelyEnabled, id);
        b.Command!.Execute(null);
        Harness.Pump();
    }

    private static bool IsOn(Harness h, string id) => h.Find<Button>(id).IsEffectivelyEnabled;

    private static void Pick(Harness h, params string[] names)
    {
        foreach (var l in h.Vm.Drawing!.Layers)
        {
            l.IsPicked = names.Contains(l.Name);
        }

        Harness.Pump();
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-367")]
    public async Task S4_AC367_NameSearch_PartialCaseInsensitive_TrimmedAndImmediate()
    {
        using var h = await OpenedAsync();
        Type(h, " wall ");
        Assert.Equal(new[] { "A_wall", "WALL", "Wall-Ext" }.OrderBy(x => x, StringComparer.Ordinal), Visible(h).OrderBy(x => x, StringComparer.Ordinal));
        Assert.DoesNotContain("DOOR", Visible(h));
        Type(h, "d");
        Assert.Contains("DOOR", Visible(h));
        Assert.Equal(h.Vm.Drawing!.Layers.Count(l => l.Name.Contains('d', StringComparison.OrdinalIgnoreCase)), Visible(h).Count);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-368")]
    public async Task S4_AC368_SearchFiltersListOnly_NoDisplaySelectionOrCurrentLayerChange()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Item(h, "DOOR").IsShown = false;
        d.SelectAll();
        var selected = d.Session.Selection.Handles.ToList();
        var current = d.Session.CurrentLayer;
        var hidden = d.Visibility.HiddenLayers.ToList();
        Type(h, "door");
        Assert.Equal(["DOOR"], Visible(h));
        Assert.False(Shown(h, "DOOR")); // 꺼 둔 레이어가 검색 결과에 나와도 체크는 꺼진 채
        Type(h, "zzz");
        Type(h, string.Empty);
        Assert.Equal(hidden, d.Visibility.HiddenLayers.ToList());
        Assert.Equal(selected, d.Session.Selection.Handles.ToList());
        Assert.Equal(current, d.Session.CurrentLayer);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-369")]
    public async Task S4_AC369_SearchTextIsLiteral_BlankShowsAll()
    {
        using var h = await OpenedAsync();
        var total = h.Vm.Drawing!.Layers.Count;
        Type(h, "*");
        Assert.Equal(["A*B"], Visible(h));
        Type(h, "a?b");
        Assert.Empty(Visible(h));
        Type(h, ".");
        Assert.Empty(Visible(h));
        Type(h, "[1]");
        Assert.Equal(["한글 [1]"], Visible(h));
        Type(h, "한글 [");
        Assert.Equal(["한글 [1]"], Visible(h));
        Type(h, "   ");
        Assert.Equal(total, Visible(h).Count);
        Type(h, string.Empty);
        Assert.Equal(total, Visible(h).Count);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-370")]
    public async Task S4_AC370_NoMatch_ShowsGuide_DisablesButtons_RecoversOnEdit()
    {
        using var h = await OpenedAsync();
        Assert.False(h.IsEffectivelyVisible("S4.Layers.NoMatch"));
        var hiddenBefore = h.Vm.Drawing!.Visibility.HiddenLayers.Count;
        Type(h, "없는이름");
        Assert.True(h.IsEffectivelyVisible("S4.Layers.NoMatch"));
        Assert.Equal("일치하는 레이어가 없습니다", h.Find<TextBlock>("S4.Layers.NoMatch").Text);
        Assert.False(IsOn(h, "S4.Layers.ShowAll"));
        Assert.False(IsOn(h, "S4.Layers.HideAll"));
        Pick(h, "WALL");
        Assert.False(IsOn(h, "S4.Layers.KeepPicked"));
        Assert.Equal(hiddenBefore, h.Vm.Drawing.Visibility.HiddenLayers.Count);
        Type(h, "wall");
        Assert.False(h.IsEffectivelyVisible("S4.Layers.NoMatch"));
        Assert.True(IsOn(h, "S4.Layers.ShowAll"));
        Assert.True(IsOn(h, "S4.Layers.HideAll"));
        Assert.True(IsOn(h, "S4.Layers.KeepPicked"));
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-371")]
    public async Task S4_AC371_ClearSearch_ByButtonAndEsc_KeepsStates_AndSearchSurvivesToggleAndMenu()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Type(h, "wall");
        Item(h, "WALL").IsShown = false;
        Assert.Equal("wall", F(h).SearchText); // 켜고 끄기로 검색어가 바뀌지 않는다
        h.Vm.ShowOnlyLayerCommand.Execute(Item(h, "Wall-Ext"));
        h.Vm.ShowAllLayersCommand.Execute(null);
        Assert.Equal("wall", F(h).SearchText);
        Assert.Equal(3, Visible(h).Count);
        Item(h, "WALL").IsShown = false;
        Press(h, "S4.Layers.SearchClear");
        Assert.Equal(string.Empty, h.Find<TextBox>(Search).Text);
        Assert.Equal(d.Layers.Count, Visible(h).Count);
        Assert.False(Shown(h, "WALL"));
        Type(h, "door");
        F(h).ClearSearchCommand.Execute(null); // Esc 키 묶음이 부르는 명령
        Assert.Equal(d.Layers.Count, Visible(h).Count);
        Assert.False(Shown(h, "WALL"));
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-372")]
    public async Task S4_AC372_CountText_OnlyWhileSearching_WithAccessibleText()
    {
        using var h = await OpenedAsync();
        Assert.False(h.IsEffectivelyVisible("S4.Layers.Count"));
        Type(h, "wall");
        var total = h.Vm.Drawing!.Layers.Count;
        Assert.True(h.IsEffectivelyVisible("S4.Layers.Count"));
        Assert.Equal($"일치 3개 / 전체 {total}개", h.Find<TextBlock>("S4.Layers.Count").Text);
        Assert.Equal(Avalonia.Automation.AutomationLiveSetting.Polite, Avalonia.Automation.AutomationProperties.GetLiveSetting(h.Find<TextBlock>("S4.Layers.Count")));
        Type(h, string.Empty);
        Assert.False(h.IsEffectivelyVisible("S4.Layers.Count"));
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-373")]
    public async Task S4_AC373_ShowAll_OnVisibleList_OffFrozenStay_OutsideUntouched_RedrawOnce()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        foreach (var l in d.Layers)
        {
            l.IsShown = false;
        }

        Type(h, "l"); // LY_LOCK, LY_OFF, LY_FRZ, A_wall, Wall-Ext, WALL, 한글 [1]
        var redraws = 0;
        d.Visibility.Changed += (_, _) => redraws++;
        Press(h, "S4.Layers.ShowAll");
        Assert.Equal(1, redraws);
        Assert.True(Shown(h, "WALL"));
        Assert.True(Shown(h, "LY_LOCK"));
        Assert.False(Shown(h, "LY_OFF")); // 도면에서 꺼짐: 켜지지 않는다(AC-11)
        Assert.False(Shown(h, "LY_FRZ"));
        Assert.False(Shown(h, "DOOR")); // 검색 결과 밖
        Assert.False(Shown(h, "A*B"));
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-373")]
    public async Task S4_AC373_ThousandLayers_BulkOn_NotifiesRedrawOnce()
    {
        var layers = new List<Layer> { L("0") };
        layers.AddRange(Enumerable.Range(0, 1000).Select(i => L("LY_" + i)));
        var model = new DrawingModel(
            new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
            layers, [Sample.Line(1, 0, 0, 10, 0, "LY_1")], null, null, null);
        using var h = await OpenedAsync(model);
        var d = h.Vm.Drawing!;
        var staticRedraws = 0;
        d.StaticInvalidated += (_, _) => staticRedraws++;
        Press(h, "S4.Layers.HideAll");
        Assert.Equal(1, staticRedraws);
        Assert.Equal(1001, d.Visibility.HiddenLayers.Count);
        Press(h, "S4.Layers.ShowAll");
        Assert.Equal(2, staticRedraws);
        Assert.Empty(d.Visibility.HiddenLayers);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-374")]
    public async Task S4_AC374_HideAll_VisibleListOnly_ObjectsLeaveSelection_CurrentLayerKept()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.SetCurrentLayer("WALL");
        Type(h, "wall");
        Press(h, "S4.Layers.HideAll");
        foreach (var n in new[] { "WALL", "Wall-Ext", "A_wall" })
        {
            Assert.False(Shown(h, n));
        }

        Assert.True(Shown(h, "DOOR"));
        Assert.False(VisibilityFilter.ForSelection(d.Model, d.Visibility).IsVisible(d.Model.ModelSpace.First(e => e.Layer == "WALL")));
        Assert.Equal("WALL", d.Session.CurrentLayer);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-375")]
    public async Task S4_AC375_SearchAndBulkCombination_OutsideLayersStayAcrossAlternation()
    {
        using var h = await OpenedAsync();
        Type(h, "wall");
        Press(h, "S4.Layers.HideAll");
        Type(h, "door");
        Press(h, "S4.Layers.ShowAll");
        Press(h, "S4.Layers.HideAll");
        Press(h, "S4.Layers.ShowAll");
        Assert.False(Shown(h, "WALL")); // 검색 결과 밖은 그대로 꺼짐
        Assert.True(Shown(h, "DOOR"));
        Type(h, string.Empty);
        Assert.Equal(h.Vm.Drawing!.Layers.Count, Visible(h).Count);
        Assert.False(Shown(h, "Wall-Ext"));
        Assert.True(Shown(h, "A*B"));
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-376")]
    public async Task S4_AC376_LockedLayer_IncludedInSearchAndBulk_ButStillNotSelectable()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Type(h, "lock");
        Assert.Equal(["LY_LOCK"], Visible(h));
        Press(h, "S4.Layers.HideAll");
        Assert.False(Shown(h, "LY_LOCK"));
        Press(h, "S4.Layers.ShowAll");
        Assert.True(Shown(h, "LY_LOCK"));
        var e = d.Model.ModelSpace.First(x => x.Layer == "LY_LOCK");
        Assert.True(VisibilityFilter.ForDisplay(d.Model, d.Visibility).IsVisible(e));
        Assert.False(VisibilityFilter.ForSelection(d.Model, d.Visibility).IsVisible(e));
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-377")]
    public async Task S4_AC377_KeepPicked_HidesEveryOtherLayer_AndShowsPreviouslyHiddenPicked()
    {
        using var h = await OpenedAsync();
        Assert.False(IsOn(h, "S4.Layers.KeepPicked")); // 고른 레이어 없음
        Item(h, "DOOR").IsShown = false;
        // 화면 목록에서 Ctrl·Shift로 다중 선택(스타일 바인딩이 IsPicked로 이어진다).
        var list = h.Find<ListBox>("S4.Layers.List");
        list.SelectedItems!.Add(Item(h, "DOOR"));
        list.SelectedItems.Add(Item(h, "WALL"));
        Harness.Pump();
        Assert.True(Item(h, "DOOR").IsPicked && Item(h, "WALL").IsPicked);
        Press(h, "S4.Layers.KeepPicked");
        Assert.True(Shown(h, "DOOR"));
        Assert.True(Shown(h, "WALL"));
        Assert.All(h.Vm.Drawing!.Layers.Where(l => l.CanToggle && l.Name is not ("DOOR" or "WALL")), l => Assert.False(l.IsShown));
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-378")]
    public async Task S4_AC378_PickedStaysWhenSearchHidesIt_KeepIncludesIt_WithNote()
    {
        using var h = await OpenedAsync();
        Pick(h, "WALL", "DOOR");
        Type(h, "door");
        Assert.True(Item(h, "WALL").IsPicked);
        Assert.Equal(1, F(h).OutsidePickedCount);
        Assert.True(h.IsEffectivelyVisible("S4.Layers.OutsidePicked"));
        Assert.Equal("검색 결과 밖의 고른 레이어 1개도 포함됩니다", h.Find<TextBlock>("S4.Layers.OutsidePicked").Text);
        Press(h, "S4.Layers.KeepPicked");
        Assert.True(Shown(h, "WALL"));
        Assert.True(Shown(h, "DOOR"));
        Assert.False(Shown(h, "Wall-Ext"));
        Type(h, string.Empty);
        Assert.False(h.IsEffectivelyVisible("S4.Layers.OutsidePicked"));
        Assert.True(Item(h, "WALL").IsPicked);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-379")]
    public async Task S4_AC379_KeepPicked_OffFrozenNotTurnedOn_AllUnavailableChangesNothing()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Pick(h, "WALL", "LY_OFF");
        Press(h, "S4.Layers.KeepPicked");
        Assert.True(Shown(h, "WALL"));
        Assert.False(Shown(h, "LY_OFF"));
        Assert.False(Shown(h, "DOOR"));
        Assert.Contains("1개", h.Vm.StatusMessage); // 켜지 못한 개수 안내
        d.ShowAllLayers();
        var before = d.Visibility.HiddenLayers.ToList();
        Pick(h, "LY_OFF", "LY_FRZ");
        Press(h, "S4.Layers.KeepPicked");
        Assert.Equal(before, d.Visibility.HiddenLayers.ToList());
        Assert.Equal("켤 수 있는 레이어가 없습니다", h.Vm.StatusMessage);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-380")]
    public async Task S4_AC380_ShowAllMenuRestores_ShowOnlyEqualsKeepOne_SearchAndPickUnchanged()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Type(h, "wall");
        Pick(h, "WALL");
        Press(h, "S4.Layers.HideAll");
        h.Vm.ShowAllLayersCommand.Execute(null);
        Assert.True(Shown(h, "WALL"));
        Assert.Equal("wall", F(h).SearchText);
        Assert.True(Item(h, "WALL").IsPicked);

        h.Vm.ShowOnlyLayerCommand.Execute(Item(h, "DOOR"));
        var viaMenu = d.Visibility.HiddenLayers.OrderBy(s => s).ToList();
        d.ShowAllLayers();
        Pick(h, "DOOR");
        Type(h, string.Empty);
        Press(h, "S4.Layers.KeepPicked");
        Assert.Equal(viaMenu, d.Visibility.HiddenLayers.OrderBy(s => s).ToList());
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-381")]
    public async Task S4_AC381_FilterActions_NeverDirtyModelOrUndoList()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var before = d.Model.Layers.Values.Select(l => (l.Name, l.IsOn, l.IsFrozen, l.IsLocked, l.Color, l.Linetype)).OrderBy(x => x.Name).ToList();
        Type(h, "wall");
        Press(h, "S4.Layers.HideAll");
        Press(h, "S4.Layers.ShowAll");
        Pick(h, "DOOR");
        Press(h, "S4.Layers.KeepPicked");
        Assert.False(d.IsDirty);
        Assert.False(d.CanUndo);
        Assert.False(d.Session.Stack.CanUndo);
        Assert.Equal(before, d.Model.Layers.Values.Select(l => (l.Name, l.IsOn, l.IsFrozen, l.IsLocked, l.Color, l.Linetype)).OrderBy(x => x.Name).ToList());
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-382")]
    public async Task S4_AC382_NewOpenResets_EditUndoAndLanguageDoNot()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Type(h, "wall");
        Pick(h, "WALL");
        Press(h, "S4.Layers.HideAll");
        d.SelectAll();
        Assert.True(d.DeleteSelection());
        Assert.True(d.Undo());
        h.Localization.Set(AppLanguage.En);
        Harness.Pump();
        Assert.Equal("wall", F(h).SearchText);
        Assert.True(Item(h, "WALL").IsPicked);
        Assert.False(Shown(h, "WALL"));

        await h.Vm.OpenPathAsync(h.OpenFake("다른.dwg", Sample.Doc(Build())));
        Harness.Pump();
        Assert.NotSame(d, h.Vm.Drawing);
        Assert.Equal(string.Empty, F(h).SearchText);
        Assert.Equal(0, F(h).PickedCount);
        Assert.Empty(h.Vm.Drawing!.Visibility.HiddenLayers);
        Assert.Equal(string.Empty, h.Find<TextBox>(Search).Text);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-383")]
    public async Task S4_AC383_ReadOnlyDrawing_FilterFullyUsable()
    {
        using var h = await OpenedAsync(ro: ReadOnlyReason.HandleSeedInvalid);
        Type(h, "wall");
        Assert.Equal(3, Visible(h).Count);
        Press(h, "S4.Layers.HideAll");
        Assert.False(Shown(h, "WALL"));
        Press(h, "S4.Layers.ShowAll");
        Pick(h, "WALL");
        Press(h, "S4.Layers.KeepPicked");
        Assert.True(Shown(h, "WALL"));
        Assert.False(Shown(h, "DOOR"));
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-383")]
    public async Task S4_AC383_CompareResultScreen_HasNoLayerFilter()
    {
        var h = Harness.Create();
        try
        {
            var a = h.OpenFake("기준.dwg", Sample.Doc(Build()));
            var b = h.OpenFake("대상.dwg", Sample.Doc(Build()));
            h.Dialogs.OnCompareSetup = async m =>
            {
                m.FileA = a;
                m.FileB = b;
                await Harness.PumpUntil(() => m.CanCompare);
                return true;
            };
            await h.Vm.OpenPathAsync(a);
            Harness.Pump();
            Assert.True(h.IsEffectivelyVisible(Search));
            await h.Vm.RunCompareAsync(false);
            Harness.Pump(6);
            Assert.NotNull(h.Vm.Compare);
            Assert.False(h.IsEffectivelyVisible(Search)); // 레이어 패널(과 필터)은 비교 화면에 없다
            Assert.False(h.IsEffectivelyVisible("S4.Layers.ShowAll"));
        }
        finally
        {
            h.Dispose();
        }
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-384")]
    public async Task S4_AC384_IndividualToggleAndMenu_WorkDuringSearch()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Type(h, "wall");
        Item(h, "WALL").IsShown = false;
        Assert.False(Shown(h, "WALL"));
        Item(h, "WALL").IsShown = true;
        Assert.True(Shown(h, "WALL"));
        h.Vm.SetCurrentLayerFromListCommand.Execute(Item(h, "A_wall"));
        Assert.Equal("A_wall", d.Session.CurrentLayer);
        Assert.True(Item(h, "A_wall").IsCurrent);
        // 검색어가 없고 새 단추를 쓰지 않으면 전체 목록과 기존 동작 그대로
        Type(h, string.Empty);
        Assert.Equal(d.Layers.Count, Visible(h).Count);
        Assert.Empty(d.Visibility.HiddenLayers);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-385")]
    public async Task S4_AC385_Keyboard_TabOrder_NamesAndAutomationIds_NoNewShortcut()
    {
        using var h = await OpenedAsync();
        var ids = new[] { Search, "S4.Layers.ShowAll", "S4.Layers.HideAll", "S4.Layers.KeepPicked" };
        foreach (var id in ids)
        {
            var c = h.Find<Control>(id);
            Assert.True(c.Focusable, id);
            Assert.False(string.IsNullOrWhiteSpace(Avalonia.Automation.AutomationProperties.GetName(c)), id);
        }

        var order = ids.Select(id => h.Find<Control>(id)).Concat([h.Find<Control>("S4.Layers.List")]).ToList();
        var all = ((Avalonia.Visual)h.Window).GetVisualDescendants().OfType<Control>().ToList();
        var idx = order.Select(c => all.IndexOf(c)).ToList();
        Assert.Equal(idx.OrderBy(i => i), idx); // 입력칸 → 단추 → 목록 순서
        Assert.Equal(SelectionMode.Multiple, h.Find<ListBox>("S4.Layers.List").SelectionMode);
        Assert.Contains(h.Find<TextBox>(Search).KeyBindings, k => k.Gesture.Key == Avalonia.Input.Key.Escape);
        Assert.DoesNotContain(h.Window.KeyBindings, k => k.Command == F(h).ShowAllVisibleCommand || k.Command == F(h).HideAllVisibleCommand || k.Command == F(h).KeepPickedCommand);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-386")]
    public async Task S4_AC386_BulkResultAnnounced_WithSkippedCount()
    {
        using var h = await OpenedAsync();
        Type(h, "ly_");
        Press(h, "S4.Layers.ShowAll");
        Assert.Equal("레이어 1개 켬 (도면에서 꺼짐·동결인 2개는 켜지 않음)", h.Vm.StatusMessage);
        Press(h, "S4.Layers.HideAll");
        Assert.StartsWith("레이어 1개 끔", h.Vm.StatusMessage);
        Type(h, "door");
        Press(h, "S4.Layers.ShowAll");
        Assert.Equal("레이어 1개 켬", h.Vm.StatusMessage);
        Pick(h, "DOOR");
        Press(h, "S4.Layers.KeepPicked");
        Assert.Equal("레이어 1개만 남김", h.Vm.StatusMessage);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-387")]
    public async Task S4_AC387_Language_KeysInBothDictionaries_StateKept_LayerNamesUntranslated()
    {
        using var h = await OpenedAsync();
        Type(h, "wall");
        Pick(h, "WALL");
        var ko = h.Find<Button>("S4.Layers.KeepPicked").Content as string;
        Assert.Equal("고른 레이어만 남기기", ko);
        h.Localization.Set(AppLanguage.En);
        Harness.Pump();
        Assert.Equal("Keep Selected Only", h.Find<Button>("S4.Layers.KeepPicked").Content);
        Assert.Equal("Search layers by name", Avalonia.Automation.AutomationProperties.GetName(h.Find<TextBox>(Search)));
        Assert.Equal("3 matching of " + h.Vm.Drawing!.Layers.Count + " layers", h.Find<TextBlock>("S4.Layers.Count").Text);
        Assert.Equal("wall", F(h).SearchText);
        Assert.Contains("WALL", Visible(h)); // 레이어 이름은 번역하지 않는다
        Assert.True(Item(h, "WALL").IsPicked);
        foreach (var key in new[]
        {
            "layerFilter.search.placeholder", "layerFilter.search.name", "layerFilter.search.clear", "layerFilter.btn.showAll", "layerFilter.btn.hideAll",
            "layerFilter.btn.keepPicked", "layerFilter.tip.showAll", "layerFilter.tip.hideAll", "layerFilter.tip.keepPicked", "layerFilter.noMatch",
            "layerFilter.count", "layerFilter.outsidePicked", "layerFilter.status.on", "layerFilter.status.off", "layerFilter.status.kept",
            "layerFilter.status.skipped", "layerFilter.status.noneAvailable",
        })
        {
            Assert.False(string.IsNullOrWhiteSpace(Strings.Get(key)), key);
            Assert.NotEqual(key, Strings.Get(key));
        }
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-388")]
    public async Task S4_AC388_PanelToggleAndNarrowWidth_KeepState_ButtonsWrapNotClip()
    {
        using var h = await OpenedAsync();
        Type(h, "wall");
        Pick(h, "WALL");
        Item(h, "DOOR").IsShown = false;
        h.Vm.ToggleLayerPanelCommand.Execute(null);
        Harness.Pump();
        h.Vm.ToggleLayerPanelCommand.Execute(null);
        Harness.Pump();
        Assert.Equal("wall", F(h).SearchText);
        Assert.True(Item(h, "WALL").IsPicked);
        Assert.False(Shown(h, "DOOR"));
        var panel = h.Find<Border>("S4.Layers");
        var filter = h.Find<StackPanel>("S4.Layers.Filter");
        // 단추는 고정 크기 없이 내용 크기로 잰다: 폭·높이 지정이 없고 글자가 잘리지 않으며, 좁으면 줄을 바꿔 패널 폭 안에 든다.
        foreach (var id in new[] { "S4.Layers.ShowAll", "S4.Layers.HideAll", "S4.Layers.KeepPicked" })
        {
            var b = h.Find<Button>(id);
            Assert.True(double.IsNaN(b.Width) && double.IsNaN(b.Height), id);
            Assert.True(b.Bounds.Width >= b.DesiredSize.Width - b.Margin.Left - b.Margin.Right - 0.5, id);
            Assert.True(b.Bounds.Height >= b.DesiredSize.Height - b.Margin.Top - b.Margin.Bottom - 0.5, id);
            var wrap = (Control)b.Parent!;
            Assert.True(b.Bounds.Right <= wrap.Bounds.Width + 0.5, id + " clipped");
            Assert.True(wrap.Bounds.Width <= filter.Bounds.Width + 0.5, id + " panel overflow");
        }

        Assert.True(panel.Bounds.Width > 0);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-389")]
    public async Task S4_AC389_OutOfScope_NoPickByDrawingSelection_NoPersistence()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.SelectAll(); // 도면에서 고른 객체는 레이어 선택·표시에 영향이 없다
        Assert.Equal(0, F(h).PickedCount);
        Assert.Empty(d.Visibility.HiddenLayers);
        Type(h, "wall");
        Pick(h, "WALL");
        Press(h, "S4.Layers.HideAll");
        // 필터 상태는 설정에 저장하지 않는다: 설정 모델에 검색어·숨김 레이어에 해당하는 항목이 없다.
        var json = System.Text.Json.JsonSerializer.Serialize(h.Vm.Settings);
        Assert.DoesNotContain("wall", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("LayerFilter", json, StringComparison.OrdinalIgnoreCase);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-373")]
    [Trait("AC", "AC-378")]
    public async Task S4_AC373_AC378_ThousandLayers_SearchTypingAndPickAll_FinishWithinLooseBound()
    {
        var layers = new List<Layer> { L("0") };
        layers.AddRange(Enumerable.Range(0, 1000).Select(i => L("LY_" + i)));
        var model = new DrawingModel(
            new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
            layers, [Sample.Line(1, 0, 0, 10, 0, "LY_1")], null, null, null);
        using var h = await OpenedAsync(model);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        foreach (var t in new[] { "l", "ly", "ly_", "ly_9", "ly_99", string.Empty })
        {
            Type(h, t);
        }

        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(2), "search " + sw.Elapsed);
        sw.Restart();
        foreach (var l in h.Vm.Drawing!.Layers)
        {
            l.IsPicked = true;
        }

        Type(h, "ly_9");
        Assert.Equal(1001, F(h).PickedCount);
        Assert.Equal(1001 - F(h).MatchCount, F(h).OutsidePickedCount);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(2), "pick " + sw.Elapsed);
    }
}
