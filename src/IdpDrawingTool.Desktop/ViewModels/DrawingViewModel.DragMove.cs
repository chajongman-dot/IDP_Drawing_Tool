using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Core.Snapping;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>끌어서 이동(F-41, AC-243~AC-256): 선택된 객체 위에서 끌면 미리보기를 보이고, 놓으면 이동 명령(F-23) 한 번으로 확정한다.</summary>
public sealed partial class DrawingViewModel
{
    /// <summary>미리보기를 외곽선 상자로 줄이는 객체 수 기준(AC-255).</summary>
    public const int DragPreviewFullLimit = 1000;

    private Point2? _dragOrigin;
    private List<Handle> _dragTargets = [];
    private HashSet<Handle>? _dragSnapExclude;

    public enum DragStart
    {
        /// <summary>끌기 이동 대상이 아니다(선택 안 된 객체·빈 곳·다른 명령 진행 중).</summary>
        None,

        /// <summary>선택된 객체 위이고 끌기 이동을 시작할 수 있다.</summary>
        Allowed,

        /// <summary>선택된 객체 위이지만 읽기 전용·저장 중 등으로 막혀 있다.</summary>
        Blocked,
    }

    public bool IsDragMoving => _dragOrigin is not null;

    /// <summary>끌기 중 변위(도면 단위). 끌기가 아니면 0.</summary>
    public Vector2 DragDelta { get; private set; }

    public IReadOnlyList<Handle> DragTargets => _dragTargets;

    /// <summary>끌기 미리보기를 외곽선 상자로 줄이는가(대상이 <see cref="DragPreviewFullLimit"/>개를 넘을 때, AC-255).</summary>
    public bool DragPreviewIsBox => _dragTargets.Count > DragPreviewFullLimit;

    /// <summary>누른 점이 끌기 이동을 시작할 수 있는 곳인가(AC-243): 명령 대기, 선택된 객체 5 DIP 이내.</summary>
    public DragStart CheckDragStart(Point2 world)
    {
        if (_isHandMode || Edit.IsActive || Measure.IsActive || ZoomTool.IsActive || Session.Selection.Count == 0 || IsDragMoving)
        {
            return DragStart.None;
        }

        var hit = Hits.Pick(world, Viewport.ToWorldLength(5), VisibilityFilter.ForSelection(Model, Visibility));
        if (hit is not { } h || !Session.Selection.Handles.Contains(h))
        {
            return DragStart.None;
        }

        return IsEditAllowed ? DragStart.Allowed : DragStart.Blocked;
    }

    /// <summary>끌기 시작(누른 점은 스냅하지 않는다, AC-250). 이동할 수 있는 대상이 없으면 false.</summary>
    public bool BeginDragMove(Point2 pressWorld)
    {
        if (!IsEditAllowed || IsDragMoving)
        {
            return false;
        }

        var (targets, _) = EditController.SplitTargets(Model, Session.Selection.Handles);
        if (targets.Count == 0)
        {
            RequestStatus(LocalizedText.Of("err.EmptyTarget.locked", ("command", Strings.Get("tool.move"))));
            return false;
        }

        _dragTargets = targets;
        _dragSnapExclude = [.. targets];
        _dragOrigin = pressWorld;
        DragDelta = new Vector2(0, 0);
        NotifyDragChanged();
        return true;
    }

    /// <summary>끌기 중 커서 갱신: 스냅이 켜져 있으면 목표점만 맞춘다(AC-250).</summary>
    public void UpdateDragMove(Point2 cursorWorld)
    {
        if (_dragOrigin is not { } origin)
        {
            return;
        }

        UpdateCursor(cursorWorld);
        var target = PointerTarget ?? cursorWorld; // 스냅, 없으면 직교(누른 점 기준, AC-438)
        DragDelta = target - origin;
        NotifyDragChanged();
    }

    /// <summary>놓기: 변위가 0이면 아무것도 하지 않고, 아니면 이동 명령 한 번(실행 취소 한 단계)으로 확정한다.</summary>
    public bool CommitDragMove()
    {
        if (!IsDragMoving)
        {
            return false;
        }

        var targets = _dragTargets;
        var delta = DragDelta;
        var skipped = Session.Selection.Count - targets.Count;
        CancelDragMove();
        if (!IsEditAllowed || (delta.X == 0 && delta.Y == 0))
        {
            return false;
        }

        var result = Session.Stack.Execute(new MoveCommand(targets, delta));
        if (!result.IsSuccess)
        {
            RequestStatus(LocalizedText.Of("prompt.error.editFailed"));
            return false;
        }

        if (skipped > 0)
        {
            RequestStatus(LocalizedText.Of("status.dragMoveSkipped", ("n", skipped), ("m", targets.Count)));
        }

        return true;
    }

    /// <summary>끌기 취소: 도면·선택·실행 취소 단계는 그대로다(AC-248).</summary>
    public void CancelDragMove()
    {
        if (!IsDragMoving)
        {
            return;
        }

        _dragOrigin = null;
        _dragTargets = [];
        _dragSnapExclude = null;
        DragDelta = new Vector2(0, 0);
        NotifyDragChanged();
    }

    /// <summary>끌기 안내 문구(ΔX, ΔY). 끌기 중이 아니면 null.</summary>
    public string? DragPrompt => IsDragMoving
        ? Strings.Format("prompt.dragMove", ("dx", FormatNumber(DragDelta.X)), ("dy", FormatNumber(DragDelta.Y)))
        : null;

    private void NotifyDragChanged()
    {
        OnPropertyChanged(nameof(IsDragMoving));
        OnPropertyChanged(nameof(DragPrompt));
        OnPropertyChanged(nameof(Prompt));
        OverlayInvalidated?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnLanguageChangedCore()
    {
        CancelDragMove(); // 끌기 중 언어 전환은 끌기를 취소한다(AC-256).
        base.OnLanguageChangedCore();
    }
}
