using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

// devops 1차 골격 확인용: Headless 환경에서 창 생성과 렌더링(캡처)이 되는지만 본다.
public class SkeletonTests
{
    [AvaloniaFact]
    public void Main_window_opens_headless_and_renders_a_frame()
    {
        var window = new MainWindow();
        window.Show();

        using var frame = window.CaptureRenderedFrame();

        Assert.Equal("도면 도구", window.Title);
        Assert.NotNull(frame);
        window.Close();
    }
}
