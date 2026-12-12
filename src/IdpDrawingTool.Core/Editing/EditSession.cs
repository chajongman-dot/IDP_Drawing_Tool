using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;

namespace IdpDrawingTool.Core.Editing;

/// <summary>열린 도면 하나의 편집 상태(architecture 5.4).</summary>
public sealed class EditSession
{
    private readonly HashSet<Handle> _pending = [];
    private ulong _tempSequence;
    private long _savedStateId;

    public EditSession(DrawingModel model, ReadOnlyReason? readOnlyReason = null)
    {
        Model = model ?? throw new ArgumentNullException(nameof(model));
        ReadOnlyReason = readOnlyReason;
        Stack = new CommandStack(this);
    }

    public DrawingModel Model { get; }

    public CommandStack Stack { get; }

    public SelectionSet Selection { get; } = new();

    public bool IsReadOnly => ReadOnlyReason is not null;

    public ReadOnlyReason? ReadOnlyReason { get; }

    /// <summary>마지막 저장 이후 바뀐 상태인가. 읽기 전용 도면은 항상 false(AC-113).</summary>
    public bool IsDirty => !IsReadOnly && Stack.StateId != _savedStateId;

    public string CurrentLayer => Model.Header.CurrentLayer;

    /// <summary>마지막 저장 이후 손댄 핸들(실행 취소한 것 포함). 저장 때 어댑터에 넘긴다.</summary>
    public IReadOnlySet<Handle> PendingSaveHandles => _pending;

    /// <summary>저장 성공 뒤 호출. 저장 기준점을 현재 위치로 옮기고 펜딩을 비운다. Undo 스택은 지우지 않는다(AC-86).</summary>
    public void MarkSaved()
    {
        _savedStateId = Stack.StateId;
        _pending.Clear();
    }

    /// <summary>임시 ID 발급(최상위 비트 1). 세션 안에서 증가하므로 중복이 없다.</summary>
    public Handle NewTempId() => Handle.Temporary(++_tempSequence);

    /// <summary>
    /// 현재 레이어 설정. Undo 대상이 아니고 변경 표시(IsDirty)도 하지 않는다 [가정: 헤더 CLAYER로만 저장].
    /// 읽기 전용이면 <see cref="ErrorCode.DocumentReadOnly"/>.
    /// </summary>
    public EditResult SetCurrentLayer(string layer)
    {
        if (IsReadOnly)
        {
            return EditResult.Rejected(ErrorCode.DocumentReadOnly);
        }

        if (!Model.Layers.TryGetValue(layer, out var found))
        {
            return EditResult.Rejected(ErrorCode.LayerNotFound);
        }

        Model.Header = Model.Header with { CurrentLayer = found.Name };
        return EditResult.Ok([]);
    }

    /// <summary>
    /// 어댑터가 <c>Add</c> 직후 읽은 실제 핸들로 임시 ID를 바꾼다(3.3). 모델·Undo/Redo 스택·PendingSaveHandles·선택에 반영한다.
    /// 값이 임시 ID이면 <see cref="ArgumentException"/>.
    /// </summary>
    public void ApplyHandleRemap(IReadOnlyDictionary<Handle, Handle> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (map.Values.Any(v => v.IsTemporary))
        {
            throw new ArgumentException("remap target must be a real handle", nameof(map));
        }

        Model.ModelSpace.Remap(map);
        Stack.RemapHandles(map);
        var mapped = _pending.Select(h => map.TryGetValue(h, out var n) ? n : h).ToList();
        _pending.Clear();
        _pending.UnionWith(mapped);
        Selection.Remap(map);
    }

    internal void AddPending(IEnumerable<Handle> handles) => _pending.UnionWith(handles);
}
