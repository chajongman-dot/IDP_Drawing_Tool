using System.Globalization;
using Avalonia;

namespace IdpDrawingTool.Desktop.Services;

/// <summary>
/// 문구 사전(<c>Resources/Strings.axaml</c>, 영어는 <c>Strings.en.axaml</c>) 조회. 키는 ui-guide 11절 이름 그대로다. 코드에 문구를 직접 쓰지 않는다.
/// 조회는 <see cref="StringTable"/>의 현재 스냅샷을 읽는다. 언어를 바꾸면 스냅샷이 통째로 교체된다(UI 스레드가 아니어도 안전).
/// </summary>
public static class Strings
{
    /// <summary>키가 없으면 키 자체를 돌려준다(빠진 문구가 화면에서 바로 보이도록).</summary>
    public static string Get(string key)
    {
        if (StringTable.Current.TryGet(key, out var value))
        {
            return value;
        }

        return Application.Current is { } app && app.TryGetResource(key, null, out var v) && v is string s ? s : key;
    }

    public static string Format(string key, params (string Name, object? Value)[] args)
    {
        var text = Get(key);
        foreach (var (name, value) in args)
        {
            text = text.Replace("{" + name + "}", Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty, StringComparison.Ordinal);
        }

        return text;
    }

    /// <summary>천 단위 쉼표가 있는 개수 표기(ui-guide 11절 {n}). 두 언어 같은 서식이다(architecture 5.10.3).</summary>
    public static string Count(long n) => n.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>시험용: 조회 상태를 처음으로 되돌린다.</summary>
    internal static void ResetForTests() => StringTable.ResetForTests();
}
