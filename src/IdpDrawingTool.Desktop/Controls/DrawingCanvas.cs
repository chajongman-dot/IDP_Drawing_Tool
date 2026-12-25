using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Controls;

/// <summary>
/// 도면 캔버스(ui-guide 8절 <c>DrawingCanvas</c>). 정적 층과 오버레이 층을 겹쳐 두고 입력을 <see cref="DrawingViewModel"/>로 넘긴다.
/// 마우스: 휠 = 커서 기준 확대·축소(1.2배), 휠 버튼 끌기·Space+왼쪽 끌기 = 이동, 휠 버튼 두 번 클릭 = 전체 보기.
/// </summary>
public sealed class DrawingCanvas : Panel
{
    public static readonly StyledProperty<DrawingViewModel?> DrawingProperty =
        AvaloniaProperty.Register<DrawingCanvas, DrawingViewModel?>(nameof(Drawing));

    private const double DragThreshold = 4;

    private readonly StaticLayer _static = new() { IsHitTestVisible = false };
    private readonly OverlayLayer _overlay = new() { IsHitTestVisible = false };
    private Point? _panLast;
    private Point? _pressAt;
    private bool _pressShift;

    /// <summary>직전 누름·놓기가 폴리선의 점 입력으로 쓰였는가(더블클릭 판정, AC-392).</summary>
    private bool _polylinePress;

    /// <summary>직전 누름(끌기 제외)이 그리기 도구의 객체를 완성했다: 더블클릭의 두 번째 누름은 삼킨다(AC-428).</summary>
    private bool _finishingPress;

    /// <summary>지금 누름이 사각형 모서리 지정인가(AC-426). 누를 때마다 다시 정한다.</summary>
    private bool _rectPress;

    /// <summary>지금 누름에서 끌어서 첫 모서리를 냈는가.</summary>
    private bool _rectDragging;
    private bool _space;
    private bool _dragCandidate;
    private bool _dragBlocked;
    private bool _dragStarted;
    private static readonly Cursor MoveCursor = new(StandardCursorType.SizeAll);
    private static readonly Cursor CrossCursor = new(StandardCursorType.Cross);
    // 손 도구 커서: Avalonia 기본 커서에는 열린 손/쥔 손이 없어 Hand(손)와 SizeAll(끄는 중)로 대체한다(사용자 지정 비트맵 자원을 늘리지 않기 위함, AC-262).
    private static readonly Cursor HandCursor = new(StandardCursorType.Hand);
    private static readonly Cursor GrabCursor = new(StandardCursorType.SizeAll);

    public DrawingCanvas()
    {
        Focusable = true;
        ClipToBounds = true;
        Cursor = CrossCursor;
        Children.Add(_static);
        Children.Add(_overlay);
        AutomationProperties.SetAutomationId(this, "Canvas.Main");
        IsHitTestVisible = true;
        Background = Brushes.Transparent;
    }

    public DrawingViewModel? Drawing
    {
        get => GetValue(DrawingProperty);
        set => SetValue(DrawingProperty, value);
    }

    /// <summary>이동 커서(선택된 객체 위, AC-254)를 보이는 중인가.</summary>
    public bool ShowsMoveCursor => ReferenceEquals(Cursor, MoveCursor);

    /// <summary>손 도구 커서(열린 손 대체)를 보이는 중인가.</summary>
    public bool ShowsHandCursor => ReferenceEquals(Cursor, HandCursor);

    /// <summary>손 도구 끄는 중 커서(쥔 손 대체)를 보이는 중인가.</summary>
    public bool ShowsGrabCursor => ReferenceEquals(Cursor, GrabCursor);

    /// <summary>시험용 진단(마지막 프레임).</summary>
    public int DrawnItems => _static.DrawnItems;

    public int DrawnOps => _static.DrawnOps;

    public int StaticFrames => _static.Frames;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != DrawingProperty)
        {
            return;
        }

        if (change.OldValue is DrawingViewModel old)
        {
            old.CancelDragMove();
            old.HandModeChanged -= OnHandChanged;
            old.ZoomTool.Changed -= OnZoomToolChanged;
            old.StaticInvalidated -= OnStaticInvalidated;
            old.OverlayInvalidated -= OnOverlayInvalidated;
        }

        if (change.NewValue is DrawingViewModel vm)
        {
            vm.ZoomTool.Changed += OnZoomToolChanged;
            vm.HandModeChanged += OnHandChanged;
            vm.StaticInvalidated += OnStaticInvalidated;
            vm.OverlayInvalidated += OnOverlayInvalidated;
            vm.Viewport.SetSize(Bounds.Width, Bounds.Height);
            FitIfNeeded(vm);
        }

        ResetDrag(); // 도면이 바뀌면 끌기 상태와 커서를 초기화한다.
        _pressAt = null;
        _static.Drawing = _overlay.Drawing = change.NewValue as DrawingViewModel;
        _overlay.CursorScreen = null;
        _overlay.Rubber = null;
        _static.InvalidateVisual();
        _overlay.InvalidateVisual();
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        if (Drawing is { } vm)
        {
            vm.Viewport.SetSize(size.Width, size.Height);
            FitIfNeeded(vm);
        }

        return size;
    }

    private static void FitIfNeeded(DrawingViewModel vm)
    {
        if (vm.NeedsInitialFit && vm.Viewport.Width > 0 && vm.Viewport.Height > 0)
        {
            vm.NeedsInitialFit = false;
            vm.ZoomExtents();
        }
    }

    private void OnZoomToolChanged(object? sender, EventArgs e)
    {
        _overlay.ZoomActive = Drawing?.ZoomTool.IsActive ?? false;
        _overlay.InvalidateVisual();
    }

    private void OnHandChanged(object? sender, EventArgs e)
    {
        _panLast = null;
        _pressAt = null;
        _overlay.Rubber = null;
        Cursor = HandOrCross();
    }

    private Cursor HandOrCross() => Drawing is { IsHandMode: true } ? (_panLast is null ? HandCursor : GrabCursor) : CrossCursor;

    private void OnStaticInvalidated(object? sender, EventArgs e) => _static.InvalidateVisual();

    private void OnOverlayInvalidated(object? sender, EventArgs e) => _overlay.InvalidateVisual();

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (Drawing is not { } vm)
        {
            return;
        }

        vm.ShiftHeld = (e.KeyModifiers & KeyModifiers.Shift) != 0;

        Focus();
        var p = e.GetPosition(this);
        var props = e.GetCurrentPoint(this).Properties;
        if (props.IsMiddleButtonPressed)
        {
            if (e.ClickCount >= 2)
            {
                vm.ZoomExtents();
            }
            else
            {
                _panLast = p;
                e.Pointer.Capture(this);
            }

            e.Handled = true;
        }
        else if (props.IsLeftButtonPressed && vm.IsHandMode)
        {
            // 손 도구: 선택·창 선택·끌어서 이동·두 번 클릭 문자 수정 없이 화면 이동만(AC-261·AC-264·AC-265).
            if (e.ClickCount < 2)
            {
                _panLast = p;
                Cursor = GrabCursor;
                e.Pointer.Capture(this);
            }

            e.Handled = true;
        }
        else if (props.IsLeftButtonPressed && !_space && vm.ZoomTool.IsActive)
        {
            // 구역 확대는 선택·측정·편집 입력보다 먼저 포인터를 받아 소비한다(AC-164).
            _ = vm.ZoomTool.PointerDown(p);
            e.Pointer.Capture(this);
            e.Handled = true;
        }
        else if (props.IsLeftButtonPressed)
        {
            if (e.ClickCount >= 2 && !_space && (_polylinePress || _finishingPress))
            {
                // 더블클릭의 첫 누름이 이미 그 위치를 점으로 냈다. 두 번째 누름은 점을 내지 않고 끝내기만 한다(AC-392).
                // 첫 누름이 이미 객체를 끝냈으면(남은 점 없음) 아무것도 하지 않는다: 도구를 끄거나 문자 수정 창을 열지 않는다(AC-428).
                if (vm.Edit.HasPendingPoints)
                {
                    _ = vm.Edit.FinishPolyline();
                }

                e.Handled = true;
                return;
            }

            _polylinePress = false;
            _finishingPress = false;
            if (e.ClickCount >= 2 && !_space && !vm.Edit.NeedsPoint && !vm.Measure.IsActive)
            {
                vm.DoubleClick(vm.Viewport.ToWorld(p.X, p.Y)); // 문자 두 번 클릭 = 내용 수정(AC-97)
                e.Handled = true;
                return;
            }

            if (_space)
            {
                _panLast = p;
            }
            else
            {
                _pressAt = p;
                _pressShift = (e.KeyModifiers & KeyModifiers.Shift) != 0;
                var start = _pressShift ? DrawingViewModel.DragStart.None : vm.CheckDragStart(vm.Viewport.ToWorld(p.X, p.Y));
                _dragCandidate = start == DrawingViewModel.DragStart.Allowed;
                _dragBlocked = start == DrawingViewModel.DragStart.Blocked;
                _dragStarted = false;
                _rectPress = vm.Edit.Stage is EditStage.RectFirst or EditStage.RectSecond;
                _rectDragging = false;
            }

            e.Pointer.Capture(this);
            e.Handled = true;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (Drawing is not { } vm)
        {
            return;
        }

        vm.ShiftHeld = (e.KeyModifiers & KeyModifiers.Shift) != 0;

        var p = e.GetPosition(this);
        _overlay.CursorScreen = p;
        if (_panLast is { } last)
        {
            vm.Viewport.Pan(p.X - last.X, p.Y - last.Y);
            _panLast = p;
        }
        else if (vm.ZoomTool.IsActive)
        {
            _ = vm.ZoomTool.PointerMove(p);
        }
        else if (_dragStarted)
        {
            vm.UpdateDragMove(vm.Viewport.ToWorld(p.X, p.Y));
            Cursor = MoveCursor;
            _overlay.InvalidateVisual();
            return;
        }
        else if (_pressAt is { } corner && _rectPress)
        {
            // 사각형 끌어서 그리기(AC-426): 4px 넘게 끌면 누른 점을 첫 모서리로 낸다. 선택 창은 만들지 않는다.
            if (vm.Edit.Stage == EditStage.RectFirst && (Math.Abs(p.X - corner.X) > DragThreshold || Math.Abs(p.Y - corner.Y) > DragThreshold))
            {
                vm.Click(vm.Viewport.ToWorld(corner.X, corner.Y), _pressShift);
                _rectDragging = vm.Edit.Stage == EditStage.RectSecond;
            }
        }
        else if (_pressAt is { } dragFrom && (_dragCandidate || _dragBlocked) && !_overlay.Rubber.HasValue
            && (Math.Abs(p.X - dragFrom.X) >= DragThreshold || Math.Abs(p.Y - dragFrom.Y) >= DragThreshold))
        {
            if (_dragCandidate && vm.BeginDragMove(vm.Viewport.ToWorld(dragFrom.X, dragFrom.Y)))
            {
                _dragStarted = true;
                vm.UpdateDragMove(vm.Viewport.ToWorld(p.X, p.Y));
                Cursor = MoveCursor;
                _overlay.InvalidateVisual();
                return;
            }

            if (_dragBlocked && !vm.IsEditAllowed)
            {
                vm.NotifyEditBlocked(); // 읽기 전용·저장 불가·저장 중: 안내만 하고 기존 선택 동작(AC-251)
            }

            _dragCandidate = _dragBlocked = false;
            _overlay.Rubber = (dragFrom, p);
        }
        else if (_pressAt is { } start && (Math.Abs(p.X - start.X) > DragThreshold || Math.Abs(p.Y - start.Y) > DragThreshold || _overlay.Rubber is not null) && !vm.Measure.IsActive)
        {
            _overlay.Rubber = (start, p);
        }

        var world = vm.Viewport.ToWorld(p.X, p.Y);
        vm.UpdateCursor(world);
        Cursor = vm.IsHandMode
            ? (_panLast is null ? HandCursor : GrabCursor)
            : _pressAt is null && !_space && vm.CheckDragStart(world) == DrawingViewModel.DragStart.Allowed ? MoveCursor : CrossCursor;
        _overlay.InvalidateVisual();
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_pressAt is not null && _rectPress)
        {
            // [가정] 캡처 상실: 이 끌기로 낸 첫 모서리는 버리고 첫 모서리 단계로 돌아간다. 클릭으로 정한 첫 모서리는 유지한다.
            _pressAt = null;
            if (_rectDragging && Drawing is { Edit.Stage: EditStage.RectSecond } rect)
            {
                _ = rect.Edit.Start(EditTool.Rectangle);
                _overlay.InvalidateVisual();
            }
        }

        if (_panLast is not null && Drawing is { IsHandMode: true })
        {
            _panLast = null; // 캡처 상실: 이동한 채로 끌기만 끝내고 손 도구는 유지(AC-266).
            Cursor = HandCursor;
        }

        if (_dragStarted)
        {
            // 마우스 캡처 상실(창 포커스 잃음 등)은 끌기 취소(AC-248). 놓기에서 직접 푸는 경우는 _dragStarted를 먼저 지운다.
            Drawing?.CancelDragMove();
            ResetDrag();
            _pressAt = null;
            _overlay.Rubber = null;
            _overlay.InvalidateVisual();
        }
    }

    private void ResetDrag()
    {
        _dragStarted = _dragCandidate = _dragBlocked = false;
        Cursor = HandOrCross();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (Drawing is not { } vm)
        {
            return;
        }

        vm.ShiftHeld = (e.KeyModifiers & KeyModifiers.Shift) != 0;

        var p = e.GetPosition(this);
        if (_dragStarted)
        {
            _dragStarted = false;
            if (vm.IsDragMoving)
            {
                vm.UpdateDragMove(vm.Viewport.ToWorld(p.X, p.Y));
                vm.CommitDragMove();
            }

            _pressAt = null;
        }
        else if (_panLast is not null)
        {
            _panLast = null;
        }
        else if (vm.ZoomTool.IsActive)
        {
            _ = vm.ZoomTool.PointerUp(p);
        }
        else if (_pressAt is { } start)
        {
            var from = vm.Viewport.ToWorld(start.X, start.Y);
            var to = vm.Viewport.ToWorld(p.X, p.Y);
            if (_rectPress)
            {
                // 흔들림과 상관없이 놓은 점이 모서리다. 누른 동안 명령이 바뀌었으면 아무것도 하지 않는다.
                _pressAt = null;
                if (vm.Edit.Stage is EditStage.RectFirst or EditStage.RectSecond)
                {
                    var finished = ClickFinishesObject(vm, to);
                    _finishingPress = finished && !_rectDragging;
                }
            }
            else if (_overlay.Rubber is not null)
            {
                vm.SelectRectangle(from, to, _pressShift);
            }
            else
            {
                _polylinePress = vm.Edit.Tool == EditTool.Polyline && vm.Edit.NeedsPoint;
                _finishingPress = ClickFinishesObject(vm, to);
            }
        }

        _pressAt = null;
        ResetDrag();
        _overlay.Rubber = null;
        e.Pointer.Capture(null);
        _overlay.InvalidateVisual();
    }

    /// <summary>클릭을 넘기고, 그리기 도구에서 그 클릭이 객체를 만들었는지 돌려준다.</summary>
    private bool ClickFinishesObject(DrawingViewModel vm, Point2 world)
    {
        var before = vm.Session.Stack.UndoCount;
        vm.Click(world, _pressShift);
        return vm.Edit.IsRepeatTool && vm.Session.Stack.UndoCount > before;
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _overlay.CursorScreen = null;
        Drawing?.UpdateCursor(null);
        _overlay.InvalidateVisual();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (Drawing is not { } vm || e.Delta.Y == 0)
        {
            return;
        }

        if (vm.IsDragMoving)
        {
            e.Handled = true; // 끌기 중에는 휠을 무시한다(AC-249).
            return;
        }

        var step = CanvasPalette.For(vm.Background).ZoomStep;
        var p = e.GetPosition(this);
        var outcome = vm.Viewport.ZoomAt(p.X, p.Y, e.Delta.Y > 0 ? step : 1 / step);
        if (outcome == ZoomOutcome.LimitIn)
        {
            vm.RequestStatus(LocalizedText.Of("status.zoomLimitIn"));
        }
        else if (outcome == ZoomOutcome.LimitOut)
        {
            vm.RequestStatus(LocalizedText.Of("status.zoomLimitOut"));
        }

        vm.UpdateCursor(vm.Viewport.ToWorld(p.X, p.Y));
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Space)
        {
            _space = true;
            e.Handled = true;
        }
        else if (Drawing is { Edit.IsMirrorErase: true } mirroring && e.KeyModifiers == KeyModifiers.None && YesNoOfKey(e) is { } erase)
        {
            _ = mirroring.Edit.AnswerMirror(erase);
            e.Handled = true;
        }
        else if (Drawing is { Edit.Tool: EditTool.Polyline } drawing && HandlePolylineKey(drawing, e))
        {
            e.Handled = true;
        }
        else if (Drawing is { Edit.IsDrawModeTool: true } moded && DrawToolOfKey(e) == moded.Edit.Tool)
        {
            // 원 진행 중 O, 호 진행 중 A를 다시 누르면 다음 방식(AC-405·413).
            if (moded.Edit.IsOffsetTool)
            {
                moded.Edit.CycleOffsetMode();
            }
            else if (moded.Edit.IsArcTool)
            {
                moded.Edit.CycleArcMode();
            }
            else
            {
                moded.Edit.CycleCircleMode();
            }

            e.Handled = true;
        }
        else if (IsHandKey(e) && Drawing is { } handVm)
        {
            // 한 글자 단축키 H(손 도구 켜기·끄기): Z와 같은 물리 키 규칙. 끌어서 이동 중에는 Esc만 받는다.
            _ = handVm.ToggleHand();
            e.Handled = true;
        }
        else if (IsZoomWindowKey(e) && Drawing is { } zoomVm)
        {
            // 한 글자 단축키 Z: 물리 키 기준(한글 입력 상태에서도), Ctrl·Alt·Cmd가 눌리면 무시, 텍스트 입력 중에는 가로채지 않는다.
            _ = zoomVm.StartZoomWindow();
            e.Handled = true;
        }
        else if (DrawToolOfKey(e) is { } drawTool && Drawing is { } drawVm)
        {
            // 한 글자 단축키 R·O·A·P·B: 물리 키 기준(한글 입력 상태에서도), Ctrl·Alt·Cmd가 눌리면 무시, 텍스트 입력 중에는 가로채지 않는다.
            // 명령 중에도 다른 도구로 바로 바꾼다(AC-429). 같은 도구 키는 찍은 점을 버리지 않는다.
            if (drawVm.Edit.Tool != drawTool)
            {
                _ = drawVm.Edit.Start(drawTool);
            }

            e.Handled = true;
        }
        else if (EditToolOfKey(e) is { } tool && Drawing is { } hot)
        {
            // 한 글자 단축키(M·C·L)는 캔버스에 포커스가 있을 때만(텍스트 상자 입력과 겹치지 않게). 읽기 전용이면 상태 표시줄 메시지만.
            if (hot.Edit.Tool != tool)
            {
                _ = hot.Edit.Start(tool);
            }

            e.Handled = true;
        }
        else if (e.Key == Key.Delete && Drawing is { } del)
        {
            del.DeleteSelection();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && Drawing is { } ent)
        {
            ent.Edit.Enter();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && Drawing is { } vm)
        {
            _panLast = null; // 끌기 중 Esc: 이동한 위치에서 끌기를 끝내고 손 도구도 끈다(AC-266).
            vm.Escape();
            ResetDrag();
            _pressAt = null;
            _overlay.Rubber = null;
            e.Handled = true;
        }
    }

    /// <summary>
    /// 폴리선 진행 중의 키(AC-393·397): C 닫기, U·Backspace 마지막 점 되돌리기. 글자 키는 물리 키 기준(한글 입력 상태 포함).
    /// C는 이 동안 복사 단축키가 아니다.
    /// </summary>
    private static bool HandlePolylineKey(DrawingViewModel vm, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || e.Source is TextBox)
        {
            return false;
        }

        // 찍은 점이 없으면 C는 닫을 것이 없으므로 복사 단축키로 넘긴다(AC-429).
        if (!vm.Edit.HasPendingPoints && (e.PhysicalKey == PhysicalKey.C || e.Key == Key.C))
        {
            return false;
        }

        if (e.PhysicalKey == PhysicalKey.C || e.Key == Key.C)
        {
            _ = vm.Edit.ClosePolyline();
            return true;
        }

        if (e.PhysicalKey == PhysicalKey.U || e.Key == Key.U || e.Key == Key.Back)
        {
            _ = vm.Edit.UndoPoint();
            return true;
        }

        return false;
    }

    /// <summary>손 도구 켜기·끄기 키(H)인가. 물리 키로 판정하고 Ctrl·Alt·Meta 조합과 텍스트 상자 입력은 제외한다.</summary>
    internal static bool IsHandKey(KeyEventArgs e) =>
        (e.PhysicalKey == PhysicalKey.H || e.Key == Key.H)
        && (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) == 0
        && e.Source is not TextBox;

    /// <summary>구역 확대 시작 키(Z)인가. 물리 키로 판정하고 Ctrl·Alt·Meta 조합과 텍스트 상자 입력은 제외한다.</summary>
    internal static bool IsZoomWindowKey(KeyEventArgs e) =>
        (e.PhysicalKey == PhysicalKey.Z || e.Key == Key.Z)
        && (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) == 0
        && e.Source is not TextBox;

    /// <summary>예(Y)·아니오(N) 키. 물리 키로도 판정한다. 그 밖은 null.</summary>
    internal static bool? YesNoOfKey(KeyEventArgs e) =>
        e.Source is TextBox ? null
        : e.PhysicalKey == PhysicalKey.Y || e.Key == Key.Y ? true
        : e.PhysicalKey == PhysicalKey.N || e.Key == Key.N ? false
        : null;

    /// <summary>한 글자 편집 단축키(R 회전, O 원, A 호, T 문자 추가, I 심볼 삽입, P 폴리선, B 사각형)인가. 물리 키로 판정하고 Ctrl·Alt·Meta 조합과 텍스트 상자 입력은 제외한다.</summary>
    internal static EditTool? DrawToolOfKey(KeyEventArgs e)
    {
        if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0 || e.Source is TextBox)
        {
            return null;
        }

        return e.PhysicalKey switch
        {
            PhysicalKey.R => EditTool.Rotate,
            PhysicalKey.O => EditTool.Circle,
            PhysicalKey.A => EditTool.Arc,
            PhysicalKey.T => EditTool.Text,
            PhysicalKey.I => EditTool.Symbol,
            PhysicalKey.P => EditTool.Polyline,
            PhysicalKey.B => EditTool.Rectangle,
            PhysicalKey.V => EditTool.Mirror,
            PhysicalKey.F => EditTool.Offset,
            PhysicalKey.X => EditTool.Trim,
            PhysicalKey.E => EditTool.Extend,
            _ => e.Key switch
            {
                Key.R => EditTool.Rotate,
                Key.O => EditTool.Circle,
                Key.A => EditTool.Arc,
                Key.T => EditTool.Text,
                Key.I => EditTool.Symbol,
                Key.P => EditTool.Polyline,
                Key.B => EditTool.Rectangle,
                Key.V => EditTool.Mirror,
                Key.F => EditTool.Offset,
                Key.X => EditTool.Trim,
                Key.E => EditTool.Extend,
                _ => null,
            },
        };
    }

    /// <summary>한 글자 편집 단축키(M 이동, C 복사, L 선). 물리 키로도 판정하고(한글 입력 상태), 조합키와 텍스트 상자 입력은 제외한다.</summary>
    private static EditTool? EditToolOfKey(KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || e.Source is TextBox)
        {
            return null;
        }

        return e.PhysicalKey switch
        {
            PhysicalKey.M => EditTool.Move,
            PhysicalKey.C => EditTool.Copy,
            PhysicalKey.L => EditTool.Line,
            _ => e.Key switch
            {
                Key.M => EditTool.Move,
                Key.C => EditTool.Copy,
                Key.L => EditTool.Line,
                _ => null,
            },
        };
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Key == Key.Space)
        {
            _space = false;
        }
    }
}
