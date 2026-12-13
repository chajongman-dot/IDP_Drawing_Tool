using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Symbols;

/// <summary>
/// 내장 심볼 10종(AC-283). 코드로만 정의한다(데이터 파일 없음 → 읽기 실패 요인이 없다). 모양은 -0.5~0.5 안의 가상 일반 도형이다.
/// 블록 이름은 <c>IDP_SYM_코드</c>, 표시 이름 키는 <c>sym.코드</c>(한국어·영어 사전).
/// </summary>
public static class BuiltinSymbols
{
    /// <summary>블록 안 객체의 임시 핸들 시작값. 모형 공간의 임시 ID와 겹치지 않게 큰 값에서 시작한다.</summary>
    private const ulong ShapeHandleBase = 1UL << 40;

    private static readonly Lazy<IReadOnlyList<SymbolDefinition>> AllLazy = new(Build);

    public static IReadOnlyList<SymbolDefinition> All => AllLazy.Value;

    public static SymbolDefinition? FindByCode(string code) =>
        All.FirstOrDefault(s => string.Equals(s.Id, code, StringComparison.OrdinalIgnoreCase));

    /// <summary>블록 이름(<c>IDP_SYM_코드</c> 또는 <c>IDP_SYM_코드_n</c>)에서 내장 심볼을 찾는다. 앱 심볼이 아니면 null.</summary>
    public static SymbolDefinition? FindByBlockName(string blockName)
    {
        if (!blockName.StartsWith(SymbolDefinition.BuiltinPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var rest = blockName[SymbolDefinition.BuiltinPrefix.Length..];
        var us = rest.LastIndexOf('_');
        if (us > 0 && int.TryParse(rest[(us + 1)..], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out _))
        {
            rest = rest[..us];
        }

        return FindByCode(rest);
    }

    private static IReadOnlyList<SymbolDefinition> Build() =>
    [
        Make("ARROW", s =>
        {
            s.Line(-0.5, 0, 0.5, 0);
            s.Line(0.5, 0, 0.2, 0.15);
            s.Line(0.5, 0, 0.2, -0.15);
        }),
        Make("NORTH", s =>
        {
            s.Circle(0, 0, 0.5);
            s.Line(0, -0.35, 0, 0.4);
            s.Line(0, 0.4, -0.15, 0.05);
            s.Line(0, 0.4, 0.15, 0.05);
        }),
        Make("CROSS", s =>
        {
            s.Line(-0.5, 0, 0.5, 0);
            s.Line(0, -0.5, 0, 0.5);
        }),
        Make("TARGET", s =>
        {
            s.Circle(0, 0, 0.3);
            s.Line(-0.5, 0, 0.5, 0);
            s.Line(0, -0.5, 0, 0.5);
        }),
        Make("WARN", s =>
        {
            s.Poly(true, (-0.5, -0.433), (0.5, -0.433), (0, 0.433));
            s.Line(0, 0.2, 0, -0.05);
            s.Line(0, -0.2, 0, -0.15);
        }),
        Make("CHECK", s => s.Poly(false, (-0.4, 0), (-0.15, -0.3), (0.4, 0.35))),
        Make("BOXX", s =>
        {
            s.Poly(true, (-0.5, -0.5), (0.5, -0.5), (0.5, 0.5), (-0.5, 0.5));
            s.Line(-0.5, -0.5, 0.5, 0.5);
            s.Line(-0.5, 0.5, 0.5, -0.5);
        }),
        Make("GROUND", s =>
        {
            s.Line(0, 0.5, 0, 0.1);
            s.Line(-0.4, 0.1, 0.4, 0.1);
            s.Line(-0.27, -0.1, 0.27, -0.1);
            s.Line(-0.13, -0.3, 0.13, -0.3);
        }),
        Make("RESISTOR", s => s.Poly(false, (-0.5, 0), (-0.3, 0), (-0.2, 0.2), (-0.067, -0.2), (0.067, 0.2), (0.2, -0.2), (0.3, 0), (0.5, 0))),
        Make("LEVEL", s =>
        {
            s.Poly(true, (-0.2, 0.25), (0.2, 0.25), (0, -0.1));
            s.Line(0.2, 0.25, 0.5, 0.25);
        }),
    ];

    private static SymbolDefinition Make(string code, Action<ShapeBuilder> draw)
    {
        var b = new ShapeBuilder();
        draw(b);
        var points = b.Extremes;
        return new SymbolDefinition(
            code, SymbolSource.Builtin, SymbolDefinition.BuiltinPrefix + code, "sym." + code, null, b.Shapes, ExtentsOps.Of(points));
    }

    private sealed class ShapeBuilder
    {
        private ulong _next = ShapeHandleBase;

        public List<Entity> Shapes { get; } = [];

        public List<Point2> Extremes { get; } = [];

        private Handle NextHandle() => Handle.Temporary(++_next);

        public void Line(double x1, double y1, double x2, double y2)
        {
            Shapes.Add(new LineEntity(NextHandle(), "0", CadColor.ByBlock, "ByBlock", new Point2(x1, y1), new Point2(x2, y2)));
            Extremes.Add(new Point2(x1, y1));
            Extremes.Add(new Point2(x2, y2));
        }

        public void Circle(double cx, double cy, double r)
        {
            Shapes.Add(new CircleEntity(NextHandle(), "0", CadColor.ByBlock, "ByBlock", new Point2(cx, cy), r));
            Extremes.Add(new Point2(cx - r, cy - r));
            Extremes.Add(new Point2(cx + r, cy + r));
        }

        public void Poly(bool closed, params (double X, double Y)[] points)
        {
            var vertices = points.Select(p => new PolylineVertex(new Point2(p.X, p.Y), 0)).ToArray();
            Shapes.Add(new PolylineEntity(NextHandle(), "0", CadColor.ByBlock, "ByBlock", vertices, closed, PolylineSource.LightWeight, 0));
            Extremes.AddRange(vertices.Select(v => v.Point));
        }
    }
}
