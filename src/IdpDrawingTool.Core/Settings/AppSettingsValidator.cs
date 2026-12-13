namespace IdpDrawingTool.Core.Settings;

/// <summary>연결된 화면의 작업 영역(DIP).</summary>
public sealed record WorkArea(double X, double Y, double Width, double Height);

/// <summary>설정 복원 시 검증(architecture 5.8). 잘못된 필드만 기본값으로 되돌리고 나머지는 유지한다.</summary>
public static class AppSettingsValidator
{
    public const double MinWindowWidth = 1024;
    public const double MinWindowHeight = 680;

    private static readonly string[] AllowedLogLevels = ["Information", "Debug"];
    private static readonly string[] FontFileExtensions = [".ttf", ".otf", ".ttc", ".otc", ".fon", ".shx", ".woff", ".woff2"];

    /// <summary>미래 <c>SchemaVersion</c>(또는 0 이하)이면 false. 호출 쪽이 기본값으로 시작하고 원본을 .invalid로 남긴다.</summary>
    public static bool IsSupportedSchema(int schemaVersion) => schemaVersion is >= 1 and <= AppSettings.CurrentSchemaVersion;

    public static AppSettings Sanitize(AppSettings settings, IReadOnlyList<WorkArea> screens)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(screens);
        var d = new AppSettings();
        var w = settings.Window ?? d.Window;
        var c = settings.Compare ?? d.Compare;
        return settings with
        {
            FontMappings = (settings.FontMappings ?? []).Where(IsValidMapping).Select(NormalizeMapping).ToArray(),
            DefaultFont = AppSettings.IsBundledFont(settings.DefaultFont) ? AppSettings.DefaultFontName : IsValidFamily(settings.DefaultFont) ? settings.DefaultFont : d.DefaultFont,
            Background = Enum.IsDefined(settings.Background) ? settings.Background : d.Background,
            Compare = new CompareDefaults
            {
                Tolerance = IsValidTolerance(c.Tolerance) ? c.Tolerance : AppSettings.DefaultTolerance,
                GeometryOnly = c.GeometryOnly,
            },
            Snap = settings.Snap ?? d.Snap,
            Window = w with
            {
                Bounds = SanitizeBounds(w.Bounds, screens),
                LayerPanel = Panel(w.LayerPanel, AppSettings.DefaultLayerPanelWidth, 200, 400),
                PropertyPanel = Panel(w.PropertyPanel, AppSettings.DefaultPropertyPanelWidth, 240, 420),
                DiffListPanel = Panel(w.DiffListPanel, AppSettings.DefaultDiffListPanelWidth, 320, 560),
            },
            LogLevel = AllowedLogLevels.Contains(settings.LogLevel) ? settings.LogLevel : d.LogLevel,
            Language = AppSettings.NormalizeLanguage(settings.Language),
        };
    }

    public static bool IsValidTolerance(double value) => double.IsFinite(value) && value > 0 && value <= AppSettings.MaxTolerance;

    private static FontMapping NormalizeMapping(FontMapping m) =>
        AppSettings.IsBundledFont(m.ReplacementFamily) ? m with { ReplacementFamily = AppSettings.DefaultFontName } : m;

    private static bool IsValidMapping(FontMapping? m) =>
        m is not null && !string.IsNullOrWhiteSpace(m.OriginalName) && IsValidFamily(m.ReplacementFamily);

    /// <summary>설치된 글꼴 패밀리 이름 또는 번들 글꼴 이름만 허용한다. 파일 경로·글꼴 파일 이름은 받지 않는다(7절).</summary>
    private static bool IsValidFamily(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.AsSpan().IndexOfAny('/', '\\', ':') >= 0)
        {
            return false;
        }

        return !FontFileExtensions.Any(e => name.EndsWith(e, StringComparison.OrdinalIgnoreCase));
    }

    private static PanelState Panel(PanelState? p, double defaultWidth, double min, double max)
    {
        if (p is null || !double.IsFinite(p.Width) || p.Width <= 0)
        {
            return new PanelState(defaultWidth, p?.IsCollapsed ?? false);
        }

        return p with { Width = Math.Clamp(p.Width, min, max) };
    }

    private static WindowBounds? SanitizeBounds(WindowBounds? b, IReadOnlyList<WorkArea> screens)
    {
        if (b is null
            || !double.IsFinite(b.X) || !double.IsFinite(b.Y)
            || !double.IsFinite(b.Width) || !double.IsFinite(b.Height)
            || b.Width <= 0 || b.Height <= 0)
        {
            return null;
        }

        var visible = screens.Any(s =>
            b.X < s.X + s.Width && b.X + b.Width > s.X && b.Y < s.Y + s.Height && b.Y + b.Height > s.Y);
        return visible
            ? b with { Width = Math.Max(b.Width, MinWindowWidth), Height = Math.Max(b.Height, MinWindowHeight) }
            : null;
    }
}
