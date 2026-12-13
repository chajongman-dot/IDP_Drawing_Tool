using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Symbols;

/// <summary>선택에서 심볼 정의를 만든 결과. <see cref="Used"/>는 심볼에 쓴 원본 핸들, <see cref="ExcludedCount"/>는 지원하지 않아 제외한 객체 수(AC-311).</summary>
public sealed record SymbolBuildResult(SymbolDefinition? Definition, IReadOnlyList<Handle> Used, int ExcludedCount, ErrorCode? Error);

/// <summary>
/// 선택한 객체로 내 심볼 정의를 만든다(F-44, AC-309~AC-314). 지원: 선·원·호·폴리선(LWPOLYLINE)·문자(TEXT). 그 밖은 제외하고 개수만 센다.
/// 좌표는 모두 기준점을 원점으로 옮기고 색·선종류는 ByBlock, 레이어는 "0"으로 통일한다.
/// </summary>
public static class SymbolFromSelection
{
    public const int MaxShapes = 1000;

    private static bool IsSupported(Entity e) => e is LineEntity or CircleEntity or ArcEntity or TextEntity
        || (e is PolylineEntity p && p.Vertices.Count >= 2);

    private static (List<Entity> Supported, int Excluded) Split(DrawingModel model, IReadOnlyCollection<Handle> selected)
    {
        var set = selected.ToHashSet();
        var supported = new List<Entity>();
        var excluded = 0;
        foreach (var e in model.ModelSpace)
        {
            if (!set.Contains(e.Handle))
            {
                continue;
            }

            if (IsSupported(e))
            {
                supported.Add(e);
            }
            else
            {
                excluded++;
            }
        }

        return (supported, excluded);
    }

    /// <summary>지원 객체 경계 상자의 중심(AC-314). 지원 객체가 없으면 (0,0).</summary>
    public static Point2 DefaultBase(DrawingModel model, IReadOnlyCollection<Handle> selected)
    {
        var (supported, _) = Split(model, selected);
        return supported.Count == 0 ? new Point2(0, 0) : SymbolBounds.Of(supported).Center();
    }

    /// <summary>선택 중 지원 객체와 제외 객체 수(창이 미리 안내하는 데 쓴다).</summary>
    public static (int Supported, int Excluded) Count(DrawingModel model, IReadOnlyCollection<Handle> selected)
    {
        var (s, x) = Split(model, selected);
        return (s.Count, x);
    }

    public static SymbolBuildResult Build(DrawingModel model, IReadOnlyCollection<Handle> selected, Point2 basePoint, string name)
    {
        ArgumentNullException.ThrowIfNull(model);
        var (supported, excluded) = Split(model, selected);
        if (supported.Count == 0)
        {
            return new SymbolBuildResult(null, [], excluded, ErrorCode.EmptyTarget);
        }

        if (supported.Count > MaxShapes)
        {
            return new SymbolBuildResult(null, [], excluded, ErrorCode.SymbolTooLarge);
        }

        if (!basePoint.IsFinite || Math.Abs(basePoint.X) > UserSymbolCodec.MaxCoordinate || Math.Abs(basePoint.Y) > UserSymbolCodec.MaxCoordinate)
        {
            return new SymbolBuildResult(null, [], excluded, ErrorCode.InvalidArgument);
        }

        var delta = new Vector2(-basePoint.X, -basePoint.Y);
        ulong seq = 1UL << 40;
        var shapes = new List<Entity>(supported.Count);
        foreach (var e in supported)
        {
            var moved = e.Translate(delta);
            shapes.Add(moved with { Handle = Handle.Temporary(++seq), Layer = "0", Color = CadColor.ByBlock, Linetype = "ByBlock" });
        }

        var normalized = SymbolNameRules.Normalize(name);
        var def = new SymbolDefinition(
            Guid.NewGuid().ToString("D"), SymbolSource.User, SymbolDefinition.UserPrefix + normalized, null, normalized, shapes, SymbolBounds.Of(shapes));
        if (!UserSymbolCodec.AreShapesValid(UserSymbolCodec.ToRecord(def, DateTime.UtcNow).Shapes))
        {
            return new SymbolBuildResult(null, [], excluded, ErrorCode.SymbolInvalidShape);
        }

        return new SymbolBuildResult(def, [.. supported.Select(e => e.Handle)], excluded, null);
    }

    /// <summary>원본 교체 때의 INSERT 레이어: 원본 객체가 가장 많은 레이어, 같으면 현재 레이어(AC-312).</summary>
    public static string ChooseLayer(DrawingModel model, IReadOnlyCollection<Handle> used, string currentLayer)
    {
        var counts = used.Select(model.Find).OfType<Entity>().GroupBy(e => e.Layer, StringComparer.OrdinalIgnoreCase)
            .Select(g => (Layer: g.Key, Count: g.Count())).ToList();
        if (counts.Count == 0)
        {
            return currentLayer;
        }

        var max = counts.Max(c => c.Count);
        var top = counts.Where(c => c.Count == max).ToList();
        return top.Count == 1 ? top[0].Layer : currentLayer;
    }
}
