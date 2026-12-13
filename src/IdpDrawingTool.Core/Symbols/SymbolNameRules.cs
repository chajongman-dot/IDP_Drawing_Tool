namespace IdpDrawingTool.Core.Symbols;

/// <summary>내 심볼 이름 검증 오류(AC-313).</summary>
public enum NameError { Empty, TooLong, InvalidChar, Duplicate, BuiltinName }

/// <summary>
/// 내 심볼 이름 규칙(F-44, AC-313): 앞뒤 공백 제거 뒤 1~31자(UTF-16), 한글·영문·숫자·공백·<c>_</c>·<c>-</c>만 허용.
/// 내 라이브러리의 다른 이름(대소문자 무시)·내장 심볼 표시 이름(한국어·영어 둘 다)과 같으면 거부한다.
/// </summary>
public static class SymbolNameRules
{
    public const int MaxLength = 31;

    public static string Normalize(string? raw) => (raw ?? string.Empty).Trim();

    public static NameError? Validate(string? raw, IEnumerable<string> existingUserNames, IEnumerable<string>? builtinNames = null)
    {
        var name = Normalize(raw);
        if (name.Length == 0)
        {
            return NameError.Empty;
        }

        if (name.Length > MaxLength)
        {
            return NameError.TooLong;
        }

        if (!name.All(IsAllowed))
        {
            return NameError.InvalidChar;
        }

        if (existingUserNames.Any(n => string.Equals(Normalize(n), name, StringComparison.OrdinalIgnoreCase)))
        {
            return NameError.Duplicate;
        }

        if (builtinNames is not null && builtinNames.Any(n => string.Equals(Normalize(n), name, StringComparison.OrdinalIgnoreCase)))
        {
            return NameError.BuiltinName;
        }

        return null;
    }

    private static bool IsAllowed(char c) =>
        c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or ' ' or '_' or '-'
        or >= '가' and <= '힣' // 한글 음절
        or >= 'ᄀ' and <= 'ᇿ' // 한글 자모
        or >= '㄰' and <= '㆏'; // 호환 자모
}
