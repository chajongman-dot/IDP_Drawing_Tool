using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Core.Symbols;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Dwg;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Core;

namespace IdpDrawingTool.Desktop.Composition;

/// <summary>OS 표시 언어(첫 실행 언어 규칙의 입력). 프로세스 문화권은 바꾸지 않고 시험은 ko-KR·en-US를 주입한다.</summary>
public sealed record UiCulture(System.Globalization.CultureInfo Culture);

/// <summary>주 창이 들어갈 자리. 대화상자·파일 선택기가 소유 창을 찾는 데 쓴다.</summary>
public sealed class MainWindowAccessor
{
    public Avalonia.Controls.Window? Window { get; set; }
}

/// <summary>
/// DI 구성(architecture 3.1). 이 곳에서만 Dwg 어댑터를 참조한다. 시험은 <paramref name="overrides"/>로 가짜를 끼운다
/// (파일 서비스 지연·실패, 파일 대화상자, 시계, 임시 설정 폴더).
/// </summary>
public static class AppComposition
{
    public static ServiceProvider Build(AppPaths paths, Action<IServiceCollection>? overrides = null)
    {
        var levelSwitch = new LoggingLevelSwitch();
        var log = LogSetup.Create(paths, levelSwitch);
        var store = new JsonSettingsStore(paths.SettingsFile, log);
        var settings = store.Load();
        levelSwitch.MinimumLevel = LogLevels.From(settings.LogLevel);

        var services = new ServiceCollection();
        services.AddSingleton(paths);
        // 인스턴스를 그대로 넘기면 컨테이너가 닫지 않는다. 팩터리로 넘겨 종료 때 로그 파일을 닫게 한다.
        services.AddSingleton<ILogger>(_ => log);
        services.AddSingleton<ISettingsStore>(store);
        services.AddSingleton(new StartupInfo(settings, store.ResetOccurred));
        services.AddSingleton(new UiCulture(System.Globalization.CultureInfo.CurrentUICulture));
        services.AddSingleton(sp => new LocalizationService(
            sp.GetRequiredService<ISettingsStore>(), sp.GetRequiredService<StartupInfo>(), sp.GetRequiredService<UiCulture>().Culture, sp.GetRequiredService<ILogger>()));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(ViewModels.DrawModeMemory.Shared);
        services.AddSingleton<IRecentFilesStore>(sp => new RecentFilesStore(paths.RecentFile, sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton<ISymbolLibraryStore>(sp => new JsonSymbolLibraryStore(paths.SymbolsFile, sp.GetRequiredService<ILogger>(), sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IDrawingFileService, AcadDrawingFileService>();
        services.AddSingleton<IFolderOpener, ShellFolderOpener>();
        services.AddSingleton<IManualOpener, ShellManualOpener>();
        services.AddSingleton(ManualLocation.Default);
        services.AddSingleton<MainWindowAccessor>();
        services.AddSingleton<ILastFolderStore>(new LastFolderStore(paths.LastFolderFile));
        services.AddSingleton<IFileDialogService>(sp => new Views.InAppFileDialogService(
            () => sp.GetRequiredService<MainWindowAccessor>().Window, sp.GetRequiredService<ILastFolderStore>()));
        services.AddSingleton<IDialogService>(sp => new Views.DialogService(
            () => sp.GetRequiredService<MainWindowAccessor>().Window, sp.GetRequiredService<IFolderOpener>(), paths));
        services.AddSingleton<IMemoryBudget>(new MemoryBudget());
        services.AddSingleton<MainWindowViewModel>();
        overrides?.Invoke(services);
        return services.BuildServiceProvider();
    }
}
