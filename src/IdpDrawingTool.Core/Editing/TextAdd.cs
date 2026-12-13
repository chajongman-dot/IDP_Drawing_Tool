using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Editing;

public enum AngleError { NotNumber, TooLarge }

/// <summary>각도 입력 해석 결과. 성공이면 <see cref="Degrees"/>, 아니면 <see cref="Error"/>.</summary>
public readonly record struct AngleParse(double? Degrees, AngleError? Error);

/// <summary>
/// 문자 추가(F-31) 입력의 정제·검증 규칙(architecture 5.11.2). UI(실시간 안내)와 명령(권위 있는 검증)이 같은 함수를 부른다.
/// </summary>
public static class TextInputRules
{
    public const int MaxLength = 256;
    public const double MaxHeight = 1e6;
    public const double DefaultHeight = 2.5;
    public const double MaxCoordinate = 1e12;
    public const double MaxAngleMagnitude = 1e12;

    private static readonly Regex NumberPattern = new(@"^-?(\d+(\.\d*)?|\.\d+)$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>
    /// 줄바꿈(CR LF·CR·LF 한 묶음)은 공백 1개로, 탭·그 밖의 제어 문자와 짝 없는 서로게이트는 제거한다. 앞뒤 공백·<c>%%d</c>·<c>\</c>는 건드리지 않는다.
    /// </summary>
    public static (string Text, bool LineBreaksReplaced) SanitizeContent(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return (string.Empty, false);
        }

        var sb = new StringBuilder(raw.Length);
        var replaced = false;
        for (var i = 0; i < raw.Length; i++)
        {
            var c = raw[i];
            if (c == '\r' || c == '\n')
            {
                if (c == '\r' && i + 1 < raw.Length && raw[i + 1] == '\n')
                {
                    i++;
                }

                sb.Append(' ');
                replaced = true;
            }
            else if (c < 0x20 || (c >= 0x7F && c <= 0x9F))
            {
                // 탭·제어 문자 제거
            }
            else if (char.IsHighSurrogate(c))
            {
                if (i + 1 < raw.Length && char.IsLowSurrogate(raw[i + 1]))
                {
                    sb.Append(c).Append(raw[i + 1]);
                    i++;
                }
            }
            else if (!char.IsLowSurrogate(c))
            {
                sb.Append(c);
            }
        }

        return (sb.ToString(), replaced);
    }

    /// <summary>정제된 내용 검사: 비었거나 공백뿐이면 TextEmpty, UTF-16 길이 &gt; 256이면 TextTooLong(자르지 않음).</summary>
    public static ErrorCode? ValidateContent(string? sanitized)
    {
        if (string.IsNullOrEmpty(sanitized) || sanitized.All(c => c is ' ' or '\t'))
        {
            return ErrorCode.TextEmpty;
        }

        return sanitized.Length > MaxLength ? ErrorCode.TextTooLong : null;
    }

    public static bool ValidateHeight(double h) => double.IsFinite(h) && h > 0 && h <= MaxHeight;

    /// <summary>높이 입력(십진수만) 해석. 유효하지 않으면 null.</summary>
    public static double? ParseHeight(string? text)
    {
        var t = (text ?? string.Empty).Trim();
        return NumberPattern.IsMatch(t)
            && double.TryParse(t, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var v)
            && ValidateHeight(v)
            ? v
            : null;
    }

    /// <summary>각도 입력 해석(회전 F-25와 같은 규칙): 십진수, 끝 ° 하나 허용, 지수·쉼표·@ 불가, 절댓값 ≤ 1e12. 빈 칸은 오류.</summary>
    public static AngleParse ParseAngleDegrees(string? text)
    {
        var t = (text ?? string.Empty).Trim();
        if (t.EndsWith('°'))
        {
            t = t[..^1];
        }

        if (!NumberPattern.IsMatch(t))
        {
            return new AngleParse(null, AngleError.NotNumber);
        }

        if (!double.TryParse(t, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var v))
        {
            return new AngleParse(null, AngleError.NotNumber);
        }

        return !double.IsFinite(v) || Math.Abs(v) > MaxAngleMagnitude ? new AngleParse(null, AngleError.TooLarge) : new AngleParse(v, null);
    }

    /// <summary>도 → 라디안 [0, 2π). 450 → 90°, -90 → 270°, 360 → 0. 0도도 정상값이다.</summary>
    public static double NormalizeAngleRad(double degrees)
    {
        var d = degrees % 360.0;
        if (d < 0)
        {
            d += 360.0;
        }

        var r = d * Math.PI / 180.0;
        return r >= 2 * Math.PI ? 0 : r;
    }
}

/// <summary>미리보기와 확정 객체를 같은 곳에서 만든다(AC-217).</summary>
public static class TextEntityFactory
{
    public static TextEntity Build(Handle handle, string layer, Point2 insert, string text, double height, double rotationRad, TextStyle style, CadColor color) =>
        new(handle, layer, color, "ByLayer", text, insert, height, rotationRad,
            double.IsFinite(style.WidthFactor) && style.WidthFactor > 0 ? style.WidthFactor : 1,
            double.IsFinite(style.Oblique) ? style.Oblique : 0,
            style.Name, 0, 0, null);
}

/// <summary>기본 문자 스타일 선택(AC-210).</summary>
public static class TextStyleDefaults
{
    public static string? Pick(DrawingModel model)
    {
        var choices = model.TextStyleChoices();
        if (choices.Count == 0)
        {
            return null;
        }

        string? Find(string? name) =>
            name is null ? null : choices.FirstOrDefault(c => string.Equals(c.Style.Name, name, StringComparison.OrdinalIgnoreCase))?.Style.Name;

        return Find(model.CurrentTextStyleName) ?? Find("Standard") ?? choices[0].Style.Name;
    }
}

public static class TextStyleAdvice
{
    /// <summary>한글이 들어 있고 SHX 스타일이며 BigFont가 없으면 true(한글이 안 보일 수 있음 `[가정]` 휴리스틱, 안내만 한다).</summary>
    public static bool MayLackHangul(TextStyle style, string content)
    {
        if (!content.Any(IsHangul))
        {
            return false;
        }

        var info = TextStyleFontInfo.From(style);
        return info.Kind == StyleFontKind.Shx && string.IsNullOrWhiteSpace(info.BigFontName);
    }

    private static bool IsHangul(char c) => c is (>= '가' and <= '힣') or (>= 'ᄀ' and <= 'ᇿ') or (>= '㄰' and <= '㆏');
}

/// <summary>문자 추가(F-31, AC-199~AC-232). 현재 레이어에 한 줄 TEXT를 임시 핸들로 더한다.</summary>
public sealed class AddTextCommand : IEditCommand
{
    private readonly EditSession _session;
    private readonly Point2 _insert;
    private readonly string _rawText;
    private readonly double _height;
    private readonly double _rotation;
    private readonly string _styleName;
    private readonly int _colorIndex;
    private readonly string _layer;
    private TextEntity? _text;

    public AddTextCommand(EditSession session, Point2 insert, string text, double height, double rotationRad, string styleName, int colorIndex)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _insert = insert;
        _rawText = text ?? string.Empty;
        _height = height;
        _rotation = rotationRad;
        _styleName = styleName ?? string.Empty;
        _colorIndex = colorIndex;
        _layer = session.CurrentLayer;
        SanitizedText = TextInputRules.SanitizeContent(_rawText).Text;
    }

    public string Name => "AddText";

    public string SanitizedText { get; }

    /// <summary>실행 뒤: 현재 레이어가 꺼짐·동결이라 화면에 보이지 않는가(AC-219).</summary>
    public bool CurrentLayerHidden { get; private set; }

    public IReadOnlyCollection<Handle> TouchedHandles => _text is null ? [] : [_text.Handle];

    public EditResult Execute(DrawingModel model)
    {
        if (!_insert.IsFinite || Math.Abs(_insert.X) > TextInputRules.MaxCoordinate || Math.Abs(_insert.Y) > TextInputRules.MaxCoordinate
            || !double.IsFinite(_rotation) || _colorIndex is < 0 or > 256)
        {
            return EditResult.Rejected(ErrorCode.InvalidArgument);
        }

        if (TextInputRules.ValidateContent(SanitizedText) is { } contentError)
        {
            return EditResult.Rejected(contentError);
        }

        if (!TextInputRules.ValidateHeight(_height))
        {
            return EditResult.Rejected(ErrorCode.InvalidHeight);
        }

        if (ExtendedHelpers.CheckCurrentLayer(model, _layer, out var layer) is { } layerError)
        {
            return EditResult.Rejected(layerError);
        }

        if (!model.TextStyles.TryGetValue(_styleName, out var style))
        {
            return EditResult.Rejected(ErrorCode.TextStyleNotFound);
        }

        _text ??= TextEntityFactory.Build(_session.NewTempId(), layer!.Name, _insert, SanitizedText, _height, _rotation, style, CadColor.FromIndex(_colorIndex));
        model.ModelSpace.Add(_text);
        _session.RegisterNewText(_text.Handle);
        CurrentLayerHidden = !layer!.IsOn || layer.IsFrozen;
        return EditResult.Ok(TouchedHandles);
    }

    public void Undo(DrawingModel model)
    {
        if (_text is not null)
        {
            model.ModelSpace.RemoveHandles([_text.Handle]);
            _session.UnregisterNewText(_text.Handle);
        }
    }

    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        if (_text is not null)
        {
            _text = _text with { Handle = CommandHelpers.Map(map, _text.Handle) };
        }
    }
}
