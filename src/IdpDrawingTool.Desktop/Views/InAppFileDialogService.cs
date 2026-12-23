using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>
/// IFileDialogService의 앱 자체 창 구현(F-45, architecture 5.15). Windows 기본 선택창(StorageProvider)은 호출하지 않는다.
/// 시작 폴더는 호출자가 준 폴더 → 마지막 폴더 → 문서 폴더 → 드라이브 목록 순이고, 선택 성공 시 그 폴더를 기억한다.
/// 로그에는 파일 경로를 남기지 않는다.
/// </summary>
public sealed class InAppFileDialogService(Func<Window?> owner, ILastFolderStore lastFolder) : IFileDialogService
{
    public Task<string?> PickDrawingAsync() => ShowAsync(FileDialogMode.Open, ".dwg", string.Empty, null);

    public Task<string?> PickSaveDrawingAsync(string suggestedFileName, string? initialFolder) =>
        ShowAsync(FileDialogMode.Save, ".dwg", suggestedFileName, initialFolder);

    public Task<string?> PickSaveCsvAsync(string suggestedFileName) => ShowAsync(FileDialogMode.Save, ".csv", suggestedFileName, null);

    private async Task<string?> ShowAsync(FileDialogMode mode, string extension, string suggested, string? preferredFolder)
    {
        var model = new FileDialogViewModel(mode, extension, suggested);
        var window = new FileDialogWindow(model);
        _ = model.InitializeAsync([preferredFolder, lastFolder.Load(), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)]);
        if (TopWindow() is { } parent)
        {
            await window.ShowDialog(parent);
        }
        else
        {
            var tcs = new TaskCompletionSource();
            window.Closed += (_, _) => tcs.TrySetResult();
            window.Show();
            await tcs.Task;
        }

        if (model.ResultPath is { } path)
        {
            if (Path.GetDirectoryName(path) is { Length: > 0 } folder)
            {
                lastFolder.Save(folder);
            }

            return path;
        }

        return null;
    }

    /// <summary>가장 위에 떠 있는 창(비교 설정 같은 모달 위에서도 열려야 한다). 진행 창은 모달이 아니라 제외한다.</summary>
    private Window? TopWindow()
    {
        if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime life
            && life.Windows.LastOrDefault(w => w.IsVisible && w is not ProgressDialog && w is not FileDialogWindow) is { } top)
        {
            return top;
        }

        return owner();
    }
}
