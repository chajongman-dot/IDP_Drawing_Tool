using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Tests;

/// <summary>선택·스냅·비교 시험용 엔티티·도면 빌더(가상 도면만).</summary>
internal static class Ents
{
    public static Handle H(ulong v) => new(v);

    public static LineEntity Ln(ulong h, double x1, double y1, double x2, double y2, string layer = "0") =>
        new(H(h), layer, CadColor.ByLayer, "ByLayer", new Point2(x1, y1), new Point2(x2, y2));

    public static CircleEntity Ci(ulong h, double cx, double cy, double r, string layer = "0") =>
        new(H(h), layer, CadColor.ByLayer, "ByLayer", new Point2(cx, cy), r);

    public static ArcEntity Ar(ulong h, double cx, double cy, double r, double startDeg, double endDeg, string layer = "0") =>
        new(H(h), layer, CadColor.ByLayer, "ByLayer", new Point2(cx, cy), r, startDeg * Math.PI / 180, endDeg * Math.PI / 180);

    public static PolylineEntity Pl(ulong h, bool closed, string layer = "0", params (double X, double Y, double B)[] v) =>
        new(H(h), layer, CadColor.ByLayer, "ByLayer", v.Select(p => new PolylineVertex(new Point2(p.X, p.Y), p.B)).ToArray(), closed, PolylineSource.LightWeight, 0);

    public static TextEntity Tx(ulong h, string text, double x, double y, string layer = "0", double height = 2.5, double rot = 0) =>
        new(H(h), layer, CadColor.ByLayer, "ByLayer", text, new Point2(x, y), height, rot, 1, 0, "Standard", 0, 0, null);

    public static EllipseEntity El(ulong h, double cx, double cy, double major, double ratio, double start, double end, string layer = "0") =>
        new(H(h), layer, CadColor.ByLayer, "ByLayer", new Point2(cx, cy), new Vector2(major, 0), ratio, start, end);

    public static InsertEntity Ins(
        ulong h, string block, double x, double y, double sx = 1, double sy = 1, double rotDeg = 0, string layer = "0", params AttributeRef[] attrs) =>
        new(H(h), layer, CadColor.ByLayer, "ByLayer", block, new Point2(x, y), new Vector2(sx, sy), rotDeg * Math.PI / 180, attrs);

    public static BlockDefinition Blk(string name, params Entity[] entities) =>
        new(name, new Point2(0, 0), name.StartsWith('*'), false, null, new EntityCollection(entities), H(0x900 + (ulong)name.Length));

    public static Layer Lay(string name, bool on = true, bool frozen = false, bool locked = false, int aci = 7, string lt = "Continuous") =>
        new(name, CadColor.FromAci(aci), lt, on, frozen, locked, H(0x10));

    public static DrawingModel Doc(IEnumerable<Entity> entities, IEnumerable<BlockDefinition>? blocks = null, IEnumerable<Layer>? layers = null, int decimals = 4)
    {
        var header = new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", decimals, "Degrees"), "0", new Handle(0x10000), "ANSI_949");
        return new DrawingModel(header, layers ?? [Lay("0"), Lay("A"), Lay("B"), Lay("LOCK", locked: true), Lay("OFF", on: false), Lay("FRZ", frozen: true)], entities, blocks);
    }

    public static DrawingModel Doc(params Entity[] entities) => Doc(entities, null, null);

    public static double Rad(double deg) => deg * Math.PI / 180;
}
