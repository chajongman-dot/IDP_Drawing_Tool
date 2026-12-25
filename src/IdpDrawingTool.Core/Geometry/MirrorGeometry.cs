using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Geometry;

/// <summary>대칭(F-58, AC-491·492, architecture 5.19.1). 대칭선은 두 점을 지나는 직선이다. 순수 함수.</summary>
public static class MirrorGeometry
{
    public static bool Supports(Entity e) =>
        e is LineEntity or CircleEntity or ArcEntity or PolylineEntity or PointEntity or SolidEntity or TextEntity or MTextEntity;

    /// <summary>점을 대칭선(a-b)에 대해 뒤집는다. <c>-0.0</c>은 <c>0</c>으로 만든다.</summary>
    public static Point2 Reflect(Point2 p, Point2 a, Point2 b)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        var (ux, uy) = (dx / length, dy / length);
        var (px, py) = (p.X - a.X, p.Y - a.Y);
        var along = (px * ux) + (py * uy);
        return new Point2(a.X + (2 * along * ux) - px + 0.0, a.Y + (2 * along * uy) - py + 0.0);
    }

    /// <summary>뒤집은 객체(핸들은 그대로). 대칭선이 0.001 이하이거나 지원하지 않는 종류면 null.</summary>
    public static Entity? Mirror(Entity e, Point2 a, Point2 b, ITextMetrics metrics)
    {
        if (!a.IsFinite || !b.IsFinite || CurveMath.Distance(a, b) <= CurveMath.Tolerance)
        {
            return null;
        }

        var theta = Math.Atan2(b.Y - a.Y, b.X - a.X);
        Point2 R(Point2 p) => Reflect(p, a, b);
        switch (e)
        {
            case LineEntity l:
                return l with { Start = R(l.Start), End = R(l.End) };
            case CircleEntity c:
                return c with { Center = R(c.Center) };
            case ArcEntity arc:
                return arc with
                {
                    Center = R(arc.Center),
                    StartAngle = RotationMath.NormalizeAngle((2 * theta) - arc.EndAngle),
                    EndAngle = RotationMath.NormalizeAngle((2 * theta) - arc.StartAngle),
                };
            case PolylineEntity pl:
                return pl with { Vertices = pl.Vertices.Select(v => new PolylineVertex(R(v.Point), -v.Bulge + 0.0)).ToArray() };
            case PointEntity pt:
                return pt with { Position = R(pt.Position) };
            case SolidEntity so:
                return so with { Vertices = so.Vertices.Select(R).ToArray() };
            case TextEntity t:
                {
                    // 글자는 뒤집지 않는다: 차지하는 상자의 중심을 반사 위치에 두고 읽는 방향만 반사한 기준선을 따른다(AC-492).
                    var next = Readable((2 * theta) - t.Rotation);
                    var move = BoxMove(EntityShapes.TextBox(t, metrics), next - t.Rotation, R);
                    return t with
                    {
                        Insert = move(t.Insert),
                        AlignPoint = t.AlignPoint is { } ap ? move(ap) : null,
                        Rotation = RotationMath.NormalizeAngle(next),
                    };
                }

            case MTextEntity m:
                {
                    var next = Readable((2 * theta) - m.Rotation);
                    var move = BoxMove(EntityShapes.MTextBox(m, metrics), next - m.Rotation, R);
                    return m with { Insert = move(m.Insert), Rotation = RotationMath.NormalizeAngle(next) };
                }

            default:
                return null;
        }
    }

    /// <summary>각도를 (-90°, 90°] 로 접어 거꾸로 보이지 않게 한다.</summary>
    private static double Readable(double angle)
    {
        var folded = Math.IEEERemainder(angle, Math.PI);
        return folded <= (-Math.PI / 2) + 1e-9 ? folded + Math.PI : folded;
    }

    /// <summary>상자 중심 c 를 R(c)로 옮기고 그 둘레로 <paramref name="turn"/>만큼 돌리는 점 변환.</summary>
    private static Func<Point2, Point2> BoxMove(Point2[] box, double turn, Func<Point2, Point2> reflect)
    {
        var center = new Point2(box.Average(p => p.X), box.Average(p => p.Y));
        var target = reflect(center);
        var (sin, cos) = Math.SinCos(turn);
        return p =>
        {
            var (x, y) = (p.X - center.X, p.Y - center.Y);
            return new Point2(target.X + (x * cos) - (y * sin), target.Y + (x * sin) + (y * cos));
        };
    }
}
