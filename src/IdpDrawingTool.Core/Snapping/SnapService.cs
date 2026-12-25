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
/// 객체 스냅 후보 계산(architecture 5.6·5.18). 점 후보(끝점·중점·중심·교차점·사분점)와 곡선 후보(수직·접점·선 위에서 잡은 중심)를
/// 모두 모은 뒤 우선순위(AC-450)로 하나를 고른다. 블록 내부 객체는 변환을 적용한다. 허용 거리는 10 DIP 를 도면 단위로 환산해 넘긴다.
/// </summary>
public sealed class SnapService
{
    /// <summary>교차점 계산에 쓰는 곡선 수 상한(커서에 가까운 것부터, AC-460).</summary>
    public const int MaxIntersectionCurves = 200;

    private readonly SceneIndex _index;

    /// <summary>경계 상자 밖에 있을 수 있는 호 중심(X 정렬). 모델이 바뀌면 다시 만든다.</summary>
    private List<FarCenter>? _centers;
    private long _centersVersion = -1;

    public SnapService(DrawingModel model, ITextMetrics? metrics = null)
        : this(new SceneIndex(model, metrics))
    {
    }

    public SnapService(SceneIndex index)
    {
        _index = index ?? throw new ArgumentNullException(nameof(index));
    }

    /// <summary>
    /// 우선순위(AC-450): 점 후보 중 가장 가까운 것(1픽셀 = <paramref name="tolWorld"/>/10 이내는 끝점 &gt; 교차점 &gt; 중점 &gt; 중심 &gt; 사분점),
    /// 없으면 수직 &gt; 접점, 그것도 없으면 원·호의 선 위에서 잡은 중심. 후보가 없으면 null.
    /// <paramref name="from"/>은 직전 점이며 없으면 수직·접점이 없다(AC-449).
    /// <paramref name="exclude"/>의 객체는 교차점·중심을 포함한 모든 후보에서 뺀다(끌어서 이동 중인 대상, AC-452).
    /// 잠긴 레이어의 객체에도 스냅한다(선택이 아니므로 표시 필터만 본다).
    /// </summary>
    public SnapResult? Find(
        Point2 cursor, double tolWorld, SnapModes modes, VisibilityFilter filter, IReadOnlyList<Point2>? pendingPath = null, Point2? from = null,
        IReadOnlySet<Handle>? exclude = null)
    {
        ArgumentNullException.ThrowIfNull(filter);
        if (modes == SnapModes.None || !cursor.IsFinite || !double.IsFinite(tolWorld) || tolWorld < 0)
        {
            return null;
        }

        var found = new Candidates(cursor, tolWorld, modes, from);
        var query = new Extents2(new Point2(cursor.X - tolWorld, cursor.Y - tolWorld), new Point2(cursor.X + tolWorld, cursor.Y + tolWorld));
        var stack = new List<string>();
        foreach (var item in _index.Query(query))
        {
            if (!filter.IsLayerDrawn(item.Entity.Layer) || exclude?.Contains(item.Entity.Handle) == true)
            {
                continue;
            }

            found.Source = item.Entity.Handle;
            Collect(item.Entity, Transform2.Identity, item.Entity.Layer, filter, stack, found);
        }

        if (pendingPath is { Count: > 0 })
        {
            // 지금 그리는 폴리선의 꼭짓점·구간 중점(AC-400). 아직 객체가 아니므로 레이어 필터 대상이 아니다.
            found.Source = Handle.None;
            found.Point(pendingPath[0], SnapKind.Endpoint);
            for (var i = 1; i < pendingPath.Count; i++)
            {
                found.Point(pendingPath[i], SnapKind.Endpoint);
                found.Point(Mid(pendingPath[i - 1], pendingPath[i]), SnapKind.Midpoint);
                found.PendingSegment(pendingPath[i - 1], pendingPath[i]);
            }
        }

        if (modes.HasFlag(SnapModes.Center))
        {
            AddFarCenters(found, filter, exclude);
        }

        found.AddIntersections();
        return found.Best();
    }

    private static Point2 Mid(Point2 a, Point2 b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    private static void AddSegment(Candidates sink, Transform2 t, Point2 a, Point2 b)
    {
        var ta = t.Apply(a);
        var tb = t.Apply(b);
        sink.Point(ta, SnapKind.Endpoint);
        sink.Point(tb, SnapKind.Endpoint);
        sink.Point(Mid(ta, tb), SnapKind.Midpoint);
        sink.Curve(Curve2.Segment(ta, tb));
    }

    /// <summary>닮음 변환(회전·균일 축척·거울)에서만 원·호가 원·호로 남는다. 변환 규칙은 <see cref="EntityShapes.AddArc"/>와 같다.</summary>
    private static Curve2? WorldArc(Transform2 t, Point2 center, double radius, double start, double sweep)
    {
        if (!t.IsSimilarity)
        {
            return null;
        }

        var scale = Math.Sqrt((t.M11 * t.M11) + (t.M21 * t.M21));
        var phi = Math.Atan2(t.M21, t.M11);
        return Curve2.Arc(t.Apply(center), radius * scale, t.Determinant >= 0 ? start + phi : phi - (start + sweep), sweep);
    }

    /// <summary>사분점·중심(선 위 판정)·곡선. 비균일 축척 블록 안에서는 중심만(AC-446).</summary>
    private static void AddRound(Candidates sink, Transform2 t, Point2 c, double r, double start, double sweep, bool centerOnLine)
    {
        sink.Point(t.Apply(c), SnapKind.Center);
        if (WorldArc(t, c, r, start, sweep) is not { } arc)
        {
            return;
        }

        sink.Curve(arc, centerOnLine);
        var o = arc.Center;
        var q = arc.Radius;
        Quadrant(0, new Point2(o.X + q, o.Y));
        Quadrant(Math.PI / 2, new Point2(o.X, o.Y + q));
        Quadrant(Math.PI, new Point2(o.X - q, o.Y));
        Quadrant(Math.PI * 3 / 2, new Point2(o.X, o.Y - q));

        void Quadrant(double angle, Point2 p)
        {
            if (CurveMath.InSweep(arc, angle))
            {
                sink.Point(p, SnapKind.Quadrant);
            }
        }
    }

    private static void AddArc(Candidates sink, Transform2 t, Point2 c, double r, double start, double sweep, bool centerOnLine)
    {
        Point2 At(double a) => new(c.X + (r * Math.Cos(a)), c.Y + (r * Math.Sin(a)));
        sink.Point(t.Apply(At(start)), SnapKind.Endpoint);
        sink.Point(t.Apply(At(start + sweep)), SnapKind.Endpoint);
        sink.Point(t.Apply(At(start + (sweep / 2))), SnapKind.Midpoint);
        AddRound(sink, t, c, r, start, sweep, centerOnLine);
    }

    private void Collect(Entity e, Transform2 t, string effectiveLayer, VisibilityFilter filter, List<string> stack, Candidates sink)
    {
        switch (e)
        {
            case LineEntity l:
                AddSegment(sink, t, l.Start, l.End);
                break;
            case ArcEntity a:
                AddArc(sink, t, a.Center, a.Radius, a.StartAngle, EntityShapes.ArcSweep(a.StartAngle, a.EndAngle), centerOnLine: true);
                break;
            case CircleEntity c:
                AddRound(sink, t, c.Center, c.Radius, 0, Math.PI * 2, centerOnLine: true);
                break;
            case PolylineEntity p:
                CollectPolyline(p, t, sink);
                break;
            case PointEntity pt:
                sink.Point(t.Apply(pt.Position), SnapKind.Endpoint);
                break;
            case SolidEntity so:
                foreach (var v in so.Vertices.Distinct())
                {
                    sink.Point(t.Apply(v), SnapKind.Endpoint);
                }

                break;
            case EllipseEntity el:
                sink.Point(t.Apply(el.Center), SnapKind.Center);
                if (!EntityShapes.IsFullEllipse(el))
                {
                    var end = el.EndParam <= el.StartParam ? el.EndParam + ArcPrim.TwoPi : el.EndParam;
                    sink.Point(t.Apply(EntityShapes.EllipsePoint(el, el.StartParam)), SnapKind.Endpoint);
                    sink.Point(t.Apply(EntityShapes.EllipsePoint(el, end)), SnapKind.Endpoint);
                    sink.Point(t.Apply(EntityShapes.EllipsePoint(el, (el.StartParam + end) / 2)), SnapKind.Midpoint);
                }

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
        IEnumerable<Entity> children, Transform2 t, string parentLayer, VisibilityFilter filter, List<string> stack, Candidates sink)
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

    private static void CollectPolyline(PolylineEntity p, Transform2 t, Candidates sink)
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
                AddArc(sink, t, arc.Center, arc.Radius, arc.Start, arc.Sweep, centerOnLine: false);
            }
        }
    }

    // ---- 경계 상자 밖 중심 -----------------------------------------------------------

    private readonly record struct FarCenter(Point2 Point, string[] Layers, Handle Source);

    private void AddFarCenters(Candidates found, VisibilityFilter filter, IReadOnlySet<Handle>? exclude)
    {
        var space = _index.Model.ModelSpace;
        if (_centers is null || _centersVersion != space.Version)
        {
            var list = new List<FarCenter>();
            foreach (var e in space)
            {
                Centers(e, Transform2.Identity, [e.Layer], [], e.Handle, list);
            }

            list.Sort((a, b) => a.Point.X.CompareTo(b.Point.X));
            _centers = list;
            _centersVersion = space.Version;
        }

        var lo = 0;
        var hi = _centers.Count;
        var min = found.Cursor.X - found.Tolerance;
        while (lo < hi)
        {
            var mid = (lo + hi) / 2;
            if (_centers[mid].Point.X < min)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid;
            }
        }

        for (var i = lo; i < _centers.Count && _centers[i].Point.X <= found.Cursor.X + found.Tolerance; i++)
        {
            var c = _centers[i];
            if (c.Layers.All(filter.IsLayerDrawn) && exclude?.Contains(c.Source) != true)
            {
                found.Source = c.Source;
                found.Point(c.Point, SnapKind.Center);
            }
        }
    }

    private void Centers(Entity e, Transform2 t, string[] layers, List<string> stack, Handle source, List<FarCenter> sink)
    {
        void Add(Point2 p)
        {
            var w = t.Apply(p);
            if (w.IsFinite)
            {
                sink.Add(new FarCenter(w, layers, source));
            }
        }

        void Children(IEnumerable<Entity> children, Transform2 local)
        {
            foreach (var child in children)
            {
                var layer = EntityShapes.EffectiveLayer(child.Layer, layers[^1]);
                Centers(child, local, layer == layers[^1] ? layers : [.. layers, layer], stack, source, sink);
            }
        }

        switch (e)
        {
            case ArcEntity a:
                Add(a.Center);
                break;
            case CircleEntity c when stack.Count > 0: // 최상위 원의 중심은 경계 상자 안이라 질의로 잡힌다.
                Add(c.Center);
                break;
            case EllipseEntity el:
                Add(el.Center);
                break;
            case PolylineEntity p when p.Vertices.Count >= 2:
                var v = p.Vertices;
                for (var i = 0; i < (p.IsClosed ? v.Count : v.Count - 1); i++)
                {
                    var b = v[(i + 1) % v.Count].Point;
                    if (v[i].Bulge != 0 && v[i].Point != b)
                    {
                        Add(BulgeArc.From(v[i].Point, b, v[i].Bulge).Center);
                    }
                }

                break;
            case InsertEntity ins when _index.Model.Blocks.TryGetValue(ins.BlockName, out var block)
                                       && stack.Count < EntityShapes.MaxBlockDepth && !stack.Contains(ins.BlockName, StringComparer.OrdinalIgnoreCase):
                stack.Add(ins.BlockName);
                Children(block.Entities, t.Compose(Transform2.ForInsert(block.BasePoint, ins.Insert, ins.Scale, ins.Rotation)));
                stack.RemoveAt(stack.Count - 1);
                break;
            case DimensionEntity d when d.BlockName.Length > 0 && _index.Model.Blocks.TryGetValue(d.BlockName, out var dimBlock)
                                        && stack.Count < EntityShapes.MaxBlockDepth:
                stack.Add(d.BlockName);
                Children(dimBlock.Entities, t.Compose(d.BlockTransform()));
                stack.RemoveAt(stack.Count - 1);
                break;
            default:
                break;
        }
    }

    // ---- 후보 모으기와 고르기 -------------------------------------------------------

    private readonly record struct Hit(SnapResult Result, double Distance);

    private sealed class Candidates(Point2 cursor, double tolerance, SnapModes modes, Point2? from)
    {
        private readonly List<Hit> _points = [];
        private readonly List<(Curve2 Curve, Handle Source, double Distance)> _curves = [];
        private double _nearest = double.PositiveInfinity;
        private double _curveCutoff = double.PositiveInfinity;
        private Hit? _onLine;
        private Hit? _perpendicular;
        private Hit? _tangent;

        public Point2 Cursor => cursor;

        public double Tolerance => tolerance;

        /// <summary>지금 모으는 객체의 핸들.</summary>
        public Handle Source { get; set; }

        public void Point(Point2 p, SnapKind kind)
        {
            if (!modes.HasFlag(Flag(kind)))
            {
                return;
            }

            var d = CurveMath.Distance(p, cursor);
            // 가장 가까운 것보다 1픽셀 넘게 먼 점은 고를 일이 없어 담지 않는다.
            if (d <= tolerance && d <= _nearest + (tolerance / 10))
            {
                _nearest = Math.Min(_nearest, d);
                _points.Add(new Hit(new SnapResult(p, kind, Source), d));
            }
        }

        /// <summary>커서 허용 범위를 지나는 곡선만 쓴다.</summary>
        public void Curve(Curve2 curve, bool centerOnLine = false)
        {
            var onLine = centerOnLine && modes.HasFlag(SnapModes.Center);
            var crossing = modes.HasFlag(SnapModes.Intersection);
            var perpendicular = from is not null && modes.HasFlag(SnapModes.Perpendicular);
            var tangent = from is not null && curve.IsArc && modes.HasFlag(SnapModes.Tangent);
            if (!onLine && !crossing && !perpendicular && !tangent)
            {
                return;
            }

            var d = CurveMath.DistanceTo(curve, cursor);
            if (d > tolerance)
            {
                return;
            }

            if (crossing)
            {
                AddCrossing(curve, Source, d);
            }

            // 결과 점은 커서에서 멀어도 된다. 해가 둘이면 커서에 가까운 쪽, 객체가 여럿이면 커서에 가까운 객체.
            if (perpendicular)
            {
                Offer(ref _perpendicular, CurveMath.PerpendicularFeet(from!.Value, curve), SnapKind.Perpendicular, d);
            }

            if (tangent)
            {
                Offer(ref _tangent, CurveMath.TangentPoints(from!.Value, curve), SnapKind.Tangent, d);
            }

            if (onLine && (_onLine is not { } best || d < best.Distance))
            {
                _onLine = new Hit(new SnapResult(curve.Center, SnapKind.Center, Source), d);
            }
        }

        private void Offer(ref Hit? slot, IReadOnlyList<Point2> solutions, SnapKind kind, double curveDistance)
        {
            if (solutions.Count > 0 && (slot is not { } best || curveDistance < best.Distance))
            {
                var p = solutions.MinBy(s => CurveMath.Distance(s, cursor));
                slot = new Hit(new SnapResult(p, kind, Source), curveDistance);
            }
        }

        /// <summary>커서에 가까운 <see cref="MaxIntersectionCurves"/>개만 남긴다(모으는 중에도 줄여 메모리를 묶는다).</summary>
        private void AddCrossing(Curve2 curve, Handle source, double distance)
        {
            if (distance >= _curveCutoff)
            {
                return;
            }

            _curves.Add((curve, source, distance));
            if (_curves.Count >= MaxIntersectionCurves * 2)
            {
                TrimCurves();
                _curveCutoff = _curves[^1].Distance;
            }
        }

        private void TrimCurves()
        {
            if (_curves.Count > MaxIntersectionCurves)
            {
                _curves.Sort((a, b) => a.Distance.CompareTo(b.Distance));
                _curves.RemoveRange(MaxIntersectionCurves, _curves.Count - MaxIntersectionCurves);
            }
        }

        /// <summary>지금 그리는 폴리선의 구간: 교차점 대상이지만 객체가 아니라 수직·접점·중심 대상은 아니다.</summary>
        public void PendingSegment(Point2 a, Point2 b)
        {
            var curve = Curve2.Segment(a, b);
            if (modes.HasFlag(SnapModes.Intersection) && CurveMath.DistanceTo(curve, cursor) is var d && d <= tolerance)
            {
                AddCrossing(curve, Handle.None, d);
            }
        }

        /// <summary>커서 허용 범위를 지나는 곡선 쌍만 계산한다(도면 전체를 미리 계산하지 않는다).</summary>
        public void AddIntersections()
        {
            if (!modes.HasFlag(SnapModes.Intersection))
            {
                return;
            }

            TrimCurves();
            for (var i = 0; i < _curves.Count; i++)
            {
                for (var j = i + 1; j < _curves.Count; j++)
                {
                    foreach (var p in CurveMath.Intersect(_curves[i].Curve, _curves[j].Curve, cursor))
                    {
                        Source = _curves[i].Source;
                        Point(p, SnapKind.Intersection);
                    }
                }
            }
        }

        public SnapResult? Best()
        {
            if (_points.Count == 0)
            {
                return (_perpendicular ?? _tangent ?? _onLine)?.Result;
            }

            var limit = _nearest + (tolerance / 10); // 1픽셀 이내는 같은 거리로 본다.
            Hit? best = null;
            foreach (var h in _points)
            {
                if (h.Distance <= limit && (best is not { } b || Rank(h.Result.Kind) < Rank(b.Result.Kind)
                    || (Rank(h.Result.Kind) == Rank(b.Result.Kind) && h.Distance < b.Distance)))
                {
                    best = h;
                }
            }

            return best!.Value.Result;
        }

        private static int Rank(SnapKind kind) => kind switch
        {
            SnapKind.Endpoint => 0,
            SnapKind.Intersection => 1,
            SnapKind.Midpoint => 2,
            SnapKind.Center => 3,
            _ => 4,
        };

        private static SnapModes Flag(SnapKind kind) => (SnapModes)(1 << (int)kind);
    }
}
