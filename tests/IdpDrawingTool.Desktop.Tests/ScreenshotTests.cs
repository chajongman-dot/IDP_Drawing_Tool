using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>화면 캡처(PR 첨부용). 환경 변수 <c>IDP_CAPTURE_DIR</c>이 있을 때만 PNG를 쓰고 없으면 건너뛴 것과 같다(가상 데이터만).</summary>
public class ScreenshotTests
{
    private static async Task SaveAsync(Harness h, string name)
    {
        var dir = Environment.GetEnvironmentVariable("IDP_CAPTURE_DIR");
        for (var i = 0; i < 6; i++)
        {
            Harness.Pump();
            h.Window.CaptureRenderedFrame()?.Dispose();
            await Task.Delay(20);
        }

        if (string.IsNullOrEmpty(dir))
        {
            return;
        }

        Directory.CreateDirectory(dir);
        using var frame = h.Window.CaptureRenderedFrame()!;
        frame.Save(Path.Combine(dir, name));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-411")]
    [Trait("Screen", "S-4")]
    public async Task S4_Capture_ThreePointCircle()
    {
        var h = Harness.Create();
        using var host = h;
        await h.Vm.OpenPathAsync(h.OpenFake("샘플-브래킷.dwg", Sample.Doc(Sample.TwelveKinds())));
        var d = h.Vm.Drawing!;
        d.Edit.SetCircleMode(CircleMode.ThreePoint);
        h.Vm.StartEditCommand.Execute("Circle");
        d.Edit.SubmitPoint(new Point2(20, 45));
        d.Edit.SubmitPoint(new Point2(40, 60));
        d.UpdateCursor(new Point2(55, 45));
        await SaveAsync(h, "S-4-circle-mode.png");
        Assert.NotNull(d.Edit.PreviewCircle);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-399")]
    [Trait("Screen", "S-4")]
    public async Task S4_Capture_PolylinePreview()
    {
        var h = Harness.Create();
        using var host = h;
        await h.Vm.OpenPathAsync(h.OpenFake("샘플-브래킷.dwg", Sample.Doc(Sample.TwelveKinds())));
        var d = h.Vm.Drawing!;
        h.Vm.StartEditCommand.Execute("Polyline");
        foreach (var (x, y) in new[] { (15.0, 45.0), (35.0, 55.0), (55.0, 45.0), (60.0, 65.0) })
        {
            d.Edit.SubmitPoint(new Point2(x, y));
        }

        d.UpdateCursor(new Point2(30, 75));
        await SaveAsync(h, "S-4-polyline.png");
        Assert.True(d.Edit.HasPendingPoints);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-63")]
    [Trait("AC", "AC-64")]
    public async Task S6_Capture_CompareResult()
    {
        var h = Harness.Create();
        using var host = h;
        var a = h.OpenFake("샘플-브래킷-A.dwg", Sample.Doc(Sample.TwelveKinds()));
        var src = Sample.TwelveKinds();
        var edited = src.ModelSpace.Where(e => e.Handle != Sample.H(2)).Append(Sample.Line(40, 5, 90, 60, 95)).ToList();
        var b = h.OpenFake("샘플-브래킷-B.dwg", Sample.Doc(Sample.Model(edited, blocks: src.Blocks.Values, styles: src.TextStyles.Values)));
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        h.Vm.Compare!.SelectedRow = h.Vm.Compare.Rows[0];
        await SaveAsync(h, "S-6-compare-result.png");
        Assert.NotNull(h.Vm.Compare);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-90")]
    public async Task S4_Capture_EditingWithMovePreview()
    {
        var h = Harness.Create();
        using var host = h;
        await h.Vm.OpenPathAsync(h.OpenFake("샘플-브래킷.dwg", Sample.Doc(Sample.TwelveKinds())));
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(2), Sample.H(3)]);
        h.Vm.StartEditCommand.Execute("Move");
        d.Edit.SubmitPoint(new Point2(40, 10));
        d.SetSnapEnabled(true);
        d.UpdateCursor(new Point2(60.2, 12));
        await SaveAsync(h, "S-4-editing.png");
        Assert.True(d.Edit.IsActive);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-451")]
    [Trait("AC", "AC-458")]
    public async Task S4_Capture_OrthoAndPerpendicularSnap()
    {
        var h = Harness.Create();
        using var host = h;
        await h.Vm.OpenPathAsync(h.OpenFake("샘플-도면.dwg", Sample.Doc(Sample.Model([Sample.Line(1, 0, 0, 100, 0), Sample.Line(2, 0, 0, 0, 60)]))));
        h.Window.Width = 1024;
        h.Window.Height = 680;
        h.Vm.Drafting.Ortho = true;
        h.Vm.Drafting.Perpendicular = true;
        var d = h.Vm.Drawing!;
        Harness.Pump(6);
        d.ZoomExtents();
        h.Vm.StartEditCommand.Execute("Line");
        d.Edit.SubmitPoint(new Point2(40, 40));
        d.UpdateCursor(new Point2(70, 0.3));
        await SaveAsync(h, "S-4-precision-snap.png");
        Assert.NotNull(d.HoverSnap);
    }

    private static DrawingModel TextCaptureModel()
    {
        var m = Sample.Model(
            [Sample.Line(1, 0, 0, 80, 0), Sample.Line(2, 0, 0, 0, 50), Sample.Line(3, 80, 0, 80, 50), Sample.Line(4, 0, 50, 80, 50)],
            styles:
            [
                new TextStyle("Standard", null, null, null, 1, 0),
                new TextStyle("ST_KR", "malgun.ttf", null, "맑은 고딕", 1, 0),
                new TextStyle("ST_SHX", "simplex.shx", "hanguldb.shx", null, 1, 0),
            ]);
        m.CurrentTextStyleName = "ST_KR";
        return m;
    }

    [AvaloniaTheory]
    [InlineData(AppLanguage.Ko, "S-13-add-text-ko.png")]
    [InlineData(AppLanguage.En, "S-13-add-text-en.png")]
    [Trait("AC", "AC-228")]
    [Trait("AC", "AC-230")]
    public async Task S13_Capture_AddTextWindow(AppLanguage lang, string file)
    {
        var h = Harness.Create();
        using var host = h;
        await h.Vm.OpenPathAsync(h.OpenFake("샘플-도면.dwg", Sample.Doc(TextCaptureModel())));
        h.Localization.Set(lang);
        var vm = h.Vm.Drawing!.Edit.CreateTextDialogModel();
        vm.Content = "가상 도면 주석 ABC 123";
        vm.HeightText = "3.5";
        var window = new IdpDrawingTool.Desktop.Views.AddTextDialog(vm);
        window.Show();
        Harness.Pump();
        var dir = Environment.GetEnvironmentVariable("IDP_CAPTURE_DIR");
        for (var i = 0; i < 6; i++)
        {
            Harness.Pump();
            window.CaptureRenderedFrame()?.Dispose();
            await Task.Delay(20);
        }

        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
            using var frame = window.CaptureRenderedFrame()!;
            frame.Save(Path.Combine(dir, file));
        }

        Assert.True(window.Bounds.Height <= 620 && window.Bounds.Width <= 560, window.Bounds.ToString()); // 1024×680 창 안에 들어간다.
        window.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-217")]
    public async Task S4_Capture_AddTextPreview()
    {
        var h = Harness.Create();
        using var host = h;
        await h.Vm.OpenPathAsync(h.OpenFake("샘플-도면.dwg", Sample.Doc(TextCaptureModel())));
        var d = h.Vm.Drawing!;
        h.Dialogs.OnAddText = m =>
        {
            m.Content = "가상 도면 주석 ABC 123";
            m.HeightText = "6";
            m.AciText = "1";
            m.AngleText = "20";
            return m.TryConfirm();
        };
        h.Vm.StartEditCommand.Execute("Text");
        d.UpdateCursor(new Point2(15, 20));
        await SaveAsync(h, "S-4-add-text-preview.png");
        Assert.Equal(EditStage.TextPosition, d.Edit.Stage);
    }

    [AvaloniaTheory]
    [InlineData(AppLanguage.Ko, "S-14-symbol-ko.png")]
    [InlineData(AppLanguage.En, "S-14-symbol-en.png")]
    [Trait("AC", "AC-306")]
    [Trait("AC", "AC-287")]
    public async Task S14_Capture_SymbolWindow(AppLanguage lang, string file)
    {
        var h = Harness.Create();
        using var host = h;
        await h.Vm.OpenPathAsync(h.OpenFake("샘플-도면.dwg", Sample.Doc(TextCaptureModel())));
        h.Localization.Set(lang);
        var vm = h.Vm.Drawing!.Edit.CreateSymbolDialogModel();
        vm.SelectedItem = vm.Items.Single(i => i.Id == "WARN");
        vm.AngleText = "30";
        var window = new IdpDrawingTool.Desktop.Views.SymbolDialog(vm);
        window.Show();
        Harness.Pump();
        var dir = Environment.GetEnvironmentVariable("IDP_CAPTURE_DIR");
        for (var i = 0; i < 6; i++)
        {
            Harness.Pump();
            window.CaptureRenderedFrame()?.Dispose();
            await Task.Delay(20);
        }

        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
            using var frame = window.CaptureRenderedFrame()!;
            frame.Save(Path.Combine(dir, file));
        }

        Assert.True(window.Bounds.Height <= 620 && window.Bounds.Width <= 600, window.Bounds.ToString()); // 1024×680 창 안에 들어간다.
        window.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-288")]
    [Trait("AC", "AC-286")]
    public async Task S4_Capture_SymbolPlacing_English_1024x680()
    {
        var h = Harness.Create();
        using var host = h;
        h.Localization.Set(AppLanguage.En);
        h.Window.Width = 1024;
        h.Window.Height = 680;
        await h.Vm.OpenPathAsync(h.OpenFake("sample-drawing.dwg", Sample.Doc(TextCaptureModel())));
        var d = h.Vm.Drawing!;
        h.Dialogs.OnSymbol = m =>
        {
            m.SelectedItem = m.Items.Single(i => i.Id == "NORTH");
            m.ScaleText = "12";
            m.AngleText = "20";
            return m.TryConfirm();
        };
        h.Vm.StartEditCommand.Execute("Symbol");
        Harness.Pump();
        d.Edit.SubmitPoint(new Point2(20, 25));
        d.Edit.SubmitPoint(new Point2(60, 25));
        d.UpdateCursor(new Point2(40, 12));
        await SaveAsync(h, "S-4-symbol-placing-en.png");
        Assert.Equal(2, d.Model.ModelSpace.OfType<InsertEntity>().Count());
    }
}
