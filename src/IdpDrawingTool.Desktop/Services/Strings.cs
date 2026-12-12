using System.Collections.Concurrent;
using System.Globalization;
using Avalonia;

namespace IdpDrawingTool.Desktop.Services;

/// <summary>
/// 문구 사전(<c>Resources/Strings.axaml</c>) 조회. 키는 ui-guide 11절 이름 그대로다. 코드에 한국어 문구를 직접 쓰지 않는다.
/// 값은 처음 조회할 때 앱 리소스에서 읽어 캐시한다(UI 스레드가 아니어도 안전).
/// </summary>
public static class Strings
{
    private static readonly ConcurrentDictionary<string, string> Cache = new();

    /// <summary>키가 없으면 키 자체를 돌려준다(빠진 문구가 화면에서 바로 보이도록).</summary>
    public static string Get(string key) =>
        Cache.GetOrAdd(key, k => Application.Current is { } app && app.TryGetResource(k, null, out var v) && v is string s ? s : k);

    public static string Format(string key, params (string Name, object? Value)[] args)
    {
        var text = Get(key);
        foreach (var (name, value) in args)
        {
            text = text.Replace("{" + name + "}", Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty, StringComparison.Ordinal);
        }

        return text;
    }

    /// <summary>천 단위 쉼표가 있는 개수 표기(ui-guide 11절 {n}).</summary>
    public static string Count(long n) => n.ToString("N0", CultureInfo.InvariantCulture);
}
