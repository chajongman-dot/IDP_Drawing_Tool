using IdpDrawingTool.Core.Geometry;

namespace IdpDrawingTool.Desktop.Rendering;

public enum ZoomOutcome { Applied, LimitIn, LimitOut }

/// <summary>
/// 화면 변환(architecture 5.7). 모든 값은 double, 화면 좌표는 DIP이고 y는 아래로 늘어난다.
/// 확대 범위는 1e-6 ~ 1e6 픽셀/도면 단위(5.9).
/// </summary>
public sealed class Viewport
{
    public const double MinScale = 1e-6;
    public const double MaxScale = 1e6;

    public Point2 Center { get; private set; }

    public double PixelsPerUnit { get; private set; } = 1;

    public double Width { get; private set; }

    public double Height { get; private set; }

    public event EventHandler? Changed;

    public void SetSize(double width, double height)
    {
        if (width == Width && height == Height)
        {
            return;
        }

        Width = width;
        Height = height;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public (double X, double Y) ToScreen(Point2 w) =>
        (((w.X - Center.X) * PixelsPerUnit) + (Width / 2), (Height / 2) - ((w.Y - Center.Y) * PixelsPerUnit));

    public Point2 ToWorld(double sx, double sy) =>
        new(Center.X + ((sx - (Width / 2)) / PixelsPerUnit), Center.Y - ((sy - (Height / 2)) / PixelsPerUnit));

    /// <summary>중심·배율을 직접 정한다(두 화면 동기화, <see cref="SyncedViewport"/>).</summary>
    public void SetView(Point2 center, double pixelsPerUnit)
    {
        var ppu = Math.Clamp(pixelsPerUnit, MinScale, MaxScale);
        if (center == Center && ppu == PixelsPerUnit)
        {
            return;
        }

        Center = center;
        PixelsPerUnit = ppu;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>화면 점 아래의 도면 좌표를 고정한 채 확대·축소한다(AC-15).</summary>
    public ZoomOutcome ZoomAt(double sx, double sy, double factor)
    {
        var target = PixelsPerUnit * factor;
        var clamped = Math.Clamp(target, MinScale, MaxScale);
        if (clamped == PixelsPerUnit)
        {
            return factor > 1 ? ZoomOutcome.LimitIn : ZoomOutcome.LimitOut;
        }

        var anchor = ToWorld(sx, sy);
        PixelsPerUnit = clamped;
        Center = new Point2(anchor.X - ((sx - (Width / 2)) / PixelsPerUnit), anchor.Y + ((sy - (Height / 2)) / PixelsPerUnit));
        Changed?.Invoke(this, EventArgs.Empty);
        return ZoomOutcome.Applied;
    }

    /// <summary>화면 가운데 기준 확대·축소(Ctrl+=, Ctrl+-).</summary>
    public ZoomOutcome ZoomCenter(double factor) => ZoomAt(Width / 2, Height / 2, factor);

    /// <summary>화면 이동: 드래그한 방향으로 도면이 따라온다(AC-16).</summary>
    public void Pan(double dxScreen, double dyScreen)
    {
        Center = new Point2(Center.X - (dxScreen / PixelsPerUnit), Center.Y + (dyScreen / PixelsPerUnit));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>범위가 화면에 꽉 차게(여백 5%). 범위가 없거나 한 점이면 NaN 없이 기본 배율(AC-17).</summary>
    public void ZoomExtents(Extents2? extents, double margin = 0.05)
    {
        if (extents is not { } e || !e.Min.IsFinite || !e.Max.IsFinite || Width <= 0 || Height <= 0)
        {
            Center = default;
            PixelsPerUnit = 1;
        }
        else
        {
            var w = e.Max.X - e.Min.X;
            var h = e.Max.Y - e.Min.Y;
            Center = new Point2((e.Min.X + e.Max.X) / 2, (e.Min.Y + e.Max.Y) / 2);
            var usableW = Width * (1 - (2 * margin));
            var usableH = Height * (1 - (2 * margin));
            var scale = Math.Min(w > 0 ? usableW / w : double.PositiveInfinity, h > 0 ? usableH / h : double.PositiveInfinity);
            PixelsPerUnit = double.IsInfinity(scale) ? 1 : Math.Clamp(scale, MinScale, MaxScale);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>화면 허용 거리(DIP)를 도면 단위로(선택 5, 스냅 10).</summary>
    public double ToWorldLength(double dip) => dip / PixelsPerUnit;
}
