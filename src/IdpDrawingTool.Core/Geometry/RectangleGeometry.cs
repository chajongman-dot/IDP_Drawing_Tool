namespace IdpDrawingTool.Core.Geometry;

/// <summary>두 모서리로 정하는 축에 나란한 사각형(F-49, AC-401~AC-403). 순수 계산.</summary>
public static class RectangleGeometry
{
    /// <summary>폭 또는 높이가 이 값 이하면 만들 수 없다(AC-403).</summary>
    public const double Tolerance = 0.001;

    /// <summary>
    /// 꼭짓점 4개를 (minX,minY) → (maxX,minY) → (maxX,maxY) → (minX,maxY) 순서로 돌려준다(지정 방향과 무관).
    /// 좌표가 유한하지 않거나 폭·높이가 <see cref="Tolerance"/> 이하면 null.
    /// </summary>
    public static IReadOnlyList<Point2>? FromCorners(Point2 a, Point2 b)
    {
        if (!a.IsFinite || !b.IsFinite || Math.Abs(a.X - b.X) <= Tolerance + 1e-9 || Math.Abs(a.Y - b.Y) <= Tolerance + 1e-9)
        {
            return null;
        }

        var (minX, maxX) = (Math.Min(a.X, b.X), Math.Max(a.X, b.X));
        var (minY, maxY) = (Math.Min(a.Y, b.Y), Math.Max(a.Y, b.Y));
        return [new Point2(minX, minY), new Point2(maxX, minY), new Point2(maxX, maxY), new Point2(minX, maxY)];
    }
}
