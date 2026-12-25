using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Geometry;

/// <summary>
/// 연장(F-57, AC-479~AC-481). 클릭에 가까운 끝을 진행 방향(직선 또는 같은 원)으로 처음 만나는 경계까지 늘인다.
/// 경계를 늘인 가상 교차는 쓰지 않고 호는 온 원이 되게 늘이지 않는다. 순수 함수.
/// </summary>
public static class ExtendGeometry
{
    private const double Tol = CurveMath.Tolerance;

    private static ModifyFailure Check(Entity e) => e switch
    {
        CircleEntity => ModifyFailure.Closed,
        PolylineEntity { IsClosed: true } => ModifyFailure.Closed,
        PolylineEntity p => p.Source == PolylineSource.LightWeight && !p.HasWidth && p.Vertices.Count > 1
            ? ModifyFailure.None
            : ModifyFailure.Unsupported,
        LineEntity or ArcEntity => ModifyFailure.None,
        _ => ModifyFailure.Unsupported,
    };

    /// <summary>늘어나는 끝: 진행 방향으로 놓은 마지막 구간(a→b)과 시작점 쪽인지 여부.</summary>
    private readonly record struct End(Point2 A, Point2 B, double Bulge, bool AtStart);

    private static End? EndOf(Entity target, Point2 pick)
    {
        switch (target)
        {
            case LineEntity l:
                var nearStart = CurveMath.Distance(pick, l.Start) < CurveMath.Distance(pick, l.End);
                return nearStart ? new End(l.End, l.Start, 0, true) : new End(l.Start, l.End, 0, false);
            case PolylineEntity p:
                if (PartPath.Of(p) is not { } path)
                {
                    return null;
                }

                var v = p.Vertices;
                var end = path.Nearest(pick) < path.Total / 2
                    ? new End(v[1].Point, v[0].Point, -v[0].Bulge, true)
                    : new End(v[^2].Point, v[^1].Point, v[^2].Bulge, false);
                // 끝 구간의 두 정점이 겹치면 bulge 호를 만들 수 없다(NaN). 직선으로 보면 방향이 없어 "경계 없음"이 된다.
                return CurveMath.Distance(end.A, end.B) <= Tol ? end with { Bulge = 0 } : end;
            default:
                return null;
        }
    }

    /// <summary>호의 늘어날 수 있는 나머지 원 위 구간(반시계 표현)과 늘이는 방향.</summary>
    private static (Curve2 Remainder, bool Clockwise, double From) ArcRest(Point2 center, double radius, double start, double sweep, bool atStart)
    {
        var rest = (Math.PI * 2) - sweep;
        return atStart
            ? (Curve2.Arc(center, radius, start - rest, rest), true, start)
            : (Curve2.Arc(center, radius, start + sweep, rest), false, start + sweep);
    }

    private static double? FirstTurn(Curve2 rest, bool clockwise, double from, IReadOnlyList<Curve2> boundaries, Point2 origin)
    {
        var slack = Tol / rest.Radius;
        var turn = Math.PI * 2;
        double? best = null;
        foreach (var hit in boundaries.SelectMany(b => CurveMath.Intersect(rest, b, origin)))
        {
            var angle = Math.Atan2(hit.Y - rest.Center.Y, hit.X - rest.Center.X);
            var delta = (clockwise ? from - angle : angle - from) % turn;
            if (delta < 0)
            {
                delta += turn;
            }

            if (delta > slack && delta < rest.Sweep - slack && (best is null || delta < best))
            {
                best = delta;
            }
        }

        return best;
    }

    /// <summary>경계를 찾을 범위: 도면 범위까지의 늘임 경로.</summary>
    public static Extents2? SearchArea(Entity target, Point2 pick, Extents2 drawing)
    {
        if (Check(target) != ModifyFailure.None)
        {
            return null;
        }

        if (target is ArcEntity a)
        {
            return TrimGeometry.Bounds([Curve2.Circle(a.Center, a.Radius)]);
        }

        if (EndOf(target, pick) is not { } end)
        {
            return null;
        }

        if (end.Bulge != 0)
        {
            var arc = BulgeArc.From(end.A, end.B, end.Bulge);
            return TrimGeometry.Bounds([Curve2.Circle(arc.Center, arc.Radius)]);
        }

        return Ray(end, drawing) is { } ray ? TrimGeometry.Bounds([ray]) : null;
    }

    /// <summary>끝에서 도면 범위를 벗어날 만큼 긴 선분.</summary>
    private static Curve2? Ray(End end, Extents2 drawing)
    {
        var length = CurveMath.Distance(end.A, end.B);
        if (length <= Tol)
        {
            return null;
        }

        var reach = 1 + new[]
        {
            drawing.Min, drawing.Max, new Point2(drawing.Min.X, drawing.Max.Y), new Point2(drawing.Max.X, drawing.Min.Y),
        }.Max(c => CurveMath.Distance(end.B, c));
        var k = reach / length;
        return Curve2.Segment(end.B, new Point2(end.B.X + ((end.B.X - end.A.X) * k), end.B.Y + ((end.B.Y - end.A.Y) * k)));
    }

    /// <summary><paramref name="boundaries"/>에는 대상 자신을 넣지 않는다.</summary>
    public static ModifyOutcome Extend(Entity target, Point2 pick, IReadOnlyList<Curve2> boundaries, Extents2 drawing)
    {
        if (Check(target) is var failure and not ModifyFailure.None)
        {
            return failure;
        }

        if (target is ArcEntity a)
        {
            var sweep = EntityShapes.ArcSweep(a.StartAngle, a.EndAngle);
            var offset = (Math.Atan2(pick.Y - a.Center.Y, pick.X - a.Center.X) - a.StartAngle - (sweep / 2)) % (Math.PI * 2);
            var atStart = Math.IEEERemainder(offset, Math.PI * 2) < 0;
            var (rest, clockwise, from) = ArcRest(a.Center, a.Radius, a.StartAngle, sweep, atStart);
            if (FirstTurn(rest, clockwise, from, boundaries, pick) is not { } delta)
            {
                return ModifyFailure.NoBoundary;
            }

            var angle = clockwise ? from - delta : from + delta;
            var result = atStart
                ? a with { StartAngle = RotationMath.NormalizeAngle(angle) }
                : a with { EndAngle = RotationMath.NormalizeAngle(angle) };
            return Plan(result, Curve2.Arc(a.Center, a.Radius, clockwise ? angle : from, delta), rest.PointAt(angle));
        }

        if (EndOf(target, pick) is not { } end)
        {
            return ModifyFailure.Unsupported;
        }

        if (end.Bulge == 0)
        {
            if (Ray(end, drawing) is not { } ray)
            {
                return ModifyFailure.NoBoundary;
            }

            var hits = boundaries.SelectMany(b => CurveMath.Intersect(ray, b, pick))
                .Where(p => CurveMath.Distance(end.B, p) > Tol)
                .ToList();
            if (hits.Count == 0)
            {
                return ModifyFailure.NoBoundary;
            }

            var to = hits.MinBy(p => CurveMath.Distance(end.B, p));
            return Plan(Move(target, end.AtStart, to, null), Curve2.Segment(end.B, to), to);
        }

        var arc = BulgeArc.From(end.A, end.B, end.Bulge);
        var included = 4 * Math.Atan(Math.Abs(end.Bulge));
        var direction = Math.Sign(end.Bulge);

        // 진행 방향이 반시계면 b는 호의 끝, 시계면 b는 반시계 호의 시작이다.
        var (remaining, cw, angleAtB) = ArcRest(arc.Center, arc.Radius, arc.Start, arc.Sweep, atStart: direction < 0);
        if (FirstTurn(remaining, cw, angleAtB, boundaries, pick) is not { } more)
        {
            return ModifyFailure.NoBoundary;
        }

        var endAngle = cw ? angleAtB - more : angleAtB + more;
        var point = remaining.PointAt(endAngle);
        var bulge = direction * Math.Tan((included + more) / 4);
        return Plan(Move(target, end.AtStart, point, bulge), Curve2.Arc(arc.Center, arc.Radius, cw ? endAngle : angleAtB, more), point);
    }

    private static ModifyPlan Plan(Entity kept, Curve2 added, Point2 mark) => new(kept, [], null, [added], mark);

    /// <summary>끝점을 옮긴다. <paramref name="bulge"/>는 진행 방향(a→b) 기준의 끝 구간 값이다.</summary>
    private static Entity Move(Entity target, bool atStart, Point2 to, double? bulge)
    {
        if (target is LineEntity l)
        {
            return atStart ? l with { Start = to } : l with { End = to };
        }

        var p = (PolylineEntity)target;
        var v = p.Vertices.ToList();
        if (atStart)
        {
            v[0] = new PolylineVertex(to, bulge is { } b ? -b : v[0].Bulge);
        }
        else
        {
            v[^1] = v[^1] with { Point = to };
            v[^2] = v[^2] with { Bulge = bulge ?? v[^2].Bulge };
        }

        return p with { Vertices = v };
    }
}
