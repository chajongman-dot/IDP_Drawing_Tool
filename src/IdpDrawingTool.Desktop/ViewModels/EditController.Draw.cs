using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>
/// 그리기 확장(F-48·F-49, architecture 5.17.2): 폴리선·사각형. 찍은 점은 여기에만 있고 끝낼 때 명령 하나로 모델에 넣는다
/// (진행 중 점은 도면·실행 취소 기록·저장 파일에 없다, AC-397·398·423).
/// </summary>
public sealed partial class EditController
{
    private readonly List<Point2> _points = [];
    private Point2? _inputBeforeDraw;

    /// <summary>되돌릴 수 있는 진행 중 점이 있는가(실행 취소 = 마지막 점 빼기, AC-397).</summary>
    public bool HasPendingPoints => Tool == EditTool.Polyline && _points.Count > 0;

    /// <summary>스냅에 쓰는 진행 중 꼭짓점. 폴리선이 아니면 null.</summary>
    public IReadOnlyList<Point2>? PendingPath => HasPendingPoints ? _points : null;

    /// <summary>
    /// 미리보기 경로. 폴리선 = 확정 꼭짓점 + 커서(AC-399), 사각형 = 커서를 반대 모서리로 한 닫힌 경로(AC-404).
    /// 그릴 것이 없으면 null. 모델에는 넣지 않는다.
    /// </summary>
    public IReadOnlyList<Point2>? PreviewPath
    {
        get
        {
            if (Stage == EditStage.RectSecond)
            {
                return Cursor is { } corner && RectangleGeometry.FromCorners(_base!.Value, corner) is { } r ? [.. r, r[0]] : null;
            }

            if (!HasPendingPoints)
            {
                return null;
            }

            IReadOnlyList<Point2> path = Cursor is { } c ? [.. _points, c] : [.. _points];
            return path.Count > 1 ? path : null;
        }
    }

    /// <summary>닫기로 생길 마지막 구간(마지막 확정점 → 첫 점). 점 3개 이상일 때만.</summary>
    public (Point2 From, Point2 To)? PreviewClosingSegment =>
        HasPendingPoints && _points.Count >= 3 ? (_points[^1], _points[0]) : null;

    /// <summary>둘째 모서리를 받아 닫힌 LWPOLYLINE 하나를 만든다(AC-401). 만들 수 없으면 그 단계에 머문다(AC-403).</summary>
    private bool FinishRectangle(Point2 corner)
    {
        if (RectangleGeometry.FromCorners(_base!.Value, corner) is not { } vertices)
        {
            return Fail("err.RectangleDegenerate");
        }

        var result = _d.Session.Stack.Execute(new AddPolylineCommand(_d.Session, vertices, closed: true));
        if (!result.IsSuccess)
        {
            return Fail(DrawErrorKey(result.Error));
        }

        var hidden = IsCurrentLayerHidden();
        Reset();
        NotifyChanged();
        _d.RequestStatus(hidden
            ? LocalizedText.Of("status.drawnHidden", ("kind", LocalizedText.Of("tool.rectangle")))
            : LocalizedText.Of("status.rectangleDrawn", ("w", _d.FormatNumber(vertices[2].X - vertices[0].X)), ("h", _d.FormatNumber(vertices[2].Y - vertices[0].Y))));
        return true;
    }

    private void StartPolyline()
    {
        Stage = EditStage.PolylineFirst;
        _inputBeforeDraw = _lastInput;
        WarnIfCurrentLayerHidden();
    }

    /// <summary>입력 상자의 폴리선 단어(빈 입력=Enter, C=닫기, U=점 되돌리기). 좌표로 해석해야 하면 null.</summary>
    private bool? SubmitPolylineWord(string? text)
    {
        var word = (text ?? string.Empty).Trim();
        if (word.Length == 0)
        {
            InputText = string.Empty;
            Enter();
            return true;
        }

        if (word.Equals("c", StringComparison.OrdinalIgnoreCase))
        {
            InputText = string.Empty;
            return ClosePolyline();
        }

        if (word.Equals("u", StringComparison.OrdinalIgnoreCase))
        {
            InputText = string.Empty;
            return UndoPoint();
        }

        return null;
    }

    /// <summary>점 판정 순서: 직전 점과 같음 → 첫 점 재지정(닫기) → 추가(AC-394·395).</summary>
    private bool AddPolylinePoint(Point2 p)
    {
        if (_points.Count > 0)
        {
            if (IsSamePoint(p, _points[^1]))
            {
                return Fail("err.polyline.samePoint");
            }

            if (IsSamePoint(p, _points[0]))
            {
                return ClosePolyline();
            }
        }

        _points.Add(p);
        _lastInput = p;
        Stage = EditStage.PolylineNext;
        NotifyChanged();
        return true;
    }

    private static bool IsSamePoint(Point2 a, Point2 b) => Distance(a, b) <= AddPolylineCommand.SamePointTolerance + 1e-9;

    /// <summary>닫기(C 키·입력, 첫 점 재지정). 점이 3개 미만이면 안내하고 계속한다(AC-393).</summary>
    public bool ClosePolyline()
    {
        if (Tool != EditTool.Polyline || BlockedWhileSaving())
        {
            return false;
        }

        ErrorText = null;
        return _points.Count < 3 ? Fail("err.polyline.closeNeedsThree") : ExecutePolyline(closed: true);
    }

    /// <summary>열린 채 끝내기(Enter·더블클릭). 0점이면 조용히 끝내고 1점이면 안내 후 취소한다(AC-396).</summary>
    public bool FinishPolyline()
    {
        if (Tool != EditTool.Polyline || BlockedWhileSaving())
        {
            return false;
        }

        if (_points.Count < 2)
        {
            var one = _points.Count == 1;
            Cancel();
            if (one)
            {
                _d.RequestStatus(LocalizedText.Of("status.polylineNeedsTwo"));
            }

            return true;
        }

        ErrorText = null;
        return ExecutePolyline(closed: false);
    }

    /// <summary>마지막 점 하나를 뺀다. 도면과 실행 취소 기록은 건드리지 않는다(AC-397).</summary>
    public bool UndoPoint()
    {
        if (!HasPendingPoints)
        {
            return false;
        }

        _points.RemoveAt(_points.Count - 1);
        _lastInput = _points.Count > 0 ? _points[^1] : _inputBeforeDraw;
        Stage = _points.Count > 0 ? EditStage.PolylineNext : EditStage.PolylineFirst;
        ErrorText = null;
        NotifyChanged();
        return true;
    }

    private bool ExecutePolyline(bool closed)
    {
        var count = _points.Count;
        var result = _d.Session.Stack.Execute(new AddPolylineCommand(_d.Session, _points, closed));
        if (!result.IsSuccess)
        {
            return Fail(DrawErrorKey(result.Error)); // 점을 버리지 않고 그 단계에 머문다.
        }

        var hidden = IsCurrentLayerHidden();
        Reset();
        NotifyChanged();
        _d.RequestStatus(hidden
            ? LocalizedText.Of("status.drawnHidden", ("kind", LocalizedText.Of("tool.polyline")))
            : LocalizedText.Of(closed ? "status.polylineClosed" : "status.polylineDrawn", ("n", count)));
        return true;
    }
}
