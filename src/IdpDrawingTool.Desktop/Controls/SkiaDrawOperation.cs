using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Controls;

/// <summary>Avalonia 그리기 목록에 끼우는 Skia 직접 그리기(architecture 5.9). 캔버스 좌표는 DIP다.</summary>
internal sealed class SkiaDrawOperation(Rect bounds, Action<SKCanvas> draw) : ICustomDrawOperation
{
    public Rect Bounds { get; } = bounds;

    public bool HitTest(Point p) => false;

    public bool Equals(ICustomDrawOperation? other) => false;

    public void Render(ImmediateDrawingContext context)
    {
        if (context.TryGetFeature<ISkiaSharpApiLeaseFeature>() is not { } feature)
        {
            return;
        }

        using var lease = feature.Lease();
        var canvas = lease.SkCanvas;
        canvas.Save();
        canvas.ClipRect(new SKRect(0, 0, (float)Bounds.Width, (float)Bounds.Height));
        draw(canvas);
        canvas.Restore();
    }

    public void Dispose()
    {
    }
}
