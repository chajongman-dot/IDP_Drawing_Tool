using System.Globalization;
using System.Text.RegularExpressions;
using IdpDrawingTool.Core.Editing;

namespace IdpDrawingTool.Core.Symbols;

/// <summary>
/// 심볼 삽입·수정 입력 검증(F-43, AC-292·AC-293). 창(실시간 안내)과 명령(권위 있는 검증)이 같은 함수를 부른다.
/// 각도는 문자 추가의 <see cref="TextInputRules"/>를 그대로 쓴다.
/// </summary>
public static class SymbolInputRules
{
    public const double MinScale = 0.001;
    public const double MaxScale = 1000;

    private static readonly Regex NumberPattern = new(@"^(\d+(\.\d*)?|\.\d+)$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static bool ValidateScale(double scale) => double.IsFinite(scale) && scale >= MinScale && scale <= MaxScale;

    /// <summary>배율 입력 해석: 양수 십진수만(부호·지수·쉼표 불가). 범위 밖·숫자 아님이면 null.</summary>
    public static double? ParseScale(string? text)
    {
        var t = (text ?? string.Empty).Trim();
        return NumberPattern.IsMatch(t)
            && double.TryParse(t, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v)
            && ValidateScale(v)
            ? v
            : null;
    }
}
