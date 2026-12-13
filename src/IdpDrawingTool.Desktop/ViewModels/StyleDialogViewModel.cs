using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary><c>ChangeColorLinetypeCommand</c> 실행 결과(창이 거절 코드를 문구로 바꾸고, 호스트가 상태 표시줄 안내를 만든다).</summary>
public sealed record StyleApplyResult(ErrorCode? Error, int Changed, int SkippedLocked, IReadOnlyDictionary<string, int> SkippedUnsupported)
{
    public bool IsSuccess => Error is null;
}

/// <summary>선종류 목록 한 줄. <see cref="Name"/>이 Core가 쓰는 이름(<c>AvailableLinetypes()</c> 표기)이다.</summary>
public sealed record LinetypeItem(string Name, string Display)
{
    public string AutomationId => "S12.Style.Linetype.Item." + Name;
}

/// <summary>ACI 팔레트 한 칸(14×14 견본). 7번은 반 흰색·반 검정(배경에 따라 바뀜을 알림).</summary>
public sealed record PaletteItem(int Aci, IBrush Left, IBrush Right, string Name, string IdPrefix = "S12.Style.Color.Palette.Item.")
{
    public string AutomationId => IdPrefix + Aci.ToString(CultureInfo.InvariantCulture);
}

/// <summary>
/// 색·선종류 창(S-12, F-33, AC-148~AC-160). 색·선종류를 각각 "변경 안 함/지정"으로 고르고, [적용]이면 명령 하나를 실행한다.
/// 실행은 호스트가 준 <c>execute</c> 대리자가 한다(실패하면 창은 열린 채 <see cref="ErrorText"/>에 문구).
/// </summary>
public sealed partial class StyleDialogViewModel : ViewModelBase
{
    private static readonly Regex Digits = new("^[0-9]{1,6}$", RegexOptions.CultureInvariant);

    private readonly Func<int?, string?, StyleApplyResult> _execute;
    private readonly bool _supportsDimension;

    public StyleDialogViewModel(DrawingModel model, IReadOnlyCollection<Handle> selection, Func<int?, string?, StyleApplyResult> execute, bool styleSupportsDimension = true)
    {
        _execute = execute;
        _supportsDimension = styleSupportsDimension;
        var entities = selection.Select(model.Find).OfType<Entity>().ToList();
        Count = entities.Count;

        SelectionText = Strings.Format(
            "dlg.style.selection",
            ("n", Count),
            ("kinds", string.Join(
                Strings.Get("prop.kindSeparator"),
                entities.GroupBy(e => e.Kind).OrderByDescending(g => g.Count())
                    .Select(g => Strings.Format("prop.kindCount", ("kind", PropertyPanelViewModel.KindName(g.Key)), ("n", g.Count()))))));

        TrueColorCount = entities.Count(e => e.Color.Kind == ColorKind.TrueColor);
        DimCount = entities.Count(e => e.Kind == EntityKind.Dimension);
        NoApplicableTarget = !styleSupportsDimension && entities.Count > 0 && entities.All(e => e.Kind == EntityKind.Dimension);
        ColorCurrent = Strings.Format("dlg.style.current", ("value", DescribeColors(entities.Select(e => e.Color).ToList())));
        LinetypeCurrent = Strings.Format("dlg.style.current", ("value", DescribeLinetypes(entities.Select(e => e.Linetype).ToList())));

        var all = model.AvailableLinetypes();
        var head = all.Take(3).ToList();
        var rest = all.Skip(3).OrderBy(n => n, NaturalComparer.Instance);
        Linetypes = [.. head.Concat(rest).Select(n => new LinetypeItem(n, LinetypeDisplay(n)))];

        PaletteTop = Enumerable.Range(1, 9).Select(MakePaletteItem).ToList();
        PaletteMain = Enumerable.Range(10, 240).Select(MakePaletteItem).ToList();
        PaletteBottom = Enumerable.Range(250, 6).Select(MakePaletteItem).ToList();
    }

    /// <summary>대상 객체 수와 선택 요약 줄.</summary>
    public int Count { get; }

    public string SelectionText { get; }

    public string ColorCurrent { get; }

    public string LinetypeCurrent { get; }

    public int TrueColorCount { get; }

    public int DimCount { get; }

    public bool HasTrueColor => TrueColorCount > 0;

    public string TrueColorNote => Strings.Format("dlg.style.trueColorNote", ("n", TrueColorCount));

    public bool HasDimension => DimCount > 0;

    /// <summary><c>StyleSupportsDimension</c>이 true면 치수 도형 안내, false면 제외 안내.</summary>
    public string DimNote => Strings.Format(_supportsDimension ? "dlg.style.dimNote" : "dlg.style.dimExcluded", ("n", DimCount));

    /// <summary>치수 제외 상태에서 선택이 치수뿐이라 바꿀 객체가 없다.</summary>
    public bool NoApplicableTarget { get; }

    public IReadOnlyList<LinetypeItem> Linetypes { get; }

    public IReadOnlyList<PaletteItem> PaletteTop { get; }

    public IReadOnlyList<PaletteItem> PaletteMain { get; }

    public IReadOnlyList<PaletteItem> PaletteBottom { get; }

    /// <summary>[적용]을 눌러 성공했는가.</summary>
    public bool Applied { get; private set; }

    public StyleApplyResult? Result { get; private set; }

    /// <summary>실제로 요청한 값(상태 표시줄 안내를 고르는 데 쓴다). 지정하지 않은 쪽은 null.</summary>
    public int? RequestedColor { get; private set; }

    public string? RequestedLinetype { get; private set; }

    // ---- 색 -------------------------------------------------------------------------

    [ObservableProperty]
    private bool _isColorSet;

    [ObservableProperty]
    private string _aciText = string.Empty;

    [ObservableProperty]
    private string? _colorError;

    [ObservableProperty]
    private IBrush? _swatchLeft;

    [ObservableProperty]
    private IBrush? _swatchRight;

    [ObservableProperty]
    private string _swatchName = string.Empty;

    [ObservableProperty]
    private bool _isPaletteOpen;

    public bool IsColorNoChange
    {
        get => !IsColorSet;
        set => IsColorSet = !value;
    }

    /// <summary>트루컬러 경고 줄: 색 "지정"이면 강조(굵게·경고색), 아니면 흐리게.</summary>
    public bool TrueColorNoteEmphasis => IsColorSet;

    partial void OnIsColorSetChanged(bool value)
    {
        OnPropertyChanged(nameof(IsColorNoChange));
        OnPropertyChanged(nameof(TrueColorNoteEmphasis));
        Touched();
    }

    partial void OnAciTextChanged(string value)
    {
        IsColorSet = true; // 값을 건드리면 자동으로 "지정".
        ColorError = null;
        UpdateSwatch(value);
        Touched();
    }

    /// <summary>BYLAYER 단추 = 256.</summary>
    public void SetByLayer()
    {
        AciText = "256";
        IsColorSet = true;
    }

    /// <summary>BYBLOCK 단추 = 0.</summary>
    public void SetByBlock()
    {
        AciText = "0";
        IsColorSet = true;
    }

    /// <summary>팔레트 칸 선택: 번호를 채우고 팝업을 닫는다.</summary>
    public void PickPalette(int aci)
    {
        AciText = aci.ToString(CultureInfo.InvariantCulture);
        IsColorSet = true;
        IsPaletteOpen = false;
    }

    public void TogglePalette() => IsPaletteOpen = !IsPaletteOpen;

    /// <summary>색 입력 확정(포커스 이탈): "지정"일 때만 검사한다.</summary>
    public bool ValidateColor()
    {
        if (!IsColorSet)
        {
            ColorError = null;
            return true;
        }

        ColorError = ParseAci(AciText, out _) is { } key ? Strings.Get(key) : null;
        return ColorError is null;
    }

    /// <summary>ACI 번호 해석. 오류면 문구 키, 성공이면 null(0~256 정수만).</summary>
    internal static string? ParseAci(string? text, out int aci)
    {
        aci = 0;
        var t = (text ?? string.Empty).Trim();
        if (t.Length == 0)
        {
            return "err.aciRequired";
        }

        return Digits.IsMatch(t) && int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out aci) && aci <= 256 ? null : "err.InvalidArgument.aci";
    }

    private void UpdateSwatch(string text)
    {
        if (ParseAci(text, out var aci) is not null)
        {
            SwatchLeft = SwatchRight = null;
            SwatchName = string.Empty;
            return;
        }

        (SwatchLeft, SwatchRight) = Brushes(aci);
        SwatchName = aci switch
        {
            0 => Strings.Get("dlg.style.byBlock"),
            256 => Strings.Get("dlg.style.byLayer"),
            _ => AciLabel(aci, named: true),
        };
    }

    internal static (IBrush, IBrush) Brushes(int aci)
    {
        if (aci is 0 or 256)
        {
            var none = new ImmutableSolidColorBrush(Colors.Transparent);
            return (none, none);
        }

        var c = ColorResolver.FromAci(aci);
        if (c.FollowsForeground)
        {
            return (new ImmutableSolidColorBrush(Colors.White), new ImmutableSolidColorBrush(Colors.Black));
        }

        var b = new ImmutableSolidColorBrush(Color.FromRgb(c.R, c.G, c.B));
        return (b, b);
    }

    private static PaletteItem MakePaletteItem(int aci) => MakePaletteItem(aci, "S12.Style.Color.Palette.Item.");

    internal static PaletteItem MakePaletteItem(int aci, string idPrefix)
    {
        var (l, r) = Brushes(aci);
        return new PaletteItem(aci, l, r, Strings.Format("dlg.style.current.aci", ("n", aci)), idPrefix);
    }

    // ---- 선종류 ---------------------------------------------------------------------

    [ObservableProperty]
    private bool _isLinetypeSet;

    [ObservableProperty]
    private LinetypeItem? _selectedLinetype;

    [ObservableProperty]
    private string? _linetypeError;

    public bool IsLinetypeNoChange
    {
        get => !IsLinetypeSet;
        set => IsLinetypeSet = !value;
    }

    partial void OnIsLinetypeSetChanged(bool value)
    {
        OnPropertyChanged(nameof(IsLinetypeNoChange));
        Touched();
    }

    partial void OnSelectedLinetypeChanged(LinetypeItem? value)
    {
        if (value is not null)
        {
            IsLinetypeSet = true;
        }

        LinetypeError = null;
        Touched();
    }

    // ---- 적용 -----------------------------------------------------------------------

    [ObservableProperty]
    private string? _errorText;

    /// <summary>둘 다 "변경 안 함"이면 [적용] 비활성(치수만 선택하고 치수를 제외하는 상태도).</summary>
    public bool CanApply => (IsColorSet || IsLinetypeSet) && !NoApplicableTarget;

    public string? ApplyTip => CanApply ? null : Strings.Get(NoApplicableTarget ? "err.styleNoTarget" : "tip.style.needChange");

    private void Touched()
    {
        ErrorText = null; // 값을 바꾸면 오류 줄을 지운다.
        OnPropertyChanged(nameof(CanApply));
        OnPropertyChanged(nameof(ApplyTip));
    }

    /// <summary>[적용]: 검증 → 명령 실행. 실패하면 false이고 창은 열린 채 오류 줄이 보인다.</summary>
    public bool TryApply()
    {
        ErrorText = ColorError = LinetypeError = null;
        if (!CanApply)
        {
            return false;
        }

        int? color = null;
        string? linetype = null;
        if (IsColorSet)
        {
            if (ParseAci(AciText, out var aci) is { } key)
            {
                ColorError = Strings.Get(key);
            }
            else
            {
                color = aci;
            }
        }

        if (IsLinetypeSet)
        {
            if (SelectedLinetype is null)
            {
                LinetypeError = Strings.Get("err.linetypeRequired");
            }
            else
            {
                linetype = SelectedLinetype.Name;
            }
        }

        if (ColorError is not null || LinetypeError is not null)
        {
            return false;
        }

        var result = _execute(color, linetype);
        if (!result.IsSuccess)
        {
            ErrorText = ErrorMessage(result.Error);
            return false;
        }

        Result = result;
        RequestedColor = color;
        RequestedLinetype = linetype;
        Applied = true;
        return true;
    }

    /// <summary>Core 거절 코드 → 인라인 오류 문구(ui-guide 11.3b 연결표). 이 창은 Core 명령 결과만 받는다. 저장 단계의 <c>SaveFailed</c>(디스크·잠금·선종류 검증 등)는 저장 흐름의 오류 창이 "저장 실패"로 보이므로 여기서 "선종류가 없다"로 매핑하지 않는다(리뷰 r1 R2).</summary>
    internal static string ErrorMessage(ErrorCode? error) => Strings.Get(error switch
    {
        ErrorCode.NoChange => "err.NoChange.style",
        ErrorCode.LinetypeNotFound => "err.LinetypeNotFound",
        ErrorCode.InvalidArgument => "err.InvalidArgument.aci",
        ErrorCode.EmptyTarget => "err.EmptyTarget.locked.style",
        ErrorCode.InvalidTarget => "err.styleNoTarget",
        ErrorCode.DocumentReadOnly => "error.DocumentReadOnly",
        _ => "prompt.error.editFailed",
    });

    // ---- 현재 값 표시(AC-148) -------------------------------------------------------

    internal static string AciLabel(int aci, bool named) =>
        named && aci is >= 1 and <= 9
            ? Strings.Format("dlg.style.current.aciNamed", ("n", aci), ("name", Strings.Get("dlg.style.aciName." + aci.ToString(CultureInfo.InvariantCulture))))
            : Strings.Format("dlg.style.current.aci", ("n", aci));

    private static string DescribeColors(IReadOnlyList<CadColor> colors)
    {
        if (colors.Count == 0)
        {
            return string.Empty;
        }

        if (colors.Distinct().Count() == 1)
        {
            var c = colors[0];
            return c.Kind switch
            {
                ColorKind.ByLayer => Strings.Get("dlg.style.byLayer"),
                ColorKind.ByBlock => Strings.Get("dlg.style.byBlock"),
                ColorKind.TrueColor => Strings.Format("dlg.style.current.trueColor", ("r", c.R), ("g", c.G), ("b", c.B)),
                _ => AciLabel(c.Aci, named: true),
            };
        }

        return Mixed(colors.Select(c => c.Kind switch
        {
            ColorKind.ByLayer => Strings.Get("dlg.style.byLayer"),
            ColorKind.ByBlock => Strings.Get("dlg.style.byBlock"),
            ColorKind.TrueColor => Strings.Get("dlg.style.current.trueColorShort"),
            _ => AciLabel(c.Aci, named: false),
        }));
    }

    private static string DescribeLinetypes(IReadOnlyList<string> names)
    {
        if (names.Count == 0)
        {
            return string.Empty;
        }

        var labels = names.Select(n => LinetypeShort(n)).ToList();
        return labels.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1 ? labels[0] : Mixed(labels);
    }

    private static string Mixed(IEnumerable<string> labels)
    {
        var groups = labels.GroupBy(l => l, StringComparer.OrdinalIgnoreCase).OrderByDescending(g => g.Count()).ToList();
        var parts = groups.Take(3).Select(g => Strings.Format("dlg.style.current.count", ("value", g.Key), ("n", g.Count()))).ToList();
        if (groups.Count > 3)
        {
            parts.Add(Strings.Format("dlg.style.current.more", ("k", groups.Count - 3)));
        }

        return Strings.Format("dlg.style.current.mixed", ("summary", string.Join(", ", parts)));
    }

    private static string LinetypeShort(string name) =>
        string.Equals(name, "ByLayer", StringComparison.OrdinalIgnoreCase) ? Strings.Get("dlg.style.byLayer")
        : string.Equals(name, "ByBlock", StringComparison.OrdinalIgnoreCase) ? Strings.Get("dlg.style.byBlock")
        : name;

    private static string LinetypeDisplay(string name) =>
        string.Equals(name, "ByLayer", StringComparison.OrdinalIgnoreCase) ? Strings.Get("dlg.style.lt.byLayer")
        : string.Equals(name, "ByBlock", StringComparison.OrdinalIgnoreCase) ? Strings.Get("dlg.style.lt.byBlock")
        : string.Equals(name, "Continuous", StringComparison.OrdinalIgnoreCase) ? Strings.Get("dlg.style.lt.continuous")
        : name;
}
