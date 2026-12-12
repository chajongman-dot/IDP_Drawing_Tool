using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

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
        d.SetSnapEnabled(true, h.Vm.Settings);
        d.UpdateCursor(new Point2(60.2, 12));
        await SaveAsync(h, "S-4-editing.png");
        Assert.True(d.Edit.IsActive);
    }
}
