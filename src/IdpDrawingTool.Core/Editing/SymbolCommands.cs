using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Symbols;

namespace IdpDrawingTool.Core.Editing;

/// <summary>
/// 심볼 삽입(F-43, AC-288~AC-299): 블록 정의(없을 때만)와 INSERT를 한 단계로 더한다. 선택은 바꾸지 않는다(연속 배치).
/// 검증 순서(architecture 5.14.3): 위치·각도 → 배율(<see cref="ErrorCode.InvalidScale"/>) → 레이어 → 이름 확정(<see cref="ErrorCode.SymbolNameConflict"/>).
/// </summary>
public sealed class AddSymbolCommand : IEditCommand
{
    private readonly EditSession _session;
    private readonly SymbolDefinition _definition;
    private readonly Point2 _insert;
    private readonly double _scale;
    private readonly double _rotation;
    private readonly string _layer;
    private InsertEntity? _entity;
    private bool _created;

    public AddSymbolCommand(EditSession session, SymbolDefinition definition, Point2 insert, double scale, double rotationRad, string layer)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _definition = definition ?? throw new ArgumentNullException(nameof(definition));
        _insert = insert;
        _scale = scale;
        _rotation = rotationRad;
        _layer = layer ?? string.Empty;
    }

    public string Name => "AddSymbol";

    /// <summary>실행 뒤: 확정한 블록 이름(<c>IDP_SYM_코드</c> 또는 <c>_n</c> 접미).</summary>
    public string BlockName { get; private set; } = string.Empty;

    /// <summary>이번 실행이 블록 정의를 새로 만들었는가(재사용이면 false).</summary>
    public bool CreatedDefinition => _created;

    /// <summary>실행 뒤: 선택한 레이어가 꺼짐·동결이라 화면에 보이지 않는가(AC-294).</summary>
    public bool LayerHidden { get; private set; }

    public IReadOnlyCollection<Handle> TouchedHandles => _entity is null ? [] : [_entity.Handle];

    public EditResult Execute(DrawingModel model)
    {
        if (!_insert.IsFinite || Math.Abs(_insert.X) > TextInputRules.MaxCoordinate || Math.Abs(_insert.Y) > TextInputRules.MaxCoordinate
            || !double.IsFinite(_rotation))
        {
            return EditResult.Rejected(ErrorCode.InvalidArgument);
        }

        if (!SymbolInputRules.ValidateScale(_scale))
        {
            return EditResult.Rejected(ErrorCode.InvalidScale);
        }

        if (ExtendedHelpers.CheckCurrentLayer(model, _layer, out var layer) is { } layerError)
        {
            return EditResult.Rejected(layerError);
        }

        var (name, needsCreate) = SymbolBlockResolver.Resolve(model, _definition);
        if (name is null)
        {
            return EditResult.Rejected(ErrorCode.SymbolNameConflict);
        }

        if (needsCreate)
        {
            model.SetBlock(new BlockDefinition(
                name, new Point2(0, 0), false, false, null, new EntityCollection(_definition.Shapes), _session.NewTempId()));
            _session.AddPendingBlock(name);
        }

        _created = needsCreate;
        BlockName = name;
        _entity ??= new InsertEntity(
            _session.NewTempId(), layer!.Name, CadColor.ByLayer, "ByLayer", name, _insert, new Vector2(_scale, _scale), RotationMath.NormalizeAngle(_rotation), []);
        model.ModelSpace.Add(_entity);
        LayerHidden = !layer!.IsOn || layer.IsFrozen;
        return EditResult.Ok(TouchedHandles);
    }

    public void Undo(DrawingModel model)
    {
        if (_entity is not null)
        {
            model.ModelSpace.RemoveHandles([_entity.Handle]);
        }

        if (_created)
        {
            model.RemoveBlock(BlockName);
            _session.RemovePendingBlock(BlockName);
        }
    }

    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        if (_entity is not null)
        {
            _entity = _entity with { Handle = CommandHelpers.Map(map, _entity.Handle) };
        }
    }
}

/// <summary>
/// 블록 참조(INSERT) 수정(F-43 수정 모드, AC-301~AC-303): 배율·각도·레이어만 바꾼다. 삽입점·핸들·블록 이름은 그대로.
/// null인 항목은 바꾸지 않는다. 값이 모두 같으면 <see cref="ErrorCode.NoChange"/>(실행 취소 단계 없음).
/// 비균등 배율 INSERT에 배율을 주거나, 속성(ATTRIB)이 있는 INSERT에 배율·각도를 주면 <see cref="ErrorCode.InvalidArgument"/>(속성 위치가 블록과 어긋나지 않게).
/// </summary>
public sealed class EditInsertCommand : IEditCommand
{
    private const double Tolerance = 1e-9;

    private Handle _handle;
    private readonly double? _scale;
    private readonly double? _rotation;
    private readonly string? _layer;
    private InsertEntity? _original;

    public EditInsertCommand(Handle insert, double? scale, double? rotationRad, string? layer)
    {
        _handle = insert;
        _scale = scale;
        _rotation = rotationRad;
        _layer = layer;
    }

    public string Name => "EditInsert";

    public IReadOnlyCollection<Handle> TouchedHandles => [_handle];

    public EditResult Execute(DrawingModel model)
    {
        if (model.Find(_handle) is not { } found)
        {
            return EditResult.Rejected(ErrorCode.EmptyTarget);
        }

        if (found is not InsertEntity current)
        {
            return EditResult.Rejected(ErrorCode.InvalidTarget);
        }

        if (model.IsLayerLocked(current.Layer))
        {
            return EditResult.Rejected(ErrorCode.LayerLocked);
        }

        var next = current;
        if (_scale is { } s)
        {
            if (!SymbolInputRules.ValidateScale(s))
            {
                return EditResult.Rejected(ErrorCode.InvalidScale);
            }

            if (current.Attributes.Count > 0 || Math.Abs(current.Scale.X - current.Scale.Y) > Tolerance)
            {
                return EditResult.Rejected(ErrorCode.InvalidArgument);
            }

            if (Math.Abs(current.Scale.X - s) > Tolerance)
            {
                next = next with { Scale = new Vector2(s, s) };
            }
        }

        if (_rotation is { } r)
        {
            if (!double.IsFinite(r) || current.Attributes.Count > 0)
            {
                return EditResult.Rejected(ErrorCode.InvalidArgument);
            }

            var diff = Math.Abs(RotationMath.NormalizeAngle(r) - RotationMath.NormalizeAngle(current.Rotation));
            if (diff > Tolerance && Math.Abs(diff - (2 * Math.PI)) > Tolerance)
            {
                next = next with { Rotation = RotationMath.NormalizeAngle(r) };
            }
        }

        if (_layer is not null)
        {
            if (ExtendedHelpers.CheckCurrentLayer(model, _layer, out var layer) is { } layerError)
            {
                return EditResult.Rejected(layerError);
            }

            if (!string.Equals(layer!.Name, current.Layer, StringComparison.OrdinalIgnoreCase))
            {
                next = next with { Layer = layer.Name };
            }
        }

        if (ReferenceEquals(next, current))
        {
            return EditResult.Rejected(ErrorCode.NoChange);
        }

        _original = current;
        model.ModelSpace.Replace(next);
        return EditResult.Ok(TouchedHandles);
    }

    public void Undo(DrawingModel model)
    {
        if (_original is not null)
        {
            model.ModelSpace.Replace(_original);
        }
    }

    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        _handle = CommandHelpers.Map(map, _handle);
        _original = _original?.WithHandles(h => CommandHelpers.Map(map, h)) as InsertEntity;
    }
}

/// <summary>
/// 내 심볼 만들기의 "원본 교체"(F-44, AC-312): 원본 객체 삭제 + 기준점에 심볼 INSERT(배율 1·각도 0) 추가·정의 생성을 한 단계로 한다.
/// 원본 중 하나라도 잠긴 레이어에 있으면 <see cref="ErrorCode.LayerLocked"/>로 전체를 거절한다. 라이브러리 저장은 이 명령 밖이다(되돌리지 않음).
/// </summary>
public sealed class CreateSymbolReplaceCommand : IEditCommand
{
    private readonly EditSession _session;
    private readonly SymbolDefinition _definition;
    private readonly IReadOnlyCollection<Handle> _used;
    private readonly Point2 _insert;
    private readonly string _layer;
    private InsertEntity? _entity;
    private List<(int Index, Entity Entity)> _removed = [];
    private bool _created;

    public CreateSymbolReplaceCommand(EditSession session, SymbolDefinition definition, IReadOnlyCollection<Handle> used, Point2 insertAt, string layer)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _definition = definition ?? throw new ArgumentNullException(nameof(definition));
        _used = used ?? throw new ArgumentNullException(nameof(used));
        _insert = insertAt;
        _layer = layer ?? string.Empty;
    }

    public string Name => "CreateSymbolReplace";

    public string BlockName { get; private set; } = string.Empty;

    public IReadOnlyCollection<Handle> TouchedHandles => _entity is null ? [.. _used] : [.. _used, _entity.Handle];

    public EditResult Execute(DrawingModel model)
    {
        if (!_insert.IsFinite || Math.Abs(_insert.X) > TextInputRules.MaxCoordinate || Math.Abs(_insert.Y) > TextInputRules.MaxCoordinate)
        {
            return EditResult.Rejected(ErrorCode.InvalidArgument);
        }

        var targets = _used.Select(model.Find).OfType<Entity>().ToList();
        if (targets.Count == 0)
        {
            return EditResult.Rejected(ErrorCode.EmptyTarget);
        }

        if (targets.Any(t => model.IsLayerLocked(t.Layer)))
        {
            return EditResult.Rejected(ErrorCode.LayerLocked);
        }

        if (ExtendedHelpers.CheckCurrentLayer(model, _layer, out var layer) is { } layerError)
        {
            return EditResult.Rejected(layerError);
        }

        var (name, needsCreate) = SymbolBlockResolver.Resolve(model, _definition);
        if (name is null)
        {
            return EditResult.Rejected(ErrorCode.SymbolNameConflict);
        }

        _removed = model.ModelSpace.RemoveRange(targets.Select(t => t.Handle).ToHashSet());
        if (needsCreate)
        {
            model.SetBlock(new BlockDefinition(
                name, new Point2(0, 0), false, false, null, new EntityCollection(_definition.Shapes), _session.NewTempId()));
            _session.AddPendingBlock(name);
        }

        _created = needsCreate;
        BlockName = name;
        _entity ??= new InsertEntity(
            _session.NewTempId(), layer!.Name, CadColor.ByLayer, "ByLayer", name, _insert, new Vector2(1, 1), 0, []);
        model.ModelSpace.Add(_entity);
        return EditResult.Ok(TouchedHandles);
    }

    public void Undo(DrawingModel model)
    {
        if (_entity is not null)
        {
            model.ModelSpace.RemoveHandles([_entity.Handle]);
        }

        model.ModelSpace.RestoreRange(_removed);
        if (_created)
        {
            model.RemoveBlock(BlockName);
            _session.RemovePendingBlock(BlockName);
        }
    }

    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        if (_entity is not null)
        {
            _entity = _entity with { Handle = CommandHelpers.Map(map, _entity.Handle) };
        }

        _removed = [.. _removed.Select(r => (r.Index, r.Entity.WithHandles(h => CommandHelpers.Map(map, h))))];
    }
}
