using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Selection;

/// <summary>
/// 화면용 표시 상태(architecture 5.6). 파일의 레이어 상태(켜짐·동결·잠금)와 분리되어 도면 모델을 바꾸지 않는다.
/// 모형 공간만 다룬다 [가정: 배치 공간은 1차 선택·스냅 대상이 아니다].
/// </summary>
public sealed class ViewVisibility
{
    private readonly HashSet<string> _hiddenLayers = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<DiffKind> _hiddenDiffKinds = [];

    public event EventHandler? Changed;

    /// <summary>패널에서 숨긴 레이어 이름(대소문자 무시).</summary>
    public IReadOnlyCollection<string> HiddenLayers => _hiddenLayers;

    /// <summary>비교 모드에서 숨긴 차이 종류(AC-65). 동일 객체 숨기기 등.</summary>
    public IReadOnlySet<DiffKind> HiddenDiffKinds => _hiddenDiffKinds;

    public bool IsLayerHidden(string layer) => _hiddenLayers.Contains(layer);

    public void SetLayerHidden(string layer, bool hidden)
    {
        if (hidden ? _hiddenLayers.Add(layer) : _hiddenLayers.Remove(layer))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetDiffKindHidden(DiffKind kind, bool hidden)
    {
        if (hidden ? _hiddenDiffKinds.Add(kind) : _hiddenDiffKinds.Remove(kind))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void ShowAll()
    {
        if (_hiddenLayers.Count + _hiddenDiffKinds.Count > 0)
        {
            _hiddenLayers.Clear();
            _hiddenDiffKinds.Clear();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>화면에 그릴 레이어인가: 켜짐 && !동결 && !패널 숨김(AC-11, AC-27).</summary>
    internal bool IsDrawn(DrawingModel model, string layer) =>
        !_hiddenLayers.Contains(layer) && (!model.Layers.TryGetValue(layer, out var l) || (l.IsOn && !l.IsFrozen));
}

/// <summary>
/// 레이어 기준 표시 필터. 표시용(<see cref="ForDisplay"/>)과 선택용(<see cref="ForSelection"/>, 잠긴 레이어 제외)이 있다.
/// 레이어 상태는 호출 때마다 모델에서 읽으므로 상태가 바뀌어도 새로 만들 필요가 없다.
/// </summary>
public sealed class VisibilityFilter
{
    private readonly DrawingModel _model;
    private readonly ViewVisibility _view;

    private VisibilityFilter(DrawingModel model, ViewVisibility? view, bool excludeLocked)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _view = view ?? new ViewVisibility();
        ExcludeLocked = excludeLocked;
    }

    public bool ExcludeLocked { get; }

    public static VisibilityFilter ForDisplay(DrawingModel model, ViewVisibility? view = null) => new(model, view, excludeLocked: false);

    public static VisibilityFilter ForSelection(DrawingModel model, ViewVisibility? view = null) => new(model, view, excludeLocked: true);

    public bool IsLayerVisible(string layer) =>
        _view.IsDrawn(_model, layer) && !(ExcludeLocked && _model.IsLayerLocked(layer));

    public bool IsVisible(Entity entity) => IsLayerVisible(entity.Layer);

    /// <summary>블록 내부 객체 판정용: 잠금은 최상위 객체 레이어로만 판단하므로 표시 여부만 본다.</summary>
    internal bool IsLayerDrawn(string layer) => _view.IsDrawn(_model, layer);
}
