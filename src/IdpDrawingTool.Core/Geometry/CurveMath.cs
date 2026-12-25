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
}
