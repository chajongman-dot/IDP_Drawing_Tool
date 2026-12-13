using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Symbols;

/// <summary>
/// 도면에 넣을 블록 이름을 정한다(architecture 5.14.3). 기본 이름 → 이름_2 … 이름_99 순으로 보며
/// 같은 이름(대소문자 무시)의 정의가 없으면 새로 만들고, 있고 내용이 같으면 재사용하고, 다르면 다음 후보를 본다. 사용자 블록은 바꾸지 않는다.
/// </summary>
public static class SymbolBlockResolver
{
    public const int MaxSuffix = 99;

    private const double Tolerance = 1e-9;

    /// <summary>이름을 정한다. 후보가 모두 다른 내용의 블록으로 차 있으면 Name이 null.</summary>
    public static (string? Name, bool NeedsCreate) Resolve(DrawingModel model, SymbolDefinition def)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(def);
        for (var n = 1; n <= MaxSuffix; n++)
        {
            var candidate = n == 1 ? def.BlockBaseName : def.BlockBaseName + "_" + n;
            if (!model.Blocks.TryGetValue(candidate, out var existing))
            {
                return (candidate, true);
            }

            if (SameContent(existing.Entities, def.Shapes))
            {
                return (existing.Name, false);
            }
        }

        return (null, false);
    }

    /// <summary>객체 종류·개수·좌표·반지름·각도·bulge가 1e-9 이내로 같고 문자는 내용·높이·회전·폭 계수·기울임·스타일·정렬이 같고, 모든 객체의 레이어·색·선종류도 같은가.</summary>
    public static bool SameContent(IReadOnlyList<Entity> a, IReadOnlyList<Entity> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (!SameShape(a[i], b[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool Near(double x, double y) => Math.Abs(x - y) <= Tolerance;

    private static bool SameAlign(Geometry.Point2? p, Geometry.Point2? q) => p is null ? q is null : q is not null && Near(p.Value, q.Value);

    private static bool Near(Geometry.Point2 p, Geometry.Point2 q) => Near(p.X, q.X) && Near(p.Y, q.Y);

    private static bool SameShape(Entity x, Entity y) => SameAppearance(x, y) && SameGeometry(x, y);

    private static bool SameAppearance(Entity x, Entity y) =>
        string.Equals(x.Layer, y.Layer, StringComparison.OrdinalIgnoreCase)
        && string.Equals(x.Linetype, y.Linetype, StringComparison.OrdinalIgnoreCase)
        && x.Color == y.Color;

    private static bool SameGeometry(Entity x, Entity y) => (x, y) switch
    {
        (LineEntity l1, LineEntity l2) => Near(l1.Start, l2.Start) && Near(l1.End, l2.End),
        (CircleEntity c1, CircleEntity c2) => Near(c1.Center, c2.Center) && Near(c1.Radius, c2.Radius),
        (ArcEntity a1, ArcEntity a2) =>
            Near(a1.Center, a2.Center) && Near(a1.Radius, a2.Radius) && Near(a1.StartAngle, a2.StartAngle) && Near(a1.EndAngle, a2.EndAngle),
        (PolylineEntity p1, PolylineEntity p2) =>
            p1.IsClosed == p2.IsClosed && p1.Vertices.Count == p2.Vertices.Count
            && p1.Vertices.Zip(p2.Vertices).All(v => Near(v.First.Point, v.Second.Point) && Near(v.First.Bulge, v.Second.Bulge)),
        (TextEntity t1, TextEntity t2) =>
            string.Equals(t1.Text, t2.Text, StringComparison.Ordinal) && Near(t1.Height, t2.Height) && Near(t1.Insert, t2.Insert)
            && Near(t1.Rotation, t2.Rotation) && Near(t1.WidthFactor, t2.WidthFactor) && Near(t1.Oblique, t2.Oblique)
            && string.Equals(t1.Style, t2.Style, StringComparison.OrdinalIgnoreCase) && t1.HAlign == t2.HAlign && t1.VAlign == t2.VAlign
            && SameAlign(t1.AlignPoint, t2.AlignPoint),
        _ => false,
    };
}
