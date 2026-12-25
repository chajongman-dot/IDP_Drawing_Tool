using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>대체 글꼴 후보(설치 글꼴·번들 글꼴). 파일 경로 입력은 없다(architecture 5.8).</summary>
public sealed class FontChoice(string value, LocalizedText label) : ViewModelBase
{
    public string Value { get; } = value;

    /// <summary>키+인자로 쥐어 언어가 바뀌면 닫힌 선택 상자 글자도 새 언어로 다시 그려진다(architecture 5.10.2 지점 3).</summary>
    public string Label => label.ToString();
}

public sealed partial class FontMappingRow : ObservableObject
{
    [ObservableProperty]
    private string _source = string.Empty;

    [ObservableProperty]
    private string _target = AppSettings.DefaultFontName;

    [ObservableProperty]
    private string? _error;
}

/// <summary>
/// 설정 화면(S-8). <c>[확인]</c>을 눌러야 저장하고 <c>[취소]</c>는 버린다. 필드는 <see cref="AppSettings"/>와 1:1:
/// 글꼴 매핑·기본 글꼴, 배경, 비교 기본값, 시작 시 스냅. 최근 파일 지우기는 설정 확인·취소와 무관하게 즉시 처리한다.
/// </summary>
public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly AppSettings _initial;

    public SettingsViewModel(AppSettings settings, IReadOnlyList<string> installedFonts, Func<Task> clearRecent, string? prefillFont = null, LocalizationService? localization = null)
    {
        Localization = localization;
        _initial = settings;
        _background = settings.Background;
        _tolerance = settings.Compare.Tolerance.ToString("0.##########", CultureInfo.InvariantCulture);
        _geometryOnly = settings.Compare.GeometryOnly;
        _snapEnabled = settings.Snap.Enabled;
        _snapEndpoint = settings.Snap.Endpoint;
        _snapMidpoint = settings.Snap.Midpoint;
        _snapCenter = settings.Snap.Center;
        _snapIntersection = settings.Snap.Intersection;
        _snapQuadrant = settings.Snap.Quadrant;
        _snapPerpendicular = settings.Snap.Perpendicular;
        _snapTangent = settings.Snap.Tangent;
        _ortho = settings.Ortho;
        _defaultFont = AppSettings.IsBundledFont(settings.DefaultFont) ? AppSettings.DefaultFontName : settings.DefaultFont;
        FontChoices = [new FontChoice(AppSettings.DefaultFontName, LocalizedText.Of("font.bundled")), .. installedFonts.Select(f => new FontChoice(f, LocalizedText.Literal(f)))];
        foreach (var m in settings.FontMappings)
        {
            Mappings.Add(new FontMappingRow { Source = m.OriginalName, Target = AppSettings.IsBundledFont(m.ReplacementFamily) ? AppSettings.DefaultFontName : m.ReplacementFamily });
        }

        ClearRecentAction = clearRecent;
        if (!string.IsNullOrEmpty(prefillFont))
        {
            Mappings.Add(new FontMappingRow { Source = prefillFont });
            SelectedCategory = 0;
        }
    }

    public IReadOnlyList<FontChoice> FontChoices { get; }

    /// <summary>화면 언어(F-40). null이면 언어 항목은 있지만 바꿔도 아무 일도 없다(시험에서 서비스 없이 만든 경우).</summary>
    public LocalizationService? Localization { get; }

    /// <summary>S-8 "화면 언어" 항목. [확인]·[취소]와 무관하게 고르는 즉시 적용·저장한다(5.10.4). 상단 컨트롤과 한 상태를 본다.</summary>
    public bool IsKorean
    {
        get => Localization?.Current == AppLanguage.Ko;
        set
        {
            if (value)
            {
                Localization?.Set(AppLanguage.Ko);
            }
        }
    }

    public bool IsEnglish
    {
        get => Localization?.Current == AppLanguage.En;
        set
        {
            if (value)
            {
                Localization?.Set(AppLanguage.En);
            }
        }
    }

    public ObservableCollection<FontMappingRow> Mappings { get; } = [];

    public Func<Task> ClearRecentAction { get; }

    public bool HasNoMappings => Mappings.Count == 0;

    [ObservableProperty]
    private int _selectedCategory;

    [ObservableProperty]
    private string _defaultFont;

    [ObservableProperty]
    private Background _background;

    [ObservableProperty]
    private string _tolerance;

    [ObservableProperty]
    private string? _toleranceError;

    [ObservableProperty]
    private bool _geometryOnly;

    [ObservableProperty]
    private bool _snapEnabled;

    [ObservableProperty]
    private bool _snapEndpoint;

    [ObservableProperty]
    private bool _snapMidpoint;

    [ObservableProperty]
    private bool _snapCenter;

    [ObservableProperty]
    private bool _snapIntersection;

    [ObservableProperty]
    private bool _snapQuadrant;

    [ObservableProperty]
    private bool _snapPerpendicular;

    [ObservableProperty]
    private bool _snapTangent;

    [ObservableProperty]
    private bool _ortho;

    public bool IsBlack
    {
        get => Background == Background.Black;
        set
        {
            if (value)
            {
                Background = Background.Black;
            }
        }
    }

    public bool IsWhite
    {
        get => Background == Background.White;
        set
        {
            if (value)
            {
                Background = Background.White;
            }
        }
    }

    public bool Accepted { get; set; }

    partial void OnBackgroundChanged(Background value)
    {
        OnPropertyChanged(nameof(IsBlack));
        OnPropertyChanged(nameof(IsWhite));
    }

    [RelayCommand]
    private void AddMapping()
    {
        Mappings.Add(new FontMappingRow());
        OnPropertyChanged(nameof(HasNoMappings));
    }

    [RelayCommand]
    private void RemoveMapping(FontMappingRow? row)
    {
        if (row is not null)
        {
            Mappings.Remove(row);
            OnPropertyChanged(nameof(HasNoMappings));
        }
    }

    /// <summary>모든 입력을 확정 검증한다(6절). 오류가 있으면 각 행·허용 오차에 문구를 두고 false.</summary>
    public bool Validate()
    {
        var ok = true;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in Mappings)
        {
            var name = row.Source.Trim();
            row.Error = null;
            if (name.Length == 0 || name.Length > 255)
            {
                row.Error = Strings.Get("s8.fontErrEmpty");
            }
            else if (name.Contains('\\', StringComparison.Ordinal) || name.Contains('/', StringComparison.Ordinal))
            {
                row.Error = Strings.Get("s8.fontErrPath");
            }
            else if (!seen.Add(FontKey(name)))
            {
                row.Error = Strings.Get("s8.fontErrDup");
            }
            else if (string.IsNullOrWhiteSpace(row.Target))
            {
                row.Error = Strings.Get("s8.fontErrTarget");
            }

            ok &= row.Error is null;
        }

        ToleranceError = null;
        if (!ToleranceIsValid(Tolerance, out _))
        {
            ToleranceError = Strings.Get("s5.toleranceError");
            ok = false;
        }

        return ok;
    }

    /// <summary>현재 입력으로 새 설정을 만든다(창 배치 등 화면 없는 필드는 그대로).</summary>
    public AppSettings Build(AppSettings current)
    {
        _ = ToleranceIsValid(Tolerance, out var tol);
        return current with
        {
            FontMappings = [.. Mappings.Select(m => new FontMapping(m.Source.Trim(), m.Target))],
            DefaultFont = DefaultFont,
            Background = Background,
            Compare = new CompareDefaults { Tolerance = tol, GeometryOnly = GeometryOnly },
            Ortho = Ortho,
            Snap = new SnapDefaults
            {
                Enabled = SnapEnabled,
                Endpoint = SnapEndpoint,
                Midpoint = SnapMidpoint,
                Center = SnapCenter,
                Intersection = SnapIntersection,
                Quadrant = SnapQuadrant,
                Perpendicular = SnapPerpendicular,
                Tangent = SnapTangent,
            },
        };
    }

    public AppSettings Initial => _initial;

    /// <summary>글꼴 이름 중복 비교 키: 확장자(.shx 등)는 있어도 없어도 같은 이름으로 본다(ui-guide 6절).</summary>
    private static string FontKey(string name)
    {
        var dot = name.LastIndexOf('.');
        return dot > 0 ? name[..dot] : name;
    }

    /// <summary>허용 오차 입력 검증(S-5·S-8 공통): 숫자, 0 초과 1000 이하, 소수 자릿수 최대 10.</summary>
    public static bool ToleranceIsValid(string? text, out double value)
    {
        value = 0;
        var t = (text ?? string.Empty).Trim();
        if (!double.TryParse(t, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value) || !double.IsFinite(value) || value <= 0 || value > AppSettings.MaxTolerance)
        {
            return false;
        }

        var dot = t.IndexOf('.', StringComparison.Ordinal);
        return dot < 0 || t.Length - dot - 1 <= 10;
    }
}
