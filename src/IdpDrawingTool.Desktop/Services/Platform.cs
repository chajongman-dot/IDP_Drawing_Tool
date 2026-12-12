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
}
