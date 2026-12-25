namespace IdpDrawingTool.Core.Geometry;

/// <summary>스냅 계산에 쓰는 곡선 하나: 선분(A-B) 또는 반시계 원호(중심·반지름·시작각·스윕, 원은 스윕 2π).</summary>
public readonly record struct Curve2(bool IsArc, Point2 A, Point2 B, Point2 Center, double Radius, double Start, double Sweep)
{
    public static Curve2 Segment(Point2 a, Point2 b) => new(false, a, b, default, 0, 0, 0);

    public static Curve2 Arc(Point2 center, double radius, double start, double sweep) => new(true, default, default, center, radius, start, sweep);

    public static Curve2 Circle(Point2 center, double radius) => Arc(center, radius, 0, Math.PI * 2);

    public Point2 PointAt(double angle) => new(Center.X + (Radius * Math.Cos(angle)), Center.Y + (Radius * Math.Sin(angle)));
}

/// <summary>스냅용 곡선 계산(F-53, architecture 5.18.1). 순수 함수이며 범위(선분·호) 안의 점만 낸다.</summary>
public static class CurveMath
{
    /// <summary>접촉·범위 판정 허용 오차(도면 단위).</summary>
    public const double Tolerance = 0.001;

    /// <summary>각도 <paramref name="angle"/>의 점이 호 범위 안(끝 오차 포함)인가.</summary>
    public static bool InSweep(Curve2 arc, double angle)
    {
        var turn = Math.PI * 2;
        var delta = (angle - arc.Start) % turn;
        if (delta < 0)
        {
            delta += turn;
        }

        var slack = arc.Radius > 0 ? Tolerance / arc.Radius : 0;
        return delta <= arc.Sweep + slack || delta >= turn - slack;
    }

    public static double Distance(Point2 a, Point2 b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));

    /// <summary>점에서 곡선(범위 안)까지의 거리.</summary>
    public static double DistanceTo(Curve2 c, Point2 p)
    {
        if (!c.IsArc)
        {
            var dx = c.B.X - c.A.X;
            var dy = c.B.Y - c.A.Y;
            var len2 = (dx * dx) + (dy * dy);
            var t = len2 > 0 ? Math.Clamp((((p.X - c.A.X) * dx) + ((p.Y - c.A.Y) * dy)) / len2, 0, 1) : 0;
            return Distance(p, new Point2(c.A.X + (dx * t), c.A.Y + (dy * t)));
        }

        return InSweep(c, Math.Atan2(p.Y - c.Center.Y, p.X - c.Center.X))
            ? Math.Abs(Distance(p, c.Center) - c.Radius)
            : Math.Min(Distance(p, c.PointAt(c.Start)), Distance(p, c.PointAt(c.Start + c.Sweep)));
    }

    /// <summary>
    /// 두 곡선의 교차점 0~2개. 선분·호 범위 안만 내며 평행·겹침·동심은 없음, 접촉은 <see cref="Tolerance"/> 허용.
    /// 큰 좌표의 정밀도를 위해 <paramref name="origin"/>(커서) 기준 상대좌표로 계산한다.
    /// </summary>
    public static IReadOnlyList<Point2> Intersect(Curve2 a, Curve2 b, Point2 origin)
    {
        var found = new List<Point2>(2);
        var p = Shift(a, origin);
        var q = Shift(b, origin);
        if (!p.IsArc && !q.IsArc)
        {
            SegmentSegment(p, q, found);
        }
        else if (p.IsArc && q.IsArc)
        {
            ArcArc(p, q, found);
        }
        else
        {
            SegmentArc(p.IsArc ? q : p, p.IsArc ? p : q, found);
        }

        for (var i = 0; i < found.Count; i++)
        {
            found[i] = new Point2(found[i].X + origin.X, found[i].Y + origin.Y);
        }

        return found;
    }

    /// <summary>
    /// 선분을 무한 직선으로, 호를 온 원으로 본 교차점 0~2개(간격띄우기의 모서리 잇기 전용).
    /// </summary>
    public static IReadOnlyList<Point2> IntersectUnbounded(Curve2 a, Curve2 b, Point2 origin)
    {
        var p = Shift(a, origin);
        var q = Shift(b, origin);
        var found = new List<Point2>(2);
        if (p.IsArc && q.IsArc)
        {
            ArcArc(p with { Sweep = Math.PI * 2 }, q with { Sweep = Math.PI * 2 }, found);
        }
        else if (!p.IsArc && !q.IsArc)
        {
            var (rx, ry) = (p.B.X - p.A.X, p.B.Y - p.A.Y);
            var (sx, sy) = (q.B.X - q.A.X, q.B.Y - q.A.Y);
            var cross = (rx * sy) - (ry * sx);
            var scale = Math.Sqrt(((rx * rx) + (ry * ry)) * ((sx * sx) + (sy * sy)));
            if (scale > 0 && Math.Abs(cross) > 1e-12 * scale)
            {
                var t = (((q.A.X - p.A.X) * sy) - ((q.A.Y - p.A.Y) * sx)) / cross;
                found.Add(new Point2(p.A.X + (rx * t), p.A.Y + (ry * t)));
            }
        }
        else
        {
            var (line, arc) = p.IsArc ? (q, p) : (p, q);
            var (rx, ry) = (line.B.X - line.A.X, line.B.Y - line.A.Y);
            var length = Math.Sqrt((rx * rx) + (ry * ry));
            if (length > 0)
            {
                var t0 = (((arc.Center.X - line.A.X) * rx) + ((arc.Center.Y - line.A.Y) * ry)) / (length * length);
                var h = Distance(arc.Center, new Point2(line.A.X + (rx * t0), line.A.Y + (ry * t0)));
                if (h <= arc.Radius + Tolerance)
                {
                    var half = h >= arc.Radius ? 0 : Math.Sqrt((arc.Radius * arc.Radius) - (h * h)) / length;
                    found.Add(new Point2(line.A.X + (rx * (t0 - half)), line.A.Y + (ry * (t0 - half))));
                    if (half > 0)
                    {
                        found.Add(new Point2(line.A.X + (rx * (t0 + half)), line.A.Y + (ry * (t0 + half))));
                    }
                }
            }
        }

        return [.. found.Select(x => new Point2(x.X + origin.X, x.Y + origin.Y))];
    }

    /// <summary><paramref name="from"/>에서 곡선에 내린 수선의 발 0~2개. 선분·호 범위 안만(연장선 제외). 원 중심에서는 없다.</summary>
    public static IReadOnlyList<Point2> PerpendicularFeet(Point2 from, Curve2 c)
    {
        var found = new List<Point2>(2);
        if (!c.IsArc)
        {
            var (rx, ry) = (c.B.X - c.A.X, c.B.Y - c.A.Y);
            var length = Math.Sqrt((rx * rx) + (ry * ry));
            if (length > 0)
            {
                var t = (((from.X - c.A.X) * rx) + ((from.Y - c.A.Y) * ry)) / (length * length);
                if (InRange(t, length))
                {
                    found.Add(new Point2(c.A.X + (rx * t), c.A.Y + (ry * t)));
                }
            }

            return found;
        }

        var d = Distance(from, c.Center);
        if (d > 1e-9)
        {
            var (ux, uy) = ((from.X - c.Center.X) / d, (from.Y - c.Center.Y) / d);
            foreach (var sign in new[] { 1.0, -1.0 })
            {
                var p = new Point2(c.Center.X + (sign * c.Radius * ux), c.Center.Y + (sign * c.Radius * uy));
                if (OnSweep(c, p))
                {
                    found.Add(p);
                }
            }
        }

        return found;
    }

    /// <summary><paramref name="from"/>에서 원·호에 그은 접선의 접점 0~2개. 점이 원 안이거나 원 위면 없다. 호는 범위 안만.</summary>
    public static IReadOnlyList<Point2> TangentPoints(Point2 from, Curve2 arc)
    {
        var found = new List<Point2>(2);
        var d = Distance(from, arc.Center);
        if (!arc.IsArc || d <= arc.Radius + Tolerance)
        {
            return found;
        }

        var toward = Math.Atan2(from.Y - arc.Center.Y, from.X - arc.Center.X);
        var open = Math.Acos(arc.Radius / d);
        foreach (var angle in new[] { toward + open, toward - open })
        {
            if (InSweep(arc, angle))
            {
                found.Add(arc.PointAt(angle));
            }
        }

        return found;
    }

    private static Curve2 Shift(Curve2 c, Point2 o)
    {
        Point2 S(Point2 p) => new(p.X - o.X, p.Y - o.Y);
        return c.IsArc ? c with { Center = S(c.Center) } : c with { A = S(c.A), B = S(c.B) };
    }

    private static void SegmentSegment(Curve2 p, Curve2 q, List<Point2> sink)
    {
        var (rx, ry) = (p.B.X - p.A.X, p.B.Y - p.A.Y);
        var (sx, sy) = (q.B.X - q.A.X, q.B.Y - q.A.Y);
        var lr = Math.Sqrt((rx * rx) + (ry * ry));
        var ls = Math.Sqrt((sx * sx) + (sy * sy));
        var cross = (rx * sy) - (ry * sx);
        if (lr == 0 || ls == 0 || Math.Abs(cross) <= 1e-12 * lr * ls)
        {
            return;
        }

        var (dx, dy) = (q.A.X - p.A.X, q.A.Y - p.A.Y);
        var t = ((dx * sy) - (dy * sx)) / cross;
        var u = ((dx * ry) - (dy * rx)) / cross;
        if (InRange(t, lr) && InRange(u, ls))
        {
            sink.Add(new Point2(p.A.X + (rx * t), p.A.Y + (ry * t)));
        }
    }

    private static bool InRange(double t, double length) => t >= -Tolerance / length && t <= 1 + (Tolerance / length);

    private static void SegmentArc(Curve2 line, Curve2 arc, List<Point2> sink)
    {
        var (rx, ry) = (line.B.X - line.A.X, line.B.Y - line.A.Y);
        var length = Math.Sqrt((rx * rx) + (ry * ry));
        if (length == 0)
        {
            return;
        }

        var t0 = (((arc.Center.X - line.A.X) * rx) + ((arc.Center.Y - line.A.Y) * ry)) / (length * length);
        var h = Distance(arc.Center, new Point2(line.A.X + (rx * t0), line.A.Y + (ry * t0)));
        if (h > arc.Radius + Tolerance)
        {
            return;
        }

        var half = h >= arc.Radius - (1e-9 * Math.Max(1, arc.Radius)) ? 0 : Math.Sqrt((arc.Radius * arc.Radius) - (h * h)) / length;
        Add(t0 - half);
        if (half > 0)
        {
            Add(t0 + half);
        }

        void Add(double t)
        {
            var point = new Point2(line.A.X + (rx * t), line.A.Y + (ry * t));
            if (InRange(t, length) && OnSweep(arc, point))
            {
                sink.Add(point);
            }
        }
    }

    private static bool OnSweep(Curve2 arc, Point2 p) => InSweep(arc, Math.Atan2(p.Y - arc.Center.Y, p.X - arc.Center.X));

    private static void ArcArc(Curve2 p, Curve2 q, List<Point2> sink)
    {
        var d = Distance(p.Center, q.Center);
        var (r1, r2) = (p.Radius, q.Radius);
        if (d <= Tolerance || d > r1 + r2 + Tolerance || d < Math.Abs(r1 - r2) - Tolerance)
        {
            return;
        }

        var (ux, uy) = ((q.Center.X - p.Center.X) / d, (q.Center.Y - p.Center.Y) / d);
        var a = ((d * d) + (r1 * r1) - (r2 * r2)) / (2 * d);
        var h2 = (r1 * r1) - (a * a);
        var h = h2 > 1e-9 * Math.Max(1, r1 * r1) ? Math.Sqrt(h2) : 0;
        var along = h == 0 ? Math.Clamp(a, -r1, r1) : a;
        var (mx, my) = (p.Center.X + (ux * along), p.Center.Y + (uy * along));
        Add(new Point2(mx - (uy * h), my + (ux * h)));
        if (h > 0)
        {
            Add(new Point2(mx + (uy * h), my - (ux * h)));
        }

        void Add(Point2 point)
        {
            if (OnSweep(p, point) && OnSweep(q, point))
            {
                sink.Add(point);
            }
        }
    }
}
