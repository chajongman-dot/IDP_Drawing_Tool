using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Editing;

internal static class ExtendedHelpers
{
    /// <summary>모형 공간에 있고 잠긴 레이어에 놓인 서로 다른 핸들 수(UI 안내용).</summary>
    public static int CountLocked(DrawingModel model, IEnumerable<Handle> handles)
    {
        var seen = new HashSet<Handle>();
        var count = 0;
        foreach (var h in handles)
        {
            if (seen.Add(h) && model.Find(h) is { } e && model.IsLayerLocked(e.Layer))
            {
                count++;
            }
        }

        return count;
    }

    public static IReadOnlyDictionary<string, int> CountUnsupported(IEnumerable<Entity> entities)
    {
        var dict = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var e in entities.OfType<UnsupportedEntity>())
        {
            dict[e.SourceTypeName] = dict.GetValueOrDefault(e.SourceTypeName) + 1;
        }

        return dict;
    }

    /// <summary>새 객체를 현재 레이어에 추가할 수 있는가(없으면 LayerNotFound, 잠기면 LayerLocked). 꺼짐·동결은 허용.</summary>
    public static ErrorCode? CheckCurrentLayer(DrawingModel model, string layerName, out Layer? layer)
    {
        if (!model.Layers.TryGetValue(layerName, out layer))
        {
            return ErrorCode.LayerNotFound;
        }

        return layer.IsLocked ? ErrorCode.LayerLocked : null;
    }
}

/// <summary>회전(F-25, AC-121~AC-131). 각도는 라디안, 반시계 +. architecture 5.4.1.</summary>
public sealed class RotateCommand : IEditCommand
{
    private const double NoChangeTolerance = 1e-9;

    private IReadOnlyCollection<Handle> _requested;
    private readonly Point2 _pivot;
    private readonly double _angle;
    private List<Entity> _originals = [];

    public RotateCommand(IEnumerable<Handle> handles, Point2 pivot, double angleRad)
    {
        _requested = [.. handles];
        _pivot = pivot;
        _angle = angleRad;
    }

    public string Name => "Rotate";

    public IReadOnlyCollection<Handle> TouchedHandles => _originals.Count > 0 ? [.. _originals.SelectMany(o => o.AllHandles())] : _requested;

    /// <summary>직전 <see cref="Execute"/>에서 잠긴 레이어라 제외된 객체 수.</summary>
    public int SkippedLocked { get; private set; }

    /// <summary>직전 <see cref="Execute"/>에서 회전할 수 없어 제외된 객체: 원본 종류 이름별 개수.</summary>
    public IReadOnlyDictionary<string, int> SkippedUnsupported { get; private set; } = new Dictionary<string, int>();

    /// <summary>회전 대상 종류인가. UNSUPPORTED(3D·프록시 등)만 거절한다(SP-7 확정).</summary>
    public static bool IsRotatable(Entity entity) => entity.Kind != EntityKind.Unsupported;

    public EditResult Execute(DrawingModel model)
    {
        if (!double.IsFinite(_angle) || !_pivot.IsFinite)
        {
            return EditResult.Rejected(ErrorCode.InvalidArgument);
        }

        var editable = CommandHelpers.EditableTargets(model, _requested);
        SkippedLocked = ExtendedHelpers.CountLocked(model, _requested);
        SkippedUnsupported = new Dictionary<string, int>();
        if (editable.Count == 0)
        {
            return EditResult.Rejected(ErrorCode.EmptyTarget);
        }

        var targets = editable.Where(IsRotatable).ToList();
        SkippedUnsupported = ExtendedHelpers.CountUnsupported(editable.Where(e => !IsRotatable(e)));
        if (targets.Count == 0)
        {
            return EditResult.Rejected(ErrorCode.InvalidTarget);
        }

        if (Math.Abs(Math.IEEERemainder(_angle, 2 * Math.PI)) <= NoChangeTolerance)
        {
            return EditResult.Rejected(ErrorCode.NoChange);
        }

        var (cos, sin) = RotationMath.CosSin(_angle);
        _originals = targets;
        foreach (var t in targets)
        {
            model.ModelSpace.Replace(t.Rotate(_pivot, cos, sin));
        }

        return EditResult.Ok(TouchedHandles);
    }

    public void Undo(DrawingModel model)
    {
        foreach (var o in _originals)
        {
            model.ModelSpace.Replace(o);
        }
    }

    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        _requested = [.. _requested.Select(h => CommandHelpers.Map(map, h))];
        _originals = [.. _originals.Select(o => o.WithHandles(h => CommandHelpers.Map(map, h)))];
    }
}

/// <summary>원 그리기(F-27, AC-132~AC-139). 현재 레이어에 CIRCLE을 임시 핸들로 추가한다.</summary>
public sealed class AddCircleCommand : IEditCommand
{
    public const double MaxRadius = 1e9;

    private readonly EditSession _session;
    private readonly Point2 _center;
    private readonly double _radius;
    private readonly string _layer;
    private CircleEntity? _circle;

    public AddCircleCommand(EditSession session, Point2 center, double radius)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _center = center;
        _radius = radius;
        _layer = session.CurrentLayer;
    }

    public string Name => "AddCircle";

    public IReadOnlyCollection<Handle> TouchedHandles => _circle is null ? [] : [_circle.Handle];

    public EditResult Execute(DrawingModel model)
    {
        if (!_center.IsFinite || !double.IsFinite(_radius) || _radius <= 0 || _radius > MaxRadius)
        {
            return EditResult.Rejected(ErrorCode.InvalidArgument);
        }

        if (ExtendedHelpers.CheckCurrentLayer(model, _layer, out var layer) is { } error)
        {
            return EditResult.Rejected(error);
        }

        _circle ??= new CircleEntity(_session.NewTempId(), layer!.Name, CadColor.ByLayer, "ByLayer", _center, _radius);
        model.ModelSpace.Add(_circle);
        return EditResult.Ok(TouchedHandles);
    }

    public void Undo(DrawingModel model)
    {
        if (_circle is not null)
        {
            model.ModelSpace.RemoveHandles([_circle.Handle]);
        }
    }

    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        if (_circle is not null)
        {
            _circle = _circle with { Handle = CommandHelpers.Map(map, _circle.Handle) };
        }
    }
}

/// <summary>호 그리기: 3점(F-28, AC-140~AC-148) 또는 계산된 기하(F-51). 시계 방향 입력도 반시계 호로 저장한다.</summary>
public sealed class AddArcCommand : IEditCommand
{
    private readonly EditSession _session;
    private readonly Point2 _start;
    private readonly Point2 _mid;
    private readonly Point2 _end;
    private readonly string _layer;
    private readonly ArcGeometry? _geometry;
    private ArcEntity? _arc;

    public AddArcCommand(EditSession session, Point2 start, Point2 mid, Point2 end)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _start = start;
        _mid = mid;
        _end = end;
        _layer = session.CurrentLayer;
    }

    /// <summary>중심·시작·끝 방식(F-51): 미리 계산한 기하를 그대로 쓴다.</summary>
    public AddArcCommand(EditSession session, ArcGeometry geometry)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _geometry = geometry;
        _layer = session.CurrentLayer;
    }

    public string Name => "AddArc";

    public IReadOnlyCollection<Handle> TouchedHandles => _arc is null ? [] : [_arc.Handle];

    public EditResult Execute(DrawingModel model)
    {
        if (_geometry is { } given
            && !(given.Center.IsFinite && double.IsFinite(given.StartAngle) && double.IsFinite(given.EndAngle)
                && given.Radius > 0 && given.Radius <= AddCircleCommand.MaxRadius))
        {
            return EditResult.Rejected(ErrorCode.DegenerateGeometry);
        }

        if (!_start.IsFinite || !_mid.IsFinite || !_end.IsFinite)
        {
            return EditResult.Rejected(ErrorCode.InvalidArgument);
        }

        if (ExtendedHelpers.CheckCurrentLayer(model, _layer, out var layer) is { } error)
        {
            return EditResult.Rejected(error);
        }

        if (_arc is null)
        {
            if ((_geometry ?? ArcGeometry.FromThreePoints(_start, _mid, _end, 0.001, 1e9)) is not { } g)
            {
                return EditResult.Rejected(ErrorCode.DegenerateGeometry);
            }

            _arc = new ArcEntity(_session.NewTempId(), layer!.Name, CadColor.ByLayer, "ByLayer", g.Center, g.Radius, g.StartAngle, g.EndAngle);
        }

        model.ModelSpace.Add(_arc);
        return EditResult.Ok(TouchedHandles);
    }

    public void Undo(DrawingModel model)
    {
        if (_arc is not null)
        {
            model.ModelSpace.RemoveHandles([_arc.Handle]);
        }
    }

    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        if (_arc is not null)
        {
            _arc = _arc with { Handle = CommandHelpers.Map(map, _arc.Handle) };
        }
    }
}

/// <summary>색·선종류 변경(F-33, AC-149~AC-160). null인 쪽은 그대로 둔다. 같은 값인 객체는 건너뛴다.</summary>
public sealed class ChangeColorLinetypeCommand : IEditCommand
{
    private IReadOnlyCollection<Handle> _requested;
    private readonly int? _colorIndex;
    private readonly string? _linetype;
    private List<Entity> _originals = [];

    public ChangeColorLinetypeCommand(IEnumerable<Handle> handles, int? colorIndex, string? linetype)
    {
        _requested = [.. handles];
        _colorIndex = colorIndex;
        _linetype = linetype;
    }

    public string Name => "ChangeColorLinetype";

    /// <summary>치수에 색·선종류를 적용할 수 있는가(설정 상수 [가정] 기본 true, H4-6 사람 확인 결과에 따라 false). false면 치수는 제외한다.</summary>
    public bool StyleSupportsDimension { get; init; } = true;

    public IReadOnlyCollection<Handle> TouchedHandles => _originals.Count > 0 ? [.. _originals.Select(o => o.Handle)] : _requested;

    /// <summary>직전 <see cref="Execute"/>에서 잠긴 레이어라 제외된 객체 수.</summary>
    public int SkippedLocked { get; private set; }

    /// <summary>직전 <see cref="Execute"/>에서 대상이 아니라 제외된 객체: 종류 이름별 개수(UNSUPPORTED는 원본 종류 이름, 치수는 "Dimension").</summary>
    public IReadOnlyDictionary<string, int> SkippedUnsupported { get; private set; } = new Dictionary<string, int>();

    public EditResult Execute(DrawingModel model)
    {
        if ((_colorIndex is null && _linetype is null) || _colorIndex is < 0 or > 256)
        {
            return EditResult.Rejected(ErrorCode.InvalidArgument);
        }

        string? canonical = null;
        if (_linetype is not null)
        {
            canonical = model.AvailableLinetypes().FirstOrDefault(n => string.Equals(n, _linetype, StringComparison.OrdinalIgnoreCase));
            if (canonical is null)
            {
                return EditResult.Rejected(ErrorCode.LinetypeNotFound);
            }
        }

        var editable = CommandHelpers.EditableTargets(model, _requested);
        SkippedLocked = ExtendedHelpers.CountLocked(model, _requested);
        SkippedUnsupported = new Dictionary<string, int>();
        if (editable.Count == 0)
        {
            return EditResult.Rejected(ErrorCode.EmptyTarget);
        }

        bool Styleable(Entity e) => e.Kind != EntityKind.Unsupported && (StyleSupportsDimension || e.Kind != EntityKind.Dimension);
        var targets = editable.Where(Styleable).ToList();
        var skipped = new Dictionary<string, int>(ExtendedHelpers.CountUnsupported(editable));
        var dims = editable.Count(e => e.Kind == EntityKind.Dimension && !StyleSupportsDimension);
        if (dims > 0)
        {
            skipped["Dimension"] = dims;
        }

        SkippedUnsupported = skipped;
        if (targets.Count == 0)
        {
            return EditResult.Rejected(ErrorCode.InvalidTarget);
        }

        var color = _colorIndex is { } ci ? CadColor.FromIndex(ci) : (CadColor?)null;
        var changed = new List<(Entity Original, Entity Updated)>();
        foreach (var t in targets)
        {
            var newColor = color ?? t.Color;
            var newLinetype = canonical ?? t.Linetype;
            if (newColor == t.Color && string.Equals(newLinetype, t.Linetype, StringComparison.Ordinal))
            {
                continue;
            }

            changed.Add((t, t.WithStyle(newColor, newLinetype)));
        }

        if (changed.Count == 0)
        {
            return EditResult.Rejected(ErrorCode.NoChange);
        }

        _originals = [.. changed.Select(c => c.Original)];
        foreach (var (_, updated) in changed)
        {
            model.ModelSpace.Replace(updated);
        }

        return EditResult.Ok(TouchedHandles);
    }

    public void Undo(DrawingModel model)
    {
        foreach (var o in _originals)
        {
            model.ModelSpace.Replace(o);
        }
    }

    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        _requested = [.. _requested.Select(h => CommandHelpers.Map(map, h))];
        _originals = [.. _originals.Select(o => o.WithHandles(h => CommandHelpers.Map(map, h)))];
    }
}

/// <summary>
/// 폴리선 그리기(F-48, AC-391·AC-393, architecture 5.17.1). 사각형도 같은 명령을 쓴다. 객체 하나 = 실행 취소 한 단계.
/// 새 객체는 임시 핸들의 직선 구간 LWPOLYLINE(BYLAYER, bulge 0)이다. 닫힘이면 시작점을 중복해 넣지 않는다.
/// </summary>
public sealed class AddPolylineCommand : IEditCommand
{
    /// <summary>이웃 꼭짓점이 이 거리 이하면 같은 점으로 본다(AC-395).</summary>
    public const double SamePointTolerance = 0.001;

    private readonly EditSession _session;
    private readonly Point2[] _vertices;
    private readonly bool _closed;
    private readonly string _layer;
    private PolylineEntity? _polyline;

    public AddPolylineCommand(EditSession session, IReadOnlyList<Point2> vertices, bool closed)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _vertices = [.. vertices ?? throw new ArgumentNullException(nameof(vertices))];
        _closed = closed;
        _layer = session.CurrentLayer;
    }

    public string Name => "AddPolyline";

    public IReadOnlyCollection<Handle> TouchedHandles => _polyline is null ? [] : [_polyline.Handle];

    public EditResult Execute(DrawingModel model)
    {
        if (_vertices.Length < (_closed ? 3 : 2) || _vertices.Any(v => !v.IsFinite))
        {
            return EditResult.Rejected(ErrorCode.InvalidArgument);
        }

        var segments = _closed ? _vertices.Length : _vertices.Length - 1;
        for (var i = 0; i < segments; i++)
        {
            var a = _vertices[i];
            var b = _vertices[(i + 1) % _vertices.Length];
            if (Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y))) <= SamePointTolerance + 1e-9)
            {
                return EditResult.Rejected(ErrorCode.DegenerateGeometry);
            }
        }

        if (ExtendedHelpers.CheckCurrentLayer(model, _layer, out var layer) is { } error)
        {
            return EditResult.Rejected(error);
        }

        _polyline ??= new PolylineEntity(
            _session.NewTempId(), layer!.Name, CadColor.ByLayer, "ByLayer",
            _vertices.Select(v => new PolylineVertex(v, 0)).ToArray(), _closed, PolylineSource.LightWeight, 0);
        model.ModelSpace.Add(_polyline);
        return EditResult.Ok(TouchedHandles);
    }

    public void Undo(DrawingModel model)
    {
        if (_polyline is not null)
        {
            model.ModelSpace.RemoveHandles([_polyline.Handle]);
        }
    }

    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        if (_polyline is not null)
        {
            _polyline = _polyline with { Handle = CommandHelpers.Map(map, _polyline.Handle) };
        }
    }
}
