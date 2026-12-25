using System.Reflection;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

public sealed record ShortcutRow(string Category, string Action, string Keys, string Area);

/// <summary>도움말·단축키·정보(S-11). 탭 3개: 표시 제한 안내(AC-14), 단축키(9.1), 정보(버전·고지·로그 폴더). 네트워크 링크 없음.</summary>
public sealed class HelpViewModel
{
    public HelpViewModel(int selectedTab = 0)
    {
        SelectedTab = selectedTab;
        var asm = typeof(HelpViewModel).Assembly;
        Version = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? asm.GetName().Version?.ToString(3) ?? string.Empty;
        BuildDate = TryBuildDate(asm);
        Shortcuts = [.. Enumerable.Range(1, 99)
            .Select(i => "shortcut." + i.ToString("00", System.Globalization.CultureInfo.InvariantCulture))
            .Select(Strings.Get)
            .Where(v => v.Contains('|', StringComparison.Ordinal))
            .Select(v => v.Split('|'))
            .Select(p => new ShortcutRow(p[0], p[1], p[2], p[3]))];
    }

    public int SelectedTab { get; }

    /// <summary>도움말 창의 [사용 설명서] 단추. 없으면 단추를 숨긴다.</summary>
    public Action? OpenManual { get; init; }

    public bool HasManual => OpenManual is not null;

    public string Version { get; }

    public string VersionText => Strings.Format("s11.appVersion", ("version", Version));

    public string BuildDate { get; }

    public string BuildDateText => string.IsNullOrEmpty(BuildDate) ? string.Empty : Strings.Format("s11.buildDate", ("date", BuildDate));

    public string DisplayLimits => Strings.Get("help.displayLimits");

    public string SupportedVersions => Strings.Get("help.supportedVersions");

    public string LineTypeNotice => Strings.Get("s11.lineTypeNotice");

    public string CompareScope => Strings.Get("help.compareScope");

    public IReadOnlyList<ShortcutRow> Shortcuts { get; }

    public string ThirdPartyTitle => Strings.Get("s11.thirdPartyTitle");

    public string ThirdPartyBody => Strings.Get("s11.thirdPartyBody");

    private static string TryBuildDate(Assembly asm)
    {
        try
        {
            return string.IsNullOrEmpty(asm.Location) ? string.Empty : File.GetLastWriteTime(asm.Location).ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }
}
