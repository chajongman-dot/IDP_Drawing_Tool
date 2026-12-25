using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Core.Settings;

namespace IdpDrawingTool.Core.Snapping;

[Flags]
public enum SnapModes
{
    None = 0,
    Endpoint = 1,
    Midpoint = 2,
    Center = 4,
    Intersection = 8,
    Quadrant = 16,
    Perpendicular = 32,
    Tangent = 64,
    All = Endpoint | Midpoint | Center | Intersection | Quadrant | Perpendicular | Tangent,
}

public enum SnapKind { Endpoint, Midpoint, Center, Intersection, Quadrant, Perpendicular, Tangent }

public sealed record SnapResult(Point2 Point, SnapKind Kind, Handle Source);

public static class SnapModesExtensions
{
    /// <summary>설정의 스냅 기본값을 종류 집합으로. 스냅이 꺼져 있으면 <see cref="SnapModes.None"/>.</summary>
    public static SnapModes FromSettings(SnapDefaults d)
    {
        ArgumentNullException.ThrowIfNull(d);
        if (!d.Enabled)
        {
            return SnapModes.None;
        }

        return (d.Endpoint ? SnapModes.Endpoint : 0) | (d.Midpoint ? SnapModes.Midpoint : 0)
               | (d.Center ? SnapModes.Center : 0) | (d.Intersection ? SnapModes.Intersection : 0)
               | (d.Quadrant ? SnapModes.Quadrant : 0) | (d.Perpendicular ? SnapModes.Perpendicular : 0)
               | (d.Tangent ? SnapModes.Tangent : 0);
    }
}

/// <summary>
/// 객체 스냅 후보 계산(architecture 5.6, AC-87). 1차는 끝점·중점만(Q-27). 선·호·폴리선 구간·열린 타원의 끝점과 중점이며
/// 블록 내부 객체는 변환을 적용한 점이다. 원·전체 타원은 후보가 없다. 허용 거리는 10 DIP 를 도면 단위로 환산해 넘긴다.
/// </summary>
public sealed class SnapService
{
    private readonly SceneIndex _index;

    public SnapService(DrawingModel model, ITextMetrics? metrics = null)
        : this(new SceneIndex(model, metrics))
    {
    }

    public SnapService(SceneIndex index)
    {
        _index = index ?? throw new ArgumentNullException(nameof(index));
    }

    /// <summary>
    /// 커서에서 가장 가까운 후보. 거리가 같으면 끝점이 중점보다 앞선다. 후보가 없으면 null.
    /// 잠긴 레이어의 객체에도 스냅한다(선택이 아니므로 표시 필터만 본다).
    /// </summary>
    public SnapResult? Find(
        Point2 cursor, double tolWorld, SnapModes modes, VisibilityFilter filter, IReadOnlyList<Point2>? pendingPath = null, Point2? from = null)
    {
        ArgumentNullException.ThrowIfNull(filter);
        if (modes == SnapModes.None || !cursor.IsFinite || !double.IsFinite(tolWorld) || tolWorld < 0)
        {
            return null;
        }

        SnapResult? best = null;
        var bestDist = double.PositiveInfinity;
        var query = new Extents2(new Point2(cursor.X - tolWorld, cursor.Y - tolWorld), new Point2(cursor.X + tolWorld, cursor.Y + tolWorld));
        foreach (var item in _index.Query(query))
        {
            if (!filter.IsLayerDrawn(item.Entity.Layer))
            {
                continue;
            }

            var points = new List<(Point2 P, SnapKind K)>();
            Collect(item.Entity, Transform2.Identity, item.Entity.Layer, filter, [], points);
            foreach (var (p, kind) in points)
            {
                Consider(p, kind, item.Entity.Handle);
            }
        }

        if (pendingPath is { Count: > 0 })
        {
            // 지금 그리는 폴리선의 꼭짓점·구간 중점(AC-400). 아직 객체가 아니므로 레이어 필터 대상이 아니다.
            Consider(pendingPath[0], SnapKind.Endpoint, Handle.None);
            for (var i = 1; i < pendingPath.Count; i++)
            {
                Consider(pendingPath[i], SnapKind.Endpoint, Handle.None);
                Consider(Mid(pendingPath[i - 1], pendingPath[i]), SnapKind.Midpoint, Handle.None);
            }
        }

        return best;

        void Consider(Point2 p, SnapKind kind, Handle source)
        {
            if (!ModeAllows(modes, kind))
            {
                return;
            }

            var d = Math.Sqrt(((p.X - cursor.X) * (p.X - cursor.X)) + ((p.Y - cursor.Y) * (p.Y - cursor.Y)));
            if (d <= tolWorld && (d < bestDist || (d == bestDist && best is not null && kind == SnapKind.Endpoint && best.Kind == SnapKind.Midpoint)))
            {
                best = new SnapResult(p, kind, source);
                bestDist = d;
            }
        }
    }

    private static bool ModeAllows(SnapModes modes, SnapKind kind) =>
        kind == SnapKind.Endpoint ? modes.HasFlag(SnapModes.Endpoint) : modes.HasFlag(SnapModes.Midpoint);

    private static Point2 Mid(Point2 a, Point2 b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    private static void AddSegment(List<(Point2, SnapKind)> sink, Transform2 t, Point2 a, Point2 b)
    {
        var ta = t.Apply(a);
        var tb = t.Apply(b);
        sink.Add((ta, SnapKind.Endpoint));
        sink.Add((tb, SnapKind.Endpoint));
        sink.Add((Mid(ta, tb), SnapKind.Midpoint));
    }

    private static void AddArc(List<(Point2, SnapKind)> sink, Transform2 t, Point2 c, double r, double start, double sweep)
    {
        Point2 At(double a) => new(c.X + (r * Math.Cos(a)), c.Y + (r * Math.Sin(a)));
        sink.Add((t.Apply(At(start)), SnapKind.Endpoint));
        sink.Add((t.Apply(At(start + sweep)), SnapKind.Endpoint));
        sink.Add((t.Apply(At(start + (sweep / 2))), SnapKind.Midpoint));
    }

    private void Collect(
        Entity e, Transform2 t, string effectiveLayer, VisibilityFilter filter, List<string> stack, List<(Point2, SnapKind)> sink)
    {
        switch (e)
        {
            case LineEntity l:
                AddSegment(sink, t, l.Start, l.End);
                break;
            case ArcEntity a:
                AddArc(sink, t, a.Center, a.Radius, a.StartAngle, EntityShapes.ArcSweep(a.StartAngle, a.EndAngle));
                break;
            case PolylineEntity p:
                CollectPolyline(p, t, sink);
                break;
            case PointEntity pt:
                sink.Add((t.Apply(pt.Position), SnapKind.Endpoint));
                break;
            case SolidEntity so:
                foreach (var v in so.Vertices.Distinct())
                {
                    sink.Add((t.Apply(v), SnapKind.Endpoint));
                }

                break;
            case EllipseEntity el when !EntityShapes.IsFullEllipse(el):
                var end = el.EndParam <= el.StartParam ? el.EndParam + ArcPrim.TwoPi : el.EndParam;
                sink.Add((t.Apply(EntityShapes.EllipsePoint(el, el.StartParam)), SnapKind.Endpoint));
                sink.Add((t.Apply(EntityShapes.EllipsePoint(el, end)), SnapKind.Endpoint));
                sink.Add((t.Apply(EntityShapes.EllipsePoint(el, (el.StartParam + end) / 2)), SnapKind.Midpoint));
                break;
            case InsertEntity ins when _index.Model.Blocks.TryGetValue(ins.BlockName, out var block)
                                       && stack.Count < EntityShapes.MaxBlockDepth && !stack.Contains(ins.BlockName, StringComparer.OrdinalIgnoreCase):
                var local = t.Compose(Transform2.ForInsert(block.BasePoint, ins.Insert, ins.Scale, ins.Rotation));
                stack.Add(ins.BlockName);
                CollectChildren(block.Entities, local, effectiveLayer, filter, stack, sink);
                stack.RemoveAt(stack.Count - 1);
                break;
            case DimensionEntity d when d.BlockName.Length > 0 && _index.Model.Blocks.TryGetValue(d.BlockName, out var dimBlock)
                                        && stack.Count < EntityShapes.MaxBlockDepth:
                CollectChildren(dimBlock.Entities, t.Compose(d.BlockTransform()), effectiveLayer, filter, stack, sink);
                break;
            default:
                break;
        }
    }

    private void CollectChildren(
        IEnumerable<Entity> children, Transform2 t, string parentLayer, VisibilityFilter filter, List<string> stack, List<(Point2, SnapKind)> sink)
    {
        foreach (var child in children)
        {
            var layer = EntityShapes.EffectiveLayer(child.Layer, parentLayer);
            if (filter.IsLayerDrawn(layer))
            {
                Collect(child, t, layer, filter, stack, sink);
            }
        }
    }

    private static void CollectPolyline(PolylineEntity p, Transform2 t, List<(Point2, SnapKind)> sink)
    {
        var v = p.Vertices;
        if (v.Count < 2)
        {
            return;
        }

        var count = p.IsClosed ? v.Count : v.Count - 1;
        for (var i = 0; i < count; i++)
        {
            var a = v[i];
            var b = v[(i + 1) % v.Count].Point;
            if (a.Bulge == 0 || a.Point == b)
            {
                AddSegment(sink, t, a.Point, b);
            }
            else
            {
                var arc = BulgeArc.From(a.Point, b, a.Bulge);
                AddArc(sink, t, arc.Center, arc.Radius, arc.Start, arc.Sweep);
            }
        }
    }
}
