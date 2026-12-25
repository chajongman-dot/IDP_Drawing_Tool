using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;

namespace IdpDrawingTool.Core.Editing;

/// <summary>열린 도면 하나의 편집 상태(architecture 5.4).</summary>
public sealed class EditSession
{
    private readonly HashSet<Handle> _pending = [];
    private readonly Dictionary<Handle, Handle> _copySources = [];
    private readonly Dictionary<Handle, Handle> _derivedSources = [];
    private readonly HashSet<Handle> _newTexts = [];
    private readonly HashSet<string> _pendingBlocks = new(StringComparer.OrdinalIgnoreCase);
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
        _pendingBlocks.Clear();
    }

    /// <summary>
    /// 아직 저장되지 않은 복사본 핸들 → 원본 핸들. 어댑터가 원본 객체를 <c>Clone</c>해 선형·두께 같은 속성을 유지하는 데 쓴다.
    /// 저장으로 핸들이 확정되면 항목이 빠진다.
    /// </summary>
    public IReadOnlyDictionary<Handle, Handle> CopySources => _copySources;

    /// <summary>
    /// 아직 저장되지 않은 새 객체(간격띄우기 결과, 원에서 잘라 만든 호) → 원본 핸들. 복제가 아니라 새로 만든 뒤
    /// 원본의 높이(Z)·선종류 축척·선 굵기만 옮긴다(architecture 5.19.2). 수명은 <see cref="CopySources"/>와 같다.
    /// </summary>
    public IReadOnlyDictionary<Handle, Handle> DerivedSources => _derivedSources;

    /// <summary>이 앱이 문자 추가(F-31)로 새로 만든, 아직 저장 전인 문자의 임시 핸들(복사본은 포함하지 않는다). 저장 때 스타일을 엄격히 검사하는 기준.</summary>
    public IReadOnlySet<Handle> NewTexts => _newTexts;

    /// <summary>
    /// 심볼 삽입(F-43)이 모델에 새로 넣은, 아직 저장하지 않은 블록 정의 이름. 저장 반영(어댑터)이 파일에 BlockRecord로 만든다
    /// (이미 있으면 건너뛰므로 여러 번 반영해도 같다). 저장 성공 뒤 비운다.
    /// </summary>
    public IReadOnlySet<string> PendingBlocks => _pendingBlocks;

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
        foreach (var key in map.Keys)
        {
            _copySources.Remove(key);
            _derivedSources.Remove(key);
            _newTexts.Remove(key);
        }

        foreach (var sources in new[] { _copySources, _derivedSources })
        {
            foreach (var key in sources.Keys.ToList())
            {
                sources[key] = map.TryGetValue(sources[key], out var n) ? n : sources[key];
            }
        }

        var mapped = _pending.Select(h => map.TryGetValue(h, out var n) ? n : h).ToList();
        _pending.Clear();
        _pending.UnionWith(mapped);
        Selection.Remap(map);
    }

    /// <summary>
    /// 저장 뒤 어댑터가 복사한 치수의 새 익명 블록(*D)을 알린다. 키는 <see cref="ApplyHandleRemap"/> 호출 전의 (임시) 핸들.
    /// 모델에 블록 정의를 더하고 치수가 그 블록을 오프셋 없이 가리키게 한다
    /// [가정: SP-6 표시 후보 (a) 오프셋 방식을 유지하되, 저장 뒤에는 어댑터가 확정한 블록 이름으로 바꾼다].
    /// 변경 표시·Undo 단계에는 영향이 없다.
    /// </summary>
    public void ApplyDimensionBlocks(IReadOnlyDictionary<Handle, DimensionBlockInfo> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        foreach (var (handle, info) in blocks)
        {
            if (Model.Find(handle) is DimensionEntity d)
            {
                Model.SetBlock(info.Definition);
                Model.ModelSpace.Replace(d with { BlockName = info.Definition.Name, BlockOffset = Vector2.Zero, BlockRotation = 0 });
            }
        }

        Stack.RemapDimensionBlocks(blocks);
    }

    /// <summary>
    /// 저장 뒤 어댑터가 만든 블록 정의의 실제 핸들(정의와 안의 객체)을 모델에 돌려준다. 모델에 아직 있는 이름만 바꾼다
    /// (그 사이 실행 취소로 사라졌다면 건드리지 않는다). 변경 표시·Undo 단계에는 영향이 없다.
    /// </summary>
    public void ApplyBlockDefinitions(IEnumerable<BlockDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        foreach (var d in definitions)
        {
            if (Model.Blocks.ContainsKey(d.Name))
            {
                Model.SetBlock(d);
            }
        }
    }

    internal void AddPendingBlock(string name) => _pendingBlocks.Add(name);

    internal void RemovePendingBlock(string name) => _pendingBlocks.Remove(name);

    internal void AddPending(IEnumerable<Handle> handles) => _pending.UnionWith(handles);

    internal void RegisterCopy(Handle copy, Handle original) => _copySources[copy] = original;

    internal void UnregisterCopy(Handle copy) => _copySources.Remove(copy);

    internal void RegisterDerived(Handle derived, Handle original) => _derivedSources[derived] = original;

    internal void UnregisterDerived(Handle derived) => _derivedSources.Remove(derived);

    internal void RegisterNewText(Handle text) => _newTexts.Add(text);

    internal void UnregisterNewText(Handle text) => _newTexts.Remove(text);
}
