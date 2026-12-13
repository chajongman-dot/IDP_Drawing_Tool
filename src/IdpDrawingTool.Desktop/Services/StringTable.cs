using System.Collections.Frozen;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;

namespace IdpDrawingTool.Desktop.Services;

public enum AppLanguage { Ko, En }

/// <summary>
/// 화면 문구 조회표의 불변 스냅샷(architecture 5.10.2). 영어 덧씌움 사전이 있으면 영어 키가 우선이고 없는 키는 한국어로 대체한다.
/// 언어를 바꾸면 스냅샷을 통째로 교체하므로 오래된 캐시가 남지 않고 스레드에 안전하다.
/// </summary>
public sealed class StringTable
{
    private const string BaseUri = "avares://IdpDrawingTool/";
    private static readonly object Gate = new();
    private static StringTable? _current;
    private static Loaded? _ko;
    private static Loaded? _en;

    private readonly FrozenDictionary<string, string> _map;

    private StringTable(AppLanguage language, FrozenDictionary<string, string> map)
    {
        Language = language;
        _map = map;
    }

    public static StringTable Empty { get; } = new(AppLanguage.Ko, FrozenDictionary<string, string>.Empty);

    /// <summary>지금 쓰는 스냅샷. 아직 없으면 한국어로 만든다(만들 수 없으면 빈 표: 키 이름이 그대로 보인다).</summary>
    public static StringTable Current
    {
        get
        {
            var t = Volatile.Read(ref _current);
            if (t is not null)
            {
                return t;
            }

            lock (Gate)
            {
                _current ??= TryBuild(AppLanguage.Ko) ?? Empty;
                return _current;
            }
        }
    }

    public AppLanguage Language { get; }

    public int Count => _map.Count;

    public IEnumerable<string> Keys => _map.Keys;

    public bool TryGet(string key, out string value) => _map.TryGetValue(key, out value!);

    /// <summary>이 언어의 스냅샷을 현재로 정한다.</summary>
    internal static StringTable Install(AppLanguage language)
    {
        var table = TryBuild(language) ?? Empty;
        Volatile.Write(ref _current, table);
        return table;
    }

    /// <summary>시험용: 영어·한국어 사전을 직접 주고 스냅샷을 만들어 현재로 정한다(없는 키는 한국어로 대체되는지 확인).</summary>
    internal static StringTable InstallForTests(AppLanguage language, IReadOnlyDictionary<string, string> ko, IReadOnlyDictionary<string, string> en)
    {
        var table = Create(language, ko, en);
        Volatile.Write(ref _current, table);
        return table;
    }

    /// <summary>시험용: 스냅샷을 지워 처음 상태(한국어)로 되돌린다. 읽어 둔 사전 객체는 다시 쓴다.</summary>
    internal static void ResetForTests()
    {
        lock (Gate)
        {
            _current = null;
        }
    }

    public static StringTable Create(AppLanguage language, IReadOnlyDictionary<string, string> ko, IReadOnlyDictionary<string, string> en)
    {
        var map = new Dictionary<string, string>(ko, StringComparer.Ordinal);
        if (language == AppLanguage.En)
        {
            foreach (var (k, v) in en)
            {
                map[k] = v;
            }
        }

        return new StringTable(language, map.ToFrozenDictionary(StringComparer.Ordinal));
    }

    /// <summary>앱 리소스 사전(Strings.axaml, Strings.en.axaml)에서 만든다. 한 번 읽은 사전 객체는 다시 쓴다.</summary>
    private static StringTable? TryBuild(AppLanguage language)
    {
        try
        {
            var ko = Korean();
            return Create(language, ko.Map, language == AppLanguage.En ? English().Map : new Dictionary<string, string>());
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or ArgumentException or NullReferenceException)
        {
            return null;
        }
    }

    internal static Loaded Korean()
    {
        lock (Gate)
        {
            return _ko ??= Load("Resources/Strings.axaml");
        }
    }

    internal static Loaded English()
    {
        lock (Gate)
        {
            return _en ??= Load("Resources/Strings.en.axaml");
        }
    }

    private static Loaded Load(string path)
    {
        var include = new ResourceInclude(new Uri(BaseUri)) { Source = new Uri(BaseUri + path) };
        var dict = (ResourceDictionary)include.Loaded;
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (k, v) in (IDictionary<object, object?>)dict)
        {
            if (k is string key && v is string value)
            {
                map[key] = value;
            }
        }

        return new Loaded(dict, map);
    }

    internal sealed record Loaded(ResourceDictionary Dictionary, IReadOnlyDictionary<string, string> Map);
}
