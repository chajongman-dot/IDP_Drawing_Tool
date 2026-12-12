namespace IdpDrawingTool.Core.Geometry;

/// <summary>
/// 2D 아핀 변환(도면 좌표, double). INSERT 누적 변환(AC-9)과 원점 이동(AC-13)에 쓴다.
/// x' = M11·x + M12·y + Dx, y' = M21·x + M22·y + Dy.
/// </summary>
public readonly record struct Transform2(double M11, double M12, double M21, double M22, double Dx, double Dy)
{
    public static Transform2 Identity => new(1, 0, 0, 1, 0, 0);

    public static Transform2 Translation(double dx, double dy) => new(1, 0, 0, 1, dx, dy);

    /// <summary>INSERT 변환: 블록 기준점을 원점으로 옮기고, 축척 → 회전 → 삽입점 이동 순.</summary>
    public static Transform2 ForInsert(Point2 blockBase, Point2 insert, Vector2 scale, double rotation)
    {
        var (sin, cos) = Math.SinCos(rotation);
        var linear = new Transform2(cos * scale.X, -sin * scale.Y, sin * scale.X, cos * scale.Y, 0, 0);
        var shifted = linear.Apply(new Point2(-blockBase.X, -blockBase.Y));
        return linear with { Dx = insert.X + shifted.X, Dy = insert.Y + shifted.Y };
    }

    public Point2 Apply(Point2 p) => new(M11 * p.X + M12 * p.Y + Dx, M21 * p.X + M22 * p.Y + Dy);

    public Vector2 ApplyVector(Vector2 v) => new(M11 * v.X + M12 * v.Y, M21 * v.X + M22 * v.Y);

    /// <summary>먼저 <paramref name="inner"/>, 그다음 this 를 적용하는 합성.</summary>
    public Transform2 Compose(Transform2 inner) => new(
        M11 * inner.M11 + M12 * inner.M21, M11 * inner.M12 + M12 * inner.M22,
        M21 * inner.M11 + M22 * inner.M21, M21 * inner.M12 + M22 * inner.M22,
        M11 * inner.Dx + M12 * inner.Dy + Dx, M21 * inner.Dx + M22 * inner.Dy + Dy);

    public double Determinant => M11 * M22 - M12 * M21;

    /// <summary>회전·균일 축척·(거울)만 있는 변환인가. 원·호가 원·호로 남는 조건.</summary>
    public bool IsSimilarity
    {
        get
        {
            var a = Math.Sqrt((M11 * M11) + (M21 * M21));
            var b = Math.Sqrt((M12 * M12) + (M22 * M22));
            var scale = Math.Max(a, b);
            if (scale == 0)
            {
                return false;
            }

            return Math.Abs(a - b) <= 1e-9 * scale && Math.Abs((M11 * M12) + (M21 * M22)) <= 1e-9 * scale * scale;
        }
    }

    /// <summary>역변환. 특이 행렬이면 null.</summary>
    public Transform2? Inverse()
    {
        var det = Determinant;
        if (det == 0 || !double.IsFinite(det))
        {
            return null;
        }

        var i11 = M22 / det;
        var i12 = -M12 / det;
        var i21 = -M21 / det;
        var i22 = M11 / det;
        return new Transform2(i11, i12, i21, i22, -((i11 * Dx) + (i12 * Dy)), -((i21 * Dx) + (i22 * Dy)));
    }
}

/// <summary>
/// 원점 이동(architecture 5.9, AC-13). 큰 좌표를 로컬 좌표(원점 빼기)로 바꿔 float 정밀도를 지킨다.
/// 표시는 Desktop 몫이고 Core 는 변환식만 둔다. 계산은 모두 double.
/// </summary>
public readonly record struct LocalOrigin(Point2 Origin)
{
    /// <summary>도면 범위 중심을 원점으로 삼는다. 범위가 없으면 (0,0).</summary>
    public static LocalOrigin FromExtents(Extents2? extents) =>
        extents is { } e ? new LocalOrigin(new Point2((e.Min.X + e.Max.X) / 2, (e.Min.Y + e.Max.Y) / 2)) : new LocalOrigin(new Point2(0, 0));

    public Point2 ToLocal(Point2 world) => new(world.X - Origin.X, world.Y - Origin.Y);

    public Point2 ToWorld(Point2 local) => new(local.X + Origin.X, local.Y + Origin.Y);

    /// <summary>float 로컬 좌표(표시 목록에 저장되는 값). 소수점 이하 정밀도는 float 한계를 따른다.</summary>
    public (float X, float Y) ToLocalSingle(Point2 world) => ((float)(world.X - Origin.X), (float)(world.Y - Origin.Y));
}
