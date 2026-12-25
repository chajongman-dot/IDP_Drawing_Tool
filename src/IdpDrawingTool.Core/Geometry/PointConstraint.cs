namespace IdpDrawingTool.Core.Geometry;

/// <summary>점 제한(직교, F-52).</summary>
public static class PointConstraint
{
    /// <summary>
    /// <paramref name="from"/>에서 수평 또는 수직인 점. 변위 절댓값이 큰 축을 남기고, 같으면 수평이다(AC-436). 방향은 도면 좌표축 기준.
    /// </summary>
    public static Point2 Ortho(Point2 from, Point2 p) =>
        Math.Abs(p.X - from.X) >= Math.Abs(p.Y - from.Y) ? new Point2(p.X, from.Y) : new Point2(from.X, p.Y);
}
