using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Editing;

/// <summary>Undo/Redo 스택. 읽기 전용 세션이면 모두 <see cref="ErrorCode.DocumentReadOnly"/>로 거절한다(3.4).</summary>
public sealed class CommandStack
{
    public const int DefaultCapacity = 100;
    public const int MinimumCapacity = 50;

    private readonly EditSession _session;
    private readonly List<Entry> _undo = [];
    private readonly List<Entry> _redo = [];
    private int _capacity = DefaultCapacity;
    private long _nextId;

    internal CommandStack(EditSession session)
    {
        _session = session;
    }

    public event EventHandler? Changed;

    public bool CanUndo => !_session.IsReadOnly && _undo.Count > 0;

    public bool CanRedo => !_session.IsReadOnly && _redo.Count > 0;

    public int UndoCount => _undo.Count;

    public int RedoCount => _redo.Count;

    /// <summary>Undo 단계 상한. 요구 최소 50(기본 100). 넘으면 가장 오래된 단계부터 버린다.</summary>
    public int Capacity
    {
        get => _capacity;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, MinimumCapacity);
            _capacity = value;
            Trim();
        }
    }

    /// <summary>현재 상태 표식. 같은 값이면 같은 도면 상태다(IsDirty 판정용).</summary>
    internal long StateId => _undo.Count == 0 ? 0 : _undo[^1].Id;

    public EditResult Execute(IEditCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (_session.IsReadOnly)
        {
            return EditResult.Rejected(ErrorCode.DocumentReadOnly);
        }

        var result = command.Execute(_session.Model);
        if (!result.IsSuccess)
        {
            return result;
        }

        _undo.Add(new Entry(command, ++_nextId));
        _redo.Clear();
        Trim();
        _session.AddPending(command.TouchedHandles);
        OnChanged();
        return result;
    }

    public EditResult Undo()
    {
        if (_session.IsReadOnly)
        {
            return EditResult.Rejected(ErrorCode.DocumentReadOnly);
        }

        if (_undo.Count == 0)
        {
            return EditResult.Rejected(ErrorCode.EmptyTarget);
        }

        var entry = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        entry.Command.Undo(_session.Model);
        _redo.Add(entry);
        _session.AddPending(entry.Command.TouchedHandles);
        OnChanged();
        return EditResult.Ok(entry.Command.TouchedHandles);
    }

    public EditResult Redo()
    {
        if (_session.IsReadOnly)
        {
            return EditResult.Rejected(ErrorCode.DocumentReadOnly);
        }

        if (_redo.Count == 0)
        {
            return EditResult.Rejected(ErrorCode.EmptyTarget);
        }

        var entry = _redo[^1];
        var result = entry.Command.Execute(_session.Model);
        if (!result.IsSuccess)
        {
            return result;
        }

        _redo.RemoveAt(_redo.Count - 1);
        _undo.Add(entry);
        Trim();
        _session.AddPending(entry.Command.TouchedHandles);
        OnChanged();
        return result;
    }

    internal void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        foreach (var e in _undo)
        {
            e.Command.RemapHandles(map);
        }

        foreach (var e in _redo)
        {
            e.Command.RemapHandles(map);
        }
    }

    internal void RemapDimensionBlocks(IReadOnlyDictionary<Handle, DimensionBlockInfo> blocks)
    {
        foreach (var e in _undo.Concat(_redo))
        {
            e.Command.RemapDimensionBlocks(blocks);
        }
    }

    private void Trim()
    {
        if (_undo.Count > _capacity)
        {
            _undo.RemoveRange(0, _undo.Count - _capacity);
        }
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);

    private sealed record Entry(IEditCommand Command, long Id);
}
