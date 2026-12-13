using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;
using Serilog;

namespace IdpDrawingTool.Desktop.Tests;

public class ViewTests
{
    private static async Task<Harness> OpenedAsync(Action<AppPaths>? before = null, DrawingModel? model = null)
    {
        var h = Harness.Create(before);
        await h.Vm.OpenPathAsync(h.OpenFake("보기.dwg", Sample.Doc(model ?? Sample.TwelveKinds())));
        Harness.Pump();
        return h;
    }

    private static Point2 AtScreen(DrawingViewModel d, double sx, double sy) => d.Viewport.ToWorld(sx, sy);

    [AvaloniaFact]
    [Trait("AC", "AC-21")]
    [Trait("AC", "AC-22")]
    [Trait("AC", "AC-11")]
    public async Task S4_AC21_LayerToggle_HidesItemsFromDisplayFilter_AndViewOnly()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var outline = d.Layers.Single(l => l.Name == Sample.Outline);
        Assert.True(outline.IsShown);
        Assert.True(d.DisplayFilter().IsVisible(d.Model.Find(Sample.H(1))!));
        outline.IsShown = false;
        Harness.Pump();
        Assert.False(d.DisplayFilter().IsVisible(d.Model.Find(Sample.H(1))!));
        Assert.False(d.Session.IsDirty);
        Assert.Equal(Strings.Get("canvas.allLayersHidden"), d.CanvasMessage is null ? null : d.CanvasMessage); // 다른 레이어에 객체가 없어 모두 숨김
        Assert.True(d.AllLayersHidden);
        h.Vm.ShowAllLayersCommand.Execute(null);
        Assert.True(outline.IsShown);
        Assert.Null(d.CanvasMessage);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-20")]
    public async Task S4_AC20_LayerList_NaturalOrder_OffAndFrozenCannotToggle()
    {
        using var h = await OpenedAsync();
        var names = h.Vm.Drawing!.Layers.Select(l => l.Name).ToList();
        Assert.True(names.IndexOf("레이어 2") < names.IndexOf("레이어 10"));
        Assert.False(h.Vm.Drawing.Layers.Single(l => l.Name == Sample.Off).CanToggle);
        Assert.False(h.Vm.Drawing.Layers.Single(l => l.Name == Sample.Frozen).CanToggle);
        Assert.True(h.Vm.Drawing.Layers.Single(l => l.Name == Sample.Locked).CanToggle);
        Assert.NotNull(h.FindOrNull<Avalonia.Controls.CheckBox>("S4.Layers.Item." + Sample.Outline));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-23")]
    public async Task S4_AC23_ClickSelects_ShowsProperties_TemporaryHandleMarked()
    {
        var temp = new LineEntity(new Handle(Handle.TemporaryBit | 1), Sample.Outline, CadColor.ByLayer, "ByLayer", new Point2(0, 0), new Point2(100, 0));
        var model = Sample.Model([Sample.Line(0x2A, 0, 50, 100, 50), temp]);
        using var h = await OpenedAsync(model: model);
        var d = h.Vm.Drawing!;
        d.Click(new Point2(50, 50.0001), false);
        Assert.Equal([Sample.H(0x2A)], d.Session.Selection.Handles);
        Assert.Equal(Strings.Format("status.selectionCount", ("n", 1)), d.SelectionText);
        var handleRow = d.Properties.Rows.Single(r => r.ValueAutomationId == "S4.Props.Handle");
        Assert.Equal("2A", handleRow.Value);
        Assert.False(handleRow.IsItalic);

        d.Escape();
        d.Click(new Point2(50, 0), false);
        var tempRow = d.Properties.Rows.Single(r => r.ValueAutomationId == "S4.Props.Handle");
        Assert.Contains(Strings.Get("label.handle.pending"), tempRow.Value, StringComparison.Ordinal);
        Assert.True(tempRow.IsItalic);

        d.Escape();
        Assert.Empty(d.Session.Selection.Handles);
        Assert.Equal(Strings.Get("empty.selection"), d.Properties.Header);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-24")]
    [Trait("AC", "AC-25")]
    [Trait("AC", "AC-26")]
    public async Task S4_AC24_AC25_WindowSelectsInside_CrossingSelectsTouching_ShiftToggles()
    {
        var model = Sample.Model([Sample.Line(1, 0, 0, 10, 0), Sample.Line(2, 5, 5, 30, 5)]);
        using var h = await OpenedAsync(model: model);
        var d = h.Vm.Drawing!;
        d.SelectRectangle(new Point2(-1, -1), new Point2(15, 10), false);
        Assert.Equal([Sample.H(1)], d.Session.Selection.Handles);
        d.Escape();
        d.SelectRectangle(new Point2(15, 10), new Point2(-1, -1), false);
        Assert.Equal(2, d.Session.Selection.Count);
        d.SelectRectangle(new Point2(-1, -1), new Point2(15, 10), true);
        Assert.Equal([Sample.H(2)], d.Session.Selection.Handles);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-27")]
    public async Task S4_AC27_LockedAndHiddenLayers_NotSelectable_LockedShowsStatus()
    {
        var model = Sample.Model([Sample.Line(1, 0, 0, 10, 0, Sample.Locked), Sample.Line(2, 0, 5, 10, 5, Sample.Outline)]);
        using var h = await OpenedAsync(model: model);
        var d = h.Vm.Drawing!;
        string? status = null;
        d.StatusRequested += (_, m) => status = m.ToString();
        d.Click(new Point2(5, 0), false);
        Assert.Empty(d.Session.Selection.Handles);
        Assert.Equal(Strings.Get("status.lockedPick"), status);
        d.Layers.Single(l => l.Name == Sample.Outline).IsShown = false;
        d.Click(new Point2(5, 5), false);
        Assert.Empty(d.Session.Selection.Handles);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-39")]
    [Trait("AC", "AC-40")]
    [Trait("AC", "AC-41")]
    public async Task S4_AC39_MeasureDistanceAngleArea_ResultsShown()
    {
        var square = new PolylineEntity(Sample.H(5), Sample.Outline, CadColor.ByLayer, "ByLayer", [new PolylineVertex(new Point2(0, 0), 0), new PolylineVertex(new Point2(10, 0), 0), new PolylineVertex(new Point2(10, 10), 0), new PolylineVertex(new Point2(0, 10), 0)], true, PolylineSource.LightWeight, 0);
        using var h = await OpenedAsync(model: Sample.Model([square, Sample.Line(6, 0, 20, 10, 20)]));
        var d = h.Vm.Drawing!;
        d.SetSnapEnabled(false, new AppSettings());
        h.Vm.StartMeasureCommand.Execute("Distance");
        d.Click(new Point2(0, 0), false);
        d.Click(new Point2(3, 4), false);
        Assert.Contains(d.Measure.Results, r => r.Value.Contains("5.000", StringComparison.Ordinal));
        Assert.False(d.Measure.IsActive);

        h.Vm.StartMeasureCommand.Execute("Area");
        d.Click(new Point2(10, 5), false);
        Assert.Contains(d.Measure.Results, r => r.Value.Contains("100.000", StringComparison.Ordinal));
        Assert.Contains(d.Measure.Results, r => r.Value.Contains("40.000", StringComparison.Ordinal));

        h.Vm.StartMeasureCommand.Execute("Area");
        d.Click(new Point2(5, 20), false);
        Assert.Equal(Strings.Get("prompt.error.notClosed"), d.Prompt);
        d.Escape();
        Assert.False(d.Measure.IsActive);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-40")]
    public async Task S4_AC40_AngleThreePoints_Is90Degrees()
    {
        using var h = await OpenedAsync(model: Sample.Model([Sample.Line(1, 0, 0, 10, 0)]));
        var d = h.Vm.Drawing!;
        d.SetSnapEnabled(false, new AppSettings());
        h.Vm.StartMeasureCommand.Execute("Angle");
        d.Click(new Point2(0, 0), false); // 꼭짓점
        d.Click(new Point2(10, 0), false);
        d.Click(new Point2(0, 10), false);
        Assert.Contains(d.Measure.Results, r => r.Value.StartsWith("90", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-15")]
    [Trait("AC", "AC-17")]
    public void S4_AC15_Viewport_ZoomKeepsCursorPoint_LimitsReported_EmptyExtentsNoNaN()
    {
        var vp = new Viewport();
        vp.SetSize(800, 600);
        vp.ZoomExtents(new Extents2(new Point2(0, 0), new Point2(100, 50)));
        var before = vp.ToWorld(200, 100);
        Assert.Equal(ZoomOutcome.Applied, vp.ZoomAt(200, 100, 1.2));
        var after = vp.ToWorld(200, 100);
        Assert.Equal(before.X, after.X, 9);
        Assert.Equal(before.Y, after.Y, 9);
        vp.ZoomAt(0, 0, 1e12);
        Assert.Equal(ZoomOutcome.LimitIn, vp.ZoomAt(0, 0, 1.2));
        vp.ZoomAt(0, 0, 1e-15);
        Assert.Equal(ZoomOutcome.LimitOut, vp.ZoomAt(0, 0, 0.8));
        vp.ZoomExtents(null);
        Assert.True(double.IsFinite(vp.PixelsPerUnit) && double.IsFinite(vp.Center.X));
        vp.ZoomExtents(new Extents2(new Point2(5, 5), new Point2(5, 5)));
        Assert.True(double.IsFinite(vp.PixelsPerUnit) && vp.PixelsPerUnit > 0);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-17")]
    public async Task S4_AC17_ZoomCommandsAndHomeKey_ChangeViewport()
    {
        using var h = await OpenedAsync();
        var vp = h.Vm.Drawing!.Viewport;
        var start = vp.PixelsPerUnit;
        h.Vm.ZoomInCommand.Execute(null);
        Assert.True(vp.PixelsPerUnit > start);
        h.Window.KeyPress(Avalonia.Input.Key.Home, Avalonia.Input.RawInputModifiers.None, Avalonia.Input.PhysicalKey.Home, null);
        Assert.Equal(start, vp.PixelsPerUnit, 6);
    }

    [AvaloniaFact]
    [Trait("Spec", "settings-and-window")]
    public void S1_Spec_WindowPlacement_Rules()
    {
        var screens = new[] { new WorkArea(0, 0, 1920, 1080) };
        var def = WindowPlacement.Resolve(new WindowLayout(), screens);
        Assert.Equal(1728, def.Width, 3);
        Assert.Equal(972, def.Height, 3);
        Assert.Equal(96, def.X, 3);
        var kept = new WindowBounds(100, 100, 1200, 800);
        Assert.Equal(kept, WindowPlacement.Resolve(new WindowLayout { Bounds = kept }, screens));

        var off = AppSettingsValidator.Sanitize(new AppSettings { Window = new WindowLayout { Bounds = new WindowBounds(9000, 9000, 1200, 800) } }, screens);
        Assert.Null(off.Window.Bounds);
        var small = WindowPlacement.Resolve(new WindowLayout(), [new WorkArea(0, 0, 1000, 600)]);
        Assert.True(small.Width >= 1024 && small.Height >= 680);
    }

    [AvaloniaFact]
    [Trait("Spec", "settings-and-window")]
    public void S1_Spec_OffScreenSavedPosition_StartsAtDefaultPlacement_AndSavesOnClose()
    {
        using var h = Harness.Create(p => new JsonSettingsStore(p.SettingsFile, new LoggerConfiguration().CreateLogger())
            .Save(new AppSettings { Window = new WindowLayout { Bounds = new WindowBounds(99999, 99999, 1300, 800) } }));
        Assert.Null(h.Vm.Settings.Window.Bounds);
        Assert.True(h.Window.Width >= 1024);
        h.Window.Close();
        var saved = new JsonSettingsStore(h.Paths.SettingsFile, new LoggerConfiguration().CreateLogger()).Load();
        Assert.NotNull(saved.Window.Bounds);
    }

    [AvaloniaFact]
    [Trait("Spec", "settings-and-window")]
    public async Task S1_Spec_PropertyPanel_AutoCollapsesBelow1280()
    {
        using var h = await OpenedAsync();
        h.Vm.SetWindowWidth(1100);
        Assert.False(h.Vm.IsPropertyPanelVisible);
        h.Vm.SetWindowWidth(1400);
        Assert.True(h.Vm.IsPropertyPanelVisible);
    }

    [AvaloniaFact]
    [Trait("Spec", "settings-and-window")]
    public void S1_Spec_CorruptSettings_MovedToInvalid_DefaultsAndNoticeShown()
    {
        using var h = Harness.Create(p => File.WriteAllText(p.SettingsFile, "{ 이건 JSON이 아니다"));
        Assert.True(File.Exists(h.Paths.SettingsFile + ".invalid"));
        Assert.Equal(Background.Black, h.Vm.Settings.Background);
        Assert.Contains(h.Vm.Notices, n => n.Text == Strings.Get("notice.settingsReset"));
        Harness.Pump();
        Assert.True(h.IsEffectivelyVisible("S1.Notice.SettingsReset"));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-42")]
    public async Task S1_AC42_RecentFiles_ShownNewestFirst_MaxTen_Dedupe_ClearPersisted()
    {
        using var h = Harness.Create();
        for (var i = 1; i <= 12; i++)
        {
            await h.Vm.OpenPathAsync(h.OpenFake($"파일{i}.dwg", Sample.Doc(Sample.TwelveKinds())));
        }

        await h.Vm.OpenPathAsync(h.Files.Documents.Keys.First(k => k.EndsWith("파일5.dwg", StringComparison.Ordinal)));
        Assert.Equal(10, h.Vm.RecentFiles.Count);
        Assert.EndsWith("파일5.dwg", h.Vm.RecentFiles[0].Path, StringComparison.Ordinal);
        Assert.Single(h.Vm.RecentFiles, r => r.Path.EndsWith("파일5.dwg", StringComparison.Ordinal));

        h.Vm.CloseDrawingCommand.Execute(null);
        Harness.Pump();
        Assert.True(h.IsEffectivelyVisible("S1.RecentList"));
        h.Dialogs.Answer = _ => "clear";
        await h.Vm.ClearRecentCommand.ExecuteAsync(null);
        Harness.Pump();
        Assert.Empty(h.Vm.RecentFiles);
        Assert.True(h.IsEffectivelyVisible("S1.Recent.Empty"));
        Assert.Equal("S1.ClearRecent.Dialog", Assert.Single(h.Dialogs.Messages).AutomationId);
        var reloaded = new RecentFilesStore(Path.Combine(h.Paths.SettingsDirectory, "recent.json"), TimeProvider.System);
        Assert.Empty(reloaded.Items);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-43")]
    public async Task S1_AC43_RecentFileMissing_RemovedFromList()
    {
        using var h = Harness.Create();
        var path = h.OpenFake("사라질.dwg", Sample.Doc(Sample.TwelveKinds()));
        await h.Vm.OpenPathAsync(path);
        h.Files.Documents.Remove(path);
        await h.Vm.OpenRecentCommand.ExecuteAsync(h.Vm.RecentFiles[0]);
        Assert.Empty(h.Vm.RecentFiles);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-36")]
    public async Task AC36_Logging_CompactJson_NoFullPathsInLogFile()
    {
        using var h = await OpenedAsync();
        h.Services.Dispose();
        var files = Directory.GetFiles(h.Paths.LogDirectory);
        Assert.NotEmpty(files);
        var text = string.Join('\n', files.Select(File.ReadAllText));
        Assert.DoesNotContain(h.Root, text, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-8")]
    public void AC8_Strings_AllCanvasTokensPresent_ForBothBackgrounds()
    {
        foreach (var bg in new[] { "OnBlack", "OnWhite" })
        {
            foreach (var name in new[] { "CanvasBg", "Selection", "Snap", "Cursor", "Preview", "WindowFill", "CrossingFill", "DiffAdded" })
            {
                Assert.True(Avalonia.Application.Current!.TryGetResource("Cad" + name + bg, null, out _), name + bg);
            }
        }

        foreach (var key in new[] { "error.CorruptFile", "notice.readOnly.HandleSeedInvalid", "btn.openLogFolder", "tip.readOnly" })
        {
            Assert.NotEqual(key, Strings.Get(key));
        }
    }
}
