using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Snapping;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>
/// 점을 정하는 한 곳(F-52~F-54, architecture 5.18.2): 객체 스냅 후보가 있으면 그 점, 없고 직교가 유효하면 직교 점, 아니면 받은 점.
/// </summary>
public sealed partial class DrawingViewModel
{
    private bool _shiftHeld;

    /// <summary>Shift를 누르고 있는 동안 직교 상태를 반대로 한다(AC-442).</summary>
    public bool ShiftHeld
    {
        get => _shiftHeld;
        set
        {
            if (_shiftHeld == value)
            {
                return;
            }

            _shiftHeld = value;
            Edit.ShiftChanged();
            RefreshCursor();
        }
    }

    public bool EffectiveOrtho => Drafting.Ortho ^ ShiftHeld;

    /// <summary>캔버스에서 마지막으로 가리킨 도면 좌표. 포인터가 나가도 지우지 않는다(AC-455).</summary>
    public Point2? LastPointerWorld { get; private set; }

    /// <summary>지금 누르면 쓰일 점(스냅·직교 반영). 캔버스 밖이면 null.</summary>
    public Point2? PointerTarget { get; private set; }

    private Point2? LastPoint => Edit.NeedsPoint ? Edit.LastPoint : Measure.LastPoint;

    private Point2? OrthoBase => Edit.NeedsPoint ? Edit.OrthoBase : Measure.NeedsPoint ? Measure.LastPoint : _dragOrigin;

    /// <summary>받은 점에 스냅·직교를 적용한 점(직접 거리 입력의 방향 계산용).</summary>
    public Point2 ResolvePoint(Point2 raw, bool ortho) => Resolve(raw, ortho, out _);

    private Point2 Resolve(Point2 raw, bool ortho, out SnapResult? snap)
    {
        snap = (Measure.NeedsPoint || (Edit.NeedsPoint && Edit.UsesSnap) || IsDragMoving) && SnapModes != SnapModes.None
            ? Snapper.Find(raw, Viewport.ToWorldLength(10), SnapModes, DisplayFilter(), Edit.PendingPath, LastPoint, _dragSnapExclude)
            : null;
        if (snap is not null)
        {
            return snap.Point; // 직교보다 스냅이 먼저다(AC-440).
        }

        return ortho && OrthoBase is { } from ? PointConstraint.Ortho(from, raw) : raw;
    }

    /// <summary>커서가 캔버스 위에 있으면 마지막 위치를 다시 계산한다(직교·스냅·Shift 전환 즉시 반영, AC-435·443).</summary>
    public void RefreshCursor()
    {
        if (CursorWorld is not { } w)
        {
            return;
        }

        if (IsDragMoving)
        {
            UpdateDragMove(w);
        }
        else
        {
            UpdateCursor(w);
        }
    }
}
