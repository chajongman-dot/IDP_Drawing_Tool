using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Selection;

/// <summary>선택한 객체 핸들 모음. 임시 ID → 실제 핸들 교체(<see cref="Remap"/>)를 받는다.</summary>
public sealed class SelectionSet
{
    private readonly HashSet<Handle> _handles = [];

    public IReadOnlySet<Handle> Handles => _handles;

    public int Count => _handles.Count;

    public event EventHandler? Changed;

    public void Set(IEnumerable<Handle> handles)
    {
        var next = new HashSet<Handle>(handles);
        if (!next.SetEquals(_handles))
        {
            _handles.Clear();
            _handles.UnionWith(next);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Add(Handle handle)
    {
        if (_handles.Add(handle))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Shift+클릭: 선택된 객체는 빠진다(AC-26).</summary>
    public void Remove(Handle handle)
    {
        if (_handles.Remove(handle))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Esc: 모두 해제(AC-26).</summary>
    public void Clear()
    {
        if (_handles.Count > 0)
        {
            _handles.Clear();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    internal void Remap(IReadOnlyDictionary<Handle, Handle> map)
    {
        if (!_handles.Any(map.ContainsKey))
        {
            return;
        }

        var mapped = _handles.Select(h => map.TryGetValue(h, out var n) ? n : h).ToList();
        _handles.Clear();
        _handles.UnionWith(mapped);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
