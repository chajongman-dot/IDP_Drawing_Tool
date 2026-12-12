using Avalonia;
using Avalonia.Headless;
using IdpDrawingTool.Desktop;

[assembly: AvaloniaTestApplication(typeof(IdpDrawingTool.Desktop.Tests.TestAppBuilder))]

namespace IdpDrawingTool.Desktop.Tests;

// Avalonia.Headless: 창을 띄우지 않고 UI 를 실행한다. Skia 를 켜 두어 화면 캡처(스크린샷)가 가능하다.
public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
