using System.Collections;

namespace IdpDrawingTool.Core.Model;

/// <summary>그리기 순서를 유지하는 엔티티 모음. 핸들 조회는 O(1). 변경은 편집 명령만 한다(internal).</summary>
public sealed class EntityCollection : IReadOnlyList<Entity>
{
    private readonly List<Entity> _list;
    private Dictionary<Handle, int> _index = [];

    public EntityCollection(IEnumerable<Entity>? entities = null)
    {
        _list = [.. entities ?? []];
        Reindex();
    }

    public int Count => _list.Count;

    /// <summary>내용이 바뀔 때마다 늘어나는 번호. 공간 인덱스 같은 파생 캐시가 낡았는지 보는 데 쓴다.</summary>
    public long Version { get; private set; }

    public Entity this[int index] => _list[index];

    public bool Contains(Handle handle) => _index.ContainsKey(handle);

    public bool TryGet(Handle handle, out Entity entity)
    {
        if (_index.TryGetValue(handle, out var i))
        {
            entity = _list[i];
            return true;
        }

        entity = null!;
        return false;
    }

    public IEnumerator<Entity> GetEnumerator() => _list.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    internal void Add(Entity entity)
    {
        if (!_index.TryAdd(entity.Handle, _list.Count))
        {
            throw new InvalidOperationException($"duplicate handle {entity.Handle}");
        }

        _list.Add(entity);
        Version++;
    }

    internal void Replace(Entity entity)
    {
        if (!_index.TryGetValue(entity.Handle, out var i))
        {
            throw new KeyNotFoundException(entity.Handle.ToString());
        }

        _list[i] = entity;
        Version++;
    }

    /// <summary>핸들 집합에 든 엔티티를 한 번에 지우고 (원래 위치, 엔티티)를 위치 오름차순으로 돌려준다.</summary>
    internal List<(int Index, Entity Entity)> RemoveRange(IReadOnlySet<Handle> handles)
    {
        var removed = new List<(int, Entity)>();
        for (var i = 0; i < _list.Count; i++)
        {
            if (handles.Contains(_list[i].Handle))
            {
                removed.Add((i, _list[i]));
            }
        }

        if (removed.Count > 0)
        {
            _list.RemoveAll(e => handles.Contains(e.Handle));
            Reindex();
        }

        return removed;
    }

    /// <summary><see cref="RemoveRange"/>가 돌려준 (위치, 엔티티)를 원래 위치에 되돌린다(위치 오름차순).</summary>
    internal void RestoreRange(IReadOnlyList<(int Index, Entity Entity)> items)
    {
        foreach (var (index, entity) in items)
        {
            if (_index.ContainsKey(entity.Handle))
            {
                throw new InvalidOperationException($"duplicate handle {entity.Handle}");
            }

            _list.Insert(Math.Min(index, _list.Count), entity);
        }

        Reindex();
    }

    internal void RemoveHandles(IEnumerable<Handle> handles) => RemoveRange(new HashSet<Handle>(handles));

    /// <summary>핸들을 바꾼다(임시 ID → 실제 핸들). 엔티티 안의 하위 핸들도 함께 바뀐다.</summary>
    internal void Remap(IReadOnlyDictionary<Handle, Handle> map)
    {
        Handle Map(Handle h) => map.TryGetValue(h, out var n) ? n : h;
        for (var i = 0; i < _list.Count; i++)
        {
            _list[i] = _list[i].WithHandles(Map);
        }

        Reindex();
    }

    private void Reindex()
    {
        Version++;
        var index = new Dictionary<Handle, int>(_list.Count);
        for (var i = 0; i < _list.Count; i++)
        {
            if (!index.TryAdd(_list[i].Handle, i))
            {
                throw new InvalidOperationException($"duplicate handle {_list[i].Handle}");
            }
        }

        _index = index;
    }
}
