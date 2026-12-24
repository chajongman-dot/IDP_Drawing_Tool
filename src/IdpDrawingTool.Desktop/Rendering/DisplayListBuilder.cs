using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Rendering;

/// <summary>
/// 모형 공간 엔티티 → 표시 목록(architecture 5.7). 14종 객체(점·솔리드 포함, F-46)를 원시 도형으로 푼다.
/// <c>[가정]</c> 블록 참조는 인스턴싱 없이 변환을 적용해 펼친다(깊이 32 제한, 도형 수 상한). 곡선 분할은 고정(원 180분할).
/// </summary>
public sealed class DisplayListBuilder
{
    public const int MaxBlockDepth = 32;
    public const int MaxOps = 2_000_000;
    private const int SegmentsPerTurn = 180;

    private readonly DrawingModel _model;
    private readonly FontResolver _fonts;
    private readonly ITextMetrics _metrics;
    private int _opCount;

    private DisplayListBuilder(DrawingModel model, FontResolver fonts, ITextMetrics metrics)
    {
        _model = model;
        _fonts = fonts;
        _metrics = metrics;
    }

    private sealed class WOp
    {
        public OpKind Kind;
        public double[] Pts = [];
        public int[] Loops = [];
        public bool Closed;
        public ResolvedColor Color;
        public string Layer = string.Empty;
        public string? Text;
        public string? Family;
        public double Height;
        public double Width;
        public Transform2 M = Transform2.Identity;
        public bool Dot;
    }

    public static DisplayList Build(DrawingModel model, FontResolver fonts, ITextMetrics metrics, CancellationToken ct = default)
    {
        var b = new DisplayListBuilder(model, fonts, metrics);
        var items = new List<(Entity E, List<WOp> Ops)>();
        foreach (var e in model.ModelSpace)
        {
            ct.ThrowIfCancellationRequested();
            if (e.Kind == EntityKind.Unsupported)
            {
                continue;
            }

            var ops = new List<WOp>();
            b.Emit(e, Transform2.Identity, e.Layer, null, 0, ops);
            if (ops.Count > 0)
            {
                items.Add((e, ops));
            }
        }

        return b.Finish(items);
    }

    /// <summary>객체 하나만 표시 목록으로 만든다(문자 추가 미리보기, F-31 AC-217). 모델에 넣지 않는다.</summary>
    public static DisplayList BuildSingle(DrawingModel model, FontResolver fonts, ITextMetrics metrics, Entity entity)
    {
        var b = new DisplayListBuilder(model, fonts, metrics);
        var ops = new List<WOp>();
        b.Emit(entity, Transform2.Identity, entity.Layer, null, 0, ops);
        return ops.Count == 0 ? DisplayList.Empty : b.Finish([(entity, ops)]);
    }

    private DisplayList Finish(List<(Entity E, List<WOp> Ops)> items)
    {
        var bounds = new List<Extents2>(items.Count);
        foreach (var (_, ops) in items)
        {
            bounds.Add(ops.Select(OpBounds).Aggregate((a, c) => a.Union(c)));
        }

        Extents2? all = bounds.Count == 0 ? null : bounds.Aggregate((a, c) => a.Union(c));
        var origin = LocalOrigin.FromExtents(all);
        var ox = origin.Origin.X;
        var oy = origin.Origin.Y;
        var outItems = new DisplayItem[items.Count];
        var outOps = new List<DisplayOp>();
        for (var i = 0; i < items.Count; i++)
        {
            var first = outOps.Count;
            foreach (var w in items[i].Ops)
            {
                outOps.Add(ToDisplay(w, ox, oy));
            }

            var b = bounds[i];
            outItems[i] = new DisplayItem(
                items[i].E.Handle, items[i].E.Layer, first, outOps.Count - first,
                new SKRect((float)(b.Min.X - ox), (float)(b.Min.Y - oy), (float)(b.Max.X - ox), (float)(b.Max.Y - oy)),
                items[i].Ops.Any(o => o.Kind == OpKind.Point));
        }

        return new DisplayList(origin.Origin, outItems, [.. outOps], all) { PointStyle = _model.PointStyle };
    }

    private static DisplayOp ToDisplay(WOp w, double ox, double oy)
    {
        var b = OpBounds(w);
        var rect = new SKRect((float)(b.Min.X - ox), (float)(b.Min.Y - oy), (float)(b.Max.X - ox), (float)(b.Max.Y - oy));
        if (w.Kind == OpKind.Text)
        {
            var m = SKMatrix.Identity;
            m.ScaleX = (float)w.M.M11;
            m.SkewX = (float)w.M.M12;
            m.SkewY = (float)w.M.M21;
            m.ScaleY = (float)w.M.M22;
            m.TransX = (float)(w.M.Dx - ox);
            m.TransY = (float)(w.M.Dy - oy);
            return new DisplayOp
            {
                Kind = OpKind.Text,
                Color = w.Color,
                Layer = w.Layer,
                Text = w.Text,
                Family = w.Family,
                Height = (float)w.Height,
                TextMatrix = m,
                Bounds = rect,
            };
        }

        var pts = new SKPoint[w.Pts.Length / 2 + (w.Kind == OpKind.Poly && w.Closed ? 1 : 0)];
        for (var i = 0; i < w.Pts.Length / 2; i++)
        {
            pts[i] = new SKPoint((float)(w.Pts[2 * i] - ox), (float)(w.Pts[(2 * i) + 1] - oy));
        }

        if (w.Kind == OpKind.Poly && w.Closed && pts.Length > 1)
        {
            pts[^1] = pts[0];
        }

        return new DisplayOp { Kind = w.Kind, Points = pts, LoopLengths = w.Loops, Color = w.Color, Layer = w.Layer, Dot = w.Dot, Bounds = rect };
    }

    private static Extents2 OpBounds(WOp w)
    {
        if (w.Kind == OpKind.Text)
        {
            var corners = new[] { (0.0, -0.3 * w.Height), (w.Width, -0.3 * w.Height), (w.Width, w.Height), (0.0, w.Height) };
            return ExtentsOps.Of(corners.Select(c => w.M.Apply(new Point2(c.Item1, c.Item2))));
        }

        double minX = double.PositiveInfinity, minY = double.PositiveInfinity, maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;
        for (var i = 0; i + 1 < w.Pts.Length; i += 2)
        {
            minX = Math.Min(minX, w.Pts[i]);
            maxX = Math.Max(maxX, w.Pts[i]);
            minY = Math.Min(minY, w.Pts[i + 1]);
            maxY = Math.Max(maxY, w.Pts[i + 1]);
        }

        return new Extents2(new Point2(minX, minY), new Point2(maxX, maxY));
    }

    private void Emit(Entity e, Transform2 t, string layerName, ResolvedColor? blockColor, int depth, List<WOp> sink)
    {
        if (_opCount > MaxOps || depth > MaxBlockDepth)
        {
            return;
        }

        var effLayer = depth > 0 && e.Layer != "0" ? e.Layer : layerName;
        if (depth == 0)
        {
            effLayer = e.Layer;
        }

        _model.Layers.TryGetValue(effLayer, out var layer);
        var color = ColorResolver.Resolve(e.Color, layer, blockColor);
        switch (e)
        {
            case LineEntity l:
                Poly(sink, t, [l.Start, l.End], false, color, effLayer);
                break;
            case CircleEntity c:
                Poly(sink, t, ArcPoints(c.Center, c.Radius, 0, ArcTwoPi), true, color, effLayer, dropLast: true);
                break;
            case ArcEntity a:
                Poly(sink, t, ArcPoints(a.Center, a.Radius, a.StartAngle, Sweep(a.StartAngle, a.EndAngle)), false, color, effLayer);
                break;
            case PolylineEntity p:
                Poly(sink, t, PolylinePoints(p), p.IsClosed, color, effLayer);
                break;
            case EllipseEntity el:
                Poly(sink, t, EllipsePoints(el), false, color, effLayer);
                break;
            case SplineEntity sp:
                Poly(sink, t, SplinePoints(sp), sp.IsClosed, color, effLayer);
                break;
            case TextEntity tx:
                EmitText(sink, t, tx, color, effLayer);
                break;
            case MTextEntity mt:
                EmitMText(sink, t, mt, color, effLayer);
                break;
            case HatchEntity h:
                EmitHatch(sink, t, h, color, effLayer);
                break;
            case DimensionEntity d:
                EmitDimension(sink, t, d, color, effLayer, depth);
                break;
            case PointEntity pt:
                AddPoint(sink, t.Apply(pt.Position), color, effLayer, dot: false);
                break;
            case SolidEntity so:
                EmitSolid(sink, t, so, color, effLayer);
                break;
            case InsertEntity ins:
                EmitInsert(sink, t, ins, color, effLayer, depth);
                break;
        }
    }

    private void EmitInsert(List<WOp> sink, Transform2 t, InsertEntity ins, ResolvedColor color, string layer, int depth)
    {
        if (_model.Blocks.TryGetValue(ins.BlockName, out var block) && !block.IsXref)
        {
            var bt = t.Compose(Transform2.ForInsert(block.BasePoint, ins.Insert, ins.Scale, ins.Rotation));
            foreach (var child in block.Entities)
            {
                Emit(child, bt, layer, color, depth + 1, sink);
            }
        }

        foreach (var attr in ins.Attributes)
        {
            Emit(attr.Shape, t, attr.Shape.Layer, null, depth + 1, sink);
        }
    }

    private void EmitDimension(List<WOp> sink, Transform2 t, DimensionEntity d, ResolvedColor color, string layer, int depth)
    {
        if (_model.Blocks.TryGetValue(d.BlockName, out var block))
        {
            // *D 블록 점 p → R(BlockRotation)·(p − 기준점) + BlockOffset (회전한 치수도 맞게, architecture 5.4.1).
            var bt = t.Compose(d.BlockTransform()).Compose(Transform2.Translation(-block.BasePoint.X, -block.BasePoint.Y));
            foreach (var child in block.Entities)
            {
                Emit(child, bt, layer, color, depth + 1, sink);
            }

            return;
        }

        // 블록이 없으면 정의점 사이 선만 그린다(AC-8).
        if (d.DefinitionPoints.Count >= 2)
        {
            Poly(sink, t, d.DefinitionPoints, false, color, layer);
        }
    }

    private void AddPoint(List<WOp> sink, Point2 p, ResolvedColor color, string layer, bool dot)
    {
        if (!p.IsFinite)
        {
            return;
        }

        _opCount++;
        sink.Add(new WOp { Kind = OpKind.Point, Pts = [p.X, p.Y], Color = color, Layer = layer, Dot = dot });
    }

    /// <summary>솔리드: DXF 순서(1-2-4-3) 윤곽을 윤곽선 없이 채운다. 한 직선·한 점으로 겹치면 선·점으로 그린다(AC-344).</summary>
    private void EmitSolid(List<WOp> sink, Transform2 t, SolidEntity so, ResolvedColor color, string layer)
    {
        var pts = so.Outline.Select(t.Apply).ToList();
        if (pts.Count < 3 || pts.Any(p => !p.IsFinite))
        {
            return;
        }

        double area2 = 0;
        for (var i = 0; i < pts.Count; i++)
        {
            var a = pts[i];
            var b = pts[(i + 1) % pts.Count];
            area2 += (a.X * b.Y) - (b.X * a.Y);
        }

        var bounds = ExtentsOps.Of(pts);
        var w = bounds.Max.X - bounds.Min.X;
        var h = bounds.Max.Y - bounds.Min.Y;
        if (Math.Abs(area2) > 1e-9 * ((w * w) + (h * h)))
        {
            _opCount++;
            sink.Add(new WOp { Kind = OpKind.Fill, Pts = [.. pts.SelectMany(p => new[] { p.X, p.Y })], Loops = [pts.Count], Color = color, Layer = layer });
        }
        else if (w == 0 && h == 0)
        {
            AddPoint(sink, pts[0], color, layer, dot: true);
        }
        else
        {
            Poly(sink, Transform2.Identity, pts, false, color, layer);
        }
    }

    private void EmitHatch(List<WOp> sink, Transform2 t, HatchEntity h, ResolvedColor color, string layer)
    {
        var loops = h.BoundaryLoops.Where(l => l.Count >= 2).ToList();
        if (loops.Count == 0)
        {
            return;
        }

        if (h.IsSolid)
        {
            var pts = new List<double>();
            var lens = new List<int>();
            foreach (var loop in loops)
            {
                foreach (var p in loop)
                {
                    var q = t.Apply(p);
                    pts.Add(q.X);
                    pts.Add(q.Y);
                }

                lens.Add(loop.Count);
            }

            _opCount++;
            sink.Add(new WOp { Kind = OpKind.Fill, Pts = [.. pts], Loops = [.. lens], Color = color, Layer = layer });
        }

        foreach (var loop in loops)
        {
            Poly(sink, t, loop, true, color, layer);
        }
    }

    private void EmitText(List<WOp> sink, Transform2 t, TextEntity tx, ResolvedColor color, string layer)
    {
        var text = MTextFormat.Clean(tx.Text);
        if (string.IsNullOrEmpty(text) || tx.Height <= 0 || !tx.Insert.IsFinite)
        {
            return;
        }

        var width = _metrics.MeasureWidth(text, tx.Style, tx.Height, 1);
        var anchor = (tx.HAlign != 0 || tx.VAlign != 0) && tx.AlignPoint is { } ap ? ap : tx.Insert;
        var xs = tx.HAlign switch { 1 or 4 => -width / 2, 2 => -width, _ => 0.0 };
        var ys = tx.VAlign switch { 2 => -tx.Height / 2, 3 => -tx.Height, _ => 0.0 };
        var wf = tx.WidthFactor > 0 ? tx.WidthFactor : 1;
        var m = Transform2.Translation(anchor.X, anchor.Y)
            .Compose(Rot(tx.Rotation))
            .Compose(new Transform2(1, Math.Tan(Math.Clamp(tx.Oblique, -1.2, 1.2)), 0, 1, 0, 0))
            .Compose(new Transform2(wf, 0, 0, 1, 0, 0))
            .Compose(Transform2.Translation(xs, ys));
        AddText(sink, t.Compose(m), text, tx.Style, tx.Height, width, color, layer);
    }

    private void EmitMText(List<WOp> sink, Transform2 t, MTextEntity mt, ResolvedColor color, string layer)
    {
        if (mt.Height <= 0 || !mt.Insert.IsFinite)
        {
            return;
        }

        var lines = MTextFormat.ToLines(mt.RawText);
        var gap = mt.Height * 1.67;
        var blockHeight = ((lines.Count - 1) * gap) + mt.Height;
        var col = Math.Clamp((mt.Attachment - 1) % 3, 0, 2);
        var row = Math.Clamp((mt.Attachment - 1) / 3, 0, 2);
        var top = row * blockHeight / 2;
        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i].Length == 0)
            {
                continue;
            }

            var width = _metrics.MeasureWidth(lines[i], mt.Style, mt.Height, 1);
            var m = Transform2.Translation(mt.Insert.X, mt.Insert.Y)
                .Compose(Rot(mt.Rotation))
                .Compose(Transform2.Translation(-width * col / 2, top - mt.Height - (i * gap)));
            AddText(sink, t.Compose(m), lines[i], mt.Style, mt.Height, width, color, layer);
        }
    }

    private void AddText(List<WOp> sink, Transform2 m, string text, string style, double height, double width, ResolvedColor color, string layer)
    {
        _opCount++;
        var family = _fonts.Resolve(_model.TextStyles.TryGetValue(style, out var s) ? s : null).Family;
        sink.Add(new WOp { Kind = OpKind.Text, Text = text, Family = family, Height = height, Width = width, M = m, Color = color, Layer = layer });
    }

    private static Transform2 Rot(double a)
    {
        var (sin, cos) = Math.SinCos(a);
        return new Transform2(cos, -sin, sin, cos, 0, 0);
    }

    private void Poly(List<WOp> sink, Transform2 t, IEnumerable<Point2> points, bool closed, ResolvedColor color, string layer, bool dropLast = false)
    {
        var list = new List<double>();
        foreach (var p in points)
        {
            var q = t.Apply(p);
            if (!q.IsFinite)
            {
                continue;
            }

            list.Add(q.X);
            list.Add(q.Y);
        }

        if (dropLast && list.Count >= 4)
        {
            list.RemoveRange(list.Count - 2, 2);
        }

        if (list.Count < 4)
        {
            return;
        }

        _opCount++;
        sink.Add(new WOp { Kind = OpKind.Poly, Pts = [.. list], Closed = closed, Color = color, Layer = layer });
    }

    private const double ArcTwoPi = 2 * Math.PI;

    private static double Sweep(double start, double end)
    {
        var d = (end - start) % ArcTwoPi;
        if (d < 0)
        {
            d += ArcTwoPi;
        }

        return d == 0 ? ArcTwoPi : d;
    }

    /// <summary>반시계 호의 점들(양 끝 포함). 한 바퀴면 시작점이 끝에 한 번 더 나온다.</summary>
    internal static List<Point2> ArcPoints(Point2 c, double r, double start, double sweep)
    {
        var n = Math.Max(8, (int)Math.Ceiling(Math.Abs(sweep) / ArcTwoPi * SegmentsPerTurn));
        var pts = new List<Point2>(n + 1);
        for (var i = 0; i <= n; i++)
        {
            var a = start + (sweep * i / n);
            pts.Add(new Point2(c.X + (r * Math.Cos(a)), c.Y + (r * Math.Sin(a))));
        }

        return pts;
    }

    internal static List<Point2> PolylinePoints(PolylineEntity p)
    {
        var v = p.Vertices;
        var pts = new List<Point2>();
        var segments = p.IsClosed ? v.Count : v.Count - 1;
        for (var i = 0; i < segments; i++)
        {
            var a = v[i].Point;
            var b = v[(i + 1) % v.Count].Point;
            pts.Add(a);
            var bulge = v[i].Bulge;
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            var chord = Math.Sqrt((dx * dx) + (dy * dy));
            if (bulge == 0 || chord == 0 || !double.IsFinite(bulge))
            {
                continue;
            }

            var sweep = 4 * Math.Atan(bulge);
            var radius = chord / (2 * Math.Sin(Math.Abs(sweep) / 2));
            var offset = chord * (1 - (bulge * bulge)) / (4 * bulge);
            var cx = ((a.X + b.X) / 2) - (dy / chord * offset);
            var cy = ((a.Y + b.Y) / 2) + (dx / chord * offset);
            var a0 = Math.Atan2(a.Y - cy, a.X - cx);
            var n = Math.Max(2, (int)Math.Ceiling(Math.Abs(sweep) / ArcTwoPi * SegmentsPerTurn));
            for (var k = 1; k < n; k++)
            {
                var ang = a0 + (sweep * k / n);
                pts.Add(new Point2(cx + (radius * Math.Cos(ang)), cy + (radius * Math.Sin(ang))));
            }
        }

        if (!p.IsClosed && v.Count > 0)
        {
            pts.Add(v[^1].Point);
        }

        return pts;
    }

    internal static List<Point2> EllipsePoints(EllipseEntity el)
    {
        var major = el.MajorAxis;
        var minor = new Vector2(-major.Y * el.RatioMinor, major.X * el.RatioMinor);
        var start = el.StartParam;
        var end = el.EndParam;
        while (end <= start)
        {
            end += ArcTwoPi;
        }

        var sweep = Math.Min(end - start, ArcTwoPi);
        var n = Math.Max(16, (int)Math.Ceiling(sweep / ArcTwoPi * SegmentsPerTurn));
        var pts = new List<Point2>(n + 1);
        for (var i = 0; i <= n; i++)
        {
            var p = start + (sweep * i / n);
            pts.Add(new Point2(
                el.Center.X + (Math.Cos(p) * major.X) + (Math.Sin(p) * minor.X),
                el.Center.Y + (Math.Cos(p) * major.Y) + (Math.Sin(p) * minor.Y)));
        }

        return pts;
    }

    /// <summary>스플라인 근사(AC-8): 매듭·제어점이 유효하면 NURBS(De Boor), 아니면 맞춤점, 그것도 없으면 제어 다각형.</summary>
    internal static List<Point2> SplinePoints(SplineEntity sp)
    {
        var cp = sp.ControlPoints;
        var n = cp.Count;
        var deg = sp.Degree;
        var valid = n >= 2 && deg >= 1 && deg < n && sp.Knots.Count == n + deg + 1
            && sp.Knots[^1] > sp.Knots[0] && sp.Knots.Zip(sp.Knots.Skip(1), (a, b) => b >= a).All(x => x);
        if (!valid)
        {
            return sp.FitPoints is { Count: >= 2 } fit ? [.. fit] : [.. cp];
        }

        var knots = sp.Knots;
        var t0 = knots[deg];
        var t1 = knots[n];
        var samples = Math.Clamp(n * 12, 32, 2000);
        var pts = new List<Point2>(samples + 1);
        for (var s = 0; s <= samples; s++)
        {
            var u = t0 + ((t1 - t0) * s / samples);
            var span = deg;
            while (span < n - 1 && u >= knots[span + 1])
            {
                span++;
            }

            var d = new (double X, double Y, double W)[deg + 1];
            for (var j = 0; j <= deg; j++)
            {
                var p = cp[span - deg + j];
                var w = sp.Weights is { } ws && ws.Count == n ? ws[span - deg + j] : 1.0;
                d[j] = (p.X * w, p.Y * w, w);
            }

            for (var r = 1; r <= deg; r++)
            {
                for (var j = deg; j >= r; j--)
                {
                    var i = span - deg + j;
                    var den = knots[i + deg - r + 1] - knots[i];
                    var alpha = den == 0 ? 0 : (u - knots[i]) / den;
                    d[j] = (((1 - alpha) * d[j - 1].X) + (alpha * d[j].X), ((1 - alpha) * d[j - 1].Y) + (alpha * d[j].Y), ((1 - alpha) * d[j - 1].W) + (alpha * d[j].W));
                }
            }

            var q = d[deg];
            pts.Add(q.W == 0 ? new Point2(q.X, q.Y) : new Point2(q.X / q.W, q.Y / q.W));
        }

        return pts;
    }
}
