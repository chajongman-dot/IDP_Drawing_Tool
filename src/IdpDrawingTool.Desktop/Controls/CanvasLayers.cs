using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using IdpDrawingTool.Core.Geometry;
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
        var pal = CanvasPalette.For(vm.Background);
        canvas.Clear(pal.CanvasBg);
        var display = vm.Display;
        var vp = vm.Viewport;
        var ppu = vp.PixelsPerUnit;
        var tx = ((display.LocalOrigin.X - vp.Center.X) * ppu) + (vp.Width / 2);
        var ty = (vp.Height / 2) - ((display.LocalOrigin.Y - vp.Center.Y) * ppu);

        // 화면에 보이는 영역(로컬 좌표). 도면 밖 항목은 그리지 않는다(컬링).
        var left = (float)((0 - tx) / ppu);
        var right = (float)((vp.Width - tx) / ppu);
        var top = (float)((ty - vp.Height) / ppu);
        var bottom = (float)(ty / ppu);
        var visible = new SKRect(left, top, right, bottom);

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

        using var paint = new SKPaint { IsAntialias = true, StrokeWidth = 0, Style = SKPaintStyle.Stroke };
        using var fill = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
        using var textPaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
        var items = 0;
        var ops = 0;
        var pxMin = (float)(0.5 / ppu);
        canvas.Save();
        var m = SKMatrix.Identity;
        m.ScaleX = (float)ppu;
        m.ScaleY = (float)-ppu;
        m.TransX = (float)tx;
        m.TransY = (float)ty;
        canvas.Concat(ref m);
        foreach (var item in display.Items)
        {
            if (!IsVisible(item.Layer) || !item.Bounds.IntersectsWith(visible))
            {
                continue;
            }

            // LOD: 0.5픽셀보다 작은 객체는 그리지 않는다.
            if (item.Bounds.Width < pxMin && item.Bounds.Height < pxMin)
            {
                continue;
            }

            items++;
            for (var i = item.First; i < item.First + item.Count; i++)
            {
                var op = display.Ops[i];
                if (!IsVisible(op.Layer) || !op.Bounds.IntersectsWith(visible))
                {
                    continue;
                }

                var color = op.Color.ToSkia(vm.Background);
                switch (op.Kind)
                {
                    case OpKind.Poly:
                        paint.Color = color;
                        canvas.DrawPoints(SKPointMode.Polygon, op.Points, paint);
                        break;
                    case OpKind.Fill:
                        fill.Color = color;
                        using (var path = new SKPath { FillType = SKPathFillType.EvenOdd })
                        {
                            var at = 0;
                            foreach (var len in op.LoopLengths)
                            {
                                path.AddPoly(op.Points[at..(at + len)], true);
                                at += len;
                            }

                            canvas.DrawPath(path, fill);
                        }

                        break;
                    case OpKind.Text:
                        var scale = op.Height * ppu * Math.Sqrt((op.TextMatrix.ScaleX * op.TextMatrix.ScaleX) + (op.TextMatrix.SkewY * op.TextMatrix.SkewY));
                        if (scale < 2)
                        {
                            break; // 2픽셀 미만 문자는 생략(LOD)
                        }

                        textPaint.Color = color;
                        textPaint.Typeface = TypefaceCache.Get(op.Family!);
                        textPaint.TextSize = op.Height;
                        canvas.Save();
                        var tm = op.TextMatrix;
                        canvas.Concat(ref tm);
                        canvas.Scale(1, -1);
                        canvas.DrawText(op.Text!, 0, 0, textPaint);
                        canvas.Restore();
                        break;
                }

                ops++;
            }
        }

        canvas.Restore();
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
        DrawMeasure(canvas, vm, pal);
        DrawSnap(canvas, vm, pal);
        DrawRubber(canvas, pal);
        DrawCursor(canvas, pal);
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

        var display = vm.Display;
        var vp = vm.Viewport;
        SKPoint S(SKPoint p)
        {
            var (x, y) = vp.ToScreen(new Point2(p.X + display.LocalOrigin.X, p.Y + display.LocalOrigin.Y));
            return new SKPoint((float)x, (float)y);
        }

        using var paint = Dashed(pal.Selection, pal.HighlightWidth, pal.SelectionDash, pal.SelectionGap);
        var filter = vm.DisplayFilter();
        foreach (var h in vm.Session.Selection.Handles)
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
            var end = vm.HoverSnap is { } s ? vm.Viewport.ToScreen(s.Point) : (cur.X, cur.Y);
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
        var half = pal.SnapMarkerSize / 2;
        using var paint = new SKPaint { Color = pal.Snap, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = pal.SnapStroke };
        if (snap.Kind == Core.Snapping.SnapKind.Endpoint)
        {
            canvas.DrawRect((float)x - half, (float)y - half, pal.SnapMarkerSize, pal.SnapMarkerSize, paint); // □ 끝점
        }
        else
        {
            using var tri = new SKPath();
            tri.MoveTo((float)x, (float)y - half);
            tri.LineTo((float)x + half, (float)y + half);
            tri.LineTo((float)x - half, (float)y + half);
            tri.Close();
            canvas.DrawPath(tri, paint); // △ 중점
        }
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
        if (CursorScreen is not { } c)
        {
            return;
        }

        using var paint = new SKPaint { Color = pal.Cursor, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
        var x = (float)c.X;
        var y = (float)c.Y;
        canvas.DrawLine(x - pal.CursorRadius, y, x + pal.CursorRadius, y, paint);
        canvas.DrawLine(x, y - pal.CursorRadius, x, y + pal.CursorRadius, paint);
        canvas.DrawRect(x - (pal.CursorBox / 2), y - (pal.CursorBox / 2), pal.CursorBox, pal.CursorBox, paint);
    }
}
