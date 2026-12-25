using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Core.Snapping;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>정확히 찍기 설정(F-52·F-53, AC-443·458·459). 가상 데이터만.</summary>
public class PrecisionSettingsTests
{
    private static async Task<Harness> OpenedAsync(Action<AppPaths>? beforeStart = null)
    {
        var h = Harness.Create(beforeStart);
        await h.Vm.OpenPathAsync(h.OpenFake("설정.dwg", Sample.Doc(Sample.Model([Sample.Line(1, 0, 0, 100, 0)]))));
        Harness.Pump();
        return h;
    }

    private static AppSettings Saved(Harness h) => new JsonSettingsStore(h.Paths.SettingsFile, Serilog.Core.Logger.None).Load();

    [AvaloniaFact]
    [Trait("AC", "AC-443")]
    [Trait("AC", "AC-459")]
    public async Task AC443_Kinds_DefaultFour_F3KeepsCombination_SavedImmediately()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.Equal(SnapModes.Endpoint | SnapModes.Midpoint | SnapModes.Center | SnapModes.Intersection, d.SnapModes);
        h.Vm.Drafting.Quadrant = true;
        h.Vm.Drafting.Midpoint = false;
        var combination = d.SnapModes;
        h.Vm.ToggleSnapCommand.Execute(null);
        Assert.Equal(SnapModes.None, d.SnapModes);
        h.Vm.ToggleSnapCommand.Execute(null);
        Assert.Equal(combination, d.SnapModes);
        var saved = Saved(h).Snap;
        Assert.True(saved.Quadrant);
        Assert.False(saved.Midpoint);
        Assert.True(saved.Enabled);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-459")]
    public async Task AC459_OldSettingsFile_KeepsValues_NewItemsDefault_AndSavedStateRestored()
    {
        using var h = await OpenedAsync(p => File.WriteAllText(p.SettingsFile,
            """{"SchemaVersion":1,"Snap":{"Enabled":false,"Endpoint":true,"Midpoint":false}}"""));
        var snap = h.Vm.Settings.Snap;
        Assert.Equal(new SnapDefaults { Enabled = false, Midpoint = false }, snap);
        Assert.False(h.Vm.Settings.Ortho);
        h.Vm.ToggleOrthoCommand.Execute(null);
        Assert.True(Saved(h).Ortho);
        Assert.False(Saved(h).Snap.Midpoint);
        Assert.True(new DraftingSettings(Saved(h)).Ortho);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-458")]
    public async Task AC458_StatusBar_ShowsOrthoAndSnapAsButtons_AndKindsFlyout()
    {
        using var h = await OpenedAsync();
        var ortho = h.Find<Button>("S4.Status.Ortho");
        var snap = h.Find<Button>("S4.Status.Snap");
        Assert.Equal(Strings.Get("status.orthoOff"), ortho.Content);
        Assert.Equal(Strings.Get("status.snapOn"), snap.Content);
        ortho.Command!.Execute(null);
        Harness.Pump();
        Assert.Equal(Strings.Get("status.orthoOn"), ortho.Content);
        Assert.Contains("on", ortho.Classes);
        Assert.NotNull(h.Find<Button>("S4.Status.SnapKinds").Flyout);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-459")]
    public async Task AC459_SettingsDialog_ShowsAndAppliesSameValues()
    {
        using var h = await OpenedAsync();
        h.Vm.Drafting.Tangent = true;
        var model = new SettingsViewModel(h.Vm.Settings, [], () => Task.CompletedTask);
        Assert.True(model.SnapTangent);
        model.Ortho = true;
        model.SnapCenter = false;
        var built = model.Build(h.Vm.Settings);
        Assert.True(built.Ortho);
        Assert.False(built.Snap.Center);
        Assert.True(built.Snap.Tangent);
    }
}
