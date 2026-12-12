using System.Text.Json;

namespace IdpDrawingTool.Desktop.Services;

public sealed record RecentEntry(string Path, DateTimeOffset OpenedAt);

/// <summary>최근 파일(최대 10, recent.json). 경로는 사용자 설정 폴더에만 두고 로그에 남기지 않는다(architecture 7절).</summary>
public interface IRecentFilesStore
{
    IReadOnlyList<RecentEntry> Items { get; }

    event EventHandler? Changed;

    void Add(string path);

    void Remove(string path);

    void Clear();
}

public sealed class RecentFilesStore : IRecentFilesStore
{
    public const int MaxItems = 10;

    private readonly string _file;
    private readonly TimeProvider _time;
    private List<RecentEntry> _items;

    public RecentFilesStore(string file, TimeProvider time)
    {
        _file = file;
        _time = time;
        _items = Read();
    }

    public event EventHandler? Changed;

    public IReadOnlyList<RecentEntry> Items => _items;

    public void Add(string path)
    {
        _items = [new RecentEntry(path, _time.GetLocalNow()), .. _items.Where(i => !Same(i.Path, path))];
        if (_items.Count > MaxItems)
        {
            _items = _items.Take(MaxItems).ToList();
        }

        Persist();
    }

    public void Remove(string path)
    {
        _items = _items.Where(i => !Same(i.Path, path)).ToList();
        Persist();
    }

    public void Clear()
    {
        _items = [];
        Persist();
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private List<RecentEntry> Read()
    {
        try
        {
            return File.Exists(_file)
                ? (JsonSerializer.Deserialize<List<RecentEntry>>(File.ReadAllText(_file)) ?? []).Where(e => !string.IsNullOrWhiteSpace(e?.Path)).Take(MaxItems).ToList()
                : [];
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private void Persist()
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_file)!);
            File.WriteAllText(_file, JsonSerializer.Serialize(_items));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 최근 파일은 편의 기능이라 저장 실패가 작업을 막지 않는다.
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
