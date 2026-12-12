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
    public const string DefaultFontName = "<번들 한글 글꼴>";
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

    public WindowLayout Window { get; init; } = new();

    public string LogLevel { get; init; } = "Information";
}

/// <summary>설정 저장소(%APPDATA%\IdpDrawingTool\settings.json). 읽기 실패·형식 오류는 기본값으로 시작하고 원본을 .invalid로 남긴다.</summary>
public interface ISettingsStore
{
    AppSettings Load();

    void Save(AppSettings settings);
}
