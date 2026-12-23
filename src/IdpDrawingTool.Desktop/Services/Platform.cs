using System.Diagnostics;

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
