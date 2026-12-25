using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Selection;

/// <summary>
/// 모형 공간 최상위 엔티티의 경계 상자를 균일 격자에 넣은 공간 인덱스(architecture 5.6, 추가 의존성 없음).
/// 모델이 바뀌면(<see cref="EntityCollection.Version"/>) 다음 질의에서 다시 만든다. 한 스레드(UI)에서만 쓴다.
/// </summary>
public sealed class SceneIndex
{
    private const int LargeSpanCells = 32;

    private readonly DrawingModel _model;
    private readonly List<Item> _items = [];
    private readonly List<int> _large = [];
    private readonly Dictionary<long, List<int>> _cells = [];
    private long _builtVersion = -1;
    private double _cellSize = 1;
    private double _originX;
    private double _originY;
    private int[] _stamp = [];
    private int _query;

    public SceneIndex(DrawingModel model, ITextMetrics? metrics = null)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        Shapes = new EntityShapes(model, metrics ?? ApproxTextMetrics.Instance);
    }

    public DrawingModel Model => _model;

    internal EntityShapes Shapes { get; }

    /// <summary>경계 상자가 있는 최상위 엔티티 수(보이지 않는 것 포함).</summary>
    public int Count
    {
        get
        {
            EnsureBuilt();
            return _items.Count;
        }
    }

    private Extents2? _bounds;

    /// <summary>경계 상자가 있는 객체 전체의 상자.</summary>
    internal Extents2? Bounds
    {
        get
        {
            EnsureBuilt();
            return _bounds;
        }
    }

    internal sealed record Item(Entity Entity, int Order, Extents2 Bounds);

    /// <summary>상자와 경계 상자가 겹치는 항목(그리기 순서 오름차순).</summary>
    internal List<Item> Query(Extents2 rect)
    {
        EnsureBuilt();
        var r = rect.Normalize();
        var hits = new List<int>();
        _query++;
        var spanX = (long)Math.Floor((r.Max.X - _originX) / _cellSize) - (long)Math.Floor((r.Min.X - _originX) / _cellSize) + 1;
        var spanY = (long)Math.Floor((r.Max.Y - _originY) / _cellSize) - (long)Math.Floor((r.Min.Y - _originY) / _cellSize) + 1;
        if (!double.IsFinite(spanX * (double)spanY) || spanX * spanY > _items.Count)
        {
            for (var i = 0; i < _items.Count; i++)
            {
                if (_items[i].Bounds.Overlaps(r))
                {
                    hits.Add(i);
                }
            }
        }
        else
        {
            var x0 = (long)Math.Floor((r.Min.X - _originX) / _cellSize);
            var y0 = (long)Math.Floor((r.Min.Y - _originY) / _cellSize);
            for (var cx = x0; cx < x0 + spanX; cx++)
            {
                for (var cy = y0; cy < y0 + spanY; cy++)
                {
                    if (_cells.TryGetValue(Key(cx, cy), out var list))
                    {
                        foreach (var i in list)
                        {
                            Collect(i, r, hits);
                        }
                    }
                }
            }

            foreach (var i in _large)
            {
                Collect(i, r, hits);
            }
        }

        hits.Sort();
        return hits.Select(i => _items[i]).ToList();
    }

    /// <summary>핸들의 최상위 엔티티에 대한 항목. 없으면 null.</summary>
    internal Item? ItemOf(Handle handle)
    {
        EnsureBuilt();
        return _items.FirstOrDefault(i => i.Entity.Handle == handle);
    }

    private static long Key(long cx, long cy) => (cx << 32) ^ (cy & 0xFFFFFFFFL);

    private void Collect(int i, Extents2 r, List<int> hits)
    {
        if (_stamp[i] != _query && _items[i].Bounds.Overlaps(r))
        {
            _stamp[i] = _query;
            hits.Add(i);
        }
    }

    private void EnsureBuilt()
    {
        var space = _model.ModelSpace;
        if (_builtVersion == space.Version)
        {
            return;
        }

        _items.Clear();
        _large.Clear();
        _cells.Clear();
        var order = 0;
        foreach (var e in space)
        {
            if (Shapes.BoundsOf(e) is { } b)
            {
                _items.Add(new Item(e, order, b));
            }

            order++;
        }

        _bounds = null;
        _stamp = new int[_items.Count];
        _query = 0;
        if (_items.Count > 0)
        {
            var all = _items.Select(i => i.Bounds).Aggregate((a, b) => a.Union(b));
            _bounds = all;
            _originX = all.Min.X;
            _originY = all.Min.Y;
            var side = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(_items.Count)));
            _cellSize = Math.Max(Math.Max(all.Max.X - all.Min.X, all.Max.Y - all.Min.Y) / side, 1e-9);
            for (var i = 0; i < _items.Count; i++)
            {
                var b = _items[i].Bounds;
                var x0 = (long)Math.Floor((b.Min.X - _originX) / _cellSize);
                var x1 = (long)Math.Floor((b.Max.X - _originX) / _cellSize);
                var y0 = (long)Math.Floor((b.Min.Y - _originY) / _cellSize);
                var y1 = (long)Math.Floor((b.Max.Y - _originY) / _cellSize);
                if (x1 - x0 >= LargeSpanCells || y1 - y0 >= LargeSpanCells)
                {
                    _large.Add(i);
                    continue;
                }

                for (var cx = x0; cx <= x1; cx++)
                {
                    for (var cy = y0; cy <= y1; cy++)
                    {
                        var key = Key(cx, cy);
                        if (!_cells.TryGetValue(key, out var list))
                        {
                            _cells[key] = list = [];
                        }

                        list.Add(i);
                    }
                }
            }
        }

        _builtVersion = space.Version;
    }
}
