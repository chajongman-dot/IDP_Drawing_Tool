using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using static IdpDrawingTool.Core.Tests.Ents;

namespace IdpDrawingTool.Core.Tests;

/// <summary>레이어 필터(F-47)의 Core 쪽: <see cref="ViewVisibility.SetLayersHidden"/> 일괄 변경.</summary>
public class LayerVisibilityBatchTests
{
    private static List<string> Names(int n) => Enumerable.Range(0, n).Select(i => "LY_" + i).ToList();

    [Fact]
    [Trait("AC", "AC-373")]
    public void AC373_Thousand_Layers_BatchHide_RaisesChangedOnce()
    {
        var view = new ViewVisibility();
        var raised = 0;
        view.Changed += (_, _) => raised++;
        var changed = view.SetLayersHidden(Names(1000));
        Assert.Equal(1000, changed);
        Assert.Equal(1, raised);
        Assert.Equal(1000, view.HiddenLayers.Count);

        changed = view.SetLayersHidden([], Names(1000)); // 모두 켜기
        Assert.Equal(1000, changed);
        Assert.Equal(2, raised);
        Assert.Empty(view.HiddenLayers);
    }

    [Fact]
    [Trait("AC", "AC-373")]
    public void AC373_NothingChanged_RaisesNoEvent()
    {
        var view = new ViewVisibility();
        var raised = 0;
        view.Changed += (_, _) => raised++;
        Assert.Equal(0, view.SetLayersHidden([], Names(10))); // 이미 켜져 있음
        Assert.Equal(0, view.SetLayersHidden([]));
        view.SetLayersHidden(["A"]);
        Assert.Equal(0, view.SetLayersHidden(["a"])); // 대소문자 무시, 이미 숨김
        Assert.Equal(1, raised);
    }

    [Fact]
    [Trait("AC", "AC-377")]
    [Trait("AC", "AC-374")]
    public void AC377_KeepOnly_HidesOthersAndShowsPicked_InOneNotification()
    {
        var view = new ViewVisibility();
        view.SetLayerHidden("B", true);
        var raised = 0;
        view.Changed += (_, _) => raised++;
        var changed = view.SetLayersHidden(["A", "C"], ["B"]);
        Assert.Equal(3, changed);
        Assert.Equal(1, raised);
        Assert.False(view.IsLayerHidden("B"));
        Assert.True(view.IsLayerHidden("A"));
        Assert.True(view.IsLayerHidden("c"));
    }

    [Fact]
    [Trait("AC", "AC-374")]
    [Trait("AC", "AC-27")]
    public void AC374_BatchHidden_LayerObjectsLeaveDisplayAndSelection()
    {
        var m = new DrawingModel(
            new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
            [new Layer("A", CadColor.FromAci(1), "Continuous", true, false, false, H(0x10)), new Layer("B", CadColor.FromAci(2), "Continuous", true, false, false, H(0x11))],
            [Ln(1, 0, 0, 10, 0, "A"), Ln(2, 0, 1, 10, 1, "B")], null, null, null);
        var view = new ViewVisibility();
        view.SetLayersHidden(["A"]);
        Assert.False(VisibilityFilter.ForDisplay(m, view).IsVisible(m.Find(H(1))!));
        Assert.False(VisibilityFilter.ForSelection(m, view).IsVisible(m.Find(H(1))!));
        Assert.True(VisibilityFilter.ForSelection(m, view).IsVisible(m.Find(H(2))!));
    }

    [Fact]
    [Trait("AC", "AC-381")]
    public void AC381_BatchChange_DoesNotTouchModelLayers()
    {
        var layer = new Layer("A", CadColor.FromAci(1), "Continuous", true, false, true, H(0x10));
        var m = new DrawingModel(
            new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
            [layer], [Ln(1, 0, 0, 10, 0, "A")], null, null, null);
        var view = new ViewVisibility();
        view.SetLayersHidden(["A"]);
        view.SetLayersHidden([], ["A"]);
        var after = m.Layers["A"];
        Assert.True(after.IsOn);
        Assert.False(after.IsFrozen);
        Assert.True(after.IsLocked);
    }

    [Fact]
    [Trait("AC", "AC-373")]
    public void AC373_SameNameInHideAndShow_HideWins_AndChangedIsAccurate()
    {
        var view = new ViewVisibility();
        var raised = 0;
        view.Changed += (_, _) => raised++;
        Assert.Equal(0, view.SetLayersHidden(["A"], ["A"]) - 1); // A만 숨겨져 1건
        Assert.True(view.IsLayerHidden("A"));
        Assert.Equal(1, raised);
        Assert.Equal(0, view.SetLayersHidden(["A"], ["a"])); // 이미 숨김 상태: 변화 없음, 알림 없음
        Assert.Equal(1, raised);
    }
}
