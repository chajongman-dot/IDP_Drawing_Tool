using System.Globalization;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Compare;

/// <summary>
/// 대응된 두 엔티티의 속성 비교(AC-57, AC-58). 좌표·길이는 <c>|차| ≤ 허용 오차</c>이면 같다(부동소수 잡음 1e-12 상대 허용).
/// 각도는 각도가 만드는 점으로 바꿔 같은 허용 오차로 비교한다 [가정, architecture 5.5].
/// </summary>
internal sealed class EntityComparer(double tolerance, bool geometryOnly, Func<string, bool> isBlockChanged)
{
    private const double RelativeSlack = 1e-12;

    public double Tolerance => tolerance;

    public bool Near(double a, double b) =>
        Math.Abs(a - b) <= tolerance + (RelativeSlack * Math.Max(1, Math.Max(Math.Abs(a), Math.Abs(b))));

    public bool Near(Point2 a, Point2 b) => Near(a.X, b.X) && Near(a.Y, b.Y);

    /// <summary>같은 종류의 두 엔티티를 비교해 바뀐 속성 목록을 돌려준다(비면 동일).</summary>
    public List<PropertyChange> Compare(Entity a, Entity b)
    {
        var changes = new List<PropertyChange>();
        if (!string.Equals(a.Layer, b.Layer, StringComparison.OrdinalIgnoreCase))
        {
            changes.Add(new PropertyChange(PropertyKey.Layer, a.Layer, b.Layer));
        }

        if (!geometryOnly)
        {
            if (a.Color != b.Color)
            {
                changes.Add(new PropertyChange(PropertyKey.Color, ColorText(a.Color), ColorText(b.Color)));
            }

            if (!string.Equals(a.Linetype, b.Linetype, StringComparison.OrdinalIgnoreCase))
            {
                changes.Add(new PropertyChange(PropertyKey.Linetype, a.Linetype, b.Linetype));
            }
        }

        switch (a, b)
        {
            case (LineEntity x, LineEntity y):
                CompareLine(x, y, changes);
                break;
            case (CircleEntity x, CircleEntity y):
                CenterAndRadius(x.Center, x.Radius, y.Center, y.Radius, changes);
                break;
            case (ArcEntity x, ArcEntity y):
                CompareArc(x, y, changes);
                break;
            case (PolylineEntity x, PolylineEntity y):
                ComparePolyline(x, y, changes);
                break;
            case (EllipseEntity x, EllipseEntity y):
                CompareEllipse(x, y, changes);
                break;
            case (SplineEntity x, SplineEntity y):
                CompareSpline(x, y, changes);
                break;
            case (TextEntity x, TextEntity y):
                CompareText(x.Text, x.Height, x.Insert, x.Rotation, y.Text, y.Height, y.Insert, y.Rotation, changes);
                break;
            case (MTextEntity x, MTextEntity y):
                CompareText(x.RawText, x.Height, x.Insert, x.Rotation, y.RawText, y.Height, y.Insert, y.Rotation, changes);
                break;
            case (InsertEntity x, InsertEntity y):
                CompareInsert(x, y, changes);
                break;
            case (HatchEntity x, HatchEntity y):
                CompareHatch(x, y, changes);
                break;
            case (PointEntity x, PointEntity y):
                if (!Near(x.Position, y.Position))
                {
                    changes.Add(new PropertyChange(PropertyKey.Geometry, P(x.Position), P(y.Position), SameShift([x.Position], [y.Position], tolerance)));
                }

                break;
            case (SolidEntity x, SolidEntity y):
                if (x.Vertices.Count != y.Vertices.Count || !PointsNear(x.Vertices, y.Vertices))
                {
                    changes.Add(new PropertyChange(
                        PropertyKey.Geometry, P(x.Vertices[0]), P(y.Vertices[0]),
                        x.Vertices.Count == y.Vertices.Count ? SameShift(x.Vertices, y.Vertices, tolerance) : null));
                }

                break;
            case (DimensionEntity x, DimensionEntity y):
                CompareDimension(x, y, changes);
                break;
            case (UnsupportedEntity x, UnsupportedEntity y):
                CompareUnsupported(x, y, changes);
                break;
            default:
                changes.Add(new PropertyChange(PropertyKey.Geometry, a.Kind.ToString(), b.Kind.ToString()));
                break;
        }

        return changes;
    }

    /// <summary>대응 후보를 찾는 보조 버킷용 대표점: 허용 오차 안에서 같은 두 엔티티는 대표점도 허용 오차 안에서 같다.</summary>
    public static Point2? Anchor(Entity e)
    {
        static Point2 Mean(IEnumerable<Point2> pts)
        {
            double x = 0, y = 0;
            var n = 0;
            foreach (var p in pts)
            {
                x += p.X;
                y += p.Y;
                n++;
            }

            return n == 0 ? new Point2(0, 0) : new Point2(x / n, y / n);
        }

        var anchor = e switch
        {
            LineEntity l => Mean([l.Start, l.End]),
            CircleEntity c => c.Center,
            ArcEntity a => a.Center,
            PolylineEntity p => Mean(p.Vertices.Select(v => v.Point)),
            EllipseEntity el => el.Center,
            SplineEntity s => Mean(s.ControlPoints),
            TextEntity t => t.Insert,
            MTextEntity m => m.Insert,
            InsertEntity i => i.Insert,
            HatchEntity h => Mean(h.BoundaryLoops.SelectMany(l => l)),
            DimensionEntity d => Mean(d.DefinitionPoints),
            PointEntity pe => pe.Position,
            SolidEntity so => Mean(so.Vertices),
            UnsupportedEntity u => u.Bounds is { } b ? b.Center() : new Point2(0, 0),
            _ => new Point2(0, 0),
        };
        return anchor.IsFinite ? anchor : null;
    }

    internal static string F(double v) => v.ToString("0.######", CultureInfo.InvariantCulture);

    internal static string P(Point2 p) => $"({F(p.X)}, {F(p.Y)})";

    private static string Deg(double radians) => F(radians * 180 / Math.PI) + "°";

    private static string ColorText(CadColor c) => c.Kind switch
    {
        ColorKind.ByLayer => "ByLayer",
        ColorKind.ByBlock => "ByBlock",
        ColorKind.Aci => c.Aci.ToString(CultureInfo.InvariantCulture),
        _ => $"#{c.R:X2}{c.G:X2}{c.B:X2}",
    };

    private static Point2 AngleToPoint(Point2 origin, double reference, double angle) =>
        new(origin.X + (reference * Math.Cos(angle)), origin.Y + (reference * Math.Sin(angle)));

    private static Vector2? SameShift(IReadOnlyList<Point2> from, IReadOnlyList<Point2> to, double tol)
    {
        if (from.Count != to.Count || from.Count == 0)
        {
            return null;
        }

        var d = to[0] - from[0];
        for (var i = 1; i < from.Count; i++)
        {
            var di = to[i] - from[i];
            if (Math.Abs(di.X - d.X) > tol || Math.Abs(di.Y - d.Y) > tol)
            {
                return null;
            }
        }

        return d;
    }

    private void CompareLine(LineEntity a, LineEntity b, List<PropertyChange> changes)
    {
        var same = (Near(a.Start, b.Start) && Near(a.End, b.End)) || (Near(a.Start, b.End) && Near(a.End, b.Start));
        if (!same)
        {
            changes.Add(new PropertyChange(
                PropertyKey.Geometry, $"{P(a.Start)}-{P(a.End)}", $"{P(b.Start)}-{P(b.End)}", SameShift([a.Start, a.End], [b.Start, b.End], tolerance)));
        }
    }

    private void CenterAndRadius(Point2 ca, double ra, Point2 cb, double rb, List<PropertyChange> changes)
    {
        if (!Near(ca, cb))
        {
            changes.Add(new PropertyChange(PropertyKey.Geometry, P(ca), P(cb), Near(ra, rb) ? cb - ca : null));
        }

        if (!Near(ra, rb))
        {
            changes.Add(new PropertyChange(PropertyKey.Radius, F(ra), F(rb)));
        }
    }

    private void CompareArc(ArcEntity a, ArcEntity b, List<PropertyChange> changes)
    {
        var startA = AngleToPoint(a.Center, a.Radius, a.StartAngle);
        var endA = AngleToPoint(a.Center, a.Radius, a.EndAngle);
        var startB = AngleToPoint(b.Center, b.Radius, b.StartAngle);
        var endB = AngleToPoint(b.Center, b.Radius, b.EndAngle);
        var centerOrRadius = new List<PropertyChange>();
        CenterAndRadius(a.Center, a.Radius, b.Center, b.Radius, centerOrRadius);
        var anglesMoved = !Near(startA, startB) || !Near(endA, endB);
        if (anglesMoved && !centerOrRadius.Any(c => c.Key == PropertyKey.Geometry))
        {
            centerOrRadius.Add(new PropertyChange(PropertyKey.Geometry, $"{Deg(a.StartAngle)}~{Deg(a.EndAngle)}", $"{Deg(b.StartAngle)}~{Deg(b.EndAngle)}"));
        }

        changes.AddRange(centerOrRadius);
    }

    private void ComparePolyline(PolylineEntity a, PolylineEntity b, List<PropertyChange> changes)
    {
        if (a.Vertices.Count != b.Vertices.Count)
        {
            changes.Add(new PropertyChange(PropertyKey.Geometry, $"{a.Vertices.Count}", $"{b.Vertices.Count}"));
            return;
        }

        if (a.IsClosed != b.IsClosed)
        {
            changes.Add(new PropertyChange(PropertyKey.Geometry, a.IsClosed ? "closed" : "open", b.IsClosed ? "closed" : "open"));
            return;
        }

        var pa = a.Vertices.Select(v => v.Point).ToList();
        var pb = b.Vertices.Select(v => v.Point).ToList();
        for (var i = 0; i < pa.Count; i++)
        {
            var bulgeDiffers = a.Vertices[i].Bulge != b.Vertices[i].Bulge
                && !Near(ArcMid(pa, a, i), ArcMid(pb, b, i));
            if (!Near(pa[i], pb[i]) || bulgeDiffers)
            {
                changes.Add(new PropertyChange(PropertyKey.Geometry, $"#{i} {P(pa[i])}", $"#{i} {P(pb[i])}", SameShift(pa, pb, tolerance)));
                return;
            }
        }
    }

    /// <summary>구간의 호 중점(벌지 0이면 현의 중점). 벌지를 점으로 바꿔 비교하기 위함.</summary>
    private static Point2 ArcMid(List<Point2> pts, PolylineEntity p, int i)
    {
        var a = pts[i];
        var b = pts[(i + 1) % pts.Count];
        var bulge = p.Vertices[i].Bulge;
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var sag = bulge * Math.Sqrt((dx * dx) + (dy * dy)) / 2;
        var len = Math.Sqrt((dx * dx) + (dy * dy));
        if (len == 0)
        {
            return a;
        }

        // 오른쪽 법선 방향으로 sag 만큼(양수 벌지는 현 진행 방향의 오른쪽으로 볼록).
        return new Point2(((a.X + b.X) / 2) + (sag * dy / len), ((a.Y + b.Y) / 2) - (sag * dx / len));
    }

    private void CompareEllipse(EllipseEntity a, EllipseEntity b, List<PropertyChange> changes)
    {
        var same = Near(a.Center, b.Center);
        var majorA = new Point2(a.Center.X + a.MajorAxis.X, a.Center.Y + a.MajorAxis.Y);
        var majorB = new Point2(b.Center.X + b.MajorAxis.X, b.Center.Y + b.MajorAxis.Y);
        var minorA = new Point2(a.Center.X - (a.MajorAxis.Y * a.RatioMinor), a.Center.Y + (a.MajorAxis.X * a.RatioMinor));
        var minorB = new Point2(b.Center.X - (b.MajorAxis.Y * b.RatioMinor), b.Center.Y + (b.MajorAxis.X * b.RatioMinor));
        same = same && Near(majorA, majorB) && Near(minorA, minorB);
        if (same)
        {
            var fullA = EntityShapes.IsFullEllipse(a);
            var fullB = EntityShapes.IsFullEllipse(b);
            same = fullA == fullB
                && (fullA || (Near(EntityShapes.EllipsePoint(a, a.StartParam), EntityShapes.EllipsePoint(b, b.StartParam))
                              && Near(EntityShapes.EllipsePoint(a, a.EndParam), EntityShapes.EllipsePoint(b, b.EndParam))));
        }

        if (!same)
        {
            changes.Add(new PropertyChange(PropertyKey.Geometry, P(a.Center), P(b.Center)));
        }
    }

    private void CompareSpline(SplineEntity a, SplineEntity b, List<PropertyChange> changes)
    {
        var wa = a.Weights is { Count: > 0 } ? a.Weights : null;
        var wb = b.Weights is { Count: > 0 } ? b.Weights : null;
        var weightsSame = (wa is null && wb is null)
            || (wa is not null && wb is not null && wa.Count == wb.Count && wa.Zip(wb).All(t => Near(t.First, t.Second)));
        var fitSame = (a.FitPoints is null) == (b.FitPoints is null) && (a.FitPoints is null || PointsNear(a.FitPoints, b.FitPoints!));
        var same = a.Degree == b.Degree && a.IsClosed == b.IsClosed && PointsNear(a.ControlPoints, b.ControlPoints) && fitSame && weightsSame;
        if (!same)
        {
            changes.Add(new PropertyChange(PropertyKey.Geometry, $"{a.ControlPoints.Count}", $"{b.ControlPoints.Count}"));
        }
    }

    private bool PointsNear(IReadOnlyList<Point2> a, IReadOnlyList<Point2> b) =>
        a.Count == b.Count && a.Zip(b).All(t => Near(t.First, t.Second));

    private void CompareText(
        string textA, double heightA, Point2 insertA, double rotA, string textB, double heightB, Point2 insertB, double rotB, List<PropertyChange> changes)
    {
        if (!string.Equals(textA, textB, StringComparison.Ordinal))
        {
            changes.Add(new PropertyChange(PropertyKey.TextContent, textA, textB));
        }

        if (!Near(heightA, heightB))
        {
            changes.Add(new PropertyChange(PropertyKey.TextHeight, F(heightA), F(heightB)));
        }

        if (!Near(insertA, insertB))
        {
            changes.Add(new PropertyChange(PropertyKey.InsertPoint, P(insertA), P(insertB), insertB - insertA));
        }

        // 회전은 삽입점에서 문자 높이만큼 떨어진 점으로 바꿔 비교한다 [가정].
        var reference = heightA > 0 ? heightA : 1;
        if (!Near(AngleToPoint(insertA, reference, rotA), AngleToPoint(insertA, reference, rotB)))
        {
            changes.Add(new PropertyChange(PropertyKey.Rotation, Deg(rotA), Deg(rotB)));
        }
    }

    private void CompareInsert(InsertEntity a, InsertEntity b, List<PropertyChange> changes)
    {
        if (!string.Equals(a.BlockName, b.BlockName, StringComparison.OrdinalIgnoreCase))
        {
            changes.Add(new PropertyChange(PropertyKey.BlockName, a.BlockName, b.BlockName));
        }

        if (!Near(a.Insert, b.Insert))
        {
            changes.Add(new PropertyChange(PropertyKey.InsertPoint, P(a.Insert), P(b.Insert), b.Insert - a.Insert));
        }

        if (!Near(a.Scale.X, b.Scale.X) || !Near(a.Scale.Y, b.Scale.Y))
        {
            changes.Add(new PropertyChange(PropertyKey.Scale, $"{F(a.Scale.X)}, {F(a.Scale.Y)}", $"{F(b.Scale.X)}, {F(b.Scale.Y)}"));
        }

        if (!Near(AngleToPoint(a.Insert, 1, a.Rotation), AngleToPoint(a.Insert, 1, b.Rotation)))
        {
            changes.Add(new PropertyChange(PropertyKey.Rotation, Deg(a.Rotation), Deg(b.Rotation)));
        }

        CompareAttributes(a, b, changes);
        if (string.Equals(a.BlockName, b.BlockName, StringComparison.OrdinalIgnoreCase) && isBlockChanged(a.BlockName))
        {
            changes.Add(new PropertyChange(PropertyKey.BlockDefinition, null, a.BlockName));
        }
    }

    private static void CompareAttributes(InsertEntity a, InsertEntity b, List<PropertyChange> changes)
    {
        var bByTag = b.Attributes.GroupBy(x => x.Tag, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var x in a.Attributes)
        {
            if (!seen.Add(x.Tag))
            {
                continue;
            }

            if (!bByTag.TryGetValue(x.Tag, out var y))
            {
                changes.Add(new PropertyChange(PropertyKey.AttributeValue, $"{x.Tag}={x.Value}", null));
            }
            else if (!string.Equals(x.Value, y.Value, StringComparison.Ordinal))
            {
                changes.Add(new PropertyChange(PropertyKey.AttributeValue, $"{x.Tag}={x.Value}", $"{x.Tag}={y.Value}"));
            }
        }

        foreach (var y in b.Attributes)
        {
            if (seen.Add(y.Tag))
            {
                changes.Add(new PropertyChange(PropertyKey.AttributeValue, null, $"{y.Tag}={y.Value}"));
            }
        }
    }

    private void CompareHatch(HatchEntity a, HatchEntity b, List<PropertyChange> changes)
    {
        var same = a.IsSolid == b.IsSolid && string.Equals(a.PatternName, b.PatternName, StringComparison.OrdinalIgnoreCase)
            && a.BoundaryLoops.Count == b.BoundaryLoops.Count;
        for (var i = 0; same && i < a.BoundaryLoops.Count; i++)
        {
            same = PointsNear(a.BoundaryLoops[i], b.BoundaryLoops[i]);
        }

        if (!same)
        {
            var delta = SameShift([.. a.BoundaryLoops.SelectMany(l => l)], [.. b.BoundaryLoops.SelectMany(l => l)], tolerance);
            changes.Add(new PropertyChange(PropertyKey.Geometry, a.PatternName, b.PatternName, delta));
        }
    }

    private void CompareDimension(DimensionEntity a, DimensionEntity b, List<PropertyChange> changes)
    {
        if (a.DimKind != b.DimKind || !PointsNear(a.DefinitionPoints, b.DefinitionPoints) || !Near(a.Measurement, b.Measurement))
        {
            changes.Add(new PropertyChange(
                PropertyKey.Geometry, F(a.Measurement), F(b.Measurement),
                a.DimKind == b.DimKind && Near(a.Measurement, b.Measurement) ? SameShift(a.DefinitionPoints, b.DefinitionPoints, tolerance) : null));
        }

        if (!string.Equals(a.TextOverride, b.TextOverride, StringComparison.Ordinal))
        {
            changes.Add(new PropertyChange(PropertyKey.TextContent, a.TextOverride, b.TextOverride));
        }
    }

    private void CompareUnsupported(UnsupportedEntity a, UnsupportedEntity b, List<PropertyChange> changes)
    {
        var same = string.Equals(a.SourceTypeName, b.SourceTypeName, StringComparison.Ordinal)
            && ((a.Bounds is null) == (b.Bounds is null))
            && (a.Bounds is null || (Near(a.Bounds.Value.Min, b.Bounds!.Value.Min) && Near(a.Bounds.Value.Max, b.Bounds.Value.Max)));
        if (!same)
        {
            changes.Add(new PropertyChange(PropertyKey.Geometry, a.SourceTypeName, b.SourceTypeName));
        }
    }
}
