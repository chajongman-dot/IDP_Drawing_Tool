using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Controls;

/// <summary>정적 층: 도면 객체. 확대·이동·표시 전환·배경 전환 때만 다시 그린다(architecture 5.9).</summary>
public sealed class StaticLayer : Control
{
    public DrawingViewModel? Drawing { get; set; }

    /// <summary>시험용 진단: 마지막 프레임에 실제 그린 항목·도형 수와 프레임 번호.</summary>
    public int DrawnItems { get; private set; }

    public int DrawnOps { get; private set; }

    public int Frames { get; private set; }

    public override void Render(DrawingContext context)
    {
        if (Drawing is not { } vm || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return;
        }

        context.Custom(new SkiaDrawOperation(new Rect(Bounds.Size), c => Draw(c, vm)));
    }

    private void Draw(SKCanvas canvas, DrawingViewModel vm)
    {
        var filter = vm.DisplayFilter();
        var layerVisible = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        bool IsVisible(string layer)
        {
            if (!layerVisible.TryGetValue(layer, out var v))
            {
                layerVisible[layer] = v = filter.IsLayerVisible(layer);
            }

            return v;
        }

        var (items, ops) = DisplayPainter.Paint(canvas, vm.Display, vm.Viewport, vm.Background, IsVisible, item => IsVisible(item.Layer) ? 0 : -1, 1, null);
        DrawnItems = items;
        DrawnOps = ops;
        Frames++;
    }
}

/// <summary>오버레이 층: 선택 강조, 측정선, 스냅 표시, 창 선택 사각형, 커서. 마우스 이동은 이 층만 다시 그린다.</summary>
public sealed class OverlayLayer : Control
{
    public DrawingViewModel? Drawing { get; set; }

    public Point? CursorScreen { get; set; }

    public (Point From, Point To)? Rubber { get; set; }

    /// <summary>구역 확대 지정 중: 커서 가운데 상자를 없애고 돋보기 기호를 붙인다.</summary>
    public bool ZoomActive { get; set; }

    public override void Render(DrawingContext context)
    {
        if (Drawing is not { } vm || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return;
        }

        context.Custom(new SkiaDrawOperation(new Rect(Bounds.Size), c => Draw(c, vm)));
    }

    private void Draw(SKCanvas canvas, DrawingViewModel vm)
    {
        var pal = CanvasPalette.For(vm.Background);
        DrawSelection(canvas, vm, pal);
        DrawTargetHighlight(canvas, vm, pal);
        DrawMeasure(canvas, vm, pal);
        DrawEdit(canvas, vm, pal);
        DrawDragMove(canvas, vm, pal);
        DrawSnap(canvas, vm, pal);
        DrawRubber(canvas, pal);
        DrawZoomRect(canvas, vm.ZoomTool.Preview, pal);
        DrawCursor(canvas, pal);
    }

    /// <summary>구역 확대 사각형: 2px 점선(8/4), 채우기 없음, 네 모서리에 6×6 채운 표식(창·교차 선택과 모양이 다르다, AC-163).</summary>
    internal static void DrawZoomRect(SKCanvas canvas, Avalonia.Rect? preview, CanvasPalette pal)
    {
        if (preview is not { } r)
        {
            return;
        }

        var rect = new SKRect((float)r.Left, (float)r.Top, (float)r.Right, (float)r.Bottom);
        using var stroke = Dashed(pal.WindowStroke, pal.ZoomStrokeWidth, pal.ZoomDash, pal.ZoomGap);
        canvas.DrawRect(rect, stroke);
        using var fill = new SKPaint { Color = pal.WindowStroke, Style = SKPaintStyle.Fill };
        var h = pal.ZoomHandleSize;
        foreach (var (x, y) in new[] { (rect.Left, rect.Top), (rect.Right, rect.Top), (rect.Left, rect.Bottom), (rect.Right, rect.Bottom) })
        {
            canvas.DrawRect(x - (h / 2), y - (h / 2), h, h, fill);
        }
    }

    private static SKPaint Dashed(SKColor color, float width, float on, float off) => new()
    {
        Color = color,
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeWidth = width,
        PathEffect = SKPathEffect.CreateDash([on, off], 0),
    };

    private static void DrawSelection(SKCanvas canvas, DrawingViewModel vm, CanvasPalette pal)
    {
        if (vm.Session.Selection.Count == 0)
        {
            return;
        }

        using var paint = Dashed(pal.Selection, pal.HighlightWidth, pal.SelectionDash, pal.SelectionGap);
        DrawOutlines(canvas, vm, vm.Session.Selection.Handles, paint, p => p);
    }

    /// <summary>간격띄우기에서 고른 대상은 선택과 같은 강조로 보인다.</summary>
    private static void DrawTargetHighlight(SKCanvas canvas, DrawingViewModel vm, CanvasPalette pal)
    {
        if (vm.Edit.HighlightHandle is not { } handle)
        {
            return;
        }

        using var paint = Dashed(pal.Selection, pal.HighlightWidth, pal.SelectionDash, pal.SelectionGap);
        DrawOutlines(canvas, vm, [handle], paint, p => p);
    }

    /// <summary>끌어서 이동 미리보기(AC-245): 원래 위치는 그대로 두고 이동 후 모양을 점선으로 그린다. 1,000개를 넘으면 외곽선 상자로 줄인다(AC-255).</summary>
    private static void DrawDragMove(SKCanvas canvas, DrawingViewModel vm, CanvasPalette pal)
    {
        if (!vm.IsDragMoving)
        {
            return;
        }

        var delta = vm.DragDelta;
        using var paint = Dashed(pal.Preview, 1, pal.PreviewDash, pal.PreviewDash);
        if (!vm.DragPreviewIsBox)
        {
            DrawOutlines(canvas, vm, vm.DragTargets, paint, p => p + delta);
            return;
        }

        DrawBox(canvas, vm, vm.DragTargets, paint, p => p + delta);
    }

    /// <summary>대상이 많을 때의 미리보기: 전체 외곽선 상자를 <paramref name="map"/>으로 옮겨 그린다.</summary>
    private static void DrawBox(SKCanvas canvas, DrawingViewModel vm, IReadOnlyList<Handle> handles, SKPaint paint, Func<Point2, Point2> map)
    {
        var display = vm.Display;
        SKRect? box = null;
        foreach (var h in handles)
        {
            if (display.Index.TryGetValue(h, out var idx))
            {
                var b = display.Items[idx].Bounds;
                box = box is { } u ? SKRect.Union(u, b) : b;
            }
        }

        if (box is { } r)
        {
            SKPoint S(float x, float y)
            {
                var (sx, sy) = vm.Viewport.ToScreen(map(new Point2(x + display.LocalOrigin.X, y + display.LocalOrigin.Y)));
                return new SKPoint((float)sx, (float)sy);
            }

            SKPoint[] corners = [S(r.Left, r.Top), S(r.Right, r.Top), S(r.Right, r.Bottom), S(r.Left, r.Bottom)];
            canvas.DrawPoints(SKPointMode.Polygon, [.. corners, corners[0]], paint);
        }
    }

    /// <summary>대칭 미리보기(F-58): 대칭선(점선 8/4)과 뒤집힌 모양(점선). 1,000개를 넘으면 외곽선 상자.</summary>
    private static void DrawMirror(SKCanvas canvas, DrawingViewModel vm, CanvasPalette pal)
    {
        if (vm.Edit.MirrorAxis is not { } axis)
        {
            return;
        }

        var (ax, ay) = vm.Viewport.ToScreen(axis.A);
        var (bx, by) = vm.Viewport.ToScreen(axis.B);
        using var line = Dashed(pal.Preview, 1, 8, 4);
        canvas.DrawLine((float)ax, (float)ay, (float)bx, (float)by, line);
        using var paint = Dashed(pal.Preview, 1, pal.PreviewDash, pal.PreviewDash);
        Point2 Map(Point2 p) => MirrorGeometry.Reflect(p, axis.A, axis.B);
        if (vm.Edit.MirrorTargets.Count > 1000)
        {
            DrawBox(canvas, vm, vm.Edit.MirrorTargets, paint, Map);
        }
        else
        {
            DrawOutlines(canvas, vm, vm.Edit.MirrorTargets, paint, Map);
        }
    }

    /// <summary>
    /// 다듬기 미리보기(AC-483, 색만으로 구분하지 않는다): 간격띄우기는 편집 미리보기 점선, 없어질 부분은 비교 삭제 색의
    /// 굵은 점선(2/4)과 커서 옆 X, 늘어날 부분은 굵은 점선(4/4)과 새 끝의 빈 사각형.
    /// </summary>
    private static void DrawModify(SKCanvas canvas, DrawingViewModel vm, ModifyPreview preview, SKPaint rubber, CanvasPalette pal, float cx, float cy)
    {
        using var removed = Dashed(pal.DiffDeleted, 3, 2, 4);
        using var extended = Dashed(pal.Preview, 2, pal.PreviewDash, pal.PreviewDash);
        var paint = preview.Kind switch
        {
            PreviewKind.Removed => removed,
            PreviewKind.Extended => extended,
            _ => rubber,
        };
        foreach (var curve in preview.Curves)
        {
            DrawCurve(canvas, vm, curve, paint);
        }

        using var solid = new SKPaint { Color = paint.Color, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2 };
        if (preview.Kind == PreviewKind.Removed)
        {
            var (x, y) = (cx + 14, cy - 14);
            canvas.DrawLine(x - 5, y - 5, x + 5, y + 5, solid);
            canvas.DrawLine(x - 5, y + 5, x + 5, y - 5, solid);
        }
        else if (preview.Mark is { } mark)
        {
            var (x, y) = vm.Viewport.ToScreen(mark);
            canvas.DrawRect((float)x - 4, (float)y - 4, 8, 8, solid);
        }
    }

    private static void DrawCurve(SKCanvas canvas, DrawingViewModel vm, Curve2 curve, SKPaint paint)
    {
        SKPoint S(Point2 p)
        {
            var (x, y) = vm.Viewport.ToScreen(p);
            return new SKPoint((float)x, (float)y);
        }

        if (!curve.IsArc)
        {
            canvas.DrawLine(S(curve.A), S(curve.B), paint);
            return;
        }

        const int steps = 96;
        var points = new SKPoint[steps + 1];
        for (var i = 0; i <= steps; i++)
        {
            points[i] = S(curve.PointAt(curve.Start + (curve.Sweep * i / steps)));
        }

        canvas.DrawPoints(SKPointMode.Polygon, points, paint);
    }

    /// <summary>폴리선 미리보기(AC-399): 확정 구간 + 커서까지의 고무줄 선, 점 3개 이상이면 닫힘 예고 구간(반투명·성긴 점선).</summary>
    private static void DrawPendingPolyline(SKCanvas canvas, DrawingViewModel vm, CanvasPalette pal)
    {
        SKPoint S(Point2 p)
        {
            var (x, y) = vm.Viewport.ToScreen(p);
            return new SKPoint((float)x, (float)y);
        }

        if (vm.Edit.PreviewPath is { } path)
        {
            using var paint = Dashed(pal.Preview, 1, pal.PreviewDash, pal.PreviewDash);
            canvas.DrawPoints(SKPointMode.Polygon, [.. path.Select(S)], paint);
        }

        if (vm.Edit.PreviewClosingSegment is { } closing)
        {
            using var ghost = Dashed(pal.Preview.WithAlpha((byte)(pal.Preview.Alpha / 2)), 1, pal.PreviewGhostDash, pal.PreviewGhostGap);
            canvas.DrawLine(S(closing.From), S(closing.To), ghost);
        }
    }

    /// <summary>편집 미리보기: 이동·복사·회전 유령(점선), 고무줄 선, 원·호 미리보기, 커서 옆 라벨.</summary>
    private void DrawEdit(SKCanvas canvas, DrawingViewModel vm, CanvasPalette pal)
    {
        var edit = vm.Edit;
        if (!edit.IsActive)
        {
            return;
        }

        DrawPendingPolyline(canvas, vm, pal); // 좌표 입력만 쓰면 커서가 없어도 확정 구간은 보인다.
        DrawMirror(canvas, vm, pal); // 확인 단계의 미리보기는 커서가 없어도 보인다.
        if (edit.Cursor is not { } cursor)
        {
            return;
        }

        using var rubber = Dashed(pal.Preview, 1, pal.PreviewDash, pal.PreviewDash);
        var (cx, cy) = vm.Viewport.ToScreen(cursor);
        if (edit.Preview is { } modify)
        {
            DrawModify(canvas, vm, modify, rubber, pal, (float)cx, (float)cy);
        }

        if (edit.PreviewFrom is { } from)
        {
            var (fx, fy) = vm.Viewport.ToScreen(from);
            canvas.DrawLine((float)fx, (float)fy, (float)cx, (float)cy, rubber);
            if (edit.Stage == EditStage.TargetPoint && edit.GhostHandles.Count > 0)
            {
                var delta = cursor - from;
                DrawOutlines(canvas, vm, edit.GhostHandles, rubber, p => p + delta);
            }
        }

        if (edit.PreviewRotation is { } angle && edit.RotationPivot is { } pivot)
        {
            if (edit.StartDirectionPoint is { } dir)
            {
                var (px, py) = vm.Viewport.ToScreen(pivot);
                var (dx, dy) = vm.Viewport.ToScreen(dir);
                canvas.DrawLine((float)px, (float)py, (float)dx, (float)dy, rubber);
            }

            var (cos, sin) = (Math.Cos(angle), Math.Sin(angle));
            DrawOutlines(canvas, vm, edit.GhostHandles, rubber, p => new Point2(pivot.X + (((p.X - pivot.X) * cos) - ((p.Y - pivot.Y) * sin)), pivot.Y + (((p.X - pivot.X) * sin) + ((p.Y - pivot.Y) * cos))));
        }

        if (edit.PreviewCircle is { } circle)
        {
            var (ox, oy) = vm.Viewport.ToScreen(circle.Center);
            canvas.DrawCircle((float)ox, (float)oy, (float)(circle.Radius * vm.Viewport.PixelsPerUnit), rubber);
        }

        if (edit.PreviewArc is { } arc)
        {
            var sweep = arc.EndAngle - arc.StartAngle;
            if (sweep <= 0)
            {
                sweep += 2 * Math.PI;
            }

            var steps = 96;
            var pts = new SKPoint[steps + 1];
            for (var i = 0; i <= steps; i++)
            {
                var a = arc.StartAngle + (sweep * i / steps);
                var (sx, sy) = vm.Viewport.ToScreen(new Point2(arc.Center.X + (arc.Radius * Math.Cos(a)), arc.Center.Y + (arc.Radius * Math.Sin(a))));
                pts[i] = new SKPoint((float)sx, (float)sy);
            }

            canvas.DrawPoints(SKPointMode.Polygon, pts, rubber);
        }

        if (edit.Stage == EditStage.TextPosition)
        {
            DrawTextPreview(canvas, vm, edit, (float)cx, (float)cy, pal);
        }

        if (edit.Stage == EditStage.SymbolPosition)
        {
            DrawSymbolPreview(canvas, vm, edit, (float)cx, (float)cy, pal);
        }

        if (edit.PreviewLabel is { } label)
        {
            DrawLabel(canvas, label, (float)cx + 14, (float)cy + 22, pal);
        }
    }

    /// <summary>문자 추가 미리보기(AC-217): 실제 결과와 같은 그리기로 커서 위치에 문자를 보이고, 삽입점에 작은 십자를 둔다(내용이 비면 십자만).</summary>
    private static void DrawTextPreview(SKCanvas canvas, DrawingViewModel vm, EditController edit, float cx, float cy, CanvasPalette pal)
    {
        if (edit.PreviewText is { } text)
        {
            DisplayPainter.PaintTextOverlay(canvas, vm.BuildPreviewDisplay(text), vm.Viewport, vm.Background);
        }

        using var cross = new SKPaint { Color = pal.Preview, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
        canvas.DrawLine(cx - 6, cy, cx + 6, cy, cross);
        canvas.DrawLine(cx, cy - 6, cx, cy + 6, cross);
    }

    /// <summary>심볼 배치 미리보기(AC-288): 현재 설정이 적용된 모양을 커서 위치에 그리고, 삽입점에 작은 십자를 둔다. 곡선은 선분으로 근사한다(미리보기 전용).</summary>
    private static void DrawSymbolPreview(SKCanvas canvas, DrawingViewModel vm, EditController edit, float cx, float cy, CanvasPalette pal)
    {
        using var paint = new SKPaint { Color = pal.Preview, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f };
        SKPoint S(Point2 p)
        {
            var (x, y) = vm.Viewport.ToScreen(p);
            return new SKPoint((float)x, (float)y);
        }

        foreach (var shape in edit.PreviewSymbol ?? [])
        {
            switch (shape)
            {
                case LineEntity l:
                    canvas.DrawLine(S(l.Start), S(l.End), paint);
                    break;
                case CircleEntity c:
                    canvas.DrawCircle(S(c.Center), (float)(c.Radius * vm.Viewport.PixelsPerUnit), paint);
                    break;
                case ArcEntity a:
                    {
                        var sweep = a.EndAngle - a.StartAngle;
                        if (sweep <= 0)
                        {
                            sweep += 2 * Math.PI;
                        }

                        const int steps = 48;
                        var pts = new SKPoint[steps + 1];
                        for (var i = 0; i <= steps; i++)
                        {
                            var t = a.StartAngle + (sweep * i / steps);
                            pts[i] = S(new Point2(a.Center.X + (a.Radius * Math.Cos(t)), a.Center.Y + (a.Radius * Math.Sin(t))));
                        }

                        canvas.DrawPoints(SKPointMode.Polygon, pts, paint);
                        break;
                    }

                case PolylineEntity p when p.Vertices.Count > 1:
                    {
                        var pts = p.Vertices.Select(v => S(v.Point)).ToList();
                        if (p.IsClosed)
                        {
                            pts.Add(pts[0]);
                        }

                        canvas.DrawPoints(SKPointMode.Polygon, [.. pts], paint);
                        break;
                    }
            }
        }

        using var cross = new SKPaint { Color = pal.Preview, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
        canvas.DrawLine(cx - 6, cy, cx + 6, cy, cross);
        canvas.DrawLine(cx, cy - 6, cx, cy + 6, cross);
    }

    /// <summary>커서 옆 값 라벨(cad-label 상자: 배경 반대색 바탕 + 글자).</summary>
    private static void DrawLabel(SKCanvas canvas, string text, float x, float y, CanvasPalette pal)
    {
        using var font = new SKFont(SnapTypeface.Value, 12); // 한글 안내(회전 각도·호 불가)가 네모로 보이지 않게 한글 글꼴
        using var fg = new SKPaint { Color = pal.LabelText, IsAntialias = true, Typeface = SnapTypeface.Value, TextSize = 12 };
        var width = fg.MeasureText(text) + 8;
        using var bg = new SKPaint { Color = pal.LabelBg, Style = SKPaintStyle.Fill };
        canvas.DrawRect(x, y - 13, width, 18, bg);
        canvas.DrawText(text, x + 4, y, font, fg);
    }

    private static void DrawOutlines(SKCanvas canvas, DrawingViewModel vm, IEnumerable<Handle> handles, SKPaint paint, Func<Point2, Point2> map)
    {
        var display = vm.Display;
        var vp = vm.Viewport;
        SKPoint S(SKPoint p)
        {
            var (x, y) = vp.ToScreen(map(new Point2(p.X + display.LocalOrigin.X, p.Y + display.LocalOrigin.Y)));
            return new SKPoint((float)x, (float)y);
        }

        var filter = vm.DisplayFilter();
        foreach (var h in handles)
        {
            if (!display.Index.TryGetValue(h, out var idx) || !filter.IsLayerVisible(display.Items[idx].Layer))
            {
                continue;
            }

            var item = display.Items[idx];
            for (var i = item.First; i < item.First + item.Count; i++)
            {
                var op = display.Ops[i];
                if (op.Kind == OpKind.Text)
                {
                    var b = op.Bounds;
                    var corners = new[] { S(new SKPoint(b.Left, b.Top)), S(new SKPoint(b.Right, b.Top)), S(new SKPoint(b.Right, b.Bottom)), S(new SKPoint(b.Left, b.Bottom)) };
                    canvas.DrawPoints(SKPointMode.Polygon, [.. corners, corners[0]], paint);
                }
                else if (op.Kind == OpKind.Poly)
                {
                    canvas.DrawPoints(SKPointMode.Polygon, op.Points.Select(S).ToArray(), paint);
                }
                else if (op.Kind == OpKind.Point)
                {
                    // 점 선택 강조: 표식 크기와 무관하게 위치에 작은 사각 상자(PDMODE 1 이어도 보인다, AC-360).
                    var c = S(op.Points[0]);
                    canvas.DrawRect(c.X - 5, c.Y - 5, 10, 10, paint);
                }
                else
                {
                    var at = 0;
                    foreach (var len in op.LoopLengths)
                    {
                        var loop = op.Points[at..(at + len)].Select(S).ToArray();
                        canvas.DrawPoints(SKPointMode.Polygon, [.. loop, loop[0]], paint);
                        at += len;
                    }
                }
            }
        }
    }

    private void DrawMeasure(SKCanvas canvas, DrawingViewModel vm, CanvasPalette pal)
    {
        var pts = vm.Measure.Points.Select(p => vm.Viewport.ToScreen(p)).Select(p => new SKPoint((float)p.X, (float)p.Y)).ToList();
        if (pts.Count == 0)
        {
            return;
        }

        if (vm.Measure.IsActive && CursorScreen is { } cur)
        {
            var end = vm.PointerTarget is { } target ? vm.Viewport.ToScreen(target) : (cur.X, cur.Y);
            pts.Add(new SKPoint((float)end.Item1, (float)end.Item2));
        }

        using var paint = Dashed(pal.Preview, 1, pal.PreviewDash, pal.PreviewDash);
        canvas.DrawPoints(SKPointMode.Polygon, [.. pts], paint);
    }

    private static void DrawSnap(SKCanvas canvas, DrawingViewModel vm, CanvasPalette pal)
    {
        if (vm.HoverSnap is not { } snap)
        {
            return;
        }

        var (x, y) = vm.Viewport.ToScreen(snap.Point);
        var cx = (float)x;
        var cy = (float)y;
        var half = pal.SnapMarkerSize / 2;
        using var paint = new SKPaint { Color = pal.Snap, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = pal.SnapStroke };
        using var shape = SnapShape(snap.Kind, cx, cy, half);
        canvas.DrawPath(shape, paint);

        // 색만으로 구분하지 않는다: 기호 옆에 종류 이름. 캔버스 오른쪽·위 가장자리에서 잘리면 왼쪽·아래로 뒤집는다.
        using var text = new SKPaint { Color = pal.Snap, IsAntialias = true, TextSize = 12, Typeface = SnapTypeface.Value };
        var name = Strings.Get("status.snapKind." + snap.Kind);
        var width = text.MeasureText(name);
        var tx = cx + half + 4 + width > vm.Viewport.Width ? cx - half - 4 - width : cx + half + 4;
        var ty = cy - half - 12 < 0 ? cy + half + 12 : cy - half;
        canvas.DrawText(name, tx, ty, text);
    }

    private static readonly Lazy<SKTypeface> SnapTypeface = new(() => SKFontManager.Default.MatchCharacter('점') ?? SKTypeface.Default);

    /// <summary>종류별 도형(ui-guide S-4 "스냅 표식"). 크기 12, 채우기 없음.</summary>
    private static SKPath SnapShape(Core.Snapping.SnapKind kind, float x, float y, float half)
    {
        var path = new SKPath();
        var (l, t, r, b) = (x - half, y - half, x + half, y + half);
        switch (kind)
        {
            case Core.Snapping.SnapKind.Endpoint:
                path.AddRect(new SKRect(l, t, r, b));
                break;
            case Core.Snapping.SnapKind.Midpoint:
                path.MoveTo(x, t);
                path.LineTo(r, b);
                path.LineTo(l, b);
                path.Close();
                break;
            case Core.Snapping.SnapKind.Center:
                path.AddCircle(x, y, half);
                break;
            case Core.Snapping.SnapKind.Intersection:
                path.MoveTo(l, t);
                path.LineTo(r, b);
                path.MoveTo(r, t);
                path.LineTo(l, b);
                break;
            case Core.Snapping.SnapKind.Quadrant:
                path.MoveTo(x, t);
                path.LineTo(r, y);
                path.LineTo(x, b);
                path.LineTo(l, y);
                path.Close();
                break;
            case Core.Snapping.SnapKind.Perpendicular:
                path.MoveTo(l, t);
                path.LineTo(l, b);
                path.LineTo(r, b);
                path.MoveTo(l, y);
                path.LineTo(x, y);
                path.LineTo(x, b);
                break;
            default: // 접점: 원 + 원 위에 닿는 가로선
                path.AddCircle(x, y + (half / 4), half * 0.75f);
                path.MoveTo(l, y - (half / 2));
                path.LineTo(r, y - (half / 2));
                break;
        }

        return path;
    }

    private void DrawRubber(SKCanvas canvas, CanvasPalette pal)
    {
        if (Rubber is not { } r)
        {
            return;
        }

        var crossing = r.To.X < r.From.X;
        var rect = new SKRect((float)Math.Min(r.From.X, r.To.X), (float)Math.Min(r.From.Y, r.To.Y), (float)Math.Max(r.From.X, r.To.X), (float)Math.Max(r.From.Y, r.To.Y));
        using var fill = new SKPaint { Color = crossing ? pal.CrossingFill : pal.WindowFill, Style = SKPaintStyle.Fill };
        canvas.DrawRect(rect, fill);
        using var stroke = crossing
            ? Dashed(pal.CrossingStroke, 1, pal.PreviewDash, pal.PreviewDash)
            : new SKPaint { Color = pal.WindowStroke, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
        canvas.DrawRect(rect, stroke);
    }

    private void DrawCursor(SKCanvas canvas, CanvasPalette pal)
    {
        if (CursorScreen is not { } c || Drawing is { IsHandMode: true })
        {
            return; // 손 도구 중에는 십자 커서·스냅 표식을 그리지 않는다(AC-262·AC-269).
        }

        using var paint = new SKPaint { Color = pal.Cursor, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
        var x = (float)c.X;
        var y = (float)c.Y;
        canvas.DrawLine(x - pal.CursorRadius, y, x + pal.CursorRadius, y, paint);
        canvas.DrawLine(x, y - pal.CursorRadius, x, y + pal.CursorRadius, paint);
        if (!ZoomActive)
        {
            canvas.DrawRect(x - (pal.CursorBox / 2), y - (pal.CursorBox / 2), pal.CursorBox, pal.CursorBox, paint);
            return;
        }

        // 돋보기 기호: 오른쪽 아래(+8,+8)에 원 지름 8 + 손잡이 5, 선 1.5px.
        using var lens = new SKPaint { Color = pal.Cursor, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f };
        canvas.DrawCircle(x + 8 + 4, y + 8 + 4, 4, lens);
        canvas.DrawLine(x + 8 + 7, y + 8 + 7, x + 8 + 12, y + 8 + 12, lens);
    }
}
