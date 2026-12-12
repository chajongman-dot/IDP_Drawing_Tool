namespace IdpDrawingTool.Desktop.Services;

/// <summary>로그에 남겨도 되는 값으로 바꾼다(architecture 8절): 경로는 파일 이름만, 문자 내용·좌표는 남기지 않는다.</summary>
public static class SafeLog
{
    public static string FileName(string? path) => string.IsNullOrEmpty(path) ? string.Empty : Path.GetFileName(path);
}
