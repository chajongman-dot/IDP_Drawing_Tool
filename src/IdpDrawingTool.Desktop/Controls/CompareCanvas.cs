using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Controls;

/// <summary>비교 화면의 캔버스 한쪽(A 또는 B, ui-guide 8절 <c>Canvas.CompareA/B</c>). 두 캔버스는 같은 <see cref="SyncedViewport"/>를 공유한다.</summary>
public sealed class CompareCanvas : Panel
{
    public static readonly StyledProperty<CompareSideViewModel?> SideProperty =
        AvaloniaProperty.Register<CompareCanvas, CompareSideViewModel?>(nameof(Side));

    private readonly CompareStaticLayer _static = new() { IsHitTestVisible = false };
    private readonly CompareOverlayLayer _overlay = new() { IsHitTestVisible = false };
    private Point? _panLast;
    private static readonly Cursor CrossCursor = new(StandardCursorType.Cross);
    private static readonly Cursor HandCursor = new(StandardCursorType.Hand);
    private static readonly Cursor GrabCursor = new(StandardCursorType.SizeAll);

    public CompareCanvas()
    {
        Focusable = true;
        ClipToBounds = true;
        Background = Brushes.Transparent;
        Cursor = CrossCursor;
        Children.Add(_static);
        Children.Add(_overlay);
    }

    public CompareSideViewModel? Side
    {
        get => GetValue(SideProperty);
        set => SetValue(SideProperty, value);
    }

    private CompareWorkspaceViewModel? Owner => Side?.Owner;

    /// <summary>시험용 진단.</summary>
    public int DrawnItems => _static.DrawnItems;

    public int StaticFrames => _static.Frames;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != SideProperty)
        {
            return;
        }

        if (change.OldValue is CompareSideViewModel old)
        {
            old.StaticInvalidated -= OnStatic;
            old.OverlayInvalidated -= OnOverlay;
            old.HandChanged -= OnHandChanged;
        }

        if (change.NewValue is CompareSideViewModel side)
        {
            side.StaticInvalidated += OnStatic;
            side.OverlayInvalidated += OnOverlay;
            side.HandChanged += OnHandChanged;
            AutomationProperties.SetAutomationId(this, side.IsB ? "Canvas.CompareB" : "Canvas.CompareA");
            side.Viewport.SetSize(Bounds.Width, Bounds.Height);
        }

        _panLast = null;
        RefreshCursor();
        _static.Side = _overlay.Side = change.NewValue as CompareSideViewModel;
        _static.InvalidateVisual();
        _overlay.InvalidateVisual();
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        Side?.Viewport.SetSize(size.Width, size.Height);
        Side?.RaiseSizeChanged();
        return size;
    }

    private void OnHandChanged(object? sender, EventArgs e)
    {
        _panLast = null;
        RefreshCursor();
    }

    /// <summary>손 도구가 켜져 있으면 열린 손(끄는 중에는 이동 커서), 아니면 십자.</summary>
    private void RefreshCursor() =>
        Cursor = Side is { IsHandMode: true } ? (_panLast is null ? HandCursor : GrabCursor) : CrossCursor;

    private void OnStatic(object? sender, EventArgs e) => _static.InvalidateVisual();

    private void OnOverlay(object? sender, EventArgs e) => _overlay.InvalidateVisual();

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (Side is not { } side)
        {
            return;
        }

        Focus();
        var p = e.GetPosition(this);
        var props = e.GetCurrentPoint(this).Properties;
        if (props.IsMiddleButtonPressed)
        {
            if (e.ClickCount >= 2)
            {
                side.RaiseZoomExtents();
            }
            else
            {
                _panLast = p;
                e.Pointer.Capture(this);
            }

            e.Handled = true;
        }
        else if (props.IsLeftButtonPressed && side.IsHandMode)
        {
            // 손 도구: 클릭 선택 없이 화면 이동만(두 화면은 SyncedViewport로 함께 움직인다, AC-271·AC-273).
            if (e.ClickCount < 2)
            {
                _panLast = p;
                RefreshCursor();
                e.Pointer.Capture(this);
            }

            e.Handled = true;
        }
        else if (props.IsLeftButtonPressed && side.ZoomTool is { IsActive: true } zoom)
        {
            // 구역 확대 지정 중: 차이 선택·강조를 바꾸지 않고 도구가 소비한다(AC-170).
            _ = zoom.PointerDown(p, side.Viewport);
            e.Pointer.Capture(this);
            e.Handled = true;
        }
        else if (props.IsLeftButtonPressed)
        {
            side.RaiseClicked(side.Viewport.ToWorld(p.X, p.Y), side.Viewport.ToWorldLength(5));
            e.Handled = true;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (Side is not { } side)
        {
            return;
        }

        var p = e.GetPosition(this);
        if (_panLast is { } last)
        {
            side.Viewport.Pan(p.X - last.X, p.Y - last.Y);
            _panLast = p;
        }

        _ = side.ZoomTool?.PointerMove(p, side.Viewport);
        side.RaiseCursor(side.Viewport.ToWorld(p.X, p.Y));
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_panLast is null && Side is { ZoomTool: { IsActive: true } zoom } side)
        {
            var p = e.GetPosition(this);
            _ = zoom.PointerUp(p, side.Viewport);
        }

        _panLast = null;
        RefreshCursor();
        e.Pointer.Capture(null);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_panLast is not null)
        {
            _panLast = null; // 캡처 상실: 이동한 채로 끌기만 끝낸다(AC-266).
            RefreshCursor();
        }
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        Side?.RaiseCursor(null);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (DrawingCanvas.IsHandKey(e) && Side is not null && Owner is { } hand)
        {
            hand.ToggleHand();
            e.Handled = true;
        }
        else if (Side?.ZoomTool is { } zoom && DrawingCanvas.IsZoomWindowKey(e))
        {
            Owner?.EndHand();
            _ = zoom.Start();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && Owner is { } active && active.Escape())
        {
            _panLast = null;
            e.Handled = true;
        }
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (Side is not { } side || e.Delta.Y == 0)
        {
            return;
        }

        var p = e.GetPosition(this);
        var step = CanvasPalette.For(side.Background).ZoomStep;
        _ = side.Viewport.ZoomAt(p.X, p.Y, e.Delta.Y > 0 ? step : 1 / step);
        e.Handled = true;
    }
}

internal sealed class CompareStaticLayer : Control
{
    public CompareSideViewModel? Side { get; set; }

    public int DrawnItems { get; private set; }

    public int Frames { get; private set; }

    public override void Render(DrawingContext context)
    {
        if (Side is not { } side || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return;
        }

        context.Custom(new SkiaDrawOperation(new Rect(Bounds.Size), c => Draw(c, side)));
    }

    private void Draw(SKCanvas canvas, CompareSideViewModel side)
    {
        var pal = CanvasPalette.For(side.Background);
        var filter = VisibilityFilter.ForDisplay(side.Model);
        var cache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        bool LayerVisible(string layer)
        {
            if (!cache.TryGetValue(layer, out var v))
            {
                cache[layer] = v = filter.IsLayerVisible(layer);
            }

            return v;
        }

        // 그리기 순서: 동일 → 변경 → 삭제·추가(차이가 가려지지 않게), 숨긴 종류는 건너뛴다(AC-65).
        var (items, _) = DisplayPainter.Paint(
            canvas, side.Display, side.Viewport, side.Background, LayerVisible,
            item => side.IsItemShown(item) ? side.PassOf(item) : -1, 3,
            item => side.KindOf(item.Handle) == DiffKind.Unchanged && !side.Status.ContainsKey(item.Handle) ? pal.DiffUnchanged : pal.DiffColor(side.KindOf(item.Handle)));
        DrawnItems = items;
        Frames++;
    }
}

internal sealed class CompareOverlayLayer : Control
{
    public CompareSideViewModel? Side { get; set; }

    public override void Render(DrawingContext context)
    {
        if (Side is not { } side || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return;
        }

        context.Custom(new SkiaDrawOperation(new Rect(Bounds.Size), c => Draw(c, side)));
    }

    private static void Draw(SKCanvas canvas, CompareSideViewModel side)
    {
        var pal = CanvasPalette.For(side.Background);
        var vp = side.Viewport;
        if (side.FocusBounds is { } fb)
        {
            // 선택한 차이: 객체를 사각 모서리 괄호로 감싼다(색만으로 구분하지 않는다).
            var (x1, y1) = vp.ToScreen(new Point2(fb.Min.X, fb.Max.Y));
            var (x2, y2) = vp.ToScreen(new Point2(fb.Max.X, fb.Min.Y));
            var pad = 6f;
            var l = (float)Math.Min(x1, x2) - pad;
            var t = (float)Math.Min(y1, y2) - pad;
            var r = (float)Math.Max(x1, x2) + pad;
            var b = (float)Math.Max(y1, y2) + pad;
            var len = Math.Min(14f, Math.Min(r - l, b - t) / 2);
            using var paint = new SKPaint { Color = pal.Focus, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2 };
            canvas.DrawLine(l, t, l + len, t, paint);
            canvas.DrawLine(l, t, l, t + len, paint);
            canvas.DrawLine(r, t, r - len, t, paint);
            canvas.DrawLine(r, t, r, t + len, paint);
            canvas.DrawLine(l, b, l + len, b, paint);
            canvas.DrawLine(l, b, l, b - len, paint);
            canvas.DrawLine(r, b, r - len, b, paint);
            canvas.DrawLine(r, b, r, b - len, paint);
        }

        if (side.ZoomTool is { } zoom && ReferenceEquals(zoom.ActiveViewport, vp))
        {
            OverlayLayer.DrawZoomRect(canvas, zoom.Preview, pal); // 사각형은 지정하는 화면에만(AC-170)
        }

        if (side.SyncCursor is { } c)
        {
            // 반대 화면의 커서: 점선 십자 + 빈 원(AC-106).
            var (cx, cy) = vp.ToScreen(c);
            using var dash = new SKPaint
            {
                Color = pal.SyncCursor,
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 1,
                PathEffect = SKPathEffect.CreateDash([4f, 3f], 0),
            };
            var r = pal.CursorRadius;
            canvas.DrawLine((float)cx - r, (float)cy, (float)cx + r, (float)cy, dash);
            canvas.DrawLine((float)cx, (float)cy - r, (float)cx, (float)cy + r, dash);
            canvas.DrawCircle((float)cx, (float)cy, 5, dash);
        }
    }
}
