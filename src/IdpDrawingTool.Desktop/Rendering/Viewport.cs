using IdpDrawingTool.Core.Geometry;

namespace IdpDrawingTool.Desktop.Rendering;

public enum ZoomOutcome { Applied, LimitIn, LimitOut }

/// <summary>구역 확대 결과(architecture 5.7.1). 한계에 닿아도 오류가 아니다.</summary>
public enum ZoomWindowResult { Applied, AppliedAtLimit, TooSmall }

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

    /// <summary>
    /// 두 모서리(도면 좌표)로 정한 구역이 화면에 꽉 차게 중심·배율을 한 번에 바꾼다(F-39, architecture 5.7.1).
    /// 가드: 화면 크기 0 이하·비유한 모서리·4픽셀 미만 → <see cref="ZoomWindowResult.TooSmall"/>(뷰 불변), 배율이 한계를 넘으면 한계까지만 적용하고 <see cref="ZoomWindowResult.AppliedAtLimit"/>.
    /// 배율은 모서리 좌표 크기가 아니라 화면 거리의 비로 정해 큰 좌표에서도 정밀도를 잃지 않는다.
    /// </summary>
    public ZoomWindowResult ZoomToWindow(Point2 corner1, Point2 corner2, double minPixels = 4)
    {
        if (!(Width > 0) || !(Height > 0) || !corner1.IsFinite || !corner2.IsFinite || !double.IsFinite(PixelsPerUnit) || !(PixelsPerUnit > 0))
        {
            return ZoomWindowResult.TooSmall;
        }

        var dx = Math.Abs(corner2.X - corner1.X) * PixelsPerUnit;
        var dy = Math.Abs(corner2.Y - corner1.Y) * PixelsPerUnit;
        if (!double.IsFinite(dx) || !double.IsFinite(dy) || dx < minPixels || dy < minPixels)
        {
            return ZoomWindowResult.TooSmall;
        }

        var target = PixelsPerUnit * Math.Min(Width / dx, Height / dy);
        if (!double.IsFinite(target) || !(target > 0))
        {
            return ZoomWindowResult.TooSmall;
        }

        var result = ZoomWindowResult.Applied;
        var scale = target;
        if (target < MinScale)
        {
            scale = MinScale;
            result = ZoomWindowResult.AppliedAtLimit;
        }
        else if (target > MaxScale)
        {
            scale = MaxScale;
            result = ZoomWindowResult.AppliedAtLimit;
        }

        // 중심은 두 값을 먼저 반으로 나눈 합(큰 좌표 합산 넘침 방지). +0.0은 -0.0을 0으로 맞춘다.
        var center = new Point2((corner1.X / 2) + (corner2.X / 2) + 0.0, (corner1.Y / 2) + (corner2.Y / 2) + 0.0);
        SetView(center, scale);
        return result;
    }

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
