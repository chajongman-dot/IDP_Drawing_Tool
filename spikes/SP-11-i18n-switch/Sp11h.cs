using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;

namespace IdpDrawingTool.Desktop.Tests;

public class Sp11H
{
    [AvaloniaFact]
    public async Task Step8_OpenMenuScreenshot()
    {
        var dir = Path.Combine(Directory.GetParent(Lab.ReportDir())!.Parent!.FullName, "docs", "spikes", "sp11-screenshots");
        Directory.CreateDirectory(dir);
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("샘플-브래킷.dwg", IdpDrawingTool.Desktop.Tests.Sample.Doc(IdpDrawingTool.Desktop.Tests.Sample.TwelveKinds())));
        var en = Lab.Overlay((k, v) => Pseudo.HangulCount(v) > 0 ? (RealEn.Map.TryGetValue(k, out var e) ? e : "·" + v) : null);
        var menu = Lab.ById<MenuItem>(h.Window, "S4.Menu.File")!;
        menu.Open();
        for (var i = 0; i < 4; i++)
        {
            Harness.Pump();
            h.Window.CaptureRenderedFrame()?.Dispose();
            await Task.Delay(20);
        }

        h.Window.CaptureRenderedFrame()!.Save(Path.Combine(dir, "menu-open-ko.png"));
        Lab.Switch(h, en, true);
        for (var i = 0; i < 4; i++)
        {
            Harness.Pump();
            h.Window.CaptureRenderedFrame()?.Dispose();
            await Task.Delay(20);
        }

        h.Window.CaptureRenderedFrame()!.Save(Path.Combine(dir, "menu-open-after-switch-en.png"));
        Lab.Switch(h, en, false);
        h.Dispose();
    }
}
