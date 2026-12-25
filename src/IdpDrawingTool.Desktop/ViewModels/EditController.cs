using System.Globalization;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Symbols;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

public enum EditTool { None, Move, Copy, Line, ChangeLayer, Rotate, Circle, Arc, Text, Symbol, Polyline, Rectangle, Mirror, Offset, Trim, Extend }

public enum EditStage
{
    None,
    SelectObjects,
    BasePoint,
    TargetPoint,
    FirstPoint,
    NextPoint,
    RotateAngle,
    RotateEnd,
    CircleCenter,
    CircleRadius,
    ArcStart,
    ArcMid,
    ArcEnd,

    /// <summary>문자 추가: 입력 창이 열려 있는 단계(위치는 아직 없다, F-31).</summary>
    TextDialog,

    /// <summary>문자 추가: 입력을 마치고 삽입 위치를 기다리는 단계. 미리보기가 커서를 따라온다.</summary>
    TextPosition,

    /// <summary>심볼 삽입·수정: 심볼 창(S-14)이 열려 있는 단계(F-43).</summary>
    SymbolDialog,

    /// <summary>심볼 연속 배치: 같은 설정으로 위치를 계속 받는다. 미리보기가 커서를 따라온다(Esc로 끝).</summary>
    SymbolPosition,

    /// <summary>폴리선(F-48): 첫 점 → 다음 점(반복).</summary>
    PolylineFirst,
    PolylineNext,

    /// <summary>사각형(F-49): 첫 모서리 → 반대쪽 모서리.</summary>
    RectFirst,
    RectSecond,

    /// <summary>원 2점·3점(F-50).</summary>
    CircleP1,
    CircleP2,
    CircleP3,

    /// <summary>호 중심·시작·끝(F-51).</summary>
    ArcCenter,
    ArcCenterStart,
    ArcCenterEnd,

    /// <summary>대칭(F-58): 대칭선 첫 점 → 둘째 점 → 원본 지우기 확인.</summary>
    MirrorFirst,
    MirrorSecond,
    MirrorErase,

    /// <summary>간격띄우기(F-55): 거리 → 객체 → 쪽, 통과점 방식은 객체 → 통과점.</summary>
    OffsetDistance,
    OffsetPick,
    OffsetSide,
    OffsetThrough,

    /// <summary>자르기(F-56): 클릭 한 번이 적용 한 번이다.</summary>
    TrimPick,

    /// <summary>연장(F-57). Shift를 누른 동안은 자르기다.</summary>
    ExtendPick,
}

/// <summary>
/// 1차 편집 명령의 상태 기계(ui-guide S-4 "편집 동작"): 이동·복사(기준점 → 목표점), 선(연속 그리기), 레이어 변경의 객체 선택 단계.
/// 명령 객체의 실행·되돌리기는 Core(<see cref="CommandStack"/>)가 하고 여기는 단계 진행·입력 해석·미리보기 데이터만 맡는다.
/// Esc는 어느 단계에서나 명령을 취소하고 선택은 유지한다. 읽기 전용·저장 불가 도면에서는 시작하지 않는다.
/// </summary>
public sealed partial class EditController : ViewModelBase
{
    /// <summary>방향 점·같은 점 판정 거리(ui-guide: 0.001 이하는 같은 점, AC-124).</summary>
    public const double DirectionTolerance = 0.001;

    private static readonly HashSet<EntityKind> NotEditableKinds = [EntityKind.Unsupported];

    private readonly DrawingViewModel _d;
    private List<Handle> _targets = [];
    private Point2? _base;
    private Point2? _last;
    private Point2? _lastInput;
    private Point2? _startDir;
    private Point2? _arcStart;
    private Point2? _arcMid;
    private TextDraft? _textDraft;
    private SymbolDraft? _symbolDraft;
    private InsertEntity? _symbolTarget;
    private SymbolMemory? _lastSymbol;
    private double _lastTextHeight = TextInputRules.DefaultHeight;
    private readonly HashSet<string> _hangulAdvised = new(StringComparer.OrdinalIgnoreCase);

    public EditController(DrawingViewModel owner)
    {
        _d = owner;
    }

    public event EventHandler? Changed;

    /// <summary>선택을 Enter로 확정했을 때(레이어 변경): 호스트가 레이어 고르기를 띄운다.</summary>
    public event EventHandler? LayerPickRequested;

    /// <summary>문자 추가 시작: 호스트가 입력 창(S-13)을 띄운다. 확인이면 <see cref="ConfirmTextDraft"/>, 취소면 <see cref="Cancel"/>.</summary>
    public event EventHandler? TextInputRequested;

    /// <summary>심볼 삽입·수정 시작: 호스트가 심볼 창(S-14)을 띄운다. 확인이면 <see cref="ConfirmSymbol"/>, 취소면 <see cref="Cancel"/>.</summary>
    public event EventHandler? SymbolInputRequested;

    public EditTool Tool { get; private set; }

    public EditStage Stage { get; private set; }

    [ObservableProperty]
    private string? _errorText;

    [ObservableProperty]
    private string? _warningText;

    [ObservableProperty]
    private string _inputText = string.Empty;

    public bool IsActive => Tool != EditTool.None;

    public bool NeedsPoint => Stage is EditStage.BasePoint or EditStage.TargetPoint or EditStage.FirstPoint or EditStage.NextPoint
        or EditStage.RotateAngle or EditStage.RotateEnd or EditStage.CircleCenter or EditStage.CircleRadius
        or EditStage.ArcStart or EditStage.ArcMid or EditStage.ArcEnd or EditStage.TextPosition or EditStage.SymbolPosition
        or EditStage.PolylineFirst or EditStage.PolylineNext
        or EditStage.RectFirst or EditStage.RectSecond
        or EditStage.CircleP1 or EditStage.CircleP2 or EditStage.CircleP3
        or EditStage.ArcCenter or EditStage.ArcCenterStart or EditStage.ArcCenterEnd
        or EditStage.MirrorFirst or EditStage.MirrorSecond or EditStage.MirrorErase
        or EditStage.OffsetDistance or EditStage.OffsetPick or EditStage.OffsetSide or EditStage.OffsetThrough
        or EditStage.TrimPick or EditStage.ExtendPick;

    /// <summary>입력 창에 처음 보일 높이: 직전에 쓴 값(앱 실행 중에만, AC-207) 또는 2.5.</summary>
    public double LastTextHeight => _lastTextHeight;

    /// <summary>한글 안내를 이미 보인 스타일(세션 동안 유지, 추가·수정 창이 공유).</summary>
    public ISet<string> HangulAdvised => _hangulAdvised;

    /// <summary>문자 추가 입력 창(S-13)의 ViewModel을 만든다.</summary>
    public AddTextViewModel CreateTextDialogModel() => new(_d.Model, _d.Fonts, _lastTextHeight, _hangulAdvised);

    /// <summary>입력을 마친 문자 설정(위치 지정 단계 중에만).</summary>
    public TextDraft? TextDraftValue => Stage == EditStage.TextPosition ? _textDraft : null;

    /// <summary>연속 배치 중인가(Ctrl+Z가 배치 상태를 유지하는 조건, AC-291).</summary>
    public bool IsSymbolPlacing => Tool == EditTool.Symbol && Stage == EditStage.SymbolPosition;

    /// <summary>심볼 창을 만든다. 선택이 INSERT 하나면 수정 모드, 없으면 추가 모드(직전 설정으로 시작).</summary>
    public SymbolViewModel CreateSymbolDialogModel() =>
        _symbolTarget is { } target
            ? new SymbolViewModel(_d.Model, target)
            : new SymbolViewModel(_d.Model, _d.Session.CurrentLayer, _lastSymbol, _d.Library);

    /// <summary>배치 중인 심볼 설정(연속 배치 단계에서만).</summary>
    public SymbolDraft? SymbolDraftValue => IsSymbolPlacing ? _symbolDraft : null;

    /// <summary>심볼 배치 미리보기(AC-288): 현재 설정으로 커서 위치에 놓일 모양(모델에 넣지 않음). 커서가 없으면 null.</summary>
    public IReadOnlyList<Entity>? PreviewSymbol =>
        IsSymbolPlacing && _symbolDraft is { } draft && Cursor is { } at
            ? SymbolGeometry.Instantiate(draft.Definition, at, draft.Scale, TextInputRules.NormalizeAngleRad(draft.AngleDegrees))
            : null;

    /// <summary>문자 추가 미리보기(AC-217): 현재 설정으로 커서 위치에 놓일 TEXT. 내용이 없거나 설정이 유효하지 않으면 null(위치 표시만).</summary>
    public TextEntity? PreviewText
    {
        get
        {
            if (Stage != EditStage.TextPosition || _textDraft is not { } draft || Cursor is not { } at
                || !_d.Model.TextStyles.TryGetValue(draft.StyleName, out var style))
            {
                return null;
            }

            return TextEntityFactory.Build(
                Handle.None, _d.Session.CurrentLayer, at, draft.Content, draft.Height,
                TextInputRules.NormalizeAngleRad(draft.AngleDegrees), style, CadColor.FromIndex(draft.ColorIndex));
        }
    }

    /// <summary>직전 점(architecture 5.18.2 표): 스냅의 수직·접점 기준, 직접 거리의 기준. 첫 점·기준점 단계에는 없다.</summary>
    public Point2? LastPoint => Stage switch
    {
        EditStage.NextPoint => _last,
        EditStage.PolylineNext => _points.Count > 0 ? _points[^1] : null,
        EditStage.TargetPoint or EditStage.RotateAngle or EditStage.RotateEnd or EditStage.CircleRadius
            or EditStage.RectSecond or EditStage.ArcCenterStart or EditStage.MirrorSecond => _base,
        EditStage.CircleP2 => _circleP1,
        EditStage.CircleP3 => _circleP2,
        EditStage.ArcMid => _arcStart,
        EditStage.ArcEnd => _arcMid,
        EditStage.ArcCenterEnd => _arcStart,
        _ => null,
    };

    /// <summary>직교 기준점. 사각형 둘째 모서리에는 없고(AC-439), 중심·시작·끝 호의 끝점은 중심 기준이다(AC-437).</summary>
    public Point2? OrthoBase => Stage switch
    {
        EditStage.RectSecond => null,
        EditStage.ArcCenterEnd => _base,
        _ => LastPoint,
    };

    /// <summary>숫자 하나를 직접 거리로 받는 단계(AC-454·456).</summary>
    public bool AcceptsDistance => Stage is EditStage.NextPoint or EditStage.PolylineNext or EditStage.TargetPoint
        or EditStage.ArcMid or EditStage.ArcEnd or EditStage.ArcCenterStart or EditStage.ArcCenterEnd;

    /// <summary>미리보기 고무줄 선의 시작점(이동·복사의 기준점, 선의 마지막 점).</summary>
    public Point2? PreviewFrom => Stage switch
    {
        EditStage.TargetPoint or EditStage.RotateAngle or EditStage.RotateEnd or EditStage.CircleRadius => _base,
        EditStage.NextPoint => _last,
        EditStage.ArcMid => _arcStart,
        EditStage.ArcCenterStart or EditStage.ArcCenterEnd => _base,
        EditStage.CircleP2 when _d.DrawModes.Circle == CircleMode.ThreePoint => _circleP1,
        _ => null,
    };

    /// <summary>미리보기 유령으로 그릴 객체(이동·복사 목표점 단계, 회전각이 정해진 회전).</summary>
    public IReadOnlyList<Handle> GhostHandles => Stage == EditStage.TargetPoint || PreviewRotation is not null ? _targets : [];

    /// <summary>회전 미리보기 각도(라디안). 입력 상자의 값이 유효하면 그 값(Enter 전에도), 끝 방향 단계에서는 커서 방향. 없으면 null.</summary>
    public double? PreviewRotation => PreviewRotationDegrees is { } d ? d * Math.PI / 180 : null;

    public double? PreviewRotationDegrees
    {
        get
        {
            if (Tool != EditTool.Rotate || _base is not { } pivot)
            {
                return null;
            }

            if (Stage is EditStage.RotateAngle or EditStage.RotateEnd && TryParseAngle(InputText) is { } typed)
            {
                return typed;
            }

            if (Stage == EditStage.RotateEnd && _startDir is { } start && Cursor is { } c && Distance(c, pivot) > DirectionTolerance + 1e-9)
            {
                return AngleBetween(pivot, start, c);
            }

            return null;
        }
    }

    /// <summary>회전 기준점(회전 중에만).</summary>
    public Point2? RotationPivot => Tool == EditTool.Rotate ? _base : null;

    /// <summary>회전 시작 방향선의 끝 점(끝 방향 단계에서만).</summary>
    public Point2? StartDirectionPoint => Stage == EditStage.RotateEnd ? _startDir : null;

    /// <summary>원 미리보기(중심, 반지름). 입력 상자의 숫자가 유효하면 그 값, 아니면 커서까지의 거리.</summary>
    public (Point2 Center, double Radius)? PreviewCircle
    {
        get
        {
            if (Stage == EditStage.ArcCenterStart)
            {
                return PreviewArcGuide();
            }

            if (Stage is EditStage.CircleP2 or EditStage.CircleP3)
            {
                return PreviewMultiPointCircle();
            }

            if (Stage != EditStage.CircleRadius || _base is not { } center)
            {
                return null;
            }

            if (TryParseRadius(InputText) is { } typed)
            {
                return (center, typed);
            }

            return Cursor is { } c && Distance(c, center) is var r and > 0 && r <= AddCircleCommand.MaxRadius ? (center, r) : null;
        }
    }

    /// <summary>호 미리보기(끝점 단계). 호를 만들 수 없는 위치이면 null이고 <see cref="ArcImpossible"/>이 true.</summary>
    public ArcGeometry? PreviewArc => Stage switch
    {
        EditStage.ArcEnd when _arcStart is { } a && _arcMid is { } b && Cursor is { } c =>
            ArcGeometry.FromThreePoints(a, b, c, 0.001, AddCircleCommand.MaxRadius),
        EditStage.ArcCenterEnd when _base is { } center && _arcStart is { } s && Cursor is { } e =>
            ArcGeometry.FromCenterStartEnd(center, s, e, 0.001, AddCircleCommand.MaxRadius),
        _ => null,
    };

    public bool ArcImpossible => Stage == EditStage.ArcEnd && Cursor is not null && PreviewArc is null;

    /// <summary>커서 옆 라벨(회전 각도, 원 반지름, 호 불가 안내). 없으면 null.</summary>
    public string? PreviewLabel
    {
        get
        {
            if (PreviewRotationDegrees is { } d)
            {
                return Strings.Format("prompt.label.rotate", ("angle", (d >= 0 ? "+" : string.Empty) + _d.FormatNumber(d)));
            }

            if (PreviewCircle is { } c)
            {
                return Strings.Format("prompt.label.radius", ("r", _d.FormatNumber(c.Radius)));
            }

            return ArcImpossible ? Strings.Get("prompt.warn.arcImpossible") : null;
        }
    }

    /// <summary>입력 상자 안내 글자: 회전각은 각도, 원 반지름은 반지름 또는 점, 그 밖은 좌표.</summary>
    public string InputPlaceholder => Stage switch
    {
        EditStage.RotateAngle or EditStage.RotateEnd => Strings.Get("prompt.placeholder.angle"),
        EditStage.PolylineNext => Strings.Get("prompt.placeholder.polyline"),
        EditStage.CircleRadius => Strings.Get("prompt.placeholder.radius"),
        EditStage.MirrorErase => Strings.Get("prompt.placeholder.yn"),
        EditStage.OffsetDistance => Strings.Get("prompt.placeholder.offset"),
        _ => Strings.Get(AcceptsDistance ? "prompt.placeholder.distance" : "prompt.placeholder.point"),
    };

    partial void OnInputTextChanged(string value)
    {
        if (Stage is EditStage.RotateAngle or EditStage.RotateEnd or EditStage.CircleRadius)
        {
            // Enter 전에도 입력값이 유효하면 미리보기가 따라온다.
            OnPropertyChanged(nameof(PreviewLabel));
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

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
                EditStage.BasePoint when Tool == EditTool.Rotate => Strings.Get("prompt.rotateBase"),
                EditStage.BasePoint => Strings.Format("prompt.basePoint", ("command", cmd)),
                EditStage.RotateAngle => Strings.Get("prompt.rotateAngle"),
                EditStage.RotateEnd => Strings.Get("prompt.rotateEnd"),
                EditStage.PolylineFirst => Strings.Get("prompt.polylineFirst"),
                EditStage.PolylineNext => Strings.Get(_points.Count switch { 1 => "prompt.polylineNext1", 2 => "prompt.polylineNext2", _ => "prompt.polylineNext" }),
                EditStage.RectFirst => Strings.Get("prompt.rectFirst"),
                EditStage.RectSecond => Strings.Get("prompt.rectSecond"),
                EditStage.CircleCenter => Strings.Get("prompt.circleCenter"),
                EditStage.CircleRadius => Strings.Get("prompt.circleRadius"),
                EditStage.CircleP1 => Strings.Get(_d.DrawModes.Circle == CircleMode.TwoPoint ? "prompt.circle2First" : "prompt.circle3First"),
                EditStage.CircleP2 => Strings.Get(_d.DrawModes.Circle == CircleMode.TwoPoint ? "prompt.circle2Second" : "prompt.circle3Second"),
                EditStage.CircleP3 => Strings.Get("prompt.circle3Third"),
                EditStage.ArcStart => Strings.Get("prompt.arcStart"),
                EditStage.ArcMid => Strings.Get("prompt.arcMid"),
                EditStage.ArcEnd => Strings.Get("prompt.arcEnd"),
                EditStage.ArcCenter => Strings.Get("prompt.arcCenter"),
                EditStage.ArcCenterStart => Strings.Get("prompt.arcCenterStart"),
                EditStage.ArcCenterEnd => Strings.Get("prompt.arcCenterEnd"),
                EditStage.MirrorFirst => Strings.Get("prompt.mirrorFirst"),
                EditStage.MirrorSecond => Strings.Get("prompt.mirrorSecond"),
                EditStage.MirrorErase => Strings.Get("prompt.mirrorErase"),
                EditStage.OffsetDistance => _d.DrawModes.OffsetDistance is { } last
                    ? Strings.Format("prompt.offsetDistance", ("d", _d.FormatNumber(last)))
                    : Strings.Get("prompt.offsetDistanceFirst"),
                EditStage.OffsetPick => Strings.Get("prompt.offsetPick"),
                EditStage.OffsetSide => Strings.Get("prompt.offsetSide"),
                EditStage.OffsetThrough => Strings.Get("prompt.offsetThrough"),
                EditStage.TrimPick or EditStage.ExtendPick => Strings.Get(IsTrimming ? "prompt.trim" : "prompt.extend"),
                EditStage.TextDialog => Strings.Get("prompt.textDialog"),
                EditStage.TextPosition => Strings.Get("prompt.textPosition"),
                EditStage.SymbolDialog => Strings.Get("prompt.symbolDialog"),
                EditStage.SymbolPosition => Strings.Get("prompt.symbolPosition"),
                EditStage.TargetPoint => Strings.Format("prompt.targetPoint", ("command", cmd), ("base", _base is { } b ? _d.FormatPoint(b) : string.Empty)),
                EditStage.FirstPoint => Strings.Get("prompt.lineFirst"),
                EditStage.NextPoint => Strings.Get("prompt.lineNext"),
                _ => Strings.Get("prompt.idle"),
            };
        }
    }

    public string HintText => IsAwaitingFirstPoint ? Strings.Get("prompt.hint.repeat") : NeedsPoint ? Strings.Get("prompt.hint.input") : string.Empty;

    /// <summary>객체 하나를 완성해도 켜져 있는 그리기 도구인가(선·폴리선·사각형·원·호, AC-427).</summary>
    public bool IsRepeatTool => Tool is EditTool.Line or EditTool.Polyline or EditTool.Rectangle or EditTool.Circle or EditTool.Arc;

    /// <summary>그리기 도구가 켜져 있고 새 객체의 점을 하나도 찍지 않은 단계(Enter = 도구 끝내기, AC-428).</summary>
    public bool IsAwaitingFirstPoint => IsRepeatTool && Stage is EditStage.FirstPoint or EditStage.PolylineFirst or EditStage.RectFirst
        or EditStage.CircleCenter or EditStage.CircleP1 or EditStage.ArcStart or EditStage.ArcCenter;

    private string CommandName => Strings.Get(Tool switch
    {
        EditTool.Move => "tool.move",
        EditTool.Copy => "tool.copy",
        EditTool.Line => "tool.line",
        EditTool.Rotate => "tool.rotate",
        EditTool.Circle => "tool.circle",
        EditTool.Arc => "tool.arc",
        EditTool.Text => "tool.text",
        EditTool.Symbol => "tool.symbol",
        EditTool.Polyline => "tool.polyline",
        EditTool.Rectangle => "tool.rectangle",
        EditTool.Mirror => "tool.mirror",
        EditTool.Offset => "tool.offset",
        EditTool.Trim => "tool.trim",
        EditTool.Extend => "tool.extend",
        _ => "tool.changeLayer",
    });

    /// <summary>명령을 시작한다. 읽기 전용·저장 불가면 시작하지 않고 상태 표시줄 메시지만 보인다.</summary>
    public bool Start(EditTool tool)
    {
        if (tool == EditTool.Symbol && !_d.AllowSymbols)
        {
            return false;
        }

        if (_d.IsDragMoving)
        {
            return false; // 끌기 중에는 Esc만 받는다.
        }

        if (!_d.IsEditAllowed)
        {
            _d.NotifyEditBlocked();
            return false;
        }

        _d.EndHand(); // 손 도구 중 편집 명령을 시작하면 손 도구를 끈다(AC-263 (d)).
        _d.ZoomTool.Cancel(byCommand: true); // 구역 확대 중 편집 명령을 시작하면 구역 확대를 취소한다(AC-169).
        _d.Measure.Cancel();
        Reset();
        Tool = tool;
        switch (tool)
        {
            case EditTool.Move:
            case EditTool.Copy:
            case EditTool.Rotate:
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
            case EditTool.Polyline:
                StartPolyline();
                break;
            case EditTool.Rectangle:
                Stage = EditStage.RectFirst;
                WarnIfCurrentLayerHidden();
                break;
            case EditTool.Circle:
                Stage = FirstCircleStage();
                WarnIfCurrentLayerHidden();
                break;
            case EditTool.Arc:
                Stage = FirstArcStage();
                WarnIfCurrentLayerHidden();
                break;
            case EditTool.Mirror:
                if (_d.Session.Selection.Count > 0)
                {
                    PrepareMirror();
                    return true;
                }

                Stage = EditStage.SelectObjects;
                break;
            case EditTool.Offset:
                Stage = FirstOffsetStage(distanceKnown: false);
                break;
            case EditTool.Trim:
                Stage = EditStage.TrimPick;
                break;
            case EditTool.Extend:
                Stage = EditStage.ExtendPick;
                break;
            case EditTool.Text:
                return StartText();
            case EditTool.Symbol:
                return StartSymbol();
        }

        NotifyChanged();
        return true;
    }

    /// <summary>
    /// 문자 추가 시작(F-31, AC-199·AC-211·AC-219): 사전 검사(문자 스타일 있음·현재 레이어 잠기지 않음)를 통과하면 입력 창을 요청한다.
    /// 실패하면 도면은 그대로이고 상태 표시줄에 안내만 한다.
    /// </summary>
    private bool StartText()
    {
        if (_d.Model.TextStyleChoices().Count == 0)
        {
            Reset();
            NotifyChanged();
            _d.RequestStatus(LocalizedText.Of("err.NoTextStyle"));
            return false;
        }

        var layerOk = _d.Model.Layers.TryGetValue(_d.Session.CurrentLayer, out var currentLayer);
        if (!layerOk || currentLayer!.IsLocked)
        {
            Reset();
            NotifyChanged();
            _d.RequestStatus(LocalizedText.Of(layerOk ? "err.LayerLocked.draw" : "prompt.error.editFailed"));
            return false;
        }

        _textDraft = null;
        Stage = EditStage.TextDialog;
        NotifyChanged();
        TextInputRequested?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// 심볼 삽입·수정 시작(F-43, AC-284·AC-301): 선택 없음 = 추가 모드, INSERT 하나 = 수정 모드, 그 밖은 안내만 하고 시작하지 않는다.
    /// </summary>
    private bool StartSymbol()
    {
        var selected = _d.Session.Selection.Handles.ToList();
        if (selected.Count == 0)
        {
            _symbolTarget = null;
        }
        else if (selected.Count == 1 && _d.Model.Find(selected[0]) is InsertEntity insert)
        {
            _symbolTarget = insert;
        }
        else
        {
            Reset();
            NotifyChanged();
            _d.RequestStatus(LocalizedText.Of("status.selectOneInsert"));
            return false;
        }

        Stage = EditStage.SymbolDialog;
        NotifyChanged();
        SymbolInputRequested?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>심볼 창에서 [확인]한 결과를 받는다: 추가 모드면 연속 배치 단계로, 수정 모드면 바뀐 값을 한 단계로 적용한다.</summary>
    public bool ConfirmSymbol(SymbolViewModel model)
    {
        if (Tool != EditTool.Symbol || Stage != EditStage.SymbolDialog)
        {
            return false;
        }

        if (!_d.IsEditAllowed)
        {
            _d.NotifyEditBlocked();
            Cancel();
            return false;
        }

        if (model.IsEditMode)
        {
            return model.Change is { } change && ApplySymbolEdit(change);
        }

        if (model.Draft is not { } draft)
        {
            return false;
        }

        _symbolDraft = draft;
        _lastSymbol = model.Memory;
        Stage = EditStage.SymbolPosition;
        if (_d.Model.Layers.TryGetValue(draft.Layer, out var layer) && (!layer.IsOn || layer.IsFrozen))
        {
            WarningText = Strings.Get("prompt.warn.symbolLayerHidden");
        }

        NotifyChanged();
        return true;
    }

    private bool ApplySymbolEdit(SymbolEditChange change)
    {
        var target = _symbolTarget!;
        if (!change.HasChanges)
        {
            Reset();
            NotifyChanged();
            _d.RequestStatus(LocalizedText.Of("status.symbolNoChange"));
            return true;
        }

        var result = _d.Session.Stack.Execute(new EditInsertCommand(
            target.Handle, change.Scale, change.AngleDegrees is { } a ? TextInputRules.NormalizeAngleRad(a) : null, change.Layer));
        Reset();
        NotifyChanged();
        if (!result.IsSuccess)
        {
            _d.RequestStatus(LocalizedText.Of(result.Error switch
            {
                ErrorCode.NoChange => "status.symbolNoChange",
                ErrorCode.LayerLocked => "err.LayerLocked.insert",
                ErrorCode.InvalidScale => "err.InvalidScale",
                ErrorCode.DocumentReadOnly => "error.DocumentReadOnly",
                _ => "prompt.error.editFailed",
            }));
            return false;
        }

        _d.Session.Selection.Set([target.Handle]);
        _d.RequestStatus(LocalizedText.Of("status.symbolEdited"));
        return true;
    }

    private bool FinishSymbol(Point2 at)
    {
        var draft = _symbolDraft!;
        var cmd = new AddSymbolCommand(_d.Session, draft.Definition, at, draft.Scale, TextInputRules.NormalizeAngleRad(draft.AngleDegrees), draft.Layer);
        var result = _d.Session.Stack.Execute(cmd);
        if (!result.IsSuccess)
        {
            // 설정·단계는 유지한다(AC-290·AC-294): 같은 단계에서 다시 위치를 받는다.
            return Fail(result.Error switch
            {
                ErrorCode.LayerLocked => "err.SymbolLayerLocked",
                ErrorCode.InvalidScale => "err.InvalidScale",
                ErrorCode.SymbolNameConflict => "err.SymbolNameConflict",
                ErrorCode.InvalidArgument => "prompt.error.tooLarge",
                ErrorCode.DocumentReadOnly => "error.DocumentReadOnly",
                _ => "prompt.error.editFailed",
            });
        }

        _lastInput = at;
        ErrorText = null;
        NotifyChanged();
        _d.RequestStatus(LocalizedText.Of("status.symbolAdded"));
        return true;
    }

    /// <summary>입력 창에서 [확인]한 설정을 받아 위치 지정 단계로 간다(미리보기 시작).</summary>
    public bool ConfirmTextDraft(TextDraft draft)
    {
        if (Tool != EditTool.Text || Stage != EditStage.TextDialog)
        {
            return false;
        }

        if (!_d.IsEditAllowed)
        {
            _d.NotifyEditBlocked();
            Cancel();
            return false;
        }

        _textDraft = draft;
        Stage = EditStage.TextPosition;
        WarnIfCurrentLayerHidden();
        NotifyChanged();
        return true;
    }

    /// <summary>
    /// 같은 도구·방식의 첫 점 단계로 돌아간다(AC-427). 진행 중 점·입력·오류는 버리고, 직전 입력 점(상대좌표 기준)은 그대로 둔다.
    /// </summary>
    public void Rearm()
    {
        if (IsModifyTool)
        {
            RearmModify();
            return;
        }

        if (!IsRepeatTool)
        {
            return;
        }

        var tool = Tool;
        Reset();
        Tool = tool;
        switch (tool)
        {
            case EditTool.Line:
                Stage = EditStage.FirstPoint;
                break;
            case EditTool.Polyline:
                StartPolyline();
                break;
            case EditTool.Rectangle:
                Stage = EditStage.RectFirst;
                WarnIfCurrentLayerHidden();
                break;
            case EditTool.Circle:
                Stage = FirstCircleStage();
                WarnIfCurrentLayerHidden();
                break;
            default:
                Stage = FirstArcStage();
                WarnIfCurrentLayerHidden();
                break;
        }

        NotifyChanged();
    }

    /// <summary>Enter: 객체 선택 끝내기, 선 잇기 끝내기, 점이 없는 그리기 도구 끝내기.</summary>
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
                else if (Tool == EditTool.Mirror)
                {
                    PrepareMirror();
                }
                else
                {
                    Prepare();
                }

                break;
            case EditStage.NextPoint:
                Rearm();
                break;
            case EditStage.MirrorErase:
                _ = AnswerMirror(erase: false);
                break;
            case EditStage.OffsetDistance:
                _ = SubmitModifyText(string.Empty);
                break;
            case EditStage.OffsetPick:
            case EditStage.TrimPick:
            case EditStage.ExtendPick:
                Cancel();
                break;
            case EditStage.PolylineFirst:
            case EditStage.PolylineNext:
                _ = FinishPolyline();
                break;
            default:
                if (IsAwaitingFirstPoint)
                {
                    Cancel();
                }

                break;
        }
    }

    /// <summary>명령 취소(Esc). 선택은 유지한다.</summary>
    public void Cancel()
    {
        Reset();
        NotifyChanged();
    }

    /// <summary>다른 도구(측정·구역 확대·문자 수정·비교 화면)로 넘어갈 때 그리기 도구를 끈다(AC-429·431). 다른 명령은 건드리지 않는다.</summary>
    public void EndRepeatTool()
    {
        if (IsRepeatTool || IsModifyTool)
        {
            Cancel();
        }
    }

    /// <summary>클릭·스냅으로 정한 점을 받는다.</summary>
    public bool SubmitPoint(Point2 p)
    {
        if (BlockedWhileSaving())
        {
            return false;
        }

        ErrorText = null;
        switch (Stage)
        {
            case EditStage.MirrorFirst:
            case EditStage.MirrorSecond:
            case EditStage.MirrorErase:
            case EditStage.OffsetDistance:
            case EditStage.OffsetPick:
            case EditStage.OffsetSide:
            case EditStage.OffsetThrough:
            case EditStage.TrimPick:
            case EditStage.ExtendPick:
                return SubmitModifyPoint(p);
            case EditStage.BasePoint:
                _base = p;
                _lastInput = p;
                Stage = Tool == EditTool.Rotate ? EditStage.RotateAngle : EditStage.TargetPoint;
                break;
            case EditStage.RotateAngle:
                if (Distance(p, _base!.Value) <= DirectionTolerance + 1e-9)
                {
                    return Fail("err.rotateDirection");
                }

                _startDir = p;
                _lastInput = p;
                Stage = EditStage.RotateEnd;
                break;
            case EditStage.RotateEnd:
                if (Distance(p, _base!.Value) <= DirectionTolerance + 1e-9)
                {
                    return Fail("err.rotateDirection");
                }

                return FinishRotate(AngleBetween(_base.Value, _startDir!.Value, p));
            case EditStage.CircleCenter:
                _base = p;
                _lastInput = p;
                Stage = EditStage.CircleRadius;
                break;
            case EditStage.CircleRadius:
                return FinishCircle(Distance(p, _base!.Value));
            case EditStage.ArcStart:
                _arcStart = p;
                _lastInput = p;
                Stage = EditStage.ArcMid;
                break;
            case EditStage.ArcMid:
                if (Distance(p, _arcStart!.Value) <= 1e-9)
                {
                    return Fail("err.arcMidSame");
                }

                _arcMid = p;
                _lastInput = p;
                Stage = EditStage.ArcEnd;
                break;
            case EditStage.ArcEnd:
                return FinishArc(p);
            case EditStage.TextPosition:
                return FinishText(p);
            case EditStage.SymbolPosition:
                return FinishSymbol(p);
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
            case EditStage.PolylineFirst:
            case EditStage.PolylineNext:
                return AddPolylinePoint(p);
            case EditStage.RectFirst:
                _base = p;
                _lastInput = p;
                Stage = EditStage.RectSecond;
                break;
            case EditStage.RectSecond:
                return FinishRectangle(p);
            case EditStage.CircleP1:
            case EditStage.CircleP2:
            case EditStage.CircleP3:
                return AddCirclePoint(p);
            case EditStage.ArcCenter:
            case EditStage.ArcCenterStart:
            case EditStage.ArcCenterEnd:
                return AddCenterArcPoint(p);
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

        if (BlockedWhileSaving())
        {
            return false;
        }

        if (Tool == EditTool.Polyline && SubmitPolylineWord(text) is { } handled)
        {
            return handled;
        }

        if (IsModifyTool && SubmitModifyText(text) is { } modified)
        {
            return modified;
        }

        // 그리기 도구의 빈 입력 Enter = 캔버스 Enter(점이 없으면 도구 끝내기, 선 잇기 중이면 잇기 끝내기).
        if ((IsAwaitingFirstPoint || Stage == EditStage.NextPoint) && string.IsNullOrWhiteSpace(text))
        {
            InputText = string.Empty;
            Enter();
            return true;
        }

        if (Stage is EditStage.RotateAngle or EditStage.RotateEnd)
        {
            return SubmitAngleText(text);
        }

        if (Stage == EditStage.CircleRadius && !LooksLikePoint(text))
        {
            return SubmitRadiusText(text);
        }

        if (AcceptsDistance && TryParseNumber(text) is { } distance)
        {
            return SubmitDistance(distance);
        }

        // 이동·복사의 기준점 단계에서 @로 시작하면 변위로 바로 적용한다(ui-guide 6절).
        var reference = Stage switch
        {
            EditStage.BasePoint => (Point2?)new Point2(0, 0),
            EditStage.TargetPoint or EditStage.CircleRadius or EditStage.RectSecond => _base,
            EditStage.NextPoint => _last,
            EditStage.ArcMid => _arcStart,
            EditStage.ArcEnd => _arcMid,
            EditStage.PolylineNext => _points[^1],
            EditStage.CircleP2 => _circleP1,
            EditStage.CircleP3 => _circleP2,
            EditStage.ArcCenterStart => _base,
            EditStage.ArcCenterEnd => _arcStart,
            EditStage.MirrorSecond => _base,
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
        if (Stage == EditStage.BasePoint && parsed.IsRelative && Tool is EditTool.Move or EditTool.Copy)
        {
            ErrorText = null;
            Finish(parsed.Offset!.Value);
            return true;
        }

        return SubmitPoint(parsed.Point!.Value);
    }

    /// <summary>
    /// 직접 거리 입력(F-54, AC-454·455): 직전 점에서 마지막으로 가리킨 점(스냅·직교 설정 반영, Shift는 제외) 방향으로 그 거리.
    /// </summary>
    private bool SubmitDistance(double distance)
    {
        if (distance <= 0)
        {
            return Fail("prompt.error.distance");
        }

        if (distance > PointParser.MaxMagnitude)
        {
            return Fail("prompt.error.tooLarge");
        }

        var from = LastPoint!.Value;
        if (_d.LastPointerWorld is not { } pointer)
        {
            return Fail("prompt.error.noDirection");
        }

        var target = _d.ResolvePoint(pointer, _d.Drafting.Ortho);
        var length = Distance(from, target);
        if (length <= DirectionTolerance)
        {
            return Fail("prompt.error.noDirection");
        }

        InputText = string.Empty;
        return SubmitPoint(new Point2(from.X + ((target.X - from.X) / length * distance), from.Y + ((target.Y - from.Y) / length * distance)));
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
            var message = Tool == EditTool.Rotate
                ? (excluded.Count > 0 ? Strings.Get("err.InvalidTarget.rotate") : Strings.Format("err.EmptyTarget.locked", ("command", CommandName)))
                : Strings.Format("prompt.error.noEditable", ("command", CommandName));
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

    // ---- 회전·원·호 (ui-guide S-4 "회전·원·호의 입력·안내·오류") ------------------------------

    private static readonly Regex NumberPattern = new(@"^-?(\d+(\.\d*)?|\.\d+)$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static double Distance(Point2 a, Point2 b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));

    /// <summary>기준점에서 본 시작 방향과 끝 방향의 각도 차(도, 반시계 +, -180 초과 180 이하).</summary>
    private static double AngleBetween(Point2 pivot, Point2 start, Point2 end)
    {
        var a0 = Math.Atan2(start.Y - pivot.Y, start.X - pivot.X);
        var a1 = Math.Atan2(end.Y - pivot.Y, end.X - pivot.X);
        return Math.IEEERemainder((a1 - a0) * 180 / Math.PI, 360);
    }

    private static double? TryParseNumber(string? text)
    {
        var t = (text ?? string.Empty).Trim();
        return NumberPattern.IsMatch(t) && double.TryParse(t, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v)
            ? v
            : null;
    }

    /// <summary>회전각 텍스트를 읽는다(끝의 ° 하나 허용). 숫자가 아니면 null, 절댓값이 1e12를 넘으면 tooLarge.</summary>
    private static (double? Value, bool TooLarge) ParseAngle(string? text)
    {
        var r = TextInputRules.ParseAngleDegrees(text); // 문자 추가(F-31)와 같은 파서 한 벌(architecture 5.11.2)
        return (r.Degrees, r.Error == AngleError.TooLarge);
    }

    private static double? TryParseAngle(string? text) => ParseAngle(text).Value;

    private static double? TryParseRadius(string? text) =>
        TryParseNumber(text) is { } r && r > 0 && r <= AddCircleCommand.MaxRadius ? r : null;

    private static bool LooksLikePoint(string? text) => (text ?? string.Empty).Contains(',', StringComparison.Ordinal) || (text ?? string.Empty).Contains('<', StringComparison.Ordinal) || (text ?? string.Empty).TrimStart().StartsWith('@');

    private bool Fail(string key)
    {
        ErrorText = Strings.Get(key);
        NotifyChanged();
        return false;
    }

    /// <summary>회전·원·호 도중 저장이 시작되었거나 읽기 전용이면 입력을 받지 않고 명령을 끝낸다(AC-130·AC-138·AC-146).</summary>
    private bool BlockedWhileSaving()
    {
        if (Tool is not (EditTool.Rotate or EditTool.Circle or EditTool.Arc or EditTool.Text or EditTool.Symbol or EditTool.Polyline or EditTool.Rectangle or EditTool.Mirror or EditTool.Offset or EditTool.Trim or EditTool.Extend) || _d.IsEditAllowed)
        {
            return false;
        }

        _d.NotifyEditBlocked();
        Cancel();
        return true;
    }

    private void WarnIfCurrentLayerHidden()
    {
        if (_d.Model.Layers.TryGetValue(_d.Session.CurrentLayer, out var layer) && (!layer.IsOn || layer.IsFrozen))
        {
            WarningText = Strings.Get("prompt.warn.currentLayerHidden");
        }
    }

    private bool IsCurrentLayerHidden() =>
        _d.Model.Layers.TryGetValue(_d.Session.CurrentLayer, out var layer) && (!layer.IsOn || layer.IsFrozen);

    private bool SubmitAngleText(string? text)
    {
        var (parsed, tooLarge) = ParseAngle(text);
        if (parsed is not { } deg)
        {
            return Fail(tooLarge ? "prompt.error.tooLarge" : "err.InvalidArgument.angle");
        }

        InputText = string.Empty;
        return FinishRotate(deg);
    }

    private bool SubmitRadiusText(string? text)
    {
        if (TryParseNumber(text) is not { } r)
        {
            return Fail("err.InvalidArgument.radius");
        }

        InputText = string.Empty;
        return FinishCircle(r);
    }

    private bool FinishRotate(double degrees)
    {
        var cmd = new RotateCommand(_d.Session.Selection.Handles, _base!.Value, degrees * Math.PI / 180);
        var result = _d.Session.Stack.Execute(cmd);
        if (!result.IsSuccess)
        {
            var key = result.Error switch
            {
                ErrorCode.NoChange => "err.NoChange.rotate",
                ErrorCode.InvalidArgument => "err.InvalidArgument.angle",
                ErrorCode.InvalidTarget => "err.InvalidTarget.rotate",
                ErrorCode.DocumentReadOnly => "error.DocumentReadOnly",
                _ => null,
            };
            var message = result.Error == ErrorCode.EmptyTarget
                ? Strings.Format("err.EmptyTarget.locked", ("command", CommandName))
                : Strings.Get(key ?? "prompt.error.editFailed");
            if (result.Error is ErrorCode.NoChange or ErrorCode.InvalidArgument)
            {
                ErrorText = message;
                NotifyChanged();
                return false; // 그 단계에 머문다.
            }

            Reset();
            ErrorText = message;
            NotifyChanged();
            return false;
        }

        var parts = new List<LocalizedText> { LocalizedText.Of("status.rotated", ("n", cmd.TouchedHandles.Count), ("angle", _d.FormatNumber(degrees))) };
        if (cmd.SkippedLocked > 0)
        {
            parts.Add(LocalizedText.Of("status.skippedLocked", ("n", cmd.SkippedLocked)));
        }

        if (cmd.SkippedUnsupported.Count > 0)
        {
            parts.Add(LocalizedText.Of(
                "status.skippedUnsupported",
                ("n", cmd.SkippedUnsupported.Values.Sum()),
                ("kinds", string.Join(", ", cmd.SkippedUnsupported.Select(kv => kv.Key + " " + kv.Value)))));
        }

        var status = LocalizedText.Concat(" ", [.. parts]);
        Reset();
        NotifyChanged();
        _d.RequestStatus(status);
        return true;
    }

    private bool FinishCircle(double radius)
    {
        if (!double.IsFinite(radius) || radius <= 0 || radius > AddCircleCommand.MaxRadius)
        {
            return Fail("err.InvalidArgument.radius");
        }

        var result = _d.Session.Stack.Execute(new AddCircleCommand(_d.Session, _base!.Value, radius));
        if (!result.IsSuccess)
        {
            return Fail(DrawErrorKey(result.Error));
        }

        var hidden = IsCurrentLayerHidden();
        Rearm();
        _d.RequestStatus(hidden
            ? LocalizedText.Of("status.drawnHidden", ("kind", LocalizedText.Of("tool.circle")))
            : LocalizedText.Of("status.circleDrawn", ("r", _d.FormatNumber(radius))));
        return true;
    }

    private bool FinishArc(Point2 end)
    {
        var start = _arcStart!.Value;
        var mid = _arcMid!.Value;
        var result = _d.Session.Stack.Execute(new AddArcCommand(_d.Session, start, mid, end));
        if (!result.IsSuccess)
        {
            return Fail(DrawErrorKey(result.Error));
        }

        var radius = ArcGeometry.FromThreePoints(start, mid, end, 0.001, AddCircleCommand.MaxRadius)?.Radius ?? 0;
        var hidden = IsCurrentLayerHidden();
        Rearm();
        _d.RequestStatus(hidden
            ? LocalizedText.Of("status.drawnHidden", ("kind", LocalizedText.Of("tool.arc")))
            : LocalizedText.Of("status.arcDrawn", ("r", _d.FormatNumber(radius))));
        return true;
    }

    private bool FinishText(Point2 at)
    {
        var draft = _textDraft!;
        var cmd = new AddTextCommand(
            _d.Session, at, draft.Content, draft.Height, TextInputRules.NormalizeAngleRad(draft.AngleDegrees), draft.StyleName, draft.ColorIndex);
        var result = _d.Session.Stack.Execute(cmd);
        if (!result.IsSuccess)
        {
            // 입력·단계는 유지한다(AC-202·AC-219). 위치 오류만 같은 단계에서 다시 요청한다.
            return Fail(result.Error switch
            {
                ErrorCode.LayerLocked => "err.LayerLocked.draw",
                ErrorCode.TextEmpty => "err.TextEmpty",
                ErrorCode.TextTooLong => "err.TextTooLong",
                ErrorCode.InvalidHeight => "err.InvalidHeight",
                ErrorCode.TextStyleNotFound => "err.TextStyleNotFound",
                ErrorCode.InvalidArgument => "prompt.error.tooLarge",
                ErrorCode.DocumentReadOnly => "error.DocumentReadOnly",
                _ => "prompt.error.editFailed",
            });
        }

        _lastTextHeight = draft.Height;
        _d.Session.Selection.Set(cmd.TouchedHandles);
        var hidden = cmd.CurrentLayerHidden;
        Reset();
        NotifyChanged();
        _d.RequestStatus(hidden
            ? LocalizedText.Of("status.drawnHidden", ("kind", LocalizedText.Of("tool.text")))
            : LocalizedText.Of("status.textAdded"));
        return true;
    }

    /// <summary>원·호 그리기 거절 코드 → 문구 키(ui-guide 11.3b 연결표). 명령은 마지막 단계에 머문다.</summary>
    private string DrawErrorKey(ErrorCode? error) => error switch
    {
        ErrorCode.LayerLocked => "err.LayerLocked.draw",
        ErrorCode.DegenerateGeometry => "err.DegenerateGeometry",
        ErrorCode.InvalidArgument => Tool == EditTool.Circle ? "err.InvalidArgument.radius" : "err.DegenerateGeometry",
        ErrorCode.DocumentReadOnly => "error.DocumentReadOnly",
        _ => "prompt.error.editFailed",
    };

    private void Reset()
    {
        Tool = EditTool.None;
        Stage = EditStage.None;
        _targets = [];
        _base = null;
        _last = null;
        _startDir = null;
        _arcStart = null;
        _arcMid = null;
        _textDraft = null;
        _symbolDraft = null;
        _symbolTarget = null;
        _points.Clear();
        _circleP1 = null;
        _circleP2 = null;
        _mirrorB = null;
        _offsetTarget = null;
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
        OnPropertyChanged(nameof(InputPlaceholder));
        OnPropertyChanged(nameof(PreviewLabel));
        OnPropertyChanged(nameof(PreviewText));
        OnPropertyChanged(nameof(PreviewSymbol));
        OnPropertyChanged(nameof(IsCircleTool));
        OnPropertyChanged(nameof(IsCircleCenterRadius));
        OnPropertyChanged(nameof(IsCircleTwoPoint));
        OnPropertyChanged(nameof(IsCircleThreePoint));
        OnPropertyChanged(nameof(IsDrawModeTool));
        OnPropertyChanged(nameof(IsArcTool));
        OnPropertyChanged(nameof(IsArcThreePoint));
        OnPropertyChanged(nameof(IsArcCenterStartEnd));
        OnPropertyChanged(nameof(IsMirrorErase));
        OnPropertyChanged(nameof(IsOffsetTool));
        OnPropertyChanged(nameof(IsOffsetByDistance));
        OnPropertyChanged(nameof(IsOffsetThroughPoint));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
