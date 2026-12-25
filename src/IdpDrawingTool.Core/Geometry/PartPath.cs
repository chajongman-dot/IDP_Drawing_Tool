using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Geometry;

/// <summary>
/// 선·폴리선을 진행 방향의 길이 매개변수로 다루는 경로(자르기·연장, architecture 5.19.1). 구간은 직선 또는 bulge 호다.
/// </summary>
internal sealed class PartPath
{
    private readonly IReadOnlyList<PolylineVertex> _v;
    private readonly double[] _start;

    private PartPath(IReadOnlyList<PolylineVertex> vertices, bool closed)
    {
        _v = vertices;
        Closed = closed && vertices.Count > 1;
        Count = Closed ? vertices.Count : vertices.Count - 1;
        _start = new double[Count + 1];
        for (var i = 0; i < Count; i++)
        {
            _start[i + 1] = _start[i] + LengthOf(i);
        }
    }

    public static PartPath? Of(Entity e)
    {
        var path = e switch
        {
            LineEntity l => new PartPath([new PolylineVertex(l.Start, 0), new PolylineVertex(l.End, 0)], closed: false),
            PolylineEntity p when p.Vertices.Count > 1 => new PartPath(p.Vertices, p.IsClosed),
            _ => null,
        };
        return path is { Total: > CurveMath.Tolerance } ? path : null;
    }

    public bool Closed { get; }

    public int Count { get; }

    public double Total => _start[Count];

    private Point2 From(int i) => _v[i].Point;

    private Point2 To(int i) => _v[(i + 1) % _v.Count].Point;

    private double Bulge(int i) => From(i) == To(i) ? 0 : _v[i].Bulge;

    private double LengthOf(int i)
    {
        var chord = CurveMath.Distance(From(i), To(i));
        if (Bulge(i) == 0)
        {
            return chord;
        }

        var arc = BulgeArc.From(From(i), To(i), Bulge(i));
        return arc.Radius * arc.Sweep;
    }

    private Curve2 Curve(int i) => CurveParts.Segment(From(i), To(i), Bulge(i));

    /// <summary>구간 <paramref name="i"/> 위의 점(또는 가까운 점)의 진행 비율 0~1.</summary>
    private double Fraction(int i, Point2 p)
    {
        if (Bulge(i) == 0)
        {
            var (dx, dy) = (To(i).X - From(i).X, To(i).Y - From(i).Y);
            var length2 = (dx * dx) + (dy * dy);
            return length2 > 0 ? Math.Clamp((((p.X - From(i).X) * dx) + ((p.Y - From(i).Y) * dy)) / length2, 0, 1) : 0;
        }

        var arc = Curve(i);
        var turn = Math.PI * 2;
        var offset = (Math.Atan2(p.Y - arc.Center.Y, p.X - arc.Center.X) - arc.Start) % turn;
        if (offset < 0)
        {
            offset += turn;
        }

        if (offset > arc.Sweep)
        {
            offset = offset - arc.Sweep < turn - offset ? arc.Sweep : 0;
        }

        var f = offset / arc.Sweep;
        return Bulge(i) > 0 ? f : 1 - f;
    }

    private Point2 PointIn(int i, double f)
    {
        if (f <= 0)
        {
            return From(i);
        }

        if (f >= 1)
        {
            return To(i);
        }

        if (Bulge(i) == 0)
        {
            return new Point2(From(i).X + ((To(i).X - From(i).X) * f), From(i).Y + ((To(i).Y - From(i).Y) * f));
        }

        var arc = Curve(i);
        return arc.PointAt(arc.Start + (arc.Sweep * (Bulge(i) > 0 ? f : 1 - f)));
    }

    /// <summary>경로에서 <paramref name="p"/>에 가장 가까운 곳의 길이 위치.</summary>
    public double Nearest(Point2 p)
    {
        var best = double.PositiveInfinity;
        var at = 0.0;
        for (var i = 0; i < Count; i++)
        {
            var d = CurveMath.DistanceTo(Curve(i), p);
            if (d < best)
            {
                best = d;
                at = _start[i] + (Fraction(i, p) * (_start[i + 1] - _start[i]));
            }
        }

        return at;
    }

    /// <summary>경계와 실제로 만나는 곳의 길이 위치(정렬·중복 제거).</summary>
    public List<double> Cuts(IReadOnlyList<Curve2> boundaries, Point2 origin)
    {
        var all = new List<double>();
        for (var i = 0; i < Count; i++)
        {
            if (_start[i + 1] - _start[i] <= 0)
            {
                continue;
            }

            var curve = Curve(i);
            foreach (var boundary in boundaries)
            {
                foreach (var hit in CurveMath.Intersect(curve, boundary, origin))
                {
                    all.Add(_start[i] + (Fraction(i, hit) * (_start[i + 1] - _start[i])));
                }
            }
        }

        all.Sort();
        var cuts = new List<double>();
        foreach (var s in all)
        {
            if (cuts.Count == 0 || s - cuts[^1] > CurveMath.Tolerance)
            {
                cuts.Add(s);
            }
        }

        if (Closed && cuts.Count > 1 && cuts[0] + Total - cuts[^1] <= CurveMath.Tolerance)
        {
            cuts.RemoveAt(cuts.Count - 1);
        }

        return cuts;
    }

    /// <summary>길이 위치 s0에서 s1(&gt; s0, 닫힌 경로는 한 바퀴 넘게 감길 수 있다)까지의 열린 꼭짓점 목록.</summary>
    public List<PolylineVertex> Sub(double s0, double s1)
    {
        var result = new List<PolylineVertex>();
        var end = default(Point2);
        for (var k = 0; k < 2 * Count; k++)
        {
            var i = k % Count;
            var lap = (k / Count) * Total;
            var (from, to) = (_start[i] + lap, _start[i + 1] + lap);
            var a = Math.Max(s0, from);
            var b = Math.Min(s1, to);
            if (b - a > CurveMath.Tolerance)
            {
                var (f0, f1) = ((a - from) / (to - from), (b - from) / (to - from));
                if (b >= to - CurveMath.Tolerance)
                {
                    f1 = 1;
                }

                if (a <= from + CurveMath.Tolerance)
                {
                    f0 = 0;
                }

                var bulge = Bulge(i) == 0 ? 0 : f0 == 0 && f1 == 1 ? Bulge(i) : Math.Tan((f1 - f0) * Math.Atan(Bulge(i)));
                result.Add(new PolylineVertex(PointIn(i, f0), bulge));
                end = PointIn(i, f1);
            }

            if (to >= s1 - CurveMath.Tolerance)
            {
                break;
            }
        }

        if (result.Count > 0)
        {
            result.Add(new PolylineVertex(end, 0));
        }

        return result;
    }
}
