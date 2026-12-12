using IdpDrawingTool.Core.Geometry;

namespace IdpDrawingTool.Desktop.Rendering;

/// <summary>
/// 비교 화면 두 캔버스의 확대·이동 동기화(architecture 5.7, AC-67, AC-106). 두 <see cref="Viewport"/>는 크기는 각자 갖되
/// 중심·배율은 항상 같다. 어느 쪽에서 바꿔도 다른 쪽이 따라가며, 커서 도면 좌표도 여기서 공유한다.
/// </summary>
public sealed class SyncedViewport
{
    private bool _syncing;

    public SyncedViewport()
    {
        A = new Viewport();
        B = new Viewport();
        A.Changed += (_, _) => Follow(A, B);
        B.Changed += (_, _) => Follow(B, A);
    }

    public Viewport A { get; }

    public Viewport B { get; }

    /// <summary>커서의 도면 좌표(두 화면 공통). 커서가 두 화면 밖이면 null.</summary>
    public Point2? Cursor { get; private set; }

    /// <summary>커서가 있는 쪽(false = A, true = B). 반대쪽에 동기화 커서를 그린다.</summary>
    public bool? CursorOnB { get; private set; }

    public event EventHandler? CursorChanged;

    public void SetCursor(Point2? world, bool onB)
    {
        Cursor = world;
        CursorOnB = world is null ? null : onB;
        CursorChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>전체 보기: 두 도면 범위를 합쳐 한 번에 맞춘다.</summary>
    public void ZoomExtents(Extents2? extents)
    {
        A.ZoomExtents(extents);
    }

    /// <summary>
    /// 선택한 차이의 경계 상자로 이동·확대(AC-70). 여백은 화면 크기의 20%(양쪽 10%), 아주 작은 객체는 화면 폭의 1/8까지만 확대한다.
    /// </summary>
    public void FocusOn(Extents2 bounds)
    {
        var width = A.Width > 0 ? A.Width : B.Width;
        var height = A.Height > 0 ? A.Height : B.Height;
        if (width <= 0 || height <= 0 || !bounds.Min.IsFinite || !bounds.Max.IsFinite)
        {
            return;
        }

        var b = bounds.Normalize();
        var w = b.Max.X - b.Min.X;
        var h = b.Max.Y - b.Min.Y;
        var center = new Point2((b.Min.X + b.Max.X) / 2, (b.Min.Y + b.Max.Y) / 2);
        var fit = Math.Min(w > 0 ? width * 0.8 / w : double.PositiveInfinity, h > 0 ? height * 0.8 / h : double.PositiveInfinity);
        var longest = Math.Max(w, h);
        var cap = longest > 0 ? (width / 8) / longest : double.PositiveInfinity;
        var ppu = Math.Min(fit, cap);
        if (double.IsInfinity(ppu))
        {
            ppu = A.PixelsPerUnit;
        }

        A.SetView(center, ppu);
    }

    private void Follow(Viewport from, Viewport to)
    {
        if (_syncing)
        {
            return;
        }

        _syncing = true;
        try
        {
            to.SetView(from.Center, from.PixelsPerUnit);
        }
        finally
        {
            _syncing = false;
        }
    }
}
