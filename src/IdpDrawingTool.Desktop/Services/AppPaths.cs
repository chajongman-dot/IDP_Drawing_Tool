namespace IdpDrawingTool.Desktop.Services;

/// <summary>설정·최근 파일 폴더와 로그 폴더(architecture 5.8, 8절). 시험은 임시 폴더를 넣는다.</summary>
public sealed record AppPaths(string SettingsDirectory, string LogDirectory)
{
    public string SettingsFile => Path.Combine(SettingsDirectory, "settings.json");

    public string RecentFile => Path.Combine(SettingsDirectory, "recent.json");

    public static AppPaths Default()
    {
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return new AppPaths(Path.Combine(roaming, "IdpDrawingTool"), Path.Combine(local, "IdpDrawingTool", "logs"));
    }

    public static AppPaths Under(string root) => new(Path.Combine(root, "settings"), Path.Combine(root, "logs"));
}
