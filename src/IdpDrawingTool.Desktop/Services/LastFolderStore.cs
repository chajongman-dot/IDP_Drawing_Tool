using System.Text.Json;

namespace IdpDrawingTool.Desktop.Services;

/// <summary>S-15가 마지막으로 쓴 폴더 하나(F-45, architecture 5.15). 폴더 경로만 저장하고 파일 이름·내용은 저장하지 않는다. 읽기·쓰기 실패는 조용히 넘긴다.</summary>
public interface ILastFolderStore
{
    string? Load();

    void Save(string folder);
}

public sealed class LastFolderStore(string file) : ILastFolderStore
{
    private sealed record Doc(string? Folder);

    public string? Load()
    {
        try
        {
            return File.Exists(file) ? JsonSerializer.Deserialize<Doc>(File.ReadAllText(file))?.Folder : null;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException)
        {
            return null;
        }
    }

    public void Save(string folder)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            var temp = file + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(new Doc(folder)));
            File.Move(temp, file, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or NotSupportedException or ArgumentException)
        {
            // 마지막 폴더는 편의 기능이다. 저장하지 못해도 열기·저장을 막지 않는다.
        }
    }
}
