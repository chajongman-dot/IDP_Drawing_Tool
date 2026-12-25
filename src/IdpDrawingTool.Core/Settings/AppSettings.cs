namespace IdpDrawingTool.Core.Settings;

public enum Background { Black, White }

public sealed record FontMapping(string OriginalName, string ReplacementFamily);

public sealed record CompareDefaults
{
    public double Tolerance { get; init; } = AppSettings.DefaultTolerance;

    public bool GeometryOnly { get; init; }
}

public sealed record SnapDefaults
{
    public bool Enabled { get; init; } = true;

    public bool Endpoint { get; init; } = true;

    public bool Midpoint { get; init; } = true;

    public bool Center { get; init; } = true;

    public bool Intersection { get; init; } = true;

    public bool Quadrant { get; init; }

    public bool Perpendicular { get; init; }

    public bool Tangent { get; init; }
}

public sealed record WindowBounds(double X, double Y, double Width, double Height);

public sealed record PanelState(double Width, bool IsCollapsed = false);

public sealed record WindowLayout
{
    public WindowBounds? Bounds { get; init; }

    public bool IsMaximized { get; init; }

    public PanelState LayerPanel { get; init; } = new(AppSettings.DefaultLayerPanelWidth);

    public PanelState PropertyPanel { get; init; } = new(AppSettings.DefaultPropertyPanelWidth);

    public PanelState DiffListPanel { get; init; } = new(AppSettings.DefaultDiffListPanelWidth);

    public bool DiffDetailCollapsed { get; init; }
}

/// <summary>앱 설정(architecture 5.8). 파일 값은 사용자가 고칠 수 있는 입력이므로 <see cref="AppSettingsValidator"/>로 걸러 쓴다.</summary>
public sealed record AppSettings
{
    public const int CurrentSchemaVersion = 1;
    /// <summary>번들 한글 글꼴을 뜻하는 언어 중립 표지값(F-40: 화면에 보이는 한국어를 설정 파일에 저장하지 않는다). 화면에는 문구 키 font.bundled로 보인다.</summary>
    public const string DefaultFontName = "bundled";

    /// <summary>이전 판이 저장한 표지값. 읽을 때 <see cref="DefaultFontName"/>으로 인정한다(호환).</summary>
    public const string LegacyDefaultFontName = "<번들 한글 글꼴>";

    /// <summary>화면 언어 설정값(F-40, architecture 5.10.1).</summary>
    public const string LanguageKo = "ko";

    public const string LanguageEn = "en";

    public const double DefaultTolerance = 0.001;
    public const double MaxTolerance = 1000;
    public const double DefaultLayerPanelWidth = 240;
    public const double DefaultPropertyPanelWidth = 280;
    public const double DefaultDiffListPanelWidth = 380;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public IReadOnlyList<FontMapping> FontMappings { get; init; } = [];

    public string DefaultFont { get; init; } = DefaultFontName;

    public Background Background { get; init; } = Background.Black;

    public CompareDefaults Compare { get; init; } = new();

    public SnapDefaults Snap { get; init; } = new();

    /// <summary>직교 모드(F-52, AC-459). 이전 판 설정 파일에 없으면 꺼짐.</summary>
    public bool Ortho { get; init; }

    public WindowLayout Window { get; init; } = new();

    public string LogLevel { get; init; } = "Information";

    /// <summary>화면 언어(F-40). "ko" | "en". null이면 아직 고르지 않음(첫 실행은 OS 언어 규칙, 고르기 전에는 저장하지 않는다). 인식 못 하는 값은 null로 취급한다.</summary>
    public string? Language { get; init; }

    /// <summary>번들 한글 글꼴을 뜻하는 값인가(표지값 또는 이전 판 저장값).</summary>
    public static bool IsBundledFont(string? name) => name is DefaultFontName or LegacyDefaultFontName;

    /// <summary>"ko"/"en"(정확히 소문자)만 인식한다. 그 밖(null·빈 값·"fr"·"KO")은 null.</summary>
    public static string? NormalizeLanguage(string? value) => value is LanguageKo or LanguageEn ? value : null;
}

/// <summary>설정 저장소(%APPDATA%\IdpDrawingTool\settings.json). 읽기 실패·형식 오류는 기본값으로 시작하고 원본을 .invalid로 남긴다.</summary>
public interface ISettingsStore
{
    AppSettings Load();

    void Save(AppSettings settings);
}
