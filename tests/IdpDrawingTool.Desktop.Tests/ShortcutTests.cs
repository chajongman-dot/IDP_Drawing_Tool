using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>ui-guide 9.1 단축키 중 Ctrl+L·F5·Ctrl+E·Ctrl+,·Ctrl+Shift+Z 연결 시험(키 입력 → 명령 호출·비활성 시 무반응).</summary>
public class ShortcutTests
{
    private const RawInputModifiers Ctrl = RawInputModifiers.Control;

    private static async Task<Harness> OpenedAsync(ReadOnlyReason? readOnly = null)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("키.dwg", Sample.Doc(Sample.TwelveKinds(), readOnly)));
        Harness.Pump();
        return h;
    }

    private static void Key(Harness h, Key key, PhysicalKey physical, RawInputModifiers mods)
    {
        h.Window.KeyPress(key, mods, physical, null);
        h.Window.KeyRelease(key, mods, physical, null);
        Harness.Pump();
    }

    private static LineEntity Line(DrawingViewModel d, ulong h) => (LineEntity)d.Model.Find(Sample.H(h))!;

    private static DrawingModel TwoLines(double endX = 12) => new(
        new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
        [new Layer("0", CadColor.FromAci(7), "Continuous", true, false, false, Sample.H(0x10))],
        [Sample.Line(1, 0, 0, 10, 0), Sample.Line(2, 0, 5, endX, 5)], null, null, null);

    private static async Task<(Harness H, string A, string B)> CompareReadyAsync()
    {
        var h = Harness.Create();
        var a = h.OpenFake("기준.dwg", Sample.Doc(TwoLines(12)));
        var b = h.OpenFake("대상.dwg", Sample.Doc(TwoLines(15)));
        h.Dialogs.OnCompareSetup = async s =>
        {
            s.FileA = a;
            s.FileB = b;
            await Harness.PumpUntil(() => s.CanCompare);
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        Harness.Pump(6);
        Assert.NotNull(h.Vm.Compare);
        return (h, a, b);
    }

    // ---- Ctrl+L 레이어 변경 (AC-99) ---------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-99")]
    public async Task S4_AC99_CtrlL_StartsChangeLayer_LikeMenu()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.False(d.Edit.IsActive);
        Key(h, Avalonia.Input.Key.L, PhysicalKey.L, Ctrl);
        Assert.True(d.Edit.IsActive);
        Assert.Equal(EditTool.ChangeLayer, d.Edit.Tool);
        Assert.Equal(EditStage.SelectObjects, d.Edit.Stage);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-99")]
    public async Task S4_AC99_CtrlL_WithSelection_OpensLayerPicker()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Dialogs.OnPickLayer = _ => "레이어 10";
        d.Session.Selection.Set([Sample.H(1)]);
        Key(h, Avalonia.Input.Key.L, PhysicalKey.L, Ctrl);
        await Harness.PumpUntil(() => d.Model.Find(Sample.H(1))!.Layer == "레이어 10");
        Assert.Single(h.Dialogs.LayerPickers);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-112")]
    public async Task S4_AC112_CtrlL_ReadOnly_DoesNotStart()
    {
        using var h = await OpenedAsync(ReadOnlyReason.HandleSeedInvalid);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        Key(h, Avalonia.Input.Key.L, PhysicalKey.L, Ctrl);
        Assert.False(d.Edit.IsActive);
        Assert.Empty(h.Dialogs.LayerPickers);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-99")]
    public async Task S4_AC99_CtrlL_NoDrawing_OrSaving_DoesNothing()
    {
        using var h = Harness.Create();
        Key(h, Avalonia.Input.Key.L, PhysicalKey.L, Ctrl);
        Assert.Null(h.Vm.Drawing);

        await h.Vm.OpenPathAsync(h.OpenFake("키.dwg", Sample.Doc(Sample.TwelveKinds())));
        Harness.Pump();
        var d = h.Vm.Drawing!;
        d.IsSaving = true;
        Key(h, Avalonia.Input.Key.L, PhysicalKey.L, Ctrl);
        Assert.False(d.Edit.IsActive);
        d.IsSaving = false;
    }

    // ---- F5 다시 비교 (AC-73) ---------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-73")]
    public async Task S6_AC73_F5_Recompare_OpensSetupOnce_OnlyInCompareScreen()
    {
        var (h, _, _) = await CompareReadyAsync();
        using var host = h;
        var before = h.Dialogs.Setups.Count;
        Key(h, Avalonia.Input.Key.F5, PhysicalKey.F5, RawInputModifiers.None);
        await Harness.PumpUntil(() => h.Dialogs.Setups.Count == before + 1);
        Harness.Pump(6);
        Assert.Equal(before + 1, h.Dialogs.Setups.Count);
        Assert.NotNull(h.Vm.Compare);

        await h.Vm.CloseCompareCommand.ExecuteAsync(null);
        Assert.Null(h.Vm.Compare);
        var count = h.Dialogs.Setups.Count;
        Key(h, Avalonia.Input.Key.F5, PhysicalKey.F5, RawInputModifiers.None);
        await Task.Delay(50);
        Harness.Pump();
        Assert.Equal(count, h.Dialogs.Setups.Count);
    }

    // ---- Ctrl+E CSV 내보내기 (AC-76) --------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-76")]
    public async Task S6_AC76_CtrlE_ExportsCsv_OnlyWithDiffs()
    {
        var (h, _, _) = await CompareReadyAsync();
        using var host = h;
        var path = Path.Combine(h.Root, "키.csv");
        h.FileDialog.NextCsv = path;
        Key(h, Avalonia.Input.Key.E, PhysicalKey.E, Ctrl);
        await Harness.PumpUntil(() => File.Exists(path));
        Assert.Equal(Strings.Get("status.exported"), h.Vm.StatusMessage);

        await h.Vm.CloseCompareCommand.ExecuteAsync(null);
        var none = Path.Combine(h.Root, "없음.csv");
        h.FileDialog.NextCsv = none;
        Key(h, Avalonia.Input.Key.E, PhysicalKey.E, Ctrl);
        await Task.Delay(50);
        Harness.Pump();
        Assert.False(File.Exists(none));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-76")]
    public async Task S4_AC76_CtrlE_ViewScreen_DoesNothing()
    {
        using var h = await OpenedAsync();
        var path = Path.Combine(h.Root, "보기.csv");
        h.FileDialog.NextCsv = path;
        Key(h, Avalonia.Input.Key.E, PhysicalKey.E, Ctrl);
        await Task.Delay(50);
        Harness.Pump();
        Assert.False(File.Exists(path));
    }

    // ---- Ctrl+, 설정 (S-8) ------------------------------------------------------------

    [AvaloniaFact]
    [Trait("Spec", "shortcuts")]
    public async Task S8_CtrlComma_OpensSettings_AnyScreen_ButNotWhileSaving()
    {
        using var h = Harness.Create();
        Key(h, Avalonia.Input.Key.OemComma, PhysicalKey.Comma, Ctrl);
        await Harness.PumpUntil(() => h.Dialogs.SettingsShown.Count == 1);

        await h.Vm.OpenPathAsync(h.OpenFake("키.dwg", Sample.Doc(Sample.TwelveKinds())));
        Harness.Pump();
        var d = h.Vm.Drawing!;
        d.IsSaving = true;
        Key(h, Avalonia.Input.Key.OemComma, PhysicalKey.Comma, Ctrl);
        await Task.Delay(50);
        Harness.Pump();
        Assert.Single(h.Dialogs.SettingsShown);
        d.IsSaving = false;
        Key(h, Avalonia.Input.Key.OemComma, PhysicalKey.Comma, Ctrl);
        await Harness.PumpUntil(() => h.Dialogs.SettingsShown.Count == 2);
    }

    // ---- Ctrl+Shift+Z 다시 실행 (AC-85) -----------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-85")]
    public async Task S4_AC85_CtrlShiftZ_And_CtrlY_BothRedo_CtrlZ_StillUndoes()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Move");
        Assert.True(d.Edit.SubmitPoint(new Point2(0, 0)));
        Assert.True(d.Edit.SubmitPoint(new Point2(5, 7)));
        Assert.Equal(new Point2(5, 7), Line(d, 1).Start);

        Key(h, Avalonia.Input.Key.Z, PhysicalKey.Z, Ctrl);
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
        Key(h, Avalonia.Input.Key.Z, PhysicalKey.Z, Ctrl | RawInputModifiers.Shift);
        Assert.Equal(new Point2(5, 7), Line(d, 1).Start);

        Key(h, Avalonia.Input.Key.Z, PhysicalKey.Z, Ctrl);
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
        Key(h, Avalonia.Input.Key.Y, PhysicalKey.Y, Ctrl);
        Assert.Equal(new Point2(5, 7), Line(d, 1).Start);

        // 더 다시 실행할 것이 없으면 무반응.
        Key(h, Avalonia.Input.Key.Z, PhysicalKey.Z, Ctrl | RawInputModifiers.Shift);
        Assert.Equal(new Point2(5, 7), Line(d, 1).Start);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-112")]
    public async Task S4_AC112_CtrlShiftZ_NoDrawing_OrSaving_DoesNothing()
    {
        using var h = Harness.Create();
        Key(h, Avalonia.Input.Key.Z, PhysicalKey.Z, Ctrl | RawInputModifiers.Shift);
        Assert.Null(h.Vm.Drawing);

        await h.Vm.OpenPathAsync(h.OpenFake("키.dwg", Sample.Doc(Sample.TwelveKinds())));
        Harness.Pump();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Move");
        d.Edit.SubmitPoint(new Point2(0, 0));
        d.Edit.SubmitPoint(new Point2(5, 7));
        d.Undo();
        d.IsSaving = true;
        Key(h, Avalonia.Input.Key.Z, PhysicalKey.Z, Ctrl | RawInputModifiers.Shift);
        Assert.Equal(new Point2(0, 0), Line(d, 1).Start);
        d.IsSaving = false;
    }
}
