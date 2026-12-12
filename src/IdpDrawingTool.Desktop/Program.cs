using Avalonia;

namespace IdpDrawingTool.Desktop;

internal static class Program
{
    // Avalonia 초기화 전에는 Avalonia API 를 쓰지 않는다(템플릿 규칙).
    [STAThread]
    public static void Main(string[] args) =>
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    // 디자이너와 Headless 테스트도 이 메서드를 쓴다.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
}
