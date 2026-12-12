using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace IdpDrawingTool.Desktop.Services;

/// <summary>로그 폴더 열기(탐색기). 시험은 가짜로 바꾼다.</summary>
public interface IFolderOpener
{
    void Open(string folder);
}

public sealed class ShellFolderOpener : IFolderOpener
{
    public void Open(string folder)
    {
        Directory.CreateDirectory(folder);
        Process.Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true });
    }
}

/// <summary>파일 열기 대화상자. 시험은 가짜로 바꾼다.</summary>
public interface IFileDialogService
{
    Task<string?> PickDrawingAsync();

    /// <summary>다른 이름으로 저장할 DWG 경로(확장자 없으면 호출자가 .dwg를 붙인다). 취소면 null.</summary>
    Task<string?> PickSaveDrawingAsync(string suggestedFileName, string? initialFolder);

    /// <summary>CSV 내보내기 경로. 취소면 null.</summary>
    Task<string?> PickSaveCsvAsync(string suggestedFileName);
}

public sealed class AvaloniaFileDialogService(Func<TopLevel?> owner) : IFileDialogService
{
    public async Task<string?> PickDrawingAsync()
    {
        if (owner() is not { } top)
        {
            return null;
        }

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("DWG") { Patterns = ["*.dwg", "*.DWG"] }],
        });
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    public async Task<string?> PickSaveDrawingAsync(string suggestedFileName, string? initialFolder)
    {
        if (owner() is not { } top)
        {
            return null;
        }

        var options = new FilePickerSaveOptions
        {
            Title = Strings.Get("save.saveAsDialog.title"),
            SuggestedFileName = suggestedFileName,
            DefaultExtension = "dwg",
            FileTypeChoices = [new FilePickerFileType("DWG") { Patterns = ["*.dwg", "*.DWG"] }],
            SuggestedStartLocation = initialFolder is null ? null : await top.StorageProvider.TryGetFolderFromPathAsync(initialFolder),
        };
        var file = await top.StorageProvider.SaveFilePickerAsync(options);
        return file?.TryGetLocalPath();
    }

    public async Task<string?> PickSaveCsvAsync(string suggestedFileName)
    {
        if (owner() is not { } top)
        {
            return null;
        }

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Strings.Get("save.csvDialog.title"),
            SuggestedFileName = suggestedFileName,
            DefaultExtension = "csv",
            FileTypeChoices = [new FilePickerFileType("CSV") { Patterns = ["*.csv"] }],
        });
        return file?.TryGetLocalPath();
    }
}
