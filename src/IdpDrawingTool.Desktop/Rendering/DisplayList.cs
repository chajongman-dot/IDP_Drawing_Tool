using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Rendering;

public enum OpKind { Poly, Fill, Text }

/// <summary>원시 도형 하나. 좌표는 <see cref="DisplayList.LocalOrigin"/>을 뺀 로컬 float(AC-13).</summary>
public sealed class DisplayOp
{
    public required OpKind Kind { get; init; }

    /// <summary>Poly: 꼭짓점(닫힌 도형이면 첫 점을 끝에 한 번 더 둔다). Fill: 모든 루프를 이어 붙인 점.</summary>
    public SKPoint[] Points { get; init; } = [];

    public int[] LoopLengths { get; init; } = [];

    public required ResolvedColor Color { get; init; }

    /// <summary>화면 표시 여부를 가르는 레이어(블록 안 "0" 레이어는 삽입한 쪽을 따른다).</summary>
    public required string Layer { get; init; }

    public string? Text { get; init; }

    public string? Family { get; init; }

    public float Height { get; init; }

    /// <summary>글자 공간(기준선 왼쪽 아래 = 원점, 단위 = 글자 높이 1.0의 도면 단위) → 로컬 좌표.</summary>
    public SKMatrix TextMatrix { get; init; } = SKMatrix.Identity;

    public SKRect Bounds { get; init; }
}

public sealed record DisplayItem(Handle Handle, string Layer, int First, int Count, SKRect Bounds);

/// <summary>화면에 그릴 원시 도형 모음(architecture 5.7). 선종류는 모두 실선, 선 굵기는 1픽셀(헤어라인)이다.</summary>
public sealed class DisplayList
{
    public static DisplayList Empty { get; } = new(new Point2(0, 0), [], [], null);

    public DisplayList(Point2 localOrigin, DisplayItem[] items, DisplayOp[] ops, Extents2? extents)
    {
        LocalOrigin = localOrigin;
        Items = items;
        Ops = ops;
        Extents = extents;
        Index = new Dictionary<Handle, int>(items.Length);
        for (var i = 0; i < items.Length; i++)
        {
            Index[items[i].Handle] = i;
        }
    }

    public Point2 LocalOrigin { get; }

    public DisplayItem[] Items { get; }

    public DisplayOp[] Ops { get; }

    /// <summary>모든 표시 객체의 도면 좌표 범위(전체 보기용). 표시할 것이 없으면 null.</summary>
    public Extents2? Extents { get; }

    public Dictionary<Handle, int> Index { get; }

    public int ItemCount => Items.Length;
}
