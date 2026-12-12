using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Rendering;

/// <summary><see cref="ITextMetrics"/>의 Skia 구현. 글꼴 크기 = 문자 높이(도면 단위).</summary>
public sealed class SkiaTextMetrics(DrawingModel model, FontResolver fonts) : ITextMetrics
{
    public double MeasureWidth(string text, string style, double height, double widthFactor)
    {
        if (string.IsNullOrEmpty(text) || height <= 0)
        {
            return 0;
        }

        var family = fonts.Resolve(model.TextStyles.TryGetValue(style, out var s) ? s : null).Family;
        using var paint = new SKPaint { Typeface = TypefaceCache.Get(family), TextSize = (float)height, IsAntialias = true };
        return paint.MeasureText(text) * (widthFactor > 0 ? widthFactor : 1);
    }
}
