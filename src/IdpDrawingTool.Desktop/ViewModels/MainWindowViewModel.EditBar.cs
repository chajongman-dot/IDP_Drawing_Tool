using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>
/// 편집 도구 막대(F-38, ui-guide S-4 "편집 도구 막대")용 읽기 전용 상태: 표시 조건, 눌림(진행 중 명령), 단추별 활성·툴팁.
/// 새 명령은 없다. 단추는 기존 Command·<see cref="IsEditEnabled"/>에 바인딩하고 여기는 상태 표시만 맡는다.
/// </summary>
public sealed partial class MainWindowViewModel
{
    /// <summary>막대는 도면이 열린 S-4에서만 보인다(시작 화면·S-6에서는 숨김).</summary>
    public bool IsEditBarVisible => IsViewVisible;

    // ---- 눌림(선택됨) 표시: 명령 진행 상태를 따라간다. 선택·선·이동·복사·레이어 변경 중 하나만 true. ----

    public bool IsBarSelectActive => Drawing is { } d && !d.Edit.IsActive && !d.Measure.IsActive && !d.ZoomTool.IsActive && !d.IsHandMode;

    public bool IsBarLineActive => Drawing?.Edit.Tool == EditTool.Line;

    public bool IsBarPolylineActive => Drawing?.Edit.Tool == EditTool.Polyline;

    public bool IsBarRectangleActive => Drawing?.Edit.Tool == EditTool.Rectangle;

    public bool IsBarMoveActive => Drawing?.Edit.Tool == EditTool.Move;

    public bool IsBarCopyActive => Drawing?.Edit.Tool == EditTool.Copy;

    public bool IsBarChangeLayerActive => Drawing?.Edit.Tool == EditTool.ChangeLayer;

    public bool IsBarRotateActive => Drawing?.Edit.Tool == EditTool.Rotate;

    public bool IsBarMirrorActive => Drawing?.Edit.Tool == EditTool.Mirror;

    public bool IsBarOffsetActive => Drawing?.Edit.Tool == EditTool.Offset;

    public bool IsBarTrimActive => Drawing?.Edit.Tool == EditTool.Trim;

    public bool IsBarExtendActive => Drawing?.Edit.Tool == EditTool.Extend;

    public bool IsBarCircleActive => Drawing?.Edit.Tool == EditTool.Circle;

    public bool IsBarArcActive => Drawing?.Edit.Tool == EditTool.Arc;

    public bool IsBarTextActive => Drawing?.Edit.Tool == EditTool.Text;

    public bool IsBarSymbolActive => Drawing?.Edit.Tool == EditTool.Symbol;

    // ---- 활성 조건(공통 조건은 IsEditEnabled, 여기는 선택 조건만 더한다) ----

    public bool IsBarDeleteEnabled => IsEditEnabled && Drawing is { } d && d.Session.Selection.Count > 0;

    /// <summary>색·선종류 단추·메뉴: 편집 가능하고 선택이 있을 때만(눌림 표시는 없다, 창이 모달).</summary>
    public bool IsBarStyleEnabled => IsEditEnabled && Drawing is { } d && d.Session.Selection.Count > 0;

    /// <summary>문자 추가·수정 단추·메뉴: 선택 없음(추가 모드) 또는 문자 1개(수정 모드)일 때만 활성. 2개 이상·다른 종류는 비활성+이유(AC-237).</summary>
    public bool IsBarTextEnabled => IsEditEnabled && Drawing is { } d && (d.Session.Selection.Count == 0 || IsSingleTextSelected(d));

    /// <summary>심볼 삽입·수정 단추·메뉴: 선택 없음(추가 모드) 또는 블록 참조 1개(수정 모드)일 때만 활성. 그 밖은 비활성+이유(AC-301).</summary>
    public bool IsBarSymbolEnabled => IsEditEnabled && Drawing is { } d && (d.Session.Selection.Count == 0 || IsSingleInsertSelected(d));

    private static bool IsSingleInsertSelected(DrawingViewModel d) =>
        d.Session.Selection.Count == 1 && d.Model.Find(d.Session.Selection.Handles.First()) is InsertEntity;

    private static bool IsSingleTextSelected(DrawingViewModel d) =>
        d.Session.Selection.Count == 1 && d.Model.Find(d.Session.Selection.Handles.First()) is TextEntity or MTextEntity;

    // ---- 툴팁: 활성이면 "이름 (단축키)", 비활성이면 이유 한 줄 + 아래 "이름 (단축키)" ----

    public string BarSelectTip => Tip("tool.select", "Esc");

    public string BarLineTip => Tip("tool.line", "L", CommonReason());

    public string BarPolylineTip => Tip("tool.polyline", "P", CommonReason());

    public string BarRectangleTip => Tip("tool.rectangle", "B", CommonReason());

    public string BarMoveTip => Tip("tool.move", "M", CommonReason());

    public string BarCopyTip => Tip("tool.copy", "C", CommonReason());

    public string BarRotateTip => Tip("tool.rotate", "R", CommonReason());

    public string BarMirrorTip => Tip("tool.mirror", "V", CommonReason());

    public string BarOffsetTip => Tip("tool.offset", "F", CommonReason());

    public string BarTrimTip => Tip("tool.trim", "X", CommonReason());

    public string BarExtendTip => Tip("tool.extend", "E", CommonReason());

    public string BarCircleTip => Tip("tool.circle", "O", CommonReason());

    public string BarArcTip => Tip("tool.arc", "A", CommonReason());

    public string BarTextTip => Tip("tool.text", "T", CommonReason() ?? (IsBarTextEnabled ? null : Strings.Get("tip.editbar.needTextSelection")));

    public string BarSymbolTip => Tip("tool.symbol", "I", CommonReason() ?? (IsBarSymbolEnabled ? null : Strings.Get("tip.editbar.needInsertSelection")));

    public string BarStyleTip => Tip("tool.style", "Ctrl+Shift+L", CommonReason() ?? (IsBarStyleEnabled ? null : Strings.Get("tip.editbar.needSelection")));

    public string BarDeleteTip => Tip("tool.delete", "Delete", CommonReason() ?? (IsBarDeleteEnabled ? null : Strings.Get("tip.editbar.needSelection")));

    public string BarChangeLayerTip => Tip("tool.changeLayer", "Ctrl+L", CommonReason());

    public string BarUndoTip => Tip("tool.undo", "Ctrl+Z", CommonReason());

    public string BarRedoTip => Tip("tool.redo", "Ctrl+Y", CommonReason());

    public string BarHandTip => Tip("tool.hand", "H");

    public string BarSnapTip => Tip("menu.tools.snap", "F3");

    /// <summary>비활성 이유 우선순위: 읽기 전용 → 저장 불가 → 저장 중. (배치 탭은 아직 앱에 없어 해당 없음.)</summary>
    private string? CommonReason() =>
        Drawing is not { } d ? null
        : d.IsReadOnly ? Strings.Get("tip.readOnly")
        : d.IsSaveBlocked ? Strings.Get("tip.saveBlocked")
        : d.IsSaving ? Strings.Get("status.saving")
        : null;

    private static string Tip(string nameKey, string key, string? reason = null)
    {
        var text = Strings.Format("tip.editbar.format", ("name", Strings.Get(nameKey)), ("key", key));
        return reason is null ? text : reason + Environment.NewLine + text;
    }

    private void NotifyEditBar()
    {
        NotifyZoomState();
        OnPropertyChanged(nameof(IsEditBarVisible));
        OnPropertyChanged(nameof(IsBarSelectActive));
        OnPropertyChanged(nameof(IsBarLineActive));
        OnPropertyChanged(nameof(IsBarPolylineActive));
        OnPropertyChanged(nameof(BarPolylineTip));
        OnPropertyChanged(nameof(IsBarRectangleActive));
        OnPropertyChanged(nameof(BarRectangleTip));
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        OnPropertyChanged(nameof(IsBarMoveActive));
        OnPropertyChanged(nameof(IsBarCopyActive));
        OnPropertyChanged(nameof(IsBarChangeLayerActive));
        OnPropertyChanged(nameof(IsBarRotateActive));
        OnPropertyChanged(nameof(IsBarMirrorActive));
        OnPropertyChanged(nameof(BarMirrorTip));
        OnPropertyChanged(nameof(IsBarOffsetActive));
        OnPropertyChanged(nameof(BarOffsetTip));
        OnPropertyChanged(nameof(IsBarTrimActive));
        OnPropertyChanged(nameof(BarTrimTip));
        OnPropertyChanged(nameof(IsBarExtendActive));
        OnPropertyChanged(nameof(BarExtendTip));
        OnPropertyChanged(nameof(IsBarCircleActive));
        OnPropertyChanged(nameof(IsBarArcActive));
        OnPropertyChanged(nameof(IsBarTextActive));
        OnPropertyChanged(nameof(BarTextTip));
        OnPropertyChanged(nameof(IsBarSymbolActive));
        OnPropertyChanged(nameof(IsCreateSymbolEnabled));
        OnPropertyChanged(nameof(IsDrawSymbolEnabled));
        OnPropertyChanged(nameof(CreateSymbolTip));
        OnPropertyChanged(nameof(IsBarSymbolEnabled));
        OnPropertyChanged(nameof(BarSymbolTip));
        OnPropertyChanged(nameof(IsBarStyleEnabled));
        OnPropertyChanged(nameof(BarRotateTip));
        OnPropertyChanged(nameof(BarCircleTip));
        OnPropertyChanged(nameof(BarArcTip));
        OnPropertyChanged(nameof(BarStyleTip));
        OnPropertyChanged(nameof(IsBarDeleteEnabled));
        OnPropertyChanged(nameof(IsBarTextEnabled));
        OnPropertyChanged(nameof(BarSelectTip));
        OnPropertyChanged(nameof(BarLineTip));
        OnPropertyChanged(nameof(BarMoveTip));
        OnPropertyChanged(nameof(BarCopyTip));
        OnPropertyChanged(nameof(BarDeleteTip));
        OnPropertyChanged(nameof(BarChangeLayerTip));
        OnPropertyChanged(nameof(BarUndoTip));
        OnPropertyChanged(nameof(BarRedoTip));
        OnPropertyChanged(nameof(BarSnapTip));
        OnPropertyChanged(nameof(BarHandTip));
        OnPropertyChanged(nameof(IsHandActive));
    }

    private void OnBarStateChanged(object? sender, EventArgs e) => NotifyEditBar();
}
