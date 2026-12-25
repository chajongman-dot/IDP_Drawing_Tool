using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Geometry;

/// <summary>자르기·연장이 안 되는 이유.</summary>
public enum ModifyFailure
{
    None,
    Unsupported,
    Closed,
    NoBoundary,
}

/// <summary>
/// 자르기·연장의 결과(architecture 5.19.1). <see cref="Kept"/>는 원래 핸들을 유지하는 객체, <see cref="Added"/>는 새 객체,
/// <see cref="Removed"/>는 없어지는 원본. <see cref="Preview"/>는 없어질·늘어날 곡선, <see cref="Mark"/>는 늘어난 새 끝.
/// </summary>
public sealed record ModifyPlan(Entity? Kept, IReadOnlyList<Entity> Added, Handle? Removed, IReadOnlyList<Curve2> Preview, Point2? Mark = null);

public readonly record struct ModifyOutcome(ModifyPlan? Plan, ModifyFailure Failure)
{
    public static implicit operator ModifyOutcome(ModifyPlan plan) => new(plan, ModifyFailure.None);

    public static implicit operator ModifyOutcome(ModifyFailure failure) => new(null, failure);
}

/// <summary>자르기(F-56, AC-474~AC-478). 경계와 실제로 만나는 점 사이에서 클릭한 구간을 없앤다. 순수 함수.</summary>
public static class TrimGeometry
{
    private const double Tol = CurveMath.Tolerance;

    /// <summary>대상이 될 수 있는 종류인가(2D·폭 있는 폴리선 제외, AC-485).</summary>
    public static bool Supports(Entity e) => e switch
    {
        LineEntity or CircleEntity or ArcEntity => true,
        PolylineEntity p => p.Source == PolylineSource.LightWeight && !p.HasWidth,
        _ => false,
    };

    /// <summary>경계를 찾을 범위(대상의 경계 상자).</summary>
    public static Extents2? SearchArea(Entity target) => Bounds(CurveParts.Of(target));

    internal static Extents2? Bounds(IReadOnlyList<Curve2> curves)
    {
        Extents2? box = null;
        foreach (var c in curves)
        {
            var b = c.IsArc
                ? new Extents2(
                    new Point2(c.Center.X - c.Radius - Tol, c.Center.Y - c.Radius - Tol),
                    new Point2(c.Center.X + c.Radius + Tol, c.Center.Y + c.Radius + Tol))
                : new Extents2(
                    new Point2(Math.Min(c.A.X, c.B.X) - Tol, Math.Min(c.A.Y, c.B.Y) - Tol),
                    new Point2(Math.Max(c.A.X, c.B.X) + Tol, Math.Max(c.A.Y, c.B.Y) + Tol));
            box = box is { } u ? u.Union(b) : b;
        }

        return box;
    }

    /// <summary><paramref name="boundaries"/>에는 대상 자신을 넣지 않는다(AC-478).</summary>
    public static ModifyOutcome Trim(Entity target, Point2 pick, IReadOnlyList<Curve2> boundaries)
    {
        if (!Supports(target))
        {
            return ModifyFailure.Unsupported;
        }

        return target switch
        {
            CircleEntity c => Circle(c, pick, boundaries),
            ArcEntity a => Arc(a, pick, boundaries),
            _ => Path(target, pick, boundaries),
        };
    }

    private static double AngleFrom(double start, Point2 center, Point2 p)
    {
        var turn = Math.PI * 2;
        var angle = (Math.Atan2(p.Y - center.Y, p.X - center.X) - start) % turn;
        return angle < 0 ? angle + turn : angle;
    }

    private static List<double> Angles(Curve2 target, IReadOnlyList<Curve2> boundaries, Point2 pick)
    {
        var slack = Tol / target.Radius;
        var found = boundaries.SelectMany(b => CurveMath.Intersect(target, b, pick))
            .Select(p => AngleFrom(target.Start, target.Center, p))
            .Select(a => a > Math.PI * 2 - slack ? 0 : a)
            .Order()
            .ToList();
        var result = new List<double>();
        foreach (var a in found)
        {
            if (result.Count == 0 || a - result[^1] > slack)
            {
                result.Add(a);
            }
        }

        return result;
    }

    private static ModifyOutcome Circle(CircleEntity c, Point2 pick, IReadOnlyList<Curve2> boundaries)
    {
        var angles = Angles(Curve2.Circle(c.Center, c.Radius), boundaries, pick);
        if (angles.Count < 2)
        {
            return ModifyFailure.NoBoundary;
        }

        var at = AngleFrom(0, c.Center, pick);
        var next = angles.FindIndex(a => a > at);
        var (lo, hi) = next <= 0 ? (angles[^1], angles[0]) : (angles[next - 1], angles[next]);
        var arc = new ArcEntity(Handle.None, c.Layer, c.Color, c.Linetype, c.Center, c.Radius, hi, lo);
        var removed = Curve2.Arc(c.Center, c.Radius, lo, EntityShapes.ArcSweep(lo, hi));
        return new ModifyPlan(null, [arc], c.Handle, [removed]);
    }

    private static ModifyOutcome Arc(ArcEntity a, Point2 pick, IReadOnlyList<Curve2> boundaries)
    {
        var sweep = EntityShapes.ArcSweep(a.StartAngle, a.EndAngle);
        var slack = Tol / a.Radius;
        var cuts = Angles(Curve2.Arc(a.Center, a.Radius, a.StartAngle, sweep), boundaries, pick)
            .Where(u => u > slack && u < sweep - slack)
            .ToList();
        if (cuts.Count == 0)
        {
            return ModifyFailure.NoBoundary;
        }

        var at = AngleFrom(a.StartAngle, a.Center, pick);
        if (at > sweep)
        {
            at = at - sweep < (Math.PI * 2) - at ? sweep : 0;
        }

        var lo = cuts.LastOrDefault(u => u <= at, -1);
        var hi = cuts.FirstOrDefault(u => u > at, -1);
        ArcEntity Piece(double from, double to) => a with
        {
            StartAngle = from == 0 ? a.StartAngle : RotationMath.NormalizeAngle(a.StartAngle + from),
            EndAngle = to == sweep ? a.EndAngle : RotationMath.NormalizeAngle(a.StartAngle + to),
        };
        var pieces = new List<Entity>();
        if (lo >= 0)
        {
            pieces.Add(Piece(0, lo));
        }

        if (hi >= 0)
        {
            pieces.Add(Piece(hi, sweep));
        }

        var (cutFrom, cutTo) = (Math.Max(lo, 0), hi < 0 ? sweep : hi);
        return Plan(pieces, [Curve2.Arc(a.Center, a.Radius, a.StartAngle + cutFrom, cutTo - cutFrom)]);
    }

    private static ModifyOutcome Path(Entity target, Point2 pick, IReadOnlyList<Curve2> boundaries)
    {
        if (PartPath.Of(target) is not { } path)
        {
            return ModifyFailure.Unsupported;
        }

        var cuts = path.Cuts(boundaries, pick);
        var at = path.Nearest(pick);
        if (path.Closed)
        {
            if (cuts.Count < 2)
            {
                return ModifyFailure.NoBoundary;
            }

            var next = cuts.FindIndex(s => s > at);
            var (lo, hi) = next <= 0 ? (cuts[^1], cuts[0]) : (cuts[next - 1], cuts[next]);
            var kept = path.Sub(hi, lo > hi ? lo : lo + path.Total);
            var removedEnd = hi > lo ? hi : hi + path.Total;
            if (kept.Count < 2)
            {
                return ModifyFailure.NoBoundary; // 방어: 남길 구간이 없으면 아무것도 바꾸지 않는다.
            }

            return Plan([With(target, kept)], Curves(path.Sub(lo, removedEnd)));
        }

        cuts = [.. cuts.Where(s => s > Tol && s < path.Total - Tol)];
        if (cuts.Count == 0)
        {
            return ModifyFailure.NoBoundary;
        }

        var before = cuts.LastOrDefault(s => s <= at, -1);
        var after = cuts.FirstOrDefault(s => s > at, -1);
        var pieces = new List<Entity>();
        if (before >= 0 && path.Sub(0, before) is { Count: > 1 } head)
        {
            pieces.Add(With(target, head));
        }

        if (after >= 0 && path.Sub(after, path.Total) is { Count: > 1 } tail)
        {
            pieces.Add(With(target, tail));
        }

        if (pieces.Count == 0)
        {
            return ModifyFailure.NoBoundary;
        }

        return Plan(pieces, Curves(path.Sub(Math.Max(before, 0), after < 0 ? path.Total : after)));
    }

    /// <summary>첫 조각(시작점 쪽)이 원래 핸들을 유지하고 나머지는 새 객체다(AC-476).</summary>
    private static ModifyPlan Plan(List<Entity> pieces, IReadOnlyList<Curve2> preview) =>
        new(pieces[0], [.. pieces.Skip(1)], null, preview);

    private static Entity With(Entity target, List<PolylineVertex> vertices) => target switch
    {
        LineEntity l => l with { Start = vertices[0].Point, End = vertices[^1].Point },
        PolylineEntity p => p with { Vertices = vertices, IsClosed = false },
        _ => throw new InvalidOperationException("not a path"),
    };

    private static List<Curve2> Curves(List<PolylineVertex> vertices) =>
        [.. vertices.Zip(vertices.Skip(1), (a, b) => CurveParts.Segment(a.Point, b.Point, a.Bulge))];
}
