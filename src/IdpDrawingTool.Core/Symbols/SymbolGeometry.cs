using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Symbols;

/// <summary>미리보기·썸네일용: 심볼 정의를 놓일 위치·배율·각도로 옮긴 객체 목록. 모델에 넣지 않는다(핸들은 <see cref="Handle.None"/>).</summary>
public static class SymbolGeometry
{
    public static IReadOnlyList<Entity> Instantiate(SymbolDefinition def, Point2 at, double scale, double rotationRad)
    {
        ArgumentNullException.ThrowIfNull(def);
        var m = Transform2.ForInsert(new Point2(0, 0), at, new Vector2(scale, scale), rotationRad);
        var list = new List<Entity>(def.Shapes.Count);
        foreach (var s in def.Shapes)
        {
            list.Add(s switch
            {
                LineEntity l => l with { Handle = Handle.None, Start = m.Apply(l.Start), End = m.Apply(l.End) },
                CircleEntity c => c with { Handle = Handle.None, Center = m.Apply(c.Center), Radius = c.Radius * scale },
                ArcEntity a => a with
                {
                    Handle = Handle.None,
                    Center = m.Apply(a.Center),
                    Radius = a.Radius * scale,
                    StartAngle = RotationMath.NormalizeAngle(a.StartAngle + rotationRad),
                    EndAngle = RotationMath.NormalizeAngle(a.EndAngle + rotationRad),
                },
                PolylineEntity p => p with { Handle = Handle.None, Vertices = [.. p.Vertices.Select(v => v with { Point = m.Apply(v.Point) })] },
                TextEntity t => t with
                {
                    Handle = Handle.None,
                    Insert = m.Apply(t.Insert),
                    Height = t.Height * scale,
                    Rotation = RotationMath.NormalizeAngle(t.Rotation + rotationRad),
                },
                _ => s with { Handle = Handle.None },
            });
        }

        return list;
    }
}
