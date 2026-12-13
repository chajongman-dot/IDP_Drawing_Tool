using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

public enum EditTool { None, Move, Copy, Line, ChangeLayer }

public enum EditStage { None, SelectObjects, BasePoint, TargetPoint, FirstPoint, NextPoint }

/// <summary>
/// 1차 편집 명령의 상태 기계(ui-guide S-4 "편집 동작"): 이동·복사(기준점 → 목표점), 선(연속 그리기), 레이어 변경의 객체 선택 단계.
/// 명령 객체의 실행·되돌리기는 Core(<see cref="CommandStack"/>)가 하고 여기는 단계 진행·입력 해석·미리보기 데이터만 맡는다.
/// Esc는 어느 단계에서나 명령을 취소하고 선택은 유지한다. 읽기 전용·저장 불가 도면에서는 시작하지 않는다.
/// </summary>
public sealed partial class EditController : ObservableObject
{
    private static readonly HashSet<EntityKind> NotEditableKinds = [EntityKind.Unsupported];

    private readonly DrawingViewModel _d;
    private List<Handle> _targets = [];
    private Point2? _base;
    private Point2? _last;
    private Point2? _lastInput;

    public EditController(DrawingViewModel owner)
    {
        _d = owner;
    }

    public event EventHandler? Changed;

    /// <summary>선택을 Enter로 확정했을 때(레이어 변경): 호스트가 레이어 고르기를 띄운다.</summary>
    public event EventHandler? LayerPickRequested;

    public EditTool Tool { get; private set; }

    public EditStage Stage { get; private set; }

    [ObservableProperty]
    private string? _errorText;

    [ObservableProperty]
    private string? _warningText;

    [ObservableProperty]
    private string _inputText = string.Empty;

    public bool IsActive => Tool != EditTool.None;

    public bool NeedsPoint => Stage is EditStage.BasePoint or EditStage.TargetPoint or EditStage.FirstPoint or EditStage.NextPoint;

    /// <summary>미리보기 고무줄 선의 시작점(이동·복사의 기준점, 선의 마지막 점).</summary>
    public Point2? PreviewFrom => Stage == EditStage.TargetPoint ? _base : Stage == EditStage.NextPoint ? _last : null;

    /// <summary>미리보기 유령으로 그릴 객체(이동·복사 목표점 단계).</summary>
    public IReadOnlyList<Handle> GhostHandles => Stage == EditStage.TargetPoint ? _targets : [];

    /// <summary>커서의 도면 좌표(스냅 반영). 미리보기 끝점.</summary>
    public Point2? Cursor { get; set; }

    public string PromptText
    {
        get
        {
            var cmd = CommandName;
            return Stage switch
            {
                EditStage.SelectObjects when Tool == EditTool.ChangeLayer => Strings.Get("prompt.selectLayerObjects"),
                EditStage.SelectObjects => Strings.Format("prompt.selectThenEnter", ("command", cmd)),
                EditStage.BasePoint => Strings.Format("prompt.basePoint", ("command", cmd)),
                EditStage.TargetPoint => Strings.Format("prompt.targetPoint", ("command", cmd), ("base", _base is { } b ? _d.FormatPoint(b) : string.Empty)),
                EditStage.FirstPoint => Strings.Get("prompt.lineFirst"),
                EditStage.NextPoint => Strings.Get("prompt.lineNext"),
                _ => Strings.Get("prompt.idle"),
            };
        }
    }

    public string HintText => NeedsPoint ? Strings.Get("prompt.hint.input") : string.Empty;

    private string CommandName => Strings.Get(Tool switch
    {
        EditTool.Move => "tool.move",
        EditTool.Copy => "tool.copy",
        EditTool.Line => "tool.line",
        _ => "tool.changeLayer",
    });

    /// <summary>명령을 시작한다. 읽기 전용·저장 불가면 시작하지 않고 상태 표시줄 메시지만 보인다.</summary>
    public bool Start(EditTool tool)
    {
        if (!_d.IsEditAllowed)
        {
            _d.NotifyEditBlocked();
            return false;
        }

        _d.ZoomTool.Cancel(byCommand: true); // 구역 확대 중 편집 명령을 시작하면 구역 확대를 취소한다(AC-169).
        _d.Measure.Cancel();
        Reset();
        Tool = tool;
        switch (tool)
        {
            case EditTool.Move:
            case EditTool.Copy:
                if (_d.Session.Selection.Count > 0)
                {
                    Prepare();
                }
                else
                {
                    Stage = EditStage.SelectObjects;
                }

                break;
            case EditTool.ChangeLayer:
                Stage = EditStage.SelectObjects;
                if (_d.Session.Selection.Count > 0)
                {
                    NotifyChanged();
                    Enter();
                    return true;
                }

                break;
            case EditTool.Line:
                Stage = EditStage.FirstPoint;
                break;
        }

        NotifyChanged();
        return true;
    }

    /// <summary>Enter: 객체 선택 끝내기, 선 그리기 끝내기.</summary>
    public void Enter()
    {
        switch (Stage)
        {
            case EditStage.SelectObjects when _d.Session.Selection.Count > 0:
                if (Tool == EditTool.ChangeLayer)
                {
                    LayerPickRequested?.Invoke(this, EventArgs.Empty);
                    Cancel();
                }
                else
                {
                    Prepare();
                }

                break;
            case EditStage.NextPoint:
                Cancel();
                break;
        }
    }

    /// <summary>명령 취소(Esc). 선택은 유지한다.</summary>
    public void Cancel()
    {
        Reset();
        NotifyChanged();
    }

    /// <summary>클릭·스냅으로 정한 점을 받는다.</summary>
    public bool SubmitPoint(Point2 p)
    {
        ErrorText = null;
        switch (Stage)
        {
            case EditStage.BasePoint:
                _base = p;
                _lastInput = p;
                Stage = EditStage.TargetPoint;
                break;
            case EditStage.TargetPoint:
                Finish(p - _base!.Value);
                return true;
            case EditStage.FirstPoint:
                _last = p;
                _lastInput = p;
                Stage = EditStage.NextPoint;
                break;
            case EditStage.NextPoint:
                return AddSegment(p);
            default:
                return false;
        }

        NotifyChanged();
        return true;
    }

    /// <summary>좌표 입력 상자 확정. 오류면 <see cref="ErrorText"/>에 문구를 두고 그 단계에 머문다.</summary>
    public bool SubmitText(string? text)
    {
        if (!NeedsPoint)
        {
            return false;
        }

        // 이동·복사의 기준점 단계에서 @로 시작하면 변위로 바로 적용한다(ui-guide 6절).
        var reference = Stage switch
        {
            EditStage.BasePoint => (Point2?)new Point2(0, 0),
            EditStage.TargetPoint => _base,
            EditStage.NextPoint => _last,
            _ => _lastInput,
        };
        var parsed = PointParser.Parse(text, reference);
        if (!parsed.IsValid)
        {
            ErrorText = Strings.Get(parsed.ErrorKey!);
            NotifyChanged();
            return false;
        }

        InputText = string.Empty;
        if (Stage == EditStage.BasePoint && parsed.IsRelative)
        {
            ErrorText = null;
            Finish(parsed.Offset!.Value);
            return true;
        }

        return SubmitPoint(parsed.Point!.Value);
    }

    /// <summary>객체 선택 단계에서 선택을 마쳤는지(이동·복사·레이어 변경).</summary>
    public bool IsSelecting => Stage == EditStage.SelectObjects;

    /// <summary>편집할 수 있는 선택 객체와, 이 명령으로 다룰 수 없는 종류의 제외 개수.</summary>
    public static (List<Handle> Targets, Dictionary<EntityKind, int> Excluded) SplitTargets(DrawingModel model, IEnumerable<Handle> selection)
    {
        var targets = new List<Handle>();
        var excluded = new Dictionary<EntityKind, int>();
        foreach (var h in selection)
        {
            if (model.Find(h) is not { } e || model.IsLayerLocked(e.Layer))
            {
                continue;
            }

            if (NotEditableKinds.Contains(e.Kind))
            {
                excluded[e.Kind] = excluded.GetValueOrDefault(e.Kind) + 1;
            }
            else
            {
                targets.Add(h);
            }
        }

        return (targets, excluded);
    }

    private void Prepare()
    {
        var (targets, excluded) = SplitTargets(_d.Model, _d.Session.Selection.Handles);
        WarningText = null;
        if (excluded.Count > 0)
        {
            var kinds = string.Join(", ", excluded.Select(kv => PropertyPanelViewModel.KindName(kv.Key) + " " + kv.Value));
            WarningText = Strings.Format("prompt.warn.excludedKinds", ("command", CommandName), ("n", excluded.Values.Sum()), ("kinds", kinds));
        }

        if (targets.Count == 0)
        {
            var message = Strings.Format("prompt.error.noEditable", ("command", CommandName));
            var warning = WarningText;
            Reset();
            ErrorText = message;
            WarningText = warning;
            NotifyChanged();
            return;
        }

        _targets = targets;
        Stage = EditStage.BasePoint;
        NotifyChanged();
    }

    private void Finish(Vector2 delta)
    {
        var tool = Tool;
        var targets = _targets;
        EditResult result;
        IReadOnlyList<Entity>? copies = null;
        if (delta.X == 0 && delta.Y == 0)
        {
            Reset();
            NotifyChanged();
            return;
        }

        if (tool == EditTool.Copy)
        {
            var cmd = new CopyCommand(_d.Session, targets, delta);
            result = _d.Session.Stack.Execute(cmd);
            copies = cmd.Copies;
        }
        else
        {
            result = _d.Session.Stack.Execute(new MoveCommand(targets, delta));
        }

        var warning = WarningText;
        Reset();
        if (!result.IsSuccess)
        {
            ErrorText = Strings.Get("prompt.error.editFailed");
        }
        else if (copies is not null)
        {
            _d.Session.Selection.Set(copies.Select(c => c.Handle));
        }

        WarningText = result.IsSuccess ? warning : null;
        NotifyChanged();
    }

    private bool AddSegment(Point2 p)
    {
        var from = _last!.Value;
        var dx = p.X - from.X;
        var dy = p.Y - from.Y;
        if (Math.Sqrt((dx * dx) + (dy * dy)) <= 1e-9)
        {
            ErrorText = Strings.Get("prompt.error.zeroLine");
            NotifyChanged();
            return false;
        }

        var result = _d.Session.Stack.Execute(new AddLineCommand(_d.Session, from, p));
        if (!result.IsSuccess)
        {
            ErrorText = Strings.Get(result.Error == ErrorCode.LayerLocked ? "prompt.error.layerLocked" : "prompt.error.editFailed");
            NotifyChanged();
            return false;
        }

        _last = p;
        _lastInput = p;
        NotifyChanged();
        return true;
    }

    private void Reset()
    {
        Tool = EditTool.None;
        Stage = EditStage.None;
        _targets = [];
        _base = null;
        _last = null;
        ErrorText = null;
        WarningText = null;
        InputText = string.Empty;
    }

    private void NotifyChanged()
    {
        OnPropertyChanged(nameof(IsActive));
        OnPropertyChanged(nameof(NeedsPoint));
        OnPropertyChanged(nameof(PromptText));
        OnPropertyChanged(nameof(HintText));
        OnPropertyChanged(nameof(PreviewFrom));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
