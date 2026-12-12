namespace IdpDrawingTool.Core.Geometry;

/// <summary>회전 계산 도우미(architecture 5.4.1). <c>-0.0</c>은 <c>+0.0</c>으로 정규화한다(SP-8).</summary>
public static class RotationMath
{
    private const double TwoPi = 2 * Math.PI;

    /// <summary>각도(라디안)의 cos·sin. 90°의 배수(오차 1e-12 이내)면 정확한 0·±1을 돌려준다(AC-122).</summary>
    public static (double Cos, double Sin) CosSin(double angleRad)
    {
        var k = angleRad / (Math.PI / 2);
        var rounded = Math.Round(k);
        if (Math.Abs(k - rounded) <= 1e-12)
        {
            return (((long)rounded & 3) switch
            {
                0 => (1.0, 0.0),
                1 => (0.0, 1.0),
                2 => (-1.0, 0.0),
                _ => (0.0, -1.0),
            });
        }

        var (sin, cos) = Math.SinCos(angleRad);
        return (cos, sin);
    }

    /// <summary>각도를 [0, 2π)로 정규화하고 <c>-0.0</c>을 <c>+0.0</c>으로 만든다.</summary>
    public static double NormalizeAngle(double angle)
    {
        var r = angle % TwoPi;
        if (r < 0)
        {
            r += TwoPi;
        }

        return r >= TwoPi ? 0.0 : r + 0.0;
    }

    /// <summary>cos·sin 쌍이 나타내는 각도(라디안, atan2).</summary>
    public static double AngleOf(double cos, double sin) => Math.Atan2(sin, cos);

    public static Point2 RotatePoint(Point2 p, Point2 pivot, double cos, double sin)
    {
        var dx = p.X - pivot.X;
        var dy = p.Y - pivot.Y;
        return new Point2(pivot.X + (cos * dx) - (sin * dy) + 0.0, pivot.Y + (sin * dx) + (cos * dy) + 0.0);
    }

    public static Vector2 RotateVector(Vector2 v, double cos, double sin) =>
        new((cos * v.X) - (sin * v.Y) + 0.0, (sin * v.X) + (cos * v.Y) + 0.0);
}
