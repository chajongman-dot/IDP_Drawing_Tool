namespace IdpDrawingTool.Core.Geometry;

/// <summary>경계 상자 도우미. 모두 min ≤ max 로 정규화된 상자를 가정한다(<see cref="Normalize"/>로 맞춘다).</summary>
public static class ExtentsOps
{
    public static Extents2 Normalize(Point2 a, Point2 b) =>
        new(new Point2(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)), new Point2(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y)));

    public static Extents2 Normalize(this Extents2 e) => Normalize(e.Min, e.Max);

    public static Extents2 Union(this Extents2 a, Extents2 b) =>
        new(new Point2(Math.Min(a.Min.X, b.Min.X), Math.Min(a.Min.Y, b.Min.Y)), new Point2(Math.Max(a.Max.X, b.Max.X), Math.Max(a.Max.Y, b.Max.Y)));

    public static Extents2 Inflate(this Extents2 e, double d) =>
        new(new Point2(e.Min.X - d, e.Min.Y - d), new Point2(e.Max.X + d, e.Max.Y + d));

    public static bool Contains(this Extents2 e, Point2 p) => p.X >= e.Min.X && p.X <= e.Max.X && p.Y >= e.Min.Y && p.Y <= e.Max.Y;

    /// <summary><paramref name="inner"/>가 e 안에 완전히 들어가는가(경계 위 포함).</summary>
    public static bool Contains(this Extents2 e, Extents2 inner) => e.Contains(inner.Min) && e.Contains(inner.Max);

    public static bool Overlaps(this Extents2 a, Extents2 b) =>
        a.Min.X <= b.Max.X && a.Max.X >= b.Min.X && a.Min.Y <= b.Max.Y && a.Max.Y >= b.Min.Y;

    public static Point2 Center(this Extents2 e) => new((e.Min.X + e.Max.X) / 2, (e.Min.Y + e.Max.Y) / 2);

    public static Extents2 Of(IEnumerable<Point2> points)
    {
        double minX = double.PositiveInfinity, minY = double.PositiveInfinity, maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;
        foreach (var p in points)
        {
            minX = Math.Min(minX, p.X);
            minY = Math.Min(minY, p.Y);
            maxX = Math.Max(maxX, p.X);
            maxY = Math.Max(maxY, p.Y);
        }

        return new Extents2(new Point2(minX, minY), new Point2(maxX, maxY));
    }
}
