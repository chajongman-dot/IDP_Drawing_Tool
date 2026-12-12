using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Selection;

/// <summary>선택한 객체 핸들 모음. 임시 ID → 실제 핸들 교체(<see cref="Remap"/>)를 받는다.</summary>
public sealed class SelectionSet
{
    private readonly HashSet<Handle> _handles = [];

    public IReadOnlySet<Handle> Handles => _handles;

    public int Count => _handles.Count;

    public void Set(IEnumerable<Handle> handles)
    {
        _handles.Clear();
        _handles.UnionWith(handles);
    }

    public void Clear() => _handles.Clear();

    internal void Remap(IReadOnlyDictionary<Handle, Handle> map)
    {
        var mapped = _handles.Select(h => map.TryGetValue(h, out var n) ? n : h).ToList();
        _handles.Clear();
        _handles.UnionWith(mapped);
    }
}
