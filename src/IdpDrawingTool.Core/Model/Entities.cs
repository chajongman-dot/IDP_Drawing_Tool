using IdpDrawingTool.Core.Geometry;

namespace IdpDrawingTool.Core.Model;

public enum EntityKind
{
    Line, Circle, Arc, Polyline, Ellipse, Spline, Text, MText, Insert, Hatch, Dimension, Point, Solid, Unsupported,
}

/// <summary>불변 엔티티 레코드. 편집은 새 레코드를 만들어 모델에서 바꿔 끼운다(architecture 5.1).</summary>
public abstract record Entity(Handle Handle, string Layer, CadColor Color, string Linetype)
{
    public abstract EntityKind Kind { get; }

    /// <summary>같은 속성으로 도면 좌표를 <paramref name="delta"/>만큼 옮긴 사본. 핸들은 그대로.</summary>
    public abstract Entity Translate(Vector2 delta);

    /// <summary>
    /// <paramref name="pivot"/> 기준으로 (cos, sin) 만큼 회전한 사본(반시계 +). 핸들·크기·내용은 그대로(architecture 5.4.1 표).
    /// <c>-0.0</c>은 <c>+0.0</c>으로 만든다. 지원하지 않는 종류는 자기 자신을 돌려준다.
    /// </summary>
    public abstract Entity Rotate(Point2 pivot, double cos, double sin);

    /// <summary>색·선종류만 바꾼 사본(<c>ChangeColorLinetypeCommand</c>). 핸들·좌표는 그대로.</summary>
    public Entity WithStyle(CadColor color, string linetype) => this with { Color = color, Linetype = linetype };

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

    public override Entity Rotate(Point2 pivot, double cos, double sin) =>
        this with { Start = RotationMath.RotatePoint(Start, pivot, cos, sin), End = RotationMath.RotatePoint(End, pivot, cos, sin) };
}

public sealed record CircleEntity(Handle Handle, string Layer, CadColor Color, string Linetype, Point2 Center, double Radius)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Circle;

    public override Entity Translate(Vector2 delta) => this with { Center = Center + delta };

    public override Entity Rotate(Point2 pivot, double cos, double sin) =>
        this with { Center = RotationMath.RotatePoint(Center, pivot, cos, sin) };
}

/// <summary>각도는 라디안, 반시계.</summary>
public sealed record ArcEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype, Point2 Center, double Radius, double StartAngle, double EndAngle)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Arc;

    public override Entity Translate(Vector2 delta) => this with { Center = Center + delta };

    public override Entity Rotate(Point2 pivot, double cos, double sin)
    {
        var theta = RotationMath.AngleOf(cos, sin);
        return this with
        {
            Center = RotationMath.RotatePoint(Center, pivot, cos, sin),
            StartAngle = RotationMath.NormalizeAngle(StartAngle + theta),
            EndAngle = RotationMath.NormalizeAngle(EndAngle + theta),
        };
    }
}

public readonly record struct PolylineVertex(Point2 Point, double Bulge);

public enum PolylineSource { LightWeight, Polyline2D }

public sealed record PolylineEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype,
    IReadOnlyList<PolylineVertex> Vertices, bool IsClosed, PolylineSource Source, double Elevation)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Polyline;

    /// <summary>폭이 있는 폴리선인가. 폭 값은 Core에 두지 않으며 자르기·연장 대상에서 빼는 데만 쓴다(architecture 5.19.3).</summary>
    public bool HasWidth { get; init; }

    public override Entity Translate(Vector2 delta) =>
        this with { Vertices = Vertices.Select(v => v with { Point = v.Point + delta }).ToArray() };

    public override Entity Rotate(Point2 pivot, double cos, double sin) =>
        this with { Vertices = Vertices.Select(v => v with { Point = RotationMath.RotatePoint(v.Point, pivot, cos, sin) }).ToArray() };
}

public sealed record EllipseEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype,
    Point2 Center, Vector2 MajorAxis, double RatioMinor, double StartParam, double EndParam)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Ellipse;

    public override Entity Translate(Vector2 delta) => this with { Center = Center + delta };

    public override Entity Rotate(Point2 pivot, double cos, double sin) => this with
    {
        Center = RotationMath.RotatePoint(Center, pivot, cos, sin),
        MajorAxis = RotationMath.RotateVector(MajorAxis, cos, sin),
    };
}

public sealed record SplineEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype,
    int Degree, IReadOnlyList<Point2> ControlPoints, IReadOnlyList<double> Knots,
    IReadOnlyList<double>? Weights, IReadOnlyList<Point2>? FitPoints, bool IsClosed, double Rotation = 0)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Spline;

    public override Entity Translate(Vector2 delta) => this with
    {
        ControlPoints = ControlPoints.Select(p => p + delta).ToArray(),
        FitPoints = FitPoints?.Select(p => p + delta).ToArray(),
    };

    /// <summary>제어점·맞춤점을 회전하고 누적 회전각(<see cref="Rotation"/>)에 더한다. 시작·끝 접선은 어댑터가 이 각도로 돌린다.</summary>
    public override Entity Rotate(Point2 pivot, double cos, double sin) => this with
    {
        ControlPoints = ControlPoints.Select(p => RotationMath.RotatePoint(p, pivot, cos, sin)).ToArray(),
        FitPoints = FitPoints?.Select(p => RotationMath.RotatePoint(p, pivot, cos, sin)).ToArray(),
        Rotation = RotationMath.NormalizeAngle(Rotation + RotationMath.AngleOf(cos, sin)),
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

    public override Entity Rotate(Point2 pivot, double cos, double sin) => this with
    {
        Insert = RotationMath.RotatePoint(Insert, pivot, cos, sin),
        AlignPoint = AlignPoint is { } a ? RotationMath.RotatePoint(a, pivot, cos, sin) : null,
        Rotation = RotationMath.NormalizeAngle(Rotation + RotationMath.AngleOf(cos, sin)),
    };
}

public sealed record MTextEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype,
    string RawText, Point2 Insert, double Height, double RefWidth, double Rotation, int Attachment, string Style)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.MText;

    public override Entity Translate(Vector2 delta) => this with { Insert = Insert + delta };

    public override Entity Rotate(Point2 pivot, double cos, double sin) => this with
    {
        Insert = RotationMath.RotatePoint(Insert, pivot, cos, sin),
        Rotation = RotationMath.NormalizeAngle(Rotation + RotationMath.AngleOf(cos, sin)),
    };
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

    public override Entity Rotate(Point2 pivot, double cos, double sin) => this with
    {
        Insert = RotationMath.RotatePoint(Insert, pivot, cos, sin),
        Rotation = RotationMath.NormalizeAngle(Rotation + RotationMath.AngleOf(cos, sin)),
        Attributes = Attributes.Select(a => a with { Shape = (TextEntity)a.Shape.Rotate(pivot, cos, sin) }).ToArray(),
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
    string PatternName, bool IsSolid, IReadOnlyList<IReadOnlyList<Point2>> BoundaryLoops, double Rotation = 0)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Hatch;

    public override Entity Translate(Vector2 delta) => this with
    {
        BoundaryLoops = BoundaryLoops.Select(l => (IReadOnlyList<Point2>)l.Select(p => p + delta).ToArray()).ToArray(),
    };

    /// <summary>
    /// 경계 루프를 회전하고 누적 회전각(<see cref="Rotation"/>, 읽은 상태 기준)에 더한다. 무늬 각도·무늬 선·시드점은
    /// Core가 표시하지 않으므로 어댑터가 이 각도로 저장 때 돌린다(architecture 5.4.1 표).
    /// </summary>
    public override Entity Rotate(Point2 pivot, double cos, double sin) => this with
    {
        BoundaryLoops = BoundaryLoops
            .Select(l => (IReadOnlyList<Point2>)l.Select(p => RotationMath.RotatePoint(p, pivot, cos, sin)).ToArray()).ToArray(),
        Rotation = RotationMath.NormalizeAngle(Rotation + RotationMath.AngleOf(cos, sin)),
    };
}

/// <summary>
/// 치수. 익명 *D 블록 점 p는 <c>R(BlockRotation)·p + BlockOffset</c>으로 도면에 놓인다
/// (이동·회전의 누적 결과, architecture 5.4.1). 이동만 했다면 <see cref="BlockRotation"/>은 0이라 기존과 같다
/// [가정: architecture 5.4 후보 (a), SP-6에서 확정].
/// </summary>
public sealed record DimensionEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype,
    string DimKind, IReadOnlyList<Point2> DefinitionPoints, double Measurement, string? TextOverride,
    string BlockName, Vector2 BlockOffset, double BlockRotation = 0)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Dimension;

    public override Entity Translate(Vector2 delta) => this with
    {
        DefinitionPoints = DefinitionPoints.Select(p => p + delta).ToArray(),
        BlockOffset = new Vector2(BlockOffset.X + delta.X, BlockOffset.Y + delta.Y),
    };

    /// <summary>
    /// 정의점 회전, <c>BlockRotation += θ</c>, <c>BlockOffset = R(θ)·(BlockOffset − pivot) + pivot</c>.
    /// 도형(*D) 강체 변환·치수 속성은 Dwg 어댑터가 저장 때 반영한다.
    /// </summary>
    public override Entity Rotate(Point2 pivot, double cos, double sin)
    {
        var off = RotationMath.RotatePoint(new Point2(BlockOffset.X, BlockOffset.Y), pivot, cos, sin);
        return this with
        {
            DefinitionPoints = DefinitionPoints.Select(p => RotationMath.RotatePoint(p, pivot, cos, sin)).ToArray(),
            BlockOffset = new Vector2(off.X, off.Y),
            BlockRotation = RotationMath.NormalizeAngle(BlockRotation + RotationMath.AngleOf(cos, sin)),
        };
    }

    /// <summary>*D 블록 점을 도면 좌표로 옮기는 변환(회전 후 이동).</summary>
    public Transform2 BlockTransform()
    {
        var (cos, sin) = RotationMath.CosSin(BlockRotation);
        return new Transform2(cos, -sin, sin, cos, BlockOffset.X, BlockOffset.Y);
    }
}

/// <summary>점(POINT, F-46). 표식 모양·크기는 도면 점 스타일(<see cref="PointStyle"/>)이 정한다.</summary>
public sealed record PointEntity(Handle Handle, string Layer, CadColor Color, string Linetype, Point2 Position)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Point;

    public override Entity Translate(Vector2 delta) => this with { Position = Position + delta };

    public override Entity Rotate(Point2 pivot, double cos, double sin) =>
        this with { Position = RotationMath.RotatePoint(Position, pivot, cos, sin) };
}

/// <summary>
/// 2D 솔리드(SOLID, F-46). <see cref="Vertices"/>는 DXF 저장 순서(1, 2, 3, 4)이고 3점이면 삼각형이다.
/// 채움 윤곽은 1-2-4-3 순서(<see cref="Outline"/>). 윤곽선 없이 면만 채운다.
/// </summary>
public sealed record SolidEntity(Handle Handle, string Layer, CadColor Color, string Linetype, IReadOnlyList<Point2> Vertices)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Solid;

    /// <summary>채움 윤곽(DXF 순서 1→2→4→3, 3점이면 1→2→3).</summary>
    public IReadOnlyList<Point2> Outline => Vertices.Count >= 4 ? [Vertices[0], Vertices[1], Vertices[3], Vertices[2]] : Vertices;

    public override Entity Translate(Vector2 delta) => this with { Vertices = Vertices.Select(p => p + delta).ToArray() };

    public override Entity Rotate(Point2 pivot, double cos, double sin) =>
        this with { Vertices = Vertices.Select(p => RotationMath.RotatePoint(p, pivot, cos, sin)).ToArray() };
}

/// <summary>표시·편집하지 않는 객체(3D·래스터·OLE·프록시 등). 개수 집계·손실 경고용.</summary>
public sealed record UnsupportedEntity(
    Handle Handle, string Layer, CadColor Color, string Linetype, string SourceTypeName, Extents2? Bounds)
    : Entity(Handle, Layer, Color, Linetype)
{
    public override EntityKind Kind => EntityKind.Unsupported;

    public override Entity Translate(Vector2 delta) => this with { Bounds = Bounds?.Translate(delta) };

    public override Entity Rotate(Point2 pivot, double cos, double sin) => this;
}
