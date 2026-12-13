namespace IdpDrawingTool.Core.Geometry;

/// <summary>3점 호의 중심·반지름·시작각·끝각(라디안, 반시계, [0, 2π)). architecture 5.4.1.</summary>
public readonly record struct ArcGeometry(Point2 Center, double Radius, double StartAngle, double EndAngle)
{
    private const double TwoPi = 2 * Math.PI;

    /// <summary>
    /// 시작·경유·끝 세 점을 지나는 호. 한 직선(점-직선 거리 ≤ <paramref name="collinearTol"/>)·점 겹침(거리 ≤ 허용)·
    /// 반지름 &gt; <paramref name="maxRadius"/>·비유한 입력이면 null. 시계 방향 입력은 시작·끝을 바꿔 항상 반시계로 돌려준다.
    /// A를 원점으로 옮겨 계산하므로 큰 좌표에서도 안정적이다.
    /// </summary>
    public static ArcGeometry? FromThreePoints(Point2 a, Point2 b, Point2 c, double collinearTol = 0.001, double maxRadius = 1e9)
    {
        if (!a.IsFinite || !b.IsFinite || !c.IsFinite)
        {
            return null;
        }

        var bx = b.X - a.X;
        var by = b.Y - a.Y;
        var cx = c.X - a.X;
        var cy = c.Y - a.Y;
        var bb = (bx * bx) + (by * by);
        var cc = (cx * cx) + (cy * cy);
        var lenB = Math.Sqrt(bb);
        var lenC = Math.Sqrt(cc);
        var lenBC = Math.Sqrt(((cx - bx) * (cx - bx)) + ((cy - by) * (cy - by)));
        if (lenB <= collinearTol || lenC <= collinearTol || lenBC <= collinearTol)
        {
            return null;
        }

        var cross = (bx * cy) - (by * cx);
        if (Math.Abs(cross) / lenB <= collinearTol)
        {
            return null;
        }

        var d = 2 * cross;
        var ux = ((cy * bb) - (by * cc)) / d;
        var uy = ((bx * cc) - (cx * bb)) / d;
        var r = Math.Sqrt((ux * ux) + (uy * uy));
        if (!double.IsFinite(r) || r > maxRadius)
        {
            return null;
        }

        var aA = Norm(Math.Atan2(-uy, -ux));
        var aC = Norm(Math.Atan2(cy - uy, cx - ux));
        var center = new Point2(a.X + ux + 0.0, a.Y + uy + 0.0);
        return cross > 0 ? new ArcGeometry(center, r, aA, aC) : new ArcGeometry(center, r, aC, aA);
    }

    private static double Norm(double angle)
    {
        var r = angle < 0 ? angle + TwoPi : angle;
        return r >= TwoPi ? 0.0 : r + 0.0;
    }
}
