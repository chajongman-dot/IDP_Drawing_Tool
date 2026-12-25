using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Geometry;

/// <summary>선·원·호·폴리선을 <see cref="Curve2"/> 목록으로 푼다(다듬기의 교차 계산·미리보기 공용).</summary>
public static class CurveParts
{
    public static bool Supports(Entity e) => e is LineEntity or CircleEntity or ArcEntity or PolylineEntity;

    public static IReadOnlyList<Curve2> Of(Entity e)
    {
        var list = new List<Curve2>();
        switch (e)
        {
            case LineEntity l:
                list.Add(Curve2.Segment(l.Start, l.End));
                break;
            case CircleEntity c:
                list.Add(Curve2.Circle(c.Center, c.Radius));
                break;
            case ArcEntity a:
                list.Add(Curve2.Arc(a.Center, a.Radius, a.StartAngle, EntityShapes.ArcSweep(a.StartAngle, a.EndAngle)));
                break;
            case PolylineEntity p:
                var v = p.Vertices;
                var count = p.IsClosed && v.Count > 1 ? v.Count : v.Count - 1;
                for (var i = 0; i < count; i++)
                {
                    var b = v[(i + 1) % v.Count].Point;
                    if (v[i].Point != b)
                    {
                        list.Add(Segment(v[i].Point, b, v[i].Bulge));
                    }
                }

                break;
            default:
                break;
        }

        return list;
    }

    /// <summary>폴리선 구간 하나. 호 구간은 반시계 호로 돌려준다(시계 방향이면 시작점이 <paramref name="b"/>).</summary>
    public static Curve2 Segment(Point2 a, Point2 b, double bulge)
    {
        if (bulge == 0 || a == b)
        {
            return Curve2.Segment(a, b);
        }

        var arc = BulgeArc.From(a, b, bulge);
        return Curve2.Arc(arc.Center, arc.Radius, arc.Start, arc.Sweep);
    }
}
