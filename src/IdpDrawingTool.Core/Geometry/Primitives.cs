namespace IdpDrawingTool.Core.Geometry;

/// <summary>판정용 기본 도형. 엔티티를 변환까지 적용한 도면 좌표 도형으로 풀어 거리·교차·경계를 계산한다.</summary>
internal abstract record Prim
{
    public abstract Extents2 Bounds { get; }

    /// <summary>점에서 도형까지 거리(채워진 도형 안쪽은 0).</summary>
    public abstract double DistanceTo(Point2 p);

    /// <summary>정규화된 상자와 닿거나 겹치는가(경계 포함).</summary>
    public abstract bool Intersects(Extents2 r);
}

internal sealed record SegPrim(Point2 A, Point2 B) : Prim
{
    public override Extents2 Bounds => ExtentsOps.Normalize(A, B);

    public override double DistanceTo(Point2 p) => PrimMath.DistanceToSegment(p, A, B);

    public override bool Intersects(Extents2 r) => PrimMath.SegmentIntersectsRect(A, B, r);
}

/// <summary>호(반시계). 원은 <see cref="Sweep"/> = 2π.</summary>
internal sealed record ArcPrim(Point2 C, double R, double Start, double Sweep) : Prim
{
    public const double TwoPi = 2 * Math.PI;

    public bool IsFull => Sweep >= TwoPi - 1e-12;

    public Point2 PointAt(double angle) => new(C.X + (R * Math.Cos(angle)), C.Y + (R * Math.Sin(angle)));

    public Point2 StartPoint => PointAt(Start);

    public Point2 EndPoint => PointAt(Start + Sweep);

    /// <summary>각도(라디안)가 호의 범위 안인가(경계 포함).</summary>
    public bool ContainsAngle(double angle)
    {
        if (IsFull)
        {
            return true;
        }

        var d = PrimMath.NormalizeAngle(angle - Start);
        return d <= Sweep + 1e-12 || d >= TwoPi - 1e-12;
    }

    public override Extents2 Bounds
    {
        get
        {
            if (IsFull)
            {
                return new Extents2(new Point2(C.X - R, C.Y - R), new Point2(C.X + R, C.Y + R));
            }

            var pts = new List<Point2> { StartPoint, EndPoint };
            for (var k = 0; k < 4; k++)
            {
                if (ContainsAngle(k * Math.PI / 2))
                {
                    pts.Add(PointAt(k * Math.PI / 2));
                }
            }

            return ExtentsOps.Of(pts);
        }
    }

    public override double DistanceTo(Point2 p)
    {
        var dx = p.X - C.X;
        var dy = p.Y - C.Y;
        var dist = Math.Sqrt((dx * dx) + (dy * dy));
        if (dist == 0)
        {
            return R;
        }

        if (ContainsAngle(Math.Atan2(dy, dx)))
        {
            return Math.Abs(dist - R);
        }

        return Math.Min(Dist(p, StartPoint), Dist(p, EndPoint));
    }

    public override bool Intersects(Extents2 r)
    {
        if (!Bounds.Overlaps(r))
        {
            return false;
        }

        if (r.Contains(StartPoint) || r.Contains(EndPoint))
        {
            return true;
        }

        Point2 a = r.Min, b = new(r.Max.X, r.Min.Y), c = r.Max, d = new(r.Min.X, r.Max.Y);
        return EdgeHits(a, b) || EdgeHits(b, c) || EdgeHits(c, d) || EdgeHits(d, a);
    }

    private bool EdgeHits(Point2 a, Point2 b)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var fx = a.X - C.X;
        var fy = a.Y - C.Y;
        var qa = (dx * dx) + (dy * dy);
        if (qa == 0)
        {
            return Math.Abs(Math.Sqrt((fx * fx) + (fy * fy)) - R) <= 1e-12 * Math.Max(1, R) && ContainsAngle(Math.Atan2(fy, fx));
        }

        var qb = 2 * ((fx * dx) + (fy * dy));
        var qc = (fx * fx) + (fy * fy) - (R * R);
        var disc = (qb * qb) - (4 * qa * qc);
        if (disc < 0)
        {
            return false;
        }

        var sq = Math.Sqrt(disc);
        foreach (var t in new[] { (-qb - sq) / (2 * qa), (-qb + sq) / (2 * qa) })
        {
            if (t >= 0 && t <= 1 && ContainsAngle(Math.Atan2(fy + (t * dy), fx + (t * dx))))
            {
                return true;
            }
        }

        return false;
    }

    private static double Dist(Point2 a, Point2 b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));
}

/// <summary>채워진 영역(문자 상자, SOLID 해치). 짝수-홀수 규칙으로 안쪽을 판정한다.</summary>
internal sealed record FillPrim(IReadOnlyList<Point2[]> Loops) : Prim
{
    public override Extents2 Bounds => ExtentsOps.Of(Loops.SelectMany(l => l));

    public override double DistanceTo(Point2 p)
    {
        if (PrimMath.InsideEvenOdd(Loops, p))
        {
            return 0;
        }

        var best = double.PositiveInfinity;
        foreach (var loop in Loops)
        {
            for (var i = 0; i < loop.Length; i++)
            {
                best = Math.Min(best, PrimMath.DistanceToSegment(p, loop[i], loop[(i + 1) % loop.Length]));
            }
        }

        return best;
    }

    public override bool Intersects(Extents2 r)
    {
        foreach (var loop in Loops)
        {
            for (var i = 0; i < loop.Length; i++)
            {
                if (PrimMath.SegmentIntersectsRect(loop[i], loop[(i + 1) % loop.Length], r))
                {
                    return true;
                }
            }
        }

        return PrimMath.InsideEvenOdd(Loops, r.Min);
    }
}

internal static class PrimMath
{
    public static double NormalizeAngle(double a)
    {
        var t = a % ArcPrim.TwoPi;
        return t < 0 ? t + ArcPrim.TwoPi : t;
    }

    public static double DistanceToSegment(Point2 p, Point2 a, Point2 b)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var len2 = (dx * dx) + (dy * dy);
        var t = len2 == 0 ? 0 : Math.Clamp((((p.X - a.X) * dx) + ((p.Y - a.Y) * dy)) / len2, 0, 1);
        var qx = a.X + (t * dx) - p.X;
        var qy = a.Y + (t * dy) - p.Y;
        return Math.Sqrt((qx * qx) + (qy * qy));
    }

    /// <summary>Liang–Barsky 선분-상자 교차(경계 포함).</summary>
    public static bool SegmentIntersectsRect(Point2 a, Point2 b, Extents2 r)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        double t0 = 0, t1 = 1;
        double[] p = [-dx, dx, -dy, dy];
        double[] q = [a.X - r.Min.X, r.Max.X - a.X, a.Y - r.Min.Y, r.Max.Y - a.Y];
        for (var i = 0; i < 4; i++)
        {
            if (p[i] == 0)
            {
                if (q[i] < 0)
                {
                    return false;
                }
            }
            else
            {
                var t = q[i] / p[i];
                if (p[i] < 0)
                {
                    if (t > t1)
                    {
                        return false;
                    }

                    t0 = Math.Max(t0, t);
                }
                else
                {
                    if (t < t0)
                    {
                        return false;
                    }

                    t1 = Math.Min(t1, t);
                }
            }
        }

        return t0 <= t1;
    }

    public static bool InsideEvenOdd(IReadOnlyList<Point2[]> loops, Point2 p)
    {
        var inside = false;
        foreach (var loop in loops)
        {
            for (int i = 0, j = loop.Length - 1; i < loop.Length; j = i++)
            {
                var pi = loop[i];
                var pj = loop[j];
                if (((pi.Y > p.Y) != (pj.Y > p.Y)) && (p.X < ((pj.X - pi.X) * (p.Y - pi.Y) / (pj.Y - pi.Y)) + pi.X))
                {
                    inside = !inside;
                }
            }
        }

        return inside;
    }
}
