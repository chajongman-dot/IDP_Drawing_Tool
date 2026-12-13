using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Controls;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Rendering;

/// <summary>
/// 표시 목록을 Skia 캔버스에 그린다. 보기 화면(S-4)과 비교 화면(S-6)이 같이 쓴다.
/// 비교 화면은 항목 단위로 그리기 순서(<paramref name="passOf"/>, 동일 → 변경 → 삭제·추가)와 색(<paramref name="colorOf"/>)을 정한다.
/// </summary>
internal static class DisplayPainter
{
    public static (int Items, int Ops) Paint(
        SKCanvas canvas,
        DisplayList display,
        Viewport vp,
        Background background,
        Func<string, bool> layerVisible,
        Func<DisplayItem, int> passOf,
        int passCount,
        Func<DisplayItem, SKColor?>? colorOf)
    {
        var pal = CanvasPalette.For(background);
        canvas.Clear(pal.CanvasBg);
        var ppu = vp.PixelsPerUnit;
        var tx = ((display.LocalOrigin.X - vp.Center.X) * ppu) + (vp.Width / 2);
        var ty = (vp.Height / 2) - ((display.LocalOrigin.Y - vp.Center.Y) * ppu);

        // 화면에 보이는 영역(로컬 좌표). 도면 밖 항목은 그리지 않는다(컬링).
        var visible = new SKRect((float)((0 - tx) / ppu), (float)((ty - vp.Height) / ppu), (float)((vp.Width - tx) / ppu), (float)(ty / ppu));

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
        for (var pass = 0; pass < passCount; pass++)
        {
            foreach (var item in display.Items)
            {
                if (passOf(item) != pass || !item.Bounds.IntersectsWith(visible))
                {
                    continue;
                }

                // LOD: 0.5픽셀보다 작은 객체는 그리지 않는다.
                if (item.Bounds.Width < pxMin && item.Bounds.Height < pxMin)
                {
                    continue;
                }

                items++;
                var itemColor = colorOf?.Invoke(item);
                for (var i = item.First; i < item.First + item.Count; i++)
                {
                    var op = display.Ops[i];
                    if (!layerVisible(op.Layer) || !op.Bounds.IntersectsWith(visible))
                    {
                        continue;
                    }

                    var color = itemColor ?? op.Color.ToSkia(background);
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
        }

        canvas.Restore();
        return (items, ops);
    }

    /// <summary>미리보기: 표시 목록의 문자 도형만 현재 보기 위에 그린다(캔버스를 지우지 않는다, F-31 AC-217).</summary>
    public static void PaintTextOverlay(SKCanvas canvas, DisplayList display, Viewport vp, Background background)
    {
        var ppu = vp.PixelsPerUnit;
        var tx = ((display.LocalOrigin.X - vp.Center.X) * ppu) + (vp.Width / 2);
        var ty = (vp.Height / 2) - ((display.LocalOrigin.Y - vp.Center.Y) * ppu);
        using var textPaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
        canvas.Save();
        var m = SKMatrix.Identity;
        m.ScaleX = (float)ppu;
        m.ScaleY = (float)-ppu;
        m.TransX = (float)tx;
        m.TransY = (float)ty;
        canvas.Concat(ref m);
        foreach (var op in display.Ops)
        {
            if (op.Kind != OpKind.Text)
            {
                continue;
            }

            textPaint.Color = op.Color.ToSkia(background);
            textPaint.Typeface = TypefaceCache.Get(op.Family!);
            textPaint.TextSize = op.Height;
            canvas.Save();
            var tm = op.TextMatrix;
            canvas.Concat(ref tm);
            canvas.Scale(1, -1);
            canvas.DrawText(op.Text!, 0, 0, textPaint);
            canvas.Restore();
        }

        canvas.Restore();
    }
}
