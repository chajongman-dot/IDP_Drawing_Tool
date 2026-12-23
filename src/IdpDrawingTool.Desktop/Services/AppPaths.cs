namespace IdpDrawingTool.Desktop.Services;

/// <summary>설정·최근 파일 폴더와 로그 폴더(architecture 5.8, 8절). 시험은 임시 폴더를 넣는다.</summary>
public sealed record AppPaths(string SettingsDirectory, string LogDirectory)
{
    public string SettingsFile => Path.Combine(SettingsDirectory, "settings.json");

    public string RecentFile => Path.Combine(SettingsDirectory, "recent.json");

    /// <summary>내 심볼 라이브러리(F-44, architecture 5.14.4). 같은 폴더의 사용자 데이터라 손상돼도 지우지 않는다.</summary>
    public string SymbolsFile => Path.Combine(SettingsDirectory, "symbols.json");

    /// <summary>S-15 마지막 사용 폴더(F-45). 폴더 경로만 담는다. settings.json과 따로 두어 창 종료 때의 설정 저장이 덮어쓰지 않게 한다.</summary>
    public string LastFolderFile => Path.Combine(SettingsDirectory, "lastfolder.json");

    public static AppPaths Default()
    {
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return new AppPaths(Path.Combine(roaming, "IdpDrawingTool"), Path.Combine(local, "IdpDrawingTool", "logs"));
    }

    public static AppPaths Under(string root) => new(Path.Combine(root, "settings"), Path.Combine(root, "logs"));
}
