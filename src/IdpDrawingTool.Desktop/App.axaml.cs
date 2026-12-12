using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using IdpDrawingTool.Desktop.Composition;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;

namespace IdpDrawingTool.Desktop;

public partial class App : Application
{
    private ServiceProvider? _services;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        // Headless 시험은 데스크톱 수명 주기가 없어 이 블록을 건너뛴다(시험이 가짜 서비스로 직접 창을 만든다).
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _services = AppComposition.Build(AppPaths.Default());
            var window = new MainWindow(_services.GetRequiredService<MainWindowViewModel>());
            _services.GetRequiredService<MainWindowAccessor>().Window = window;
            new GlobalErrorHandler(_services.GetRequiredService<Serilog.ILogger>(), _services.GetRequiredService<IDialogService>()).Install();
            desktop.MainWindow = window;
            desktop.Exit += (_, _) => _services.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
