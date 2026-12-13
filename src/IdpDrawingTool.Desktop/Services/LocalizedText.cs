namespace IdpDrawingTool.Desktop.Services;

/// <summary>
/// 문구 키 + 인자. 문자열 대신 이것을 쥐고 있으면 <see cref="ToString"/>이 부를 때마다 현재 언어로 만들어 주므로
/// 언어를 바꾸면 이미 표시 중인 알림·상태 안내가 새 언어로 다시 그려진다(architecture 5.10.2, AC-180).
/// 도면 값(레이어 이름, 파일 이름)은 인자로 넘기며 번역하지 않는다.
/// </summary>
public sealed class LocalizedText
{
    private readonly string? _key;
    private readonly string? _literal;
    private readonly (string Name, object? Value)[] _args;
    private readonly LocalizedText[]? _parts;

    private LocalizedText(string? key, string? literal, (string Name, object? Value)[] args, LocalizedText[]? parts = null)
    {
        _key = key;
        _literal = literal;
        _args = args;
        _parts = parts;
    }

    /// <summary>키가 없는(이미 만들어진) 문자열이면 null.</summary>
    public string? Key => _key;

    public static LocalizedText Of(string key, params (string Name, object? Value)[] args) => new(key, null, args);

    /// <summary>번역 대상이 아닌 이미 만들어진 문구(서버·도면 값 등). 언어를 바꿔도 그대로다.</summary>
    public static LocalizedText Literal(string text) => new(null, text, []);

    /// <summary>여러 문구를 공백(또는 지정한 구분자)으로 이어 붙인 문구. 각 조각이 부를 때마다 현재 언어로 만들어진다.</summary>
    public static LocalizedText Concat(string separator, params LocalizedText[] parts) => new(null, separator, [], parts);

    public static implicit operator LocalizedText(string text) => Literal(text);

    public override string ToString() =>
        _parts is not null ? string.Join(_literal ?? string.Empty, _parts.Select(p => p.ToString())) :
        _key is null ? _literal ?? string.Empty : _args.Length == 0 ? Strings.Get(_key) : Strings.Format(_key, _args);
}
