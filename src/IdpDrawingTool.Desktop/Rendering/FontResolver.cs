using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Rendering;

public enum FontSource { Mapped, Default, TrueType }

public sealed record ResolvedFont(string Family, FontSource Source);

public sealed record FontReportRow(string StyleName, string OriginalFont, ResolvedFont Resolved)
{
    public string ResultText => Services.Strings.Get(Resolved.Source switch
    {
        FontSource.Mapped => "label.font.mapped",
        FontSource.Default => "label.font.default",
        _ => "label.font.truetype",
    });
}

/// <summary>
/// 글꼴 대체(architecture 5.9): 매핑 표 → 기본 대체 글꼴. SHX 도형은 그리지 않는다.
/// 번들 한글 글꼴 파일은 SP-4 뒤에 정해지므로(<c>[가정]</c>) 지금은 이 PC에 설치된 한글 지원 글꼴로 대신한다.
/// </summary>
public sealed class FontResolver
{
    private static readonly string[] HangulCandidates =
        ["맑은 고딕", "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR", "NanumGothic"];

    private readonly Dictionary<string, string> _mappings;
    private readonly string _defaultSetting;
    private readonly Func<string, bool> _isInstalled;
    private readonly Lazy<string> _bundledStandIn;

    public FontResolver(AppSettings settings, Func<string, bool>? isInstalled = null, string? bundledStandIn = null)
    {
        _defaultSetting = settings.DefaultFont;
        _mappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in settings.FontMappings)
        {
            _mappings[NormalizeName(m.OriginalName)] = m.ReplacementFamily;
        }

        _isInstalled = isInstalled ?? SystemFonts.IsInstalled;
        _bundledStandIn = new Lazy<string>(() => bundledStandIn ?? FindHangulFamily());
    }

    /// <summary>"원래 글꼴 이름" 비교 키: 경로·확장자 없이 이름만, 대소문자 무시.</summary>
    public static string NormalizeName(string name)
    {
        var n = Path.GetFileName(name.Replace('\\', '/'));
        var dot = n.LastIndexOf('.');
        return dot > 0 ? n[..dot] : n;
    }

    public ResolvedFont Resolve(TextStyle? style)
    {
        if (style is null)
        {
            return DefaultFont();
        }

        if (!string.IsNullOrWhiteSpace(style.TrueTypeFamily))
        {
            return _isInstalled(style.TrueTypeFamily) ? new ResolvedFont(style.TrueTypeFamily, FontSource.TrueType) : DefaultFont();
        }

        var file = style.FontFile;
        if (!string.IsNullOrWhiteSpace(file) && _mappings.TryGetValue(NormalizeName(file), out var family))
        {
            return new ResolvedFont(Concrete(family), FontSource.Mapped);
        }

        return DefaultFont();
    }

    public IReadOnlyList<FontReportRow> Report(DrawingModel model)
    {
        var rows = model.TextStyles.Values
            .Select(s => new FontReportRow(s.Name, s.TrueTypeFamily ?? s.FontFile ?? string.Empty, Resolve(s)))
            .ToList();
        return rows
            .OrderBy(r => r.Resolved.Source switch { FontSource.Default => 0, FontSource.Mapped => 1, _ => 2 })
            .ThenBy(r => r.StyleName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private ResolvedFont DefaultFont() => new(Concrete(_defaultSetting), FontSource.Default);

    private string Concrete(string family) =>
        family == AppSettings.DefaultFontName || !_isInstalled(family) ? _bundledStandIn.Value : family;

    private string FindHangulFamily()
    {
        foreach (var c in HangulCandidates)
        {
            if (_isInstalled(c))
            {
                return c;
            }
        }

        using var tf = SKFontManager.Default.MatchCharacter('한');
        return tf?.FamilyName ?? SKTypeface.Default.FamilyName;
    }
}

public static class SystemFonts
{
    private static readonly Lazy<HashSet<string>> Families =
        new(() => new HashSet<string>(SKFontManager.Default.FontFamilies, StringComparer.OrdinalIgnoreCase));

    public static bool IsInstalled(string family) => Families.Value.Contains(family);

    /// <summary>이 PC에 설치된 글꼴 패밀리 이름(설정 S-8의 대체 글꼴 후보).</summary>
    public static IReadOnlyList<string> InstalledFamilies() => [.. Families.Value.OrderBy(f => f, StringComparer.CurrentCultureIgnoreCase)];
}

/// <summary>글꼴 패밀리 → SKTypeface 캐시.</summary>
public static class TypefaceCache
{
    private static readonly Dictionary<string, SKTypeface> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static SKTypeface Get(string family)
    {
        lock (Cache)
        {
            if (!Cache.TryGetValue(family, out var tf))
            {
                tf = SKTypeface.FromFamilyName(family) ?? SKTypeface.Default;
                Cache[family] = tf;
            }

            return tf;
        }
    }
}
