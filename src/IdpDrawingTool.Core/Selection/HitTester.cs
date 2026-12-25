using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Selection;

/// <summary>
/// 클릭·창·교차 선택(architecture 5.6, AC-23~AC-27). 허용 거리는 호출자(캔버스)가 5 DIP 를 도면 단위로 환산해 넘긴다.
/// 읽기 전용 도면에서도 선택은 된다(편집만 막힌다, AC-30·3.4). 블록 참조는 최상위 INSERT 단위로 선택하되 판정은 내부 기하로 한다.
/// </summary>
public sealed class HitTester
{
    private readonly SceneIndex _index;

    public HitTester(DrawingModel model, ITextMetrics? metrics = null)
        : this(new SceneIndex(model, metrics))
    {
    }

    public HitTester(SceneIndex index)
    {
        _index = index ?? throw new ArgumentNullException(nameof(index));
    }

    /// <summary>점 근처 객체. 후보가 여럿이면 그리기 순서상 나중(위) 객체. 없으면 null.</summary>
    public Handle? Pick(Point2 p, double tolWorld, VisibilityFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        if (!p.IsFinite || !double.IsFinite(tolWorld) || tolWorld < 0)
        {
            return null;
        }

        var query = new Extents2(new Point2(p.X - tolWorld, p.Y - tolWorld), new Point2(p.X + tolWorld, p.Y + tolWorld));
        var candidates = _index.Query(query);
        for (var i = candidates.Count - 1; i >= 0; i--)
        {
            var item = candidates[i];
            if (!filter.IsVisible(item.Entity))
            {
                continue;
            }

            var prims = VisiblePrims(item.Entity, filter);
            if (prims.Any(prim => prim.DistanceTo(p) <= tolWorld))
            {
                return item.Entity.Handle;
            }
        }

        return null;
    }

    /// <summary>
    /// 창 선택(<paramref name="crossing"/> = false, 완전 포함, 경계 위 포함) 또는 교차 선택(걸치거나 안에 든 것).
    /// 결과는 그리기 순서.
    /// </summary>
    public IReadOnlyList<Handle> Window(Extents2 rect, bool crossing, VisibilityFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var r = rect.Normalize();
        var result = new List<Handle>();
        foreach (var item in _index.Query(r))
        {
            if (!filter.IsVisible(item.Entity))
            {
                continue;
            }

            var prims = VisiblePrims(item.Entity, filter);
            if (prims.Count == 0)
            {
                continue;
            }

            var selected = crossing
                ? prims.Any(p => p.Intersects(r))
                : EntityShapes.UnionBounds(prims) is { } b && r.Contains(b);
            if (selected)
            {
                result.Add(item.Entity.Handle);
            }
        }

        return result;
    }

    /// <summary>
    /// 자르기·연장의 경계(AC-473): <paramref name="area"/>와 겹치는 최상위 선·원·호·폴리선 중 <paramref name="filter"/>로 보이는 것.
    /// 대상 자신은 뺀다. 교차점은 여기서 계산하지 않는다(AC-487).
    /// </summary>
    public IReadOnlyList<Curve2> Boundaries(Extents2 area, VisibilityFilter filter, Handle exclude)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var result = new List<Curve2>();
        foreach (var item in _index.Query(area))
        {
            if (item.Entity.Handle != exclude && CurveParts.Supports(item.Entity) && filter.IsVisible(item.Entity))
            {
                result.AddRange(CurveParts.Of(item.Entity));
            }
        }

        return result;
    }

    /// <summary>모형 공간 객체 전체의 경계 상자. 객체가 없으면 null.</summary>
    public Extents2? DrawingBounds => _index.Bounds;

    private List<Prim> VisiblePrims(Entity e, VisibilityFilter filter)
    {
        var prims = new List<Prim>();
        _index.Shapes.Emit(e, filter.IsLayerDrawn, prims);
        return prims;
    }
}
