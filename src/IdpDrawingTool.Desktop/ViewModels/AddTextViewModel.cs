using System.Globalization;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>문자 추가 입력 창이 확정한 값. 각도는 입력한 도(°) 그대로이고, 명령에는 <see cref="TextInputRules.NormalizeAngleRad"/>로 바꿔 넘긴다.</summary>
public sealed record TextDraft(string Content, double Height, string StyleName, int ColorIndex, double AngleDegrees);

/// <summary>수정 모드(F-31)가 확정한 변경: null인 항목은 바꾸지 않는다. 각도는 도(°) 그대로.</summary>
public sealed record TextEditChange(string? Content, double? Height, string? StyleName, int? ColorIndex, double? AngleDegrees)
{
    public bool HasChanges => Content is not null || Height is not null || StyleName is not null || ColorIndex is not null || AngleDegrees is not null;
}

/// <summary>스타일 목록 한 줄. 스타일 이름·글꼴 이름은 도면 그대로(번역하지 않음), 글꼴을 모를 때만 문구 사전.</summary>
public sealed record TextStyleItem(string Name, string FontName, bool IsUnknownFont, string IdPrefix = "S13.AddText.Style.Item.")
{
    public string Display => Name + " · " + (IsUnknownFont ? Strings.Get("dlg.addText.fontUnknown") : FontName);

    public string AutomationId => IdPrefix + Name;
}

/// <summary>
/// 문자 추가 입력 창(S-13, F-31, AC-199~AC-232). 내용·높이·문자 스타일·색(ACI)·각도(수평·수직·숫자)를 받아 <see cref="TextDraft"/>를 만든다.
/// 검증은 Core <see cref="TextInputRules"/> 한 벌을 쓴다. 모달(색·선종류 창 S-12와 같은 방식).
/// 수정 모드(AC-233~AC-242): 선택한 TEXT의 현재 값으로 채워 열고 <see cref="Change"/>에 바뀐 속성만 담는다. MTEXT는 내용만 고친다(나머지 컨트롤 비활성).
/// </summary>
public sealed partial class AddTextViewModel : ViewModelBase
{
    private readonly DrawingModel _model;
    private readonly FontResolver? _fonts;
    private readonly ISet<string> _adviceDone;
    private readonly HashSet<string> _adviceThisDialog = new(StringComparer.OrdinalIgnoreCase);
    private bool _sanitizing;
    private bool _showEmpty;
    private bool _initializing;
    private readonly Entity? _target;
    private readonly string _origContent = string.Empty;
    private readonly string _origHeightText = string.Empty;
    private readonly string _origAciText = string.Empty;
    private readonly string _origAngleText = string.Empty;
    private readonly string? _origStyle;

    private static readonly System.Text.RegularExpressions.Regex FormatCodes = new(@"[{}]|\\[A-OQ-Za-z~]", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>여러 줄 문자(MTEXT) 최대 길이(옛 S-10 규칙).</summary>
    public const int MaxMTextLength = 10_000;

    /// <summary>수정 모드: <paramref name="target"/>(TEXT 또는 MTEXT)의 현재 값으로 채운다. 직전 값 기억은 쓰지 않는다(AC-234).</summary>
    public AddTextViewModel(DrawingModel model, FontResolver? fonts, Entity target, ISet<string>? adviceDone = null)
        : this(model, fonts, TextInputRules.DefaultHeight, adviceDone)
    {
        _target = target ?? throw new ArgumentNullException(nameof(target));
        SetInitializing(true);
        double height;
        double rotation;
        CadColor color;
        string style;
        switch (target)
        {
            case TextEntity t:
                _origContent = t.Text;
                height = t.Height;
                rotation = t.Rotation;
                color = t.Color;
                style = t.Style;
                break;
            case MTextEntity m:
                IsMText = true;
                _origContent = m.RawText;
                HasFormatCodes = FormatCodes.IsMatch(m.RawText);
                height = m.Height;
                rotation = m.Rotation;
                color = m.Color;
                style = m.Style;
                break;
            default:
                throw new ArgumentException("not a text entity", nameof(target));
        }

        _sanitizing = true;
        Content = IsMText && !HasFormatCodes ? _origContent.Replace("\\P", "\n", StringComparison.Ordinal) : _origContent;
        _sanitizing = false;
        _origHeightText = HeightText = height.ToString("0.####", CultureInfo.InvariantCulture);
        var deg = Math.Round(TextInputRules.NormalizeAngleRad(rotation * 180 / Math.PI) * 180 / Math.PI, 4);
        if (deg >= 360)
        {
            deg = 0;
        }

        _origAngleText = AngleText = deg.ToString("0.####", CultureInfo.InvariantCulture);
        if (color.ToIndex() is { } idx)
        {
            _origAciText = AciText = idx.ToString(CultureInfo.InvariantCulture);
        }
        else
        {
            KeepColor = true;
            _origAciText = AciText = string.Empty;
        }

        _origStyle = style;
        SelectedStyle = Styles.FirstOrDefault(x => string.Equals(x.Name, style, StringComparison.OrdinalIgnoreCase));
        SetInitializing(false);
        UpdateSwatch();
        Refresh();
    }

    public AddTextViewModel(DrawingModel model, FontResolver? fonts, double initialHeight, ISet<string>? adviceDone = null)
    {
        _model = model;
        _fonts = fonts;
        _adviceDone = adviceDone ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Styles = BuildStyles();
        var pick = TextStyleDefaults.Pick(model);
        _selectedStyle = Styles.FirstOrDefault(s => string.Equals(s.Name, pick, StringComparison.OrdinalIgnoreCase));
        _heightText = initialHeight.ToString("0.####", CultureInfo.InvariantCulture);
        _aciText = "256";
        _angleText = "0";
        _content = string.Empty;
        PaletteTop = Enumerable.Range(1, 9).Select(Item).ToList();
        PaletteMain = Enumerable.Range(10, 240).Select(Item).ToList();
        PaletteBottom = Enumerable.Range(250, 6).Select(Item).ToList();
        UpdateSwatch();
        Refresh();
    }

    private static PaletteItem Item(int aci) => StyleDialogViewModel.MakePaletteItem(aci, "S13.AddText.Color.Palette.Item.");

    private void SetInitializing(bool value) => _initializing = value;

    public bool IsEditMode => _target is not null;

    /// <summary>수정 대상이 MTEXT: 내용만 고칠 수 있다(AC-238).</summary>
    public bool IsMText { get; }

    public bool HasFormatCodes { get; }

    /// <summary>여러 줄 텍스트 상자(수정 모드의 MTEXT).</summary>
    public bool IsMultiline => IsMText;

    /// <summary>서식 코드가 있는 MTEXT는 원문 그대로 고친다.</summary>
    public bool IsRawMode => IsMText && HasFormatCodes;

    /// <summary>높이·스타일·색·각도 컨트롤 활성(MTEXT 수정이면 false).</summary>
    public bool AttributesEnabled => !IsMText;

    public string Title => Strings.Get(IsEditMode ? "dlg.editText.title" : "dlg.addText.title");

    public string ConfirmLabel => Strings.Get(IsEditMode ? "dlg.editText.ok" : "btn.ok");

    public string MTextNote => Strings.Get("dlg.editText.mtextNote");

    public string FormattedWarning => Strings.Get("dlg.editText.formatted");

    /// <summary>수정 모드에서 바뀐 속성(<see cref="TryConfirm"/> 뒤). 추가 모드는 null.</summary>
    public TextEditChange? Change { get; private set; }

    public string LayerLine => IsEditMode
        ? Strings.Format("dlg.editText.layer", ("layer", _target!.Layer))
        : Strings.Format("dlg.addText.layer", ("layer", _model.Header.CurrentLayer));

    public IReadOnlyList<PaletteItem> PaletteTop { get; private set; }

    public IReadOnlyList<PaletteItem> PaletteMain { get; private set; }

    public IReadOnlyList<PaletteItem> PaletteBottom { get; private set; }

    /// <summary>[확인]으로 닫혔는가.</summary>
    public bool Accepted { get; private set; }

    public TextDraft? Draft { get; private set; }

    // ---- 내용 -------------------------------------------------------------------

    [ObservableProperty]
    private string _content;

    [ObservableProperty]
    private bool _lineBreakNote;

    partial void OnContentChanged(string value)
    {
        if (_sanitizing)
        {
            return;
        }

        if (IsMText)
        {
            Refresh();
            return;
        }

        var (clean, replaced) = TextInputRules.SanitizeContent(value);
        if (replaced)
        {
            LineBreakNote = true;
        }

        if (!string.Equals(clean, value, StringComparison.Ordinal))
        {
            _sanitizing = true;
            Content = clean;
            _sanitizing = false;
        }

        Refresh();
    }

    // ---- 높이 -------------------------------------------------------------------

    [ObservableProperty]
    private string _heightText;

    partial void OnHeightTextChanged(string value) => Refresh();

    // ---- 문자 스타일 ----------------------------------------------------------------

    [ObservableProperty]
    private IReadOnlyList<TextStyleItem> _styles = [];

    [ObservableProperty]
    private TextStyleItem? _selectedStyle;

    partial void OnSelectedStyleChanged(TextStyleItem? value) => Refresh();

    private List<TextStyleItem> BuildStyles() =>
        [.. _model.TextStyleChoices().Select(c => new TextStyleItem(c.Style.Name, c.Font.FontName, c.Font.Kind == StyleFontKind.Unknown))];

    /// <summary>선택한 스타일의 글꼴을 이 앱이 못 그려 대체 글꼴로 보일 때(AC-210).</summary>
    public bool SubstituteNote => SelectedStyle is { } s && _fonts is not null && _model.TextStyles.TryGetValue(s.Name, out var style) && _fonts.Resolve(style).Source != FontSource.TrueType;

    [ObservableProperty]
    private bool _hangulNote;

    // ---- 색 -------------------------------------------------------------------------

    [ObservableProperty]
    private string _aciText;

    [ObservableProperty]
    private IBrush? _swatchLeft;

    [ObservableProperty]
    private IBrush? _swatchRight;

    [ObservableProperty]
    private string _swatchName = string.Empty;

    [ObservableProperty]
    private bool _isPaletteOpen;

    /// <summary>수정 모드에서 트루컬러 등 ACI 밖의 색: "변경 안 함"으로 열리고 그대로 둔다(AC-234).</summary>
    [ObservableProperty]
    private bool _keepColor;

    partial void OnAciTextChanged(string value)
    {
        if (!_initializing && KeepColor)
        {
            KeepColor = false;
        }

        UpdateSwatch();
        Refresh();
    }

    public void SetByLayer() => AciText = "256";

    public void SetByBlock() => AciText = "0";

    public void PickPalette(int aci)
    {
        AciText = aci.ToString(CultureInfo.InvariantCulture);
        IsPaletteOpen = false;
    }

    public void TogglePalette() => IsPaletteOpen = !IsPaletteOpen;

    private void UpdateSwatch()
    {
        if (KeepColor)
        {
            SwatchLeft = SwatchRight = null;
            SwatchName = Strings.Get("dlg.style.noChange");
            return;
        }

        if (StyleDialogViewModel.ParseAci(AciText, out var aci) is not null)
        {
            SwatchLeft = SwatchRight = null;
            SwatchName = string.Empty;
            return;
        }

        (SwatchLeft, SwatchRight) = StyleDialogViewModel.Brushes(aci);
        SwatchName = aci switch
        {
            0 => Strings.Get("dlg.style.byBlock"),
            256 => Strings.Get("dlg.style.byLayer"),
            _ => StyleDialogViewModel.AciLabel(aci, named: true),
        };
    }

    // ---- 각도 -------------------------------------------------------------------

    [ObservableProperty]
    private string _angleText;

    partial void OnAngleTextChanged(string value)
    {
        OnPropertyChanged(nameof(IsHorizontal));
        OnPropertyChanged(nameof(IsVertical));
        Refresh();
    }

    private bool IsAngle(double degrees) =>
        TextInputRules.ParseAngleDegrees(AngleText).Degrees is { } d && Math.Abs(TextInputRules.NormalizeAngleRad(d) - (degrees * Math.PI / 180)) < 1e-9;

    /// <summary>수평 = 0도. 숫자 칸과 같은 값을 보여 준다(AC-214).</summary>
    public bool IsHorizontal
    {
        get => IsAngle(0);
        set
        {
            if (value)
            {
                AngleText = "0";
            }
        }
    }

    /// <summary>수직 = 90도 회전(세로쓰기 아님, AC-214).</summary>
    public bool IsVertical
    {
        get => IsAngle(90);
        set
        {
            if (value)
            {
                AngleText = "90";
            }
        }
    }

    // ---- 오류(문구 키로 쥔다: 언어를 바꾸면 새 언어로) --------------------------------------

    private string? _contentKey;
    private string? _heightKey;
    private string? _colorKey;
    private string? _angleKey;

    public string? ContentError => _contentKey is null ? null : Strings.Get(_contentKey);

    public string? HeightError => _heightKey is null ? null : Strings.Get(_heightKey);

    public string? ColorError => _colorKey is null ? null : Strings.Get(_colorKey);

    public string? AngleError => _angleKey is null ? null : Strings.Get(_angleKey);

    public bool HasError => _contentKey is not null || _heightKey is not null || _colorKey is not null || _angleKey is not null;

    private void Refresh()
    {
        var (clean, _) = IsMText ? (MTextResult, false) : TextInputRules.SanitizeContent(Content);
        _contentKey = IsMText
            ? clean.Length == 0 ? (_showEmpty ? "err.TextEmpty" : null) : clean.Length > MaxMTextLength ? "dlg.editText.errorLen10000" : null
            : TextInputRules.ValidateContent(clean) switch
            {
                Core.Files.ErrorCode.TextTooLong => "err.TextTooLong",
                Core.Files.ErrorCode.TextEmpty when _showEmpty => "err.TextEmpty",
                _ => null,
            };
        _heightKey = TextInputRules.ParseHeight(HeightText) is null ? "err.InvalidHeight" : null;
        _colorKey = KeepColor ? null : StyleDialogViewModel.ParseAci(AciText, out _);
        if (string.IsNullOrWhiteSpace(AngleText))
        {
            _angleKey = _showEmpty ? "err.InvalidArgument.angle" : null;
        }
        else
        {
            _angleKey = TextInputRules.ParseAngleDegrees(AngleText).Error switch
            {
                Core.Editing.AngleError.NotNumber => "err.InvalidArgument.angle",
                Core.Editing.AngleError.TooLarge => "prompt.error.tooLarge",
                _ => null,
            };
        }

        if (IsMText)
        {
            // 높이·스타일·색·각도는 비활성이라 검사하지 않는다.
            _heightKey = _colorKey = _angleKey = null;
        }

        UpdateHangulNote(clean);
        OnPropertyChanged(nameof(ContentError));
        OnPropertyChanged(nameof(HeightError));
        OnPropertyChanged(nameof(ColorError));
        OnPropertyChanged(nameof(AngleError));
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(SubstituteNote));
    }

    private void UpdateHangulNote(string clean)
    {
        var show = false;
        if (SelectedStyle is { } s && _model.TextStyles.TryGetValue(s.Name, out var style) && TextStyleAdvice.MayLackHangul(style, clean))
        {
            // 같은 스타일은 한 세션에 한 번만 안내한다(이 창에서 이미 보인 것은 창이 열려 있는 동안 유지).
            show = _adviceThisDialog.Contains(s.Name) || (!_adviceDone.Contains(s.Name) && _adviceThisDialog.Add(s.Name));
        }

        HangulNote = show;
    }

    /// <summary>MTEXT 저장 값: 서식 코드가 있으면 원문 그대로, 없으면 줄바꿈을 <c>\P</c>로.</summary>
    private string MTextResult => HasFormatCodes ? Content : Content.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\\P", StringComparison.Ordinal);

    /// <summary>[확인]: 전부 검증하고 통과하면 <see cref="Draft"/>를 만든다. 실패하면 오류 줄이 보이고 창은 열린 채다.</summary>
    public bool TryConfirm()
    {
        _showEmpty = true;
        Refresh();
        if (IsEditMode)
        {
            return TryConfirmEdit();
        }

        if (HasError || SelectedStyle is null || TextInputRules.ParseHeight(HeightText) is not { } height
            || StyleDialogViewModel.ParseAci(AciText, out var aci) is not null
            || TextInputRules.ParseAngleDegrees(AngleText).Degrees is not { } angle)
        {
            return false;
        }

        var (clean, _) = TextInputRules.SanitizeContent(Content);
        Draft = new TextDraft(clean, height, SelectedStyle.Name, aci, angle);
        foreach (var name in _adviceThisDialog)
        {
            _adviceDone.Add(name);
        }

        Accepted = true;
        return true;
    }

    private bool TryConfirmEdit()
    {
        if (HasError)
        {
            return false;
        }

        if (IsMText)
        {
            var result = MTextResult;
            Change = new TextEditChange(string.Equals(result, _origContent, StringComparison.Ordinal) ? null : result, null, null, null, null);
            Accepted = true;
            return true;
        }

        string? content = null;
        if (!string.Equals(Content, _origContent, StringComparison.Ordinal))
        {
            var (clean, _) = TextInputRules.SanitizeContent(Content);
            content = string.Equals(clean, _origContent, StringComparison.Ordinal) ? null : clean;
        }

        double? height = null;
        if (!string.Equals(HeightText, _origHeightText, StringComparison.Ordinal) && TextInputRules.ParseHeight(HeightText) is { } hv)
        {
            height = hv;
        }

        string? style = null;
        if (SelectedStyle is { } s && !string.Equals(s.Name, _origStyle, StringComparison.OrdinalIgnoreCase))
        {
            style = s.Name;
        }

        int? color = null;
        if (!KeepColor && !string.Equals(AciText, _origAciText, StringComparison.Ordinal) && StyleDialogViewModel.ParseAci(AciText, out var aci) is null)
        {
            color = aci;
        }

        double? angle = null;
        if (!string.Equals(AngleText, _origAngleText, StringComparison.Ordinal) && TextInputRules.ParseAngleDegrees(AngleText).Degrees is { } av)
        {
            angle = av;
        }

        Change = new TextEditChange(content, height, style, color, angle);
        foreach (var name in _adviceThisDialog)
        {
            _adviceDone.Add(name);
        }

        Accepted = true;
        return true;
    }

    protected override void OnLanguageChangedCore()
    {
        UpdateSwatch();
        var current = SelectedStyle?.Name;
        Styles = BuildStyles();
        SelectedStyle = Styles.FirstOrDefault(s => string.Equals(s.Name, current, StringComparison.OrdinalIgnoreCase));
        PaletteTop = Enumerable.Range(1, 9).Select(Item).ToList();
        PaletteMain = Enumerable.Range(10, 240).Select(Item).ToList();
        PaletteBottom = Enumerable.Range(250, 6).Select(Item).ToList();
    }
}
