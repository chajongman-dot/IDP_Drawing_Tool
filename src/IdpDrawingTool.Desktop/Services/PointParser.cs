using System.Globalization;
using System.Text.RegularExpressions;
using IdpDrawingTool.Core.Geometry;

namespace IdpDrawingTool.Desktop.Services;

/// <summary>좌표 입력 해석 결과. 오류면 <see cref="ErrorKey"/>(문구 사전 키)만 있고 점은 없다.</summary>
public sealed record PointInput(Point2? Point, bool IsRelative, Vector2? Offset, string? ErrorKey)
{
    public bool IsValid => ErrorKey is null;
}

/// <summary>
/// 명령 안내줄 좌표 입력 파서(ui-guide 6절): 절대 <c>x,y</c> / 상대 <c>@dx,dy</c> / 극좌표 <c>길이&lt;각도</c>(원점 기준)·<c>@길이&lt;각도</c>(직전 점 기준, 도, 반시계 양수, 0°=+X).
/// 숫자는 <c>-</c>와 소수점만 허용하고 지수 표기·천 단위 쉼표는 불가, 쉼표 옆 공백은 허용, 절댓값은 1e12 이하.
/// </summary>
public static partial class PointParser
{
    public const double MaxMagnitude = 1e12;

    [GeneratedRegex(@"^-?(\d+(\.\d*)?|\.\d+)$", RegexOptions.CultureInvariant)]
    private static partial Regex NumberPattern();

    /// <summary>
    /// 입력을 해석한다. <paramref name="reference"/>는 상대 입력의 기준점(없으면 상대 입력은 <c>prompt.error.noPrevPoint</c>).
    /// </summary>
    public static PointInput Parse(string? text, Point2? reference)
    {
        var t = (text ?? string.Empty).Trim();
        if (t.Length == 0)
        {
            return Fail("prompt.error.pointFormat");
        }

        var relative = t[0] == '@';
        if (relative)
        {
            t = t[1..].TrimStart();
        }

        double a;
        double b;
        bool polar;
        var lt = t.IndexOf('<', StringComparison.Ordinal);
        if (lt >= 0)
        {
            if (!TryNumber(t[..lt], out a) || !TryNumber(t[(lt + 1)..], out b))
            {
                return Fail("prompt.error.pointFormat");
            }

            polar = true;
        }
        else
        {
            var parts = t.Split(',');
            if (parts.Length != 2 || !TryNumber(parts[0], out a) || !TryNumber(parts[1], out b))
            {
                return Fail("prompt.error.pointFormat");
            }

            polar = false;
        }

        if (Math.Abs(a) > MaxMagnitude || Math.Abs(b) > MaxMagnitude)
        {
            return Fail("prompt.error.tooLarge");
        }

        var offset = polar ? FromPolar(a, b) : new Vector2(a, b);
        if (!relative)
        {
            return new PointInput(new Point2(offset.X, offset.Y), false, null, null);
        }

        if (reference is not { } r)
        {
            return Fail("prompt.error.noPrevPoint");
        }

        return new PointInput(r + offset, true, offset, null);
    }

    private static Vector2 FromPolar(double length, double degrees)
    {
        var norm = ((degrees % 360) + 360) % 360;
        return norm switch
        {
            0 => new Vector2(length, 0),
            90 => new Vector2(0, length),
            180 => new Vector2(-length, 0),
            270 => new Vector2(0, -length),
            _ => new Vector2(length * Math.Cos(degrees * Math.PI / 180), length * Math.Sin(degrees * Math.PI / 180)),
        };
    }

    private static bool TryNumber(string s, out double value)
    {
        value = 0;
        var t = s.Trim();
        return NumberPattern().IsMatch(t) && double.TryParse(t, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    private static PointInput Fail(string key) => new(null, false, null, key);
}
