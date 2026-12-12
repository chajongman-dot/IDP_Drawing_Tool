namespace IdpDrawingTool.Core.Geometry;

/// <summary>도면 단위 좌표(double). 화면 좌표(픽셀)와 섞지 않는다.</summary>
public readonly record struct Point2(double X, double Y)
{
    public static Point2 operator +(Point2 p, Vector2 v) => new(p.X + v.X, p.Y + v.Y);

    public static Point2 operator -(Point2 p, Vector2 v) => new(p.X - v.X, p.Y - v.Y);

    public static Vector2 operator -(Point2 a, Point2 b) => new(a.X - b.X, a.Y - b.Y);

    public bool IsFinite => double.IsFinite(X) && double.IsFinite(Y);
}

public readonly record struct Vector2(double X, double Y)
{
    public static Vector2 Zero => new(0, 0);

    public bool IsFinite => double.IsFinite(X) && double.IsFinite(Y);
}

public readonly record struct Extents2(Point2 Min, Point2 Max)
{
    public Extents2 Translate(Vector2 d) => new(Min + d, Max + d);
}
