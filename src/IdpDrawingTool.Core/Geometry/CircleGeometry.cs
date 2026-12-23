using IdpDrawingTool.Core.Editing;

namespace IdpDrawingTool.Core.Geometry;

/// <summary>원의 2점(지름)·3점 지정(F-50, AC-407~AC-410). 순수 계산이며 만들 수 없으면 null.</summary>
public static class CircleGeometry
{
    /// <summary>점이 겹치거나 일직선이라고 보는 거리.</summary>
    public const double Tolerance = 0.001;

    /// <summary>두 점을 지름의 양 끝으로 하는 원. 거리가 <see cref="Tolerance"/> 이하이거나 반지름이 상한을 넘으면 null.</summary>
    public static (Point2 Center, double Radius)? FromDiameter(Point2 a, Point2 b)
    {
        if (!a.IsFinite || !b.IsFinite)
        {
            return null;
        }

        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var distance = Math.Sqrt((dx * dx) + (dy * dy));
        var radius = distance / 2;
        return distance <= Tolerance + 1e-9 || !(radius <= AddCircleCommand.MaxRadius)
            ? null
            : (new Point2(a.X + (dx / 2), a.Y + (dy / 2)), radius);
    }

    /// <summary>세 점을 지나는 원. 겹침·일직선·반지름 상한 판정은 3점 호와 같다.</summary>
    public static (Point2 Center, double Radius)? FromThreePoints(Point2 a, Point2 b, Point2 c) =>
        ArcGeometry.FromThreePoints(a, b, c, Tolerance, AddCircleCommand.MaxRadius) is { } arc ? (arc.Center, arc.Radius) : null;
}
