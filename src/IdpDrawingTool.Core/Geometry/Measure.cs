using System.Globalization;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Geometry;

public sealed record DistanceResult(double Distance, double Dx, double Dy);

/// <summary>면적 측정 결과. 닫히지 않은 객체는 <see cref="IsClosed"/> = false(AC-41).</summary>
public sealed record AreaResult(bool IsClosed, double Area, double Perimeter, bool SelfIntersecting)
{
    public static AreaResult NotClosed { get; } = new(false, 0, 0, false);
}

/// <summary>
/// 거리·각도·면적 측정(architecture 5.6, AC-39~AC-41). 단위 변환은 하지 않는다(Q-26). 표시 자릿수는 <see cref="Format"/>이 도면 단위 설정을 따른다.
/// </summary>
public static class Measure
{
    /// <summary>자기 교차 검사를 하는 최대 선분 수. 넘으면 검사하지 않고 false(O(n²) 방지).</summary>
    public const int SelfIntersectionSegmentLimit = 2000;

    private const double Eps = 1e-12;

    public static DistanceResult Distance(Point2 a, Point2 b)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        return new DistanceResult(Math.Sqrt((dx * dx) + (dy * dy)), dx, dy);
    }

    /// <summary>
    /// 꼭짓점과 두 점의 사잇각(도, 0~180). 어느 한 점이 꼭짓점과 같아 방향이 정해지지 않으면 null
    /// [가정: 정의되지 않음을 값으로 돌려주고 UI 가 안내한다].
    /// </summary>
    public static double? AngleDegrees(Point2 vertex, Point2 p1, Point2 p2)
    {
        var ax = p1.X - vertex.X;
        var ay = p1.Y - vertex.Y;
        var bx = p2.X - vertex.X;
        var by = p2.Y - vertex.Y;
        if ((ax == 0 && ay == 0) || (bx == 0 && by == 0))
        {
            return null;
        }

        var angle = Math.Abs(Math.Atan2((ax * by) - (ay * bx), (ax * bx) + (ay * by))) * 180 / Math.PI;
        return Math.Clamp(angle, 0, 180);
    }

    /// <summary>
    /// 두 선의 사잇각(도, 0~180) [가정]: 끝점을 공유하면 그 점을 꼭짓점으로 한 두 팔의 각, 아니면 각 선의 시작→끝 방향 벡터 사이의 각.
    /// 평행(같은 방향)은 0, 길이 0인 선이 있으면 null.
    /// </summary>
    public static double? AngleDegrees(LineEntity l1, LineEntity l2)
    {
        ArgumentNullException.ThrowIfNull(l1);
        ArgumentNullException.ThrowIfNull(l2);
        foreach (var (a, a2) in new[] { (l1.Start, l1.End), (l1.End, l1.Start) })
        {
            foreach (var (b, b2) in new[] { (l2.Start, l2.End), (l2.End, l2.Start) })
            {
                if (a == b)
                {
                    return AngleDegrees(a, a2, b2);
                }
            }
        }

        return AngleDegrees(new Point2(0, 0), new Point2(l1.End.X - l1.Start.X, l1.End.Y - l1.Start.Y), new Point2(l2.End.X - l2.Start.X, l2.End.Y - l2.Start.Y));
    }

    /// <summary>닫힌 폴리선(벌지 포함)과 원의 면적·둘레. 그 밖의 객체와 열린 폴리선은 <see cref="AreaResult.NotClosed"/>.</summary>
    public static AreaResult Area(Entity e)
    {
        ArgumentNullException.ThrowIfNull(e);
        return e switch
        {
            CircleEntity c => new AreaResult(true, Math.PI * c.Radius * c.Radius, 2 * Math.PI * c.Radius, false),
            PolylineEntity { IsClosed: true } p when p.Vertices.Count >= 3 || (p.Vertices.Count == 2 && p.Vertices.Any(v => v.Bulge != 0)) => PolylineArea(p),
            _ => AreaResult.NotClosed,
        };
    }

    /// <summary>
    /// 도면 단위 설정(LUPREC)에 따른 소수 자릿수 문자열. 고정 소수점, 문화권 무관(소수점은 '.').
    /// 각도·면적도 같은 자릿수를 쓴다 [가정: 각도 자릿수(AUPREC)는 모델에 없음].
    /// </summary>
    public static string Format(double value, DrawingUnits units)
    {
        ArgumentNullException.ThrowIfNull(units);
        var decimals = Math.Clamp(units.Decimals, 0, 16);
        var s = value.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        return s.StartsWith('-') && s.Trim('-', '0', '.').Length == 0 ? s[1..] : s;
    }

    private static AreaResult PolylineArea(PolylineEntity p)
    {
        var v = p.Vertices;
        double twice = 0, perimeter = 0;
        var flat = new List<Point2>();
        for (var i = 0; i < v.Count; i++)
        {
            var a = v[i].Point;
            var b = v[(i + 1) % v.Count].Point;
            twice += (a.X * b.Y) - (b.X * a.Y);
            var chord = Math.Sqrt(((b.X - a.X) * (b.X - a.X)) + ((b.Y - a.Y) * (b.Y - a.Y)));
            flat.Add(a);
            if (v[i].Bulge == 0 || chord == 0)
            {
                perimeter += chord;
            }
            else
            {
                // 호 구간: 현과 호 사이 활꼴 면적을 더하고 둘레는 호 길이.
                var theta = 4 * Math.Atan(v[i].Bulge);
                var r = chord / (2 * Math.Sin(theta / 2));
                twice += r * r * (theta - Math.Sin(theta));
                perimeter += Math.Abs(r * theta);
                var arc = BulgeArc.From(a, b, v[i].Bulge);
                const int steps = 8;
                for (var s = 1; s < steps; s++)
                {
                    var ang = Math.Atan2(a.Y - arc.Center.Y, a.X - arc.Center.X) + (Math.Sign(v[i].Bulge) * arc.Sweep * s / steps);
                    var pt = new Point2(arc.Center.X + (arc.Radius * Math.Cos(ang)), arc.Center.Y + (arc.Radius * Math.Sin(ang)));
                    flat.Add(pt);
                }
            }
        }

        return new AreaResult(true, Math.Abs(twice) / 2, perimeter, SelfIntersects(flat));
    }

    private static bool SelfIntersects(List<Point2> pts)
    {
        var n = pts.Count;
        if (n > SelfIntersectionSegmentLimit)
        {
            return false;
        }

        for (var i = 0; i < n; i++)
        {
            var a1 = pts[i];
            var a2 = pts[(i + 1) % n];
            for (var j = i + 1; j < n; j++)
            {
                if (j == i + 1 || (i == 0 && j == n - 1))
                {
                    continue;
                }

                if (Cross(a1, a2, pts[j], pts[(j + 1) % n]))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool Cross(Point2 p1, Point2 p2, Point2 p3, Point2 p4)
    {
        double D(Point2 a, Point2 b, Point2 c) => ((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X));
        var d1 = D(p3, p4, p1);
        var d2 = D(p3, p4, p2);
        var d3 = D(p1, p2, p3);
        var d4 = D(p1, p2, p4);
        return ((d1 > Eps && d2 < -Eps) || (d1 < -Eps && d2 > Eps)) && ((d3 > Eps && d4 < -Eps) || (d3 < -Eps && d4 > Eps));
    }
}
