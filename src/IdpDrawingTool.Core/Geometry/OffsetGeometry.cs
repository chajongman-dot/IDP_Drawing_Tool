using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Geometry;

/// <summary>
/// 간격띄우기(F-55, AC-462~AC-467, architecture 5.19.1). 결과의 핸들은 <see cref="Handle.None"/>이고 호출자가 새로 준다.
/// 만들 수 없으면(구간 소멸·방향 뒤집힘·이웃이 만나지 않음·자기교차·반지름 0) 부분 결과 없이 null이다. 순수 함수.
/// </summary>
public static class OffsetGeometry
{
    public const double MaxDistance = 1e9;

    /// <summary>자기교차 검사(쌍 비교) 상한. 넘는 폴리선은 만들지 않는다 [가정].</summary>
    public const int MaxVertices = 5000;

    private const double Tol = CurveMath.Tolerance;

    public static bool Supports(Entity e) => CurveParts.Supports(e);

    /// <summary>점에서 원본까지의 가장 가까운 거리. 지원하지 않거나 구간이 없으면 무한대.</summary>
    public static double DistanceToSource(Entity e, Point2 p) =>
        CurveParts.Of(e).Select(c => CurveMath.DistanceTo(c, p)).DefaultIfEmpty(double.PositiveInfinity).Min();

    /// <summary>통과점 방식: 거리 = 원본까지의 가장 가까운 거리, 쪽 = 점이 있는 쪽. 원본 위의 점이면 null.</summary>
    public static Entity? ThroughPoint(Entity e, Point2 through)
    {
        var distance = DistanceToSource(e, through);
        return distance > Tol && double.IsFinite(distance) ? ByDistance(e, distance, through) : null;
    }

    public static Entity? ByDistance(Entity e, double distance, Point2 side)
    {
        if (!(distance > 0 && distance <= MaxDistance) || !side.IsFinite)
        {
            return null;
        }

        switch (e)
        {
            case LineEntity l:
                {
                    var (dx, dy) = (l.End.X - l.Start.X, l.End.Y - l.Start.Y);
                    var length = Math.Sqrt((dx * dx) + (dy * dy));
                    if (length <= Tol)
                    {
                        return null;
                    }

                    var cross = ((dx * (side.Y - l.Start.Y)) - (dy * (side.X - l.Start.X))) / length;
                    if (Math.Abs(cross) <= Tol)
                    {
                        return null;
                    }

                    var s = Math.Sign(cross) * distance / length;
                    var shift = new Vector2(-dy * s, dx * s);
                    return l with { Handle = Handle.None, Start = l.Start + shift, End = l.End + shift };
                }

            case CircleEntity c:
                return Radius(c.Center, c.Radius, distance, side) is { } cr ? c with { Handle = Handle.None, Radius = cr } : null;
            case ArcEntity a:
                return Radius(a.Center, a.Radius, distance, side) is { } ar ? a with { Handle = Handle.None, Radius = ar } : null;
            case PolylineEntity p:
                return Polyline(p, distance, side);
            default:
                return null;
        }
    }

    private static double? Radius(Point2 center, double radius, double distance, Point2 side)
    {
        var from = CurveMath.Distance(side, center);
        if (Math.Abs(from - radius) <= Tol)
        {
            return null;
        }

        var next = from > radius ? radius + distance : radius - distance;
        return next > Tol && next <= MaxDistance ? next : null;
    }

    /// <summary>원본 구간 하나: 진행 방향 순서의 양 끝과 bulge.</summary>
    private readonly record struct Part(Point2 From, Point2 To, double Bulge)
    {
        public Curve2 Curve => CurveParts.Segment(From, To, Bulge);
    }

    private static PolylineEntity? Polyline(PolylineEntity p, double distance, Point2 side)
    {
        if (p.Vertices.Count > MaxVertices)
        {
            return null;
        }

        // 길이가 없는 구간(겹친 꼭짓점)은 뺀다.
        var v = new List<PolylineVertex>();
        foreach (var vertex in p.Vertices)
        {
            if (v.Count > 0 && CurveMath.Distance(v[^1].Point, vertex.Point) <= Tol)
            {
                v[^1] = v[^1] with { Bulge = vertex.Bulge };
            }
            else
            {
                v.Add(vertex);
            }
        }

        if (p.IsClosed && v.Count > 1 && CurveMath.Distance(v[^1].Point, v[0].Point) <= Tol)
        {
            v.RemoveAt(v.Count - 1);
        }

        if (v.Count < 2)
        {
            return null;
        }

        var closed = p.IsClosed;
        var count = closed ? v.Count : v.Count - 1;
        var parts = Enumerable.Range(0, count).Select(i => new Part(v[i].Point, v[(i + 1) % v.Count].Point, v[i].Bulge)).ToList();
        if (SelfIntersects(parts, closed) || Side(parts, closed, side) is not { } sign)
        {
            return null;
        }

        var signed = sign * distance; // 진행 방향 왼쪽이 양수
        var moved = new List<(Curve2 Curve, Point2 From, Point2 To)>(count);
        foreach (var part in parts)
        {
            if (part.Bulge == 0)
            {
                var (dx, dy) = (part.To.X - part.From.X, part.To.Y - part.From.Y);
                var length = Math.Sqrt((dx * dx) + (dy * dy));
                var shift = new Vector2(-dy / length * signed, dx / length * signed);
                var (a, b) = (part.From + shift, part.To + shift);
                moved.Add((Curve2.Segment(a, b), a, b));
            }
            else
            {
                // 반시계 호(bulge > 0)의 왼쪽은 중심 쪽이다.
                var arc = part.Curve;
                var radius = arc.Radius - (signed * Math.Sign(part.Bulge));
                if (radius <= Tol)
                {
                    return null;
                }

                Point2 Scale(Point2 q) => new(
                    arc.Center.X + ((q.X - arc.Center.X) * radius / arc.Radius), arc.Center.Y + ((q.Y - arc.Center.Y) * radius / arc.Radius));
                moved.Add((arc with { Radius = radius }, Scale(part.From), Scale(part.To)));
            }
        }

        var joints = new Point2[v.Count];
        joints[0] = moved[0].From;
        joints[^1] = moved[^1].To;
        for (var i = closed ? 0 : 1; i < count; i++)
        {
            var previous = moved[(i - 1 + count) % count];
            var next = moved[i];
            if (CurveMath.Distance(previous.To, next.From) <= Tol)
            {
                joints[i] = previous.To;
                continue;
            }

            var corner = v[i].Point;
            var candidates = CurveMath.IntersectUnbounded(previous.Curve, next.Curve, corner);
            if (candidates.Count == 0)
            {
                return null;
            }

            joints[i] = candidates.MinBy(q => CurveMath.Distance(q, corner));
        }

        var result = new PolylineVertex[v.Count];
        var check = new List<Part>(count);
        for (var i = 0; i < count; i++)
        {
            var (a, b) = (joints[i], joints[(i + 1) % v.Count]);
            var bulge = 0.0;
            if (parts[i].Bulge == 0)
            {
                var old = moved[i];
                var dot = ((b.X - a.X) * (old.To.X - old.From.X)) + ((b.Y - a.Y) * (old.To.Y - old.From.Y));
                if (dot <= 0 || CurveMath.Distance(a, b) <= Tol)
                {
                    return null;
                }
            }
            else
            {
                var arc = moved[i].Curve;
                var direction = Math.Sign(parts[i].Bulge);
                double Turn(Point2 now, Point2 before) => Math.IEEERemainder(
                    Math.Atan2(now.Y - arc.Center.Y, now.X - arc.Center.X) - Math.Atan2(before.Y - arc.Center.Y, before.X - arc.Center.X), 2 * Math.PI);
                var sweep = (4 * Math.Atan(Math.Abs(parts[i].Bulge))) + (direction * (Turn(b, moved[i].To) - Turn(a, moved[i].From)));
                if (sweep * arc.Radius <= Tol || sweep >= 2 * Math.PI - 1e-9)
                {
                    return null;
                }

                bulge = direction * Math.Tan(sweep / 4);
            }

            result[i] = new PolylineVertex(a, bulge);
            check.Add(new Part(a, b, bulge));
        }

        if (!closed)
        {
            result[^1] = new PolylineVertex(joints[^1], 0);
        }

        return SelfIntersects(check, closed)
            ? null
            : p with { Handle = Handle.None, Vertices = result, Source = PolylineSource.LightWeight, HasWidth = false };
    }

    /// <summary>점이 진행 방향의 왼쪽이면 +1, 오른쪽이면 -1. 원본 위이거나 정할 수 없으면 null.</summary>
    private static int? Side(List<Part> parts, bool closed, Point2 p)
    {
        var distances = parts.Select(part => CurveMath.DistanceTo(part.Curve, p)).ToList();
        var nearest = distances.Min();
        if (nearest <= Tol)
        {
            return null;
        }

        if (closed)
        {
            // 닫힌 폴리선은 안·밖으로 정한다. 반시계이면 왼쪽이 안쪽이다.
            var ring = new List<Point2>();
            foreach (var part in parts)
            {
                ring.Add(part.From);
                if (part.Bulge != 0)
                {
                    var arc = part.Curve;
                    for (var i = 1; i < 32; i++)
                    {
                        var t = part.Bulge > 0 ? i / 32.0 : 1 - (i / 32.0);
                        ring.Add(arc.PointAt(arc.Start + (arc.Sweep * t)));
                    }
                }
            }

            var area = 0.0;
            var inside = false;
            var o = ring[0];
            for (var i = 0; i < ring.Count; i++)
            {
                var (a, b) = (ring[i], ring[(i + 1) % ring.Count]);
                area += ((a.X - o.X) * (b.Y - o.Y)) - ((b.X - o.X) * (a.Y - o.Y));
                if (a.Y > p.Y != b.Y > p.Y && p.X < a.X + ((p.Y - a.Y) / (b.Y - a.Y) * (b.X - a.X)))
                {
                    inside = !inside;
                }
            }

            return inside == area > 0 ? 1 : -1;
        }

        var best = 0.0;
        for (var i = 0; i < parts.Count; i++)
        {
            if (distances[i] > nearest + 1e-9)
            {
                continue;
            }

            var part = parts[i];
            double cross;
            if (part.Bulge == 0)
            {
                var (dx, dy) = (part.To.X - part.From.X, part.To.Y - part.From.Y);
                cross = ((dx * (p.Y - part.From.Y)) - (dy * (p.X - part.From.X))) / Math.Sqrt((dx * dx) + (dy * dy));
            }
            else
            {
                var arc = part.Curve;
                var outward = CurveMath.Distance(p, arc.Center) - arc.Radius;
                cross = -outward * Math.Sign(part.Bulge);
            }

            if (Math.Abs(cross) > Math.Abs(best))
            {
                best = cross;
            }
        }

        return Math.Abs(best) <= 1e-9 ? null : Math.Sign(best);
    }

    /// <summary>이웃 구간의 이음점 말고 서로 만나는 곳이 있는가. 경계 상자 x 범위로 거른 쌍만 비교한다.</summary>
    private static bool SelfIntersects(List<Part> parts, bool closed)
    {
        var n = parts.Count;
        var items = parts.Select((part, i) =>
        {
            var c = part.Curve;
            var (minX, maxX) = c.IsArc
                ? (c.Center.X - c.Radius, c.Center.X + c.Radius)
                : (Math.Min(c.A.X, c.B.X), Math.Max(c.A.X, c.B.X));
            return (Curve: c, Index: i, MinX: minX, MaxX: maxX);
        }).OrderBy(x => x.MinX).ToList();

        for (var i = 0; i < items.Count; i++)
        {
            for (var j = i + 1; j < items.Count && items[j].MinX <= items[i].MaxX + Tol; j++)
            {
                var (a, b) = (Math.Min(items[i].Index, items[j].Index), Math.Max(items[i].Index, items[j].Index));
                foreach (var hit in CurveMath.Intersect(items[i].Curve, items[j].Curve, parts[a].From))
                {
                    var joint = (b == a + 1 && CurveMath.Distance(hit, parts[b].From) <= Tol)
                        || (closed && a == 0 && b == n - 1 && CurveMath.Distance(hit, parts[0].From) <= Tol);
                    if (!joint)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }
}
