using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Editing;

/// <summary>새 객체가 원본에서 무엇을 물려받는가(architecture 5.19.2).</summary>
public enum DeriveKind
{
    /// <summary>원본을 복제해 형상만 덮는다(선종류 축척·두께·선 굵기·Z 상속).</summary>
    Clone,

    /// <summary>새로 만든 뒤 원본에서 Z·선종류 축척·선 굵기만 옮긴다.</summary>
    Inherit,
}

/// <summary>새로 더할 객체. <paramref name="Entity"/>의 핸들은 무시하고 명령이 임시 ID를 준다.</summary>
public sealed record DerivedEntity(Entity Entity, Handle Source, DeriveKind Kind);

/// <summary>
/// 다듬기(F-55~F-58)의 모델 반영: 바꾸기·더하기·지우기를 실행 취소 한 단계로 한다. 대상이 없거나 잠겼으면 아무것도 바꾸지 않는다.
/// </summary>
public sealed class ModifyEntitiesCommand : IEditCommand
{
    private readonly EditSession _session;
    private List<Entity> _replace;
    private List<DerivedEntity> _add;
    private List<Handle> _remove;
    private bool _numbered;
    private List<Entity> _originals = [];
    private List<(int Index, Entity Entity)> _removed = [];

    public ModifyEntitiesCommand(
        EditSession session, string name, IEnumerable<Entity>? replace = null, IEnumerable<DerivedEntity>? add = null, IEnumerable<Handle>? remove = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        Name = name;
        _replace = [.. replace ?? []];
        _add = [.. add ?? []];
        _remove = [.. remove ?? []];
    }

    public string Name { get; }

    /// <summary>더한 객체(실행 뒤에는 임시 ID 또는 저장 뒤 실제 핸들).</summary>
    public IReadOnlyList<Entity> Added => [.. _add.Select(a => a.Entity)];

    public IReadOnlyCollection<Handle> TouchedHandles =>
        [.. _replace.Select(e => e.Handle), .. _remove, .. _numbered ? _add.Select(a => a.Entity.Handle) : []];

    public EditResult Execute(DrawingModel model)
    {
        if (_replace.Count == 0 && _add.Count == 0 && _remove.Count == 0)
        {
            return EditResult.Rejected(ErrorCode.EmptyTarget);
        }

        foreach (var handle in _replace.Select(e => e.Handle).Concat(_remove))
        {
            if (model.Find(handle) is not { } target)
            {
                return EditResult.Rejected(ErrorCode.EmptyTarget);
            }

            if (model.IsLayerLocked(target.Layer))
            {
                return EditResult.Rejected(ErrorCode.LayerLocked);
            }
        }

        foreach (var item in _add)
        {
            if (model.Find(item.Source) is null)
            {
                return EditResult.Rejected(ErrorCode.EmptyTarget);
            }

            if (model.IsLayerLocked(item.Entity.Layer))
            {
                return EditResult.Rejected(ErrorCode.LayerLocked);
            }
        }

        if (!_numbered)
        {
            _add = [.. _add.Select(a => a with { Entity = a.Entity.WithHandles(_ => _session.NewTempId()) })];
            _numbered = true;
        }

        _originals = [.. _replace.Select(e => model.Find(e.Handle)!)];
        foreach (var e in _replace)
        {
            model.ModelSpace.Replace(e);
        }

        _removed = _remove.Count > 0 ? model.ModelSpace.RemoveRange(_remove.ToHashSet()) : [];
        foreach (var item in _add)
        {
            model.ModelSpace.Add(item.Entity);
            if (item.Kind == DeriveKind.Clone)
            {
                _session.RegisterCopy(item.Entity.Handle, item.Source);
            }
            else
            {
                _session.RegisterDerived(item.Entity.Handle, item.Source);
            }
        }

        return EditResult.Ok(TouchedHandles);
    }

    public void Undo(DrawingModel model)
    {
        model.ModelSpace.RemoveHandles(_add.Select(a => a.Entity.Handle));
        foreach (var item in _add)
        {
            _session.UnregisterCopy(item.Entity.Handle);
            _session.UnregisterDerived(item.Entity.Handle);
        }

        model.ModelSpace.RestoreRange(_removed);
        foreach (var o in _originals)
        {
            model.ModelSpace.Replace(o);
        }
    }

    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        Handle M(Handle h) => CommandHelpers.Map(map, h);
        _replace = [.. _replace.Select(e => e.WithHandles(M))];
        _originals = [.. _originals.Select(e => e.WithHandles(M))];
        _add = [.. _add.Select(a => a with { Entity = a.Entity.WithHandles(M), Source = M(a.Source) })];
        _remove = [.. _remove.Select(M)];
        _removed = [.. _removed.Select(r => (r.Index, r.Entity.WithHandles(M)))];
    }
}
