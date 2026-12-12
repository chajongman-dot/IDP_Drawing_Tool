using IdpDrawingTool.Core.Geometry;

namespace IdpDrawingTool.Core.Model;

public enum EntityKind
{
    Line, Circle, Arc, Polyline, Ellipse, Spline, Text, MText, Insert, Hatch, Dimension, Unsupported,
}

/// <summary>불변 엔티티 레코드. 편집은 새 레코드를 만들어 모델에서 바꿔 끼운다(architecture 5.1).</summary>
public abstract record Entity(Handle Handle, string Layer, CadColor Color, string Linetype)
{
    public abstract EntityKind Kind { get; }

    /// <summary>같은 속성으로 도면 좌표를 <paramref name="delta"/>만큼 옮긴 사본. 핸들은 그대로.</summary>
    public abstract Entity Translate(Vector2 delta);

    /// <summary>엔티티가 가진 모든 핸들(하위 속성 포함)을 <paramref name="map"/>으로 바꾼 사본.</summary>
    public virtual Entity WithHandles(Func<Handle, Handle> map) => this with { Handle = map(Handle) };

    /// <summary>이 엔티티가 가진 모든 핸들(본인 + 하위 속성).</summary>
    public virtual IEnumerable<Handle> AllHandles()
    {
        yield return Handle;
    }
}

public sealed record LineEntity(Handle Handle, string Layer, CadColor Color, string Linetype, Point2 Start, Point2 End)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Line;

    public override Entity Translate(Vector2 delta) => this with { Start = Start + delta, End = End + delta };
}

public sealed record CircleEntity(Handle Handle, string Layer, CadColor Color, string Linetype, Point2 Center, double Radius)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Circle;

    public override Entity Translate(Vector2 delta) => this with { Center = Center + delta };
}

/// <summary>각도는 라디안, 반시계.</summary>
public sealed record ArcEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype, Point2 Center, double Radius, double StartAngle, double EndAngle)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Arc;

    public override Entity Translate(Vector2 delta) => this with { Center = Center + delta };
}

public readonly record struct PolylineVertex(Point2 Point, double Bulge);

public enum PolylineSource { LightWeight, Polyline2D }

public sealed record PolylineEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype,
    IReadOnlyList<PolylineVertex> Vertices, bool IsClosed, PolylineSource Source, double Elevation)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Polyline;

    public override Entity Translate(Vector2 delta) =>
        this with { Vertices = Vertices.Select(v => v with { Point = v.Point + delta }).ToArray() };
}

public sealed record EllipseEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype,
    Point2 Center, Vector2 MajorAxis, double RatioMinor, double StartParam, double EndParam)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Ellipse;

    public override Entity Translate(Vector2 delta) => this with { Center = Center + delta };
}

public sealed record SplineEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype,
    int Degree, IReadOnlyList<Point2> ControlPoints, IReadOnlyList<double> Knots,
    IReadOnlyList<double>? Weights, IReadOnlyList<Point2>? FitPoints, bool IsClosed)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Spline;

    public override Entity Translate(Vector2 delta) => this with
    {
        ControlPoints = ControlPoints.Select(p => p + delta).ToArray(),
        FitPoints = FitPoints?.Select(p => p + delta).ToArray(),
    };
}

public sealed record TextEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype,
    string Text, Point2 Insert, double Height, double Rotation, double WidthFactor, double Oblique,
    string Style, int HAlign, int VAlign, Point2? AlignPoint)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Text;

    public override Entity Translate(Vector2 delta) =>
        this with { Insert = Insert + delta, AlignPoint = AlignPoint is { } a ? a + delta : null };
}

public sealed record MTextEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype,
    string RawText, Point2 Insert, double Height, double RefWidth, double Rotation, int Attachment, string Style)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.MText;

    public override Entity Translate(Vector2 delta) => this with { Insert = Insert + delta };
}

public sealed record AttributeRef(string Tag, string Value, TextEntity Shape);

public sealed record InsertEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype,
    string BlockName, Point2 Insert, Vector2 Scale, double Rotation, IReadOnlyList<AttributeRef> Attributes)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Insert;

    public override Entity Translate(Vector2 delta) => this with
    {
        Insert = Insert + delta,
        Attributes = Attributes.Select(a => a with { Shape = (TextEntity)a.Shape.Translate(delta) }).ToArray(),
    };

    public override Entity WithHandles(Func<Handle, Handle> map) => this with
    {
        Handle = map(Handle),
        Attributes = Attributes.Select(a => a with { Shape = a.Shape with { Handle = map(a.Shape.Handle) } }).ToArray(),
    };

    public override IEnumerable<Handle> AllHandles() => Attributes.Select(a => a.Shape.Handle).Prepend(Handle);
}

public sealed record HatchEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype,
    string PatternName, bool IsSolid, IReadOnlyList<IReadOnlyList<Point2>> BoundaryLoops)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Hatch;

    public override Entity Translate(Vector2 delta) => this with
    {
        BoundaryLoops = BoundaryLoops.Select(l => (IReadOnlyList<Point2>)l.Select(p => p + delta).ToArray()).ToArray(),
    };
}

/// <summary>
/// 치수. <see cref="BlockOffset"/>은 익명 *D 블록 도형을 따라 움직이게 하는 누적 이동량이다
/// [가정: architecture 5.4 후보 (a), SP-6에서 확정].
/// </summary>
public sealed record DimensionEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype,
    string DimKind, IReadOnlyList<Point2> DefinitionPoints, double Measurement, string? TextOverride,
    string BlockName, Vector2 BlockOffset)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Dimension;

    public override Entity Translate(Vector2 delta) => this with
    {
        DefinitionPoints = DefinitionPoints.Select(p => p + delta).ToArray(),
        BlockOffset = new Vector2(BlockOffset.X + delta.X, BlockOffset.Y + delta.Y),
    };
}

/// <summary>표시·편집하지 않는 객체(3D·래스터·OLE·프록시 등). 개수 집계·손실 경고용.</summary>
public sealed record UnsupportedEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype, string SourceTypeName, Extents2? Bounds)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Unsupported;

    public override Entity Translate(Vector2 delta) => this with { Bounds = Bounds?.Translate(delta) };
}
