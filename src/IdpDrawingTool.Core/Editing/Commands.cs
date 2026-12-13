using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Editing;

internal static class CommandHelpers
{
    /// <summary>모형 공간에 있고 잠긴 레이어가 아닌 핸들만 남긴다(AC-27, 요구 6.4 공통). 입력 순서 유지, 중복 제거.</summary>
    public static List<Entity> EditableTargets(DrawingModel model, IEnumerable<Handle> handles)
    {
        var seen = new HashSet<Handle>();
        var list = new List<Entity>();
        foreach (var h in handles)
        {
            if (seen.Add(h) && model.Find(h) is { } e && !model.IsLayerLocked(e.Layer))
            {
                list.Add(e);
            }
        }

        return list;
    }

    public static Handle Map(IReadOnlyDictionary<Handle, Handle> map, Handle h) => map.TryGetValue(h, out var n) ? n : h;
}

/// <summary>삭제(F-22, AC-89). Undo는 원래 그리기 순서 위치에 되살린다.</summary>
public sealed class DeleteCommand : IEditCommand
{
    private IReadOnlyCollection<Handle> _requested;
    private List<(int Index, Entity Entity)> _removed = [];

    public DeleteCommand(IEnumerable<Handle> handles)
    {
        _requested = [.. handles];
    }

    public string Name => "Delete";

    public IReadOnlyCollection<Handle> TouchedHandles => _removed.Count > 0 ? [.. _removed.SelectMany(r => r.Entity.AllHandles())] : _requested;

    public EditResult Execute(DrawingModel model)
    {
        var targets = CommandHelpers.EditableTargets(model, _requested);
        if (targets.Count == 0)
        {
            return EditResult.Rejected(ErrorCode.EmptyTarget);
        }

        _removed = model.ModelSpace.RemoveRange(targets.Select(t => t.Handle).ToHashSet());
        return EditResult.Ok(TouchedHandles);
    }

    public void Undo(DrawingModel model) => model.ModelSpace.RestoreRange(_removed);

    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        _requested = [.. _requested.Select(h => CommandHelpers.Map(map, h))];
        _removed = [.. _removed.Select(r => (r.Index, r.Entity.WithHandles(h => CommandHelpers.Map(map, h))))];
    }
}

/// <summary>이동(F-23, AC-90). 좌표만 바뀌고 다른 속성은 그대로.</summary>
public sealed class MoveCommand : IEditCommand
{
    private IReadOnlyCollection<Handle> _requested;
    private readonly Vector2 _delta;
    private List<Entity> _originals = [];

    public MoveCommand(IEnumerable<Handle> handles, Vector2 delta)
    {
        _requested = [.. handles];
        _delta = delta;
    }

    public string Name => "Move";

    public IReadOnlyCollection<Handle> TouchedHandles => _originals.Count > 0 ? [.. _originals.SelectMany(o => o.AllHandles())] : _requested;

    public EditResult Execute(DrawingModel model)
    {
        if (!_delta.IsFinite)
        {
            return EditResult.Rejected(ErrorCode.InvalidArgument);
        }

        var targets = CommandHelpers.EditableTargets(model, _requested);
        if (targets.Count == 0)
        {
            return EditResult.Rejected(ErrorCode.EmptyTarget);
        }

        _originals = targets;
        foreach (var t in targets)
        {
            model.ModelSpace.Replace(t.Translate(_delta));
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

/// <summary>복사(F-24, AC-91). 사본은 임시 ID를 받는다(INSERT 속성 포함). Redo는 같은 ID로 다시 만든다.</summary>
public sealed class CopyCommand : IEditCommand
{
    private IReadOnlyCollection<Handle> _requested;
    private readonly Vector2 _delta;
    private readonly EditSession _session;
    private List<Entity> _copies = [];
    private List<Handle> _originals = [];

    public CopyCommand(EditSession session, IEnumerable<Handle> handles, Vector2 delta)
    {
        _session = session;
        _requested = [.. handles];
        _delta = delta;
    }

    public string Name => "Copy";

    /// <summary>생성된 사본(원본은 손대지 않으므로 사본 핸들만).</summary>
    public IReadOnlyCollection<Handle> TouchedHandles => _copies.Count > 0 ? [.. _copies.SelectMany(c => c.AllHandles())] : [];

    public IReadOnlyList<Entity> Copies => _copies;

    public EditResult Execute(DrawingModel model)
    {
        if (!_delta.IsFinite)
        {
            return EditResult.Rejected(ErrorCode.InvalidArgument);
        }

        if (_copies.Count == 0)
        {
            var targets = CommandHelpers.EditableTargets(model, _requested);
            if (targets.Count == 0)
            {
                return EditResult.Rejected(ErrorCode.EmptyTarget);
            }

            _copies = [.. targets.Select(t => t.Translate(_delta).WithHandles(_ => _session.NewTempId()))];
            _originals = [.. targets.Select(t => t.Handle)];
        }

        for (var i = 0; i < _copies.Count; i++)
        {
            model.ModelSpace.Add(_copies[i]);
            _session.RegisterCopy(_copies[i].Handle, _originals[i]);
        }

        return EditResult.Ok(TouchedHandles);
    }

    public void Undo(DrawingModel model)
    {
        model.ModelSpace.RemoveHandles(_copies.Select(c => c.Handle));
        foreach (var c in _copies)
        {
            _session.UnregisterCopy(c.Handle);
        }
    }

    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        _requested = [.. _requested.Select(h => CommandHelpers.Map(map, h))];
        _copies = [.. _copies.Select(c => c.WithHandles(h => CommandHelpers.Map(map, h)))];
        _originals = [.. _originals.Select(h => CommandHelpers.Map(map, h))];
    }

    public void RemapDimensionBlocks(IReadOnlyDictionary<Handle, DimensionBlockInfo> blocks)
    {
        _copies = [.. _copies.Select(c => c is DimensionEntity d && blocks.TryGetValue(d.Handle, out var info)
            ? d with { BlockName = info.Definition.Name, BlockOffset = Vector2.Zero, BlockRotation = 0 }
            : c)];
    }
}

/// <summary>선 그리기(F-26, AC-93). 만든 시점의 현재 레이어에 LINE을 추가한다.</summary>
public sealed class AddLineCommand : IEditCommand
{
    private readonly Point2 _a;
    private readonly Point2 _b;
    private readonly string _layer;
    private LineEntity? _line;

    public AddLineCommand(EditSession session, Point2 a, Point2 b)
    {
        _a = a;
        _b = b;
        _layer = session.CurrentLayer;
        _session = session;
    }

    private readonly EditSession _session;

    public string Name => "AddLine";

    public IReadOnlyCollection<Handle> TouchedHandles => _line is null ? [] : [_line.Handle];

    public EditResult Execute(DrawingModel model)
    {
        if (!_a.IsFinite || !_b.IsFinite || _a == _b)
        {
            return EditResult.Rejected(ErrorCode.InvalidArgument);
        }

        if (!model.Layers.TryGetValue(_layer, out var layer))
        {
            return EditResult.Rejected(ErrorCode.LayerNotFound);
        }

        if (layer.IsLocked)
        {
            return EditResult.Rejected(ErrorCode.LayerLocked);
        }

        _line ??= new LineEntity(_session.NewTempId(), layer.Name, CadColor.ByLayer, "ByLayer", _a, _b);
        model.ModelSpace.Add(_line);
        return EditResult.Ok(TouchedHandles);
    }

    public void Undo(DrawingModel model)
    {
        if (_line is not null)
        {
            model.ModelSpace.RemoveHandles([_line.Handle]);
        }
    }

    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        if (_line is not null)
        {
            _line = _line with { Handle = CommandHelpers.Map(map, _line.Handle) };
        }
    }
}

/// <summary>
/// 문자 수정(F-31 수정 모드, AC-233~AC-240; 옛 F-30 흡수). TEXT는 내용·높이·문자 스타일·색(ACI 0..256)·각도(라디안) 중 null이 아닌 것만 바꾸고
/// 삽입점·레이어·핸들·선종류·폭 비율·기울기는 그대로 둔다(한 번의 실행 취소 단계). MTEXT는 내용(RawText)만 바꾸며 다른 값이 오면 InvalidArgument.
/// 바뀌는 것이 없으면 NoChange.
/// </summary>
public sealed class EditTextCommand : IEditCommand
{
    private Handle _handle;
    private readonly string? _newText;
    private readonly double? _height;
    private readonly string? _styleName;
    private readonly int? _colorIndex;
    private readonly double? _rotationRad;
    private Entity? _original;

    public EditTextCommand(Handle handle, string? newText, double? height = null, string? styleName = null, int? colorIndex = null, double? rotationRad = null)
    {
        _handle = handle;
        _newText = newText;
        _height = height;
        _styleName = styleName;
        _colorIndex = colorIndex;
        _rotationRad = rotationRad;
    }

    public string Name => "EditText";

    public IReadOnlyCollection<Handle> TouchedHandles => [_handle];

    public EditResult Execute(DrawingModel model)
    {
        var current = model.Find(_handle);
        if (current is null)
        {
            return EditResult.Rejected(ErrorCode.EmptyTarget);
        }

        if (model.IsLayerLocked(current.Layer))
        {
            return EditResult.Rejected(ErrorCode.EmptyTarget);
        }

        Entity updated;
        switch (current)
        {
            case TextEntity t:
                {
                    var next = t;
                    if (_newText is not null)
                    {
                        var clean = TextInputRules.SanitizeContent(_newText).Text;
                        if (!string.Equals(clean, t.Text, StringComparison.Ordinal))
                        {
                            if (TextInputRules.ValidateContent(clean) is { } contentError)
                            {
                                return EditResult.Rejected(contentError);
                            }

                            next = next with { Text = clean };
                        }
                    }

                    if (_height is { } h && Math.Abs(h - t.Height) > 1e-9)
                    {
                        if (!TextInputRules.ValidateHeight(h))
                        {
                            return EditResult.Rejected(ErrorCode.InvalidHeight);
                        }

                        next = next with { Height = h };
                    }

                    if (_styleName is not null && !string.Equals(_styleName, t.Style, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!model.TextStyles.TryGetValue(_styleName, out var style))
                        {
                            return EditResult.Rejected(ErrorCode.TextStyleNotFound);
                        }

                        next = next with { Style = style.Name };
                    }

                    if (_colorIndex is { } ci)
                    {
                        if (ci is < 0 or > 256)
                        {
                            return EditResult.Rejected(ErrorCode.InvalidArgument);
                        }

                        var color = CadColor.FromIndex(ci);
                        if (color != t.Color)
                        {
                            next = next with { Color = color };
                        }
                    }

                    if (_rotationRad is { } r)
                    {
                        if (!double.IsFinite(r))
                        {
                            return EditResult.Rejected(ErrorCode.InvalidArgument);
                        }

                        var diff = Math.Abs(RotationMath.NormalizeAngle(r) - RotationMath.NormalizeAngle(t.Rotation));
                        if (diff > 1e-9 && Math.Abs(diff - 2 * Math.PI) > 1e-9)
                        {
                            next = next with { Rotation = r };
                        }
                    }

                    if (next == t)
                    {
                        return EditResult.Rejected(ErrorCode.NoChange);
                    }

                    updated = next;
                    break;
                }

            case MTextEntity m:
                if (_height is not null || _styleName is not null || _colorIndex is not null || _rotationRad is not null)
                {
                    return EditResult.Rejected(ErrorCode.InvalidArgument);
                }

                if (_newText is null || m.RawText == _newText)
                {
                    return EditResult.Rejected(ErrorCode.NoChange);
                }

                updated = m with { RawText = _newText };
                break;
            default:
                return EditResult.Rejected(ErrorCode.InvalidTarget);
        }

        _original = current;
        model.ModelSpace.Replace(updated);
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
        _original = _original?.WithHandles(h => CommandHelpers.Map(map, h));
    }
}

/// <summary>레이어 변경(F-32, AC-99). 대상 레이어가 잠겨 있어도 옮길 수 있다 [가정, test-plan]. 잠긴 레이어의 객체는 제외.</summary>
public sealed class ChangeLayerCommand : IEditCommand
{
    private IReadOnlyCollection<Handle> _requested;
    private readonly string _layer;
    private List<Entity> _originals = [];

    public ChangeLayerCommand(IEnumerable<Handle> handles, string layer)
    {
        _requested = [.. handles];
        _layer = layer ?? throw new ArgumentNullException(nameof(layer));
    }

    public string Name => "ChangeLayer";

    public IReadOnlyCollection<Handle> TouchedHandles => _originals.Count > 0 ? [.. _originals.Select(o => o.Handle)] : _requested;

    public EditResult Execute(DrawingModel model)
    {
        if (!model.Layers.TryGetValue(_layer, out var target))
        {
            return EditResult.Rejected(ErrorCode.LayerNotFound);
        }

        var targets = CommandHelpers.EditableTargets(model, _requested)
            .Where(t => !string.Equals(t.Layer, target.Name, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (targets.Count == 0)
        {
            return EditResult.Rejected(ErrorCode.EmptyTarget);
        }

        _originals = targets;
        foreach (var t in targets)
        {
            model.ModelSpace.Replace(t with { Layer = target.Name });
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
