using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Geometry;

/// <summary>엔티티 → 판정용 도형. 블록 참조는 블록 내부를 누적 변환해 풀어 낸다(AC-9, architecture 5.6).</summary>
internal sealed class EntityShapes(DrawingModel model, ITextMetrics metrics)
{
    public const int MaxBlockDepth = 32;
    private const int EllipseSegmentsPerTurn = 180;

    /// <summary>
    /// 엔티티의 도형을 <paramref name="sink"/>에 담는다. <paramref name="layerVisible"/>이 있으면 블록 내부 객체 중
    /// 보이지 않는 레이어의 것을 뺀다(레이어 "0"은 삽입한 쪽 레이어를 따른다).
    /// </summary>
    public void Emit(Entity e, Func<string, bool>? layerVisible, List<Prim> sink) =>
        Emit(e, Transform2.Identity, e.Layer, layerVisible, [], sink);

    public Extents2? BoundsOf(Entity e)
    {
        var prims = new List<Prim>();
        Emit(e, null, prims);
        // 내용이 없는 블록 참조는 삽입점 한 점을 경계로 삼는다(비교 목록에서 이동·확대 대상이 필요하다).
        return UnionBounds(prims) ?? (e is InsertEntity ins ? new Extents2(ins.Insert, ins.Insert) : null);
    }

    public static Extents2? UnionBounds(IReadOnlyList<Prim> prims)
    {
        Extents2? b = null;
        foreach (var p in prims)
        {
            var pb = p.Bounds;
            if (!double.IsFinite(pb.Min.X) || !double.IsFinite(pb.Max.X) || !double.IsFinite(pb.Min.Y) || !double.IsFinite(pb.Max.Y))
            {
                continue;
            }

            b = b is { } cur ? cur.Union(pb) : pb;
        }

        return b;
    }

    internal static string EffectiveLayer(string own, string inherited) => own == "0" ? inherited : own;

    /// <summary>반시계 호 하나를 변환해 넣는다. 닮음 변환이 아니면 선분으로 근사한다.</summary>
    internal static void AddArc(List<Prim> sink, Transform2 t, Point2 center, double radius, double start, double sweep)
    {
        if (t.IsSimilarity)
        {
            var s = Math.Sqrt((t.M11 * t.M11) + (t.M21 * t.M21));
            var phi = Math.Atan2(t.M21, t.M11);
            var c = t.Apply(center);
            if (t.Determinant >= 0)
            {
                sink.Add(new ArcPrim(c, radius * s, PrimMath.NormalizeAngle(start + phi), sweep));
            }
            else
            {
                // 거울: 각도 θ → φ − θ, 방향이 뒤집힌다.
                sink.Add(new ArcPrim(c, radius * s, PrimMath.NormalizeAngle(phi - (start + sweep)), sweep));
            }

            return;
        }

        var n = Math.Max(8, (int)Math.Ceiling(sweep / ArcPrim.TwoPi * 360));
        var pts = Enumerable.Range(0, n + 1)
            .Select(i => new Point2(center.X + (radius * Math.Cos(start + (sweep * i / n))), center.Y + (radius * Math.Sin(start + (sweep * i / n)))))
            .ToList();
        EmitPoints(sink, t, pts, closed: false);
    }

    internal static double ArcSweep(double start, double end)
    {
        var d = PrimMath.NormalizeAngle(end - start);
        return d == 0 ? ArcPrim.TwoPi : d;
    }

    internal static List<Point2> FlattenEllipse(EllipseEntity el)
    {
        var major = el.MajorAxis;
        var minor = new Vector2(-major.Y * el.RatioMinor, major.X * el.RatioMinor);
        var start = el.StartParam;
        var end = el.EndParam;
        while (end <= start)
        {
            end += ArcPrim.TwoPi;
        }

        var sweep = Math.Min(end - start, ArcPrim.TwoPi);
        var n = Math.Max(16, (int)Math.Ceiling(sweep / ArcPrim.TwoPi * EllipseSegmentsPerTurn));
        var pts = new List<Point2>(n + 1);
        for (var i = 0; i <= n; i++)
        {
            pts.Add(EllipsePoint(el, start + (sweep * i / n)));
        }

        return pts;
    }

    internal static Point2 EllipsePoint(EllipseEntity el, double param)
    {
        var major = el.MajorAxis;
        var minor = new Vector2(-major.Y * el.RatioMinor, major.X * el.RatioMinor);
        return new Point2(
            el.Center.X + (Math.Cos(param) * major.X) + (Math.Sin(param) * minor.X),
            el.Center.Y + (Math.Cos(param) * major.Y) + (Math.Sin(param) * minor.Y));
    }

    /// <summary>타원이 호가 아니라 전체 타원인가(시작·끝 매개변수 차이가 한 바퀴).</summary>
    internal static bool IsFullEllipse(EllipseEntity el)
    {
        var d = Math.Abs(el.EndParam - el.StartParam);
        return d >= ArcPrim.TwoPi - 1e-9 || d == 0;
    }

    /// <summary>스플라인 근사 폴리선. 제어점·매듭이 유효하면 NURBS 를 계산하고, 아니면 맞춤점, 그것도 없으면 제어 다각형.</summary>
    internal static List<Point2> FlattenSpline(SplineEntity sp)
    {
        var n = sp.ControlPoints.Count;
        var p = sp.Degree;
        if (n > p && p >= 1 && sp.Knots.Count == n + p + 1 && sp.Knots[n] > sp.Knots[p] && IsNonDecreasing(sp.Knots)
            && sp.ControlPoints.All(c => c.IsFinite))
        {
            var samples = Math.Clamp(n * 10, 32, 2000);
            var pts = new List<Point2>(samples + 1);
            for (var i = 0; i <= samples; i++)
            {
                pts.Add(DeBoor(sp, sp.Knots[p] + ((sp.Knots[n] - sp.Knots[p]) * i / samples)));
            }

            return pts;
        }

        if (sp.FitPoints is { Count: >= 2 })
        {
            return [.. sp.FitPoints];
        }

        return [.. sp.ControlPoints];
    }

    /// <summary>MTEXT 원문에서 서식 코드를 걷어 낸 줄 목록(폭 계산용 근사).</summary>
    internal static string[] MTextLines(string raw)
    {
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < raw.Length; i++)
        {
            var c = raw[i];
            if (c == '\\' && i + 1 < raw.Length)
            {
                var n = raw[++i];
                if (n == 'P')
                {
                    sb.Append('\n');
                }
                else if ("fFcChHqQtTwWaAlLoOkK".Contains(n))
                {
                    var end = raw.IndexOf(';', i);
                    i = end < 0 ? raw.Length : end;
                }
                else
                {
                    sb.Append(n);
                }
            }
            else if (c is not '{' and not '}')
            {
                sb.Append(c);
            }
        }

        return sb.ToString().Split('\n');
    }

    private static bool IsNonDecreasing(IReadOnlyList<double> k)
    {
        for (var i = 1; i < k.Count; i++)
        {
            if (k[i] < k[i - 1])
            {
                return false;
            }
        }

        return true;
    }

    private static Point2 DeBoor(SplineEntity sp, double u)
    {
        var n = sp.ControlPoints.Count;
        var p = sp.Degree;
        var k = sp.Knots;
        var span = p;
        while (span < n - 1 && u >= k[span + 1])
        {
            span++;
        }

        var d = new (double X, double Y, double W)[p + 1];
        for (var j = 0; j <= p; j++)
        {
            var cp = sp.ControlPoints[span - p + j];
            var w = sp.Weights is { } ws && ws.Count == n ? ws[span - p + j] : 1.0;
            d[j] = (cp.X * w, cp.Y * w, w);
        }

        for (var r = 1; r <= p; r++)
        {
            for (var j = p; j >= r; j--)
            {
                var den = k[j + 1 + span - r] - k[j + span - p];
                var alpha = den == 0 ? 0 : (u - k[j + span - p]) / den;
                d[j] = (
                    ((1 - alpha) * d[j - 1].X) + (alpha * d[j].X),
                    ((1 - alpha) * d[j - 1].Y) + (alpha * d[j].Y),
                    ((1 - alpha) * d[j - 1].W) + (alpha * d[j].W));
            }
        }

        var res = d[p];
        return res.W == 0 ? new Point2(res.X, res.Y) : new Point2(res.X / res.W, res.Y / res.W);
    }

    private static void EmitHatch(HatchEntity h, Transform2 t, List<Prim> sink)
    {
        var loops = h.BoundaryLoops.Where(l => l.Count >= 2).Select(l => l.Select(t.Apply).ToArray()).ToList();
        foreach (var loop in loops)
        {
            EmitPoints(sink, Transform2.Identity, loop, closed: true);
        }

        if (h.IsSolid && loops.Count > 0)
        {
            sink.Add(new FillPrim(loops));
        }
    }

    private static void EmitPoints(List<Prim> sink, Transform2 t, IReadOnlyList<Point2> pts, bool closed)
    {
        if (pts.Count == 1)
        {
            var p = t.Apply(pts[0]);
            sink.Add(new SegPrim(p, p));
            return;
        }

        for (var i = 0; i + 1 < pts.Count; i++)
        {
            sink.Add(new SegPrim(t.Apply(pts[i]), t.Apply(pts[i + 1])));
        }

        if (closed && pts.Count > 2)
        {
            sink.Add(new SegPrim(t.Apply(pts[^1]), t.Apply(pts[0])));
        }
    }

    private static void EmitPolyline(PolylineEntity p, Transform2 t, List<Prim> sink)
    {
        var v = p.Vertices;
        if (v.Count == 1)
        {
            var pt = t.Apply(v[0].Point);
            sink.Add(new SegPrim(pt, pt));
            return;
        }

        var count = p.IsClosed ? v.Count : v.Count - 1;
        for (var i = 0; i < count; i++)
        {
            var a = v[i];
            var b = v[(i + 1) % v.Count].Point;
            if (a.Bulge == 0 || a.Point == b)
            {
                sink.Add(new SegPrim(t.Apply(a.Point), t.Apply(b)));
            }
            else
            {
                var arc = BulgeArc.From(a.Point, b, a.Bulge);
                AddArc(sink, t, arc.Center, arc.Radius, arc.Start, arc.Sweep);
            }
        }
    }

    private static Point2[] RotatedBox(Point2 origin, double rotation, double x0, double y0, double x1, double y1)
    {
        var (sin, cos) = Math.SinCos(rotation);
        Point2 R(double x, double y) => new(origin.X + (x * cos) - (y * sin), origin.Y + (x * sin) + (y * cos));
        return [R(x0, y0), R(x1, y0), R(x1, y1), R(x0, y1)];
    }

    private void Emit(
        Entity e, Transform2 t, string inheritedLayer, Func<string, bool>? layerVisible, List<string> blockStack, List<Prim> sink)
    {
        switch (e)
        {
            case LineEntity l:
                sink.Add(new SegPrim(t.Apply(l.Start), t.Apply(l.End)));
                break;
            case CircleEntity c:
                AddArc(sink, t, c.Center, c.Radius, 0, ArcPrim.TwoPi);
                break;
            case ArcEntity a:
                AddArc(sink, t, a.Center, a.Radius, a.StartAngle, ArcSweep(a.StartAngle, a.EndAngle));
                break;
            case PolylineEntity p:
                EmitPolyline(p, t, sink);
                break;
            case EllipseEntity el:
                EmitPoints(sink, t, FlattenEllipse(el), closed: false);
                break;
            case SplineEntity sp:
                EmitPoints(sink, t, FlattenSpline(sp), sp.IsClosed);
                break;
            case TextEntity tx:
                sink.Add(new FillPrim([TextBox(tx, metrics).Select(t.Apply).ToArray()]));
                break;
            case MTextEntity mt:
                sink.Add(new FillPrim([MTextBox(mt, metrics).Select(t.Apply).ToArray()]));
                break;
            case InsertEntity ins:
                EmitInsert(ins, t, inheritedLayer, layerVisible, blockStack, sink);
                break;
            case HatchEntity h:
                EmitHatch(h, t, sink);
                break;
            case PointEntity pt:
                var tp = t.Apply(pt.Position);
                sink.Add(new SegPrim(tp, tp));
                break;
            case SolidEntity so when so.Vertices.Count >= 3:
                sink.Add(new FillPrim([so.Outline.Select(t.Apply).ToArray()]));
                break;
            case DimensionEntity d:
                EmitDimension(d, t, inheritedLayer, layerVisible, blockStack, sink);
                break;
            case UnsupportedEntity u when u.Bounds is { } b:
                EmitPoints(sink, t, [b.Min, new Point2(b.Max.X, b.Min.Y), b.Max, new Point2(b.Min.X, b.Max.Y)], closed: true);
                break;
            default:
                break;
        }
    }

    private void EmitInsert(
        InsertEntity ins, Transform2 t, string inheritedLayer, Func<string, bool>? layerVisible, List<string> blockStack, List<Prim> sink)
    {
        if (!model.Blocks.TryGetValue(ins.BlockName, out var block) || blockStack.Count >= MaxBlockDepth
            || blockStack.Contains(ins.BlockName, StringComparer.OrdinalIgnoreCase))
        {
            var pt = t.Apply(ins.Insert);
            sink.Add(new SegPrim(pt, pt));
            return;
        }

        var local = t.Compose(Transform2.ForInsert(block.BasePoint, ins.Insert, ins.Scale, ins.Rotation));
        var layer = EffectiveLayer(ins.Layer, inheritedLayer);
        blockStack.Add(ins.BlockName);
        EmitChildren(block.Entities, local, layer, layerVisible, blockStack, sink);
        blockStack.RemoveAt(blockStack.Count - 1);
        foreach (var attr in ins.Attributes)
        {
            if (layerVisible is null || layerVisible(EffectiveLayer(attr.Shape.Layer, layer)))
            {
                Emit(attr.Shape, t, layer, layerVisible, blockStack, sink);
            }
        }
    }

    private void EmitDimension(
        DimensionEntity d, Transform2 t, string inheritedLayer, Func<string, bool>? layerVisible, List<string> blockStack, List<Prim> sink)
    {
        if (d.BlockName.Length > 0 && model.Blocks.TryGetValue(d.BlockName, out var block) && blockStack.Count < MaxBlockDepth)
        {
            var local = t.Compose(d.BlockTransform());
            EmitChildren(block.Entities, local, EffectiveLayer(d.Layer, inheritedLayer), layerVisible, blockStack, sink);
            return;
        }

        if (d.DefinitionPoints.Count >= 2)
        {
            EmitPoints(sink, t, d.DefinitionPoints, closed: false);
        }
    }

    private void EmitChildren(
        IEnumerable<Entity> children, Transform2 t, string parentLayer, Func<string, bool>? layerVisible, List<string> blockStack, List<Prim> sink)
    {
        foreach (var child in children)
        {
            var layer = EffectiveLayer(child.Layer, parentLayer);
            if (layerVisible is null || layerVisible(layer))
            {
                Emit(child, t, layer, layerVisible, blockStack, sink);
            }
        }
    }

    internal static Point2[] TextBox(TextEntity t, ITextMetrics metrics)
    {
        var width = metrics.MeasureWidth(t.Text, t.Style, t.Height, t.WidthFactor);
        var anchor = (t.HAlign != 0 || t.VAlign != 0) && t.AlignPoint is { } ap ? ap : t.Insert;
        var x0 = t.HAlign switch { 1 or 4 => -width / 2, 2 => -width, _ => 0 };
        var (y0, y1) = t.VAlign switch { 2 => (-t.Height / 2, t.Height / 2), 3 => (-t.Height, 0.0), _ => (0.0, t.Height) };
        return RotatedBox(anchor, t.Rotation, x0, y0, x0 + width, y1);
    }

    internal static Point2[] MTextBox(MTextEntity m, ITextMetrics metrics)
    {
        var lines = MTextLines(m.RawText);
        var maxWidth = lines.Max(l => metrics.MeasureWidth(l, m.Style, m.Height, 1));
        var w = m.RefWidth > 0 ? m.RefWidth : maxWidth;
        var h = lines.Length * m.Height * 1.5;
        var col = Math.Clamp(m.Attachment - 1, 0, 8) % 3;
        var row = Math.Clamp(m.Attachment - 1, 0, 8) / 3;
        var x0 = -col * w / 2;
        var y0 = row switch { 0 => -h, 1 => -h / 2, _ => 0.0 };
        return RotatedBox(m.Insert, m.Rotation, x0, y0, x0 + w, y0 + h);
    }
}

/// <summary>벌지(bulge) 구간을 원호로 바꾼 값. 양수 벌지는 반시계(architecture 5.1 폴리선).</summary>
internal readonly record struct BulgeArc(Point2 Center, double Radius, double Start, double Sweep)
{
    public static BulgeArc From(Point2 p1, Point2 p2, double bulge)
    {
        var dx = p2.X - p1.X;
        var dy = p2.Y - p1.Y;
        var d = Math.Sqrt((dx * dx) + (dy * dy));
        var radius = d / 2 * (1 + (bulge * bulge)) / (2 * Math.Abs(bulge));
        var off = d / 2 * (1 - (bulge * bulge)) / (2 * bulge);
        var mx = (p1.X + p2.X) / 2;
        var my = (p1.Y + p2.Y) / 2;
        var center = new Point2(mx + (off * -dy / d), my + (off * dx / d));
        var sweep = 4 * Math.Atan(Math.Abs(bulge));
        var from = bulge > 0 ? p1 : p2;
        return new BulgeArc(center, radius, Math.Atan2(from.Y - center.Y, from.X - center.X), sweep);
    }
}
