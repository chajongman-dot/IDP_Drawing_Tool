using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Tests;

/// <summary>가상 도면만 쓴다(파일 없이 코드로 구성).</summary>
internal static class TestData
{
    public const string Wall = "WALL";
    public const string Locked = "LOCKED";

    public static Handle H(ulong v) => new(v);

    public static LineEntity Line(ulong handle, string layer = "0", double x1 = 0, double y1 = 0, double x2 = 10, double y2 = 0) =>
        new(H(handle), layer, CadColor.FromAci(3), "Continuous", new Point2(x1, y1), new Point2(x2, y2));

    public static TextEntity Text(ulong handle, string text, string layer = "0") =>
        new(H(handle), layer, CadColor.ByLayer, "ByLayer", text, new Point2(5, 5), 2.5, 0.3, 1, 0, "Standard", 0, 0, null);

    public static MTextEntity MText(ulong handle, string raw, string layer = "0") =>
        new(H(handle), layer, CadColor.ByLayer, "ByLayer", raw, new Point2(1, 1), 3, 20, 0, 1, "Standard");

    public static InsertEntity Insert(ulong handle, ulong attribHandle) =>
        new(H(handle), "0", CadColor.ByLayer, "ByLayer", "BLK", new Point2(0, 0), new Vector2(1, 1), 0,
            [new AttributeRef("TAG", "v", Text(attribHandle, "v"))]);

    public static DrawingModel NewModel(params Entity[] entities)
    {
        var header = new DrawingHeader(
            DwgVersion.AC1032, new DrawingUnits("Decimal", 4, "Degrees"), "0", new Handle(0x1000), "ANSI_949");
        Layer L(string n, bool locked = false) =>
            new(n, CadColor.FromAci(7), "Continuous", true, false, locked, H(0x10));
        return new DrawingModel(header, [L("0"), L(Wall), L(Locked, true)], entities);
    }

    public static EditSession Session(DrawingModel model, ReadOnlyReason? reason = null) => new(model, reason);

    public static (EditSession Session, DrawingModel Model) Open(params Entity[] entities)
    {
        var m = NewModel(entities);
        return (new EditSession(m), m);
    }
}
