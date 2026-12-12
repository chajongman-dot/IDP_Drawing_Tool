using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Model;
using static IdpDrawingTool.Core.Tests.Ents;

namespace IdpDrawingTool.Core.Tests;

/// <summary>AC-62: 정답 목록이 정해진 가상 도면 쌍의 판정이 정답과 정확히 일치한다(누락 0, 오탐 0). 가상 데이터만 쓴다.</summary>
public class GoldenCompareTests
{
    private static CompareResult Cmp(DrawingModel a, DrawingModel b) =>
        new CompareEngine().Compare(a, b, new CompareOptions(), null, CancellationToken.None);

    private static (DrawingModel A, DrawingModel B) Pair()
    {
        var blk = Blk("BLK", Ln(0x901, 0, 0, 5, 0));
        var a = Doc(
            [Ln(1, 0, 0, 10, 0), Ln(2, 0, 5, 10, 5), Ci(3, 20, 20, 10), Ln(4, 0, 9, 10, 9, "A"), Tx(5, "도면 번호 A-1", 0, 30),
             Ins(6, "BLK", 50, 50), Ln(7, 100, 100, 110, 110), Ci(8, 40, 40, 3), Ar(9, 0, 0, 5, 0, 90)],
            [blk]);
        var b = Doc(
            [Ln(1, 0, 0, 10, 0), Ln(2, 3, 5, 13, 5), Ci(3, 20, 20, 12), Ln(4, 0, 9, 10, 9, "B"), Tx(5, "도면 번호 A-2", 0, 30),
             Ins(6, "BLK", 55, 50), Ci(8, 40, 40, 3), Ar(9, 0, 0, 5, 0, 90), Ln(10, 200, 200, 210, 210)],
            [blk]);
        return (a, b);
    }

    [Fact]
    [Trait("AC", "AC-62")]
    public void AC62_GoldenPair_ResultEqualsExpectedList_NoMissingNoFalsePositive()
    {
        var (a, b) = Pair();
        var r = Cmp(a, b);

        var actual = r.Diffs
            .Select(d => (d.Kind, d.HandleA?.Value, d.HandleB?.Value, Keys: string.Join('+', d.Changes.Select(c => c.Key).OrderBy(k => k))))
            .OrderBy(x => x.Kind).ThenBy(x => x.Item2 ?? x.Item3)
            .ToList();

        var expected = new List<(DiffKind, ulong?, ulong?, string)>
        {
            (DiffKind.Deleted, 7, null, string.Empty),
            (DiffKind.Added, null, 10, string.Empty),
            (DiffKind.Changed, 2, 2, nameof(PropertyKey.Geometry)),
            (DiffKind.Changed, 3, 3, nameof(PropertyKey.Radius)),
            (DiffKind.Changed, 4, 4, nameof(PropertyKey.Layer)),
            (DiffKind.Changed, 5, 5, nameof(PropertyKey.TextContent)),
            (DiffKind.Changed, 6, 6, nameof(PropertyKey.InsertPoint)),
        }.OrderBy(x => x.Item1).ThenBy(x => x.Item2 ?? x.Item3).ToList();

        Assert.Equal(expected.Count, actual.Count);
        foreach (var (e, g) in expected.Zip(actual))
        {
            Assert.Equal(e.Item1, g.Kind);
            Assert.Equal(e.Item2, g.Item2);
            Assert.Equal(e.Item3, g.Item3);
            Assert.Equal(e.Item4, g.Keys);
        }

        Assert.Equal(new DiffCounts(Added: 1, Deleted: 1, Changed: 5, Unchanged: 3), r.Counts);
    }

    [Fact]
    [Trait("AC", "AC-62")]
    public void AC62_GoldenPair_Swapped_AddedAndDeletedInverted_ChangedSame()
    {
        var (a, b) = Pair();
        var r = Cmp(b, a);
        Assert.Equal(new DiffCounts(Added: 1, Deleted: 1, Changed: 5, Unchanged: 3), r.Counts);
        Assert.Equal(7UL, r.Diffs.Single(d => d.Kind == DiffKind.Added).HandleB!.Value.Value);
        Assert.Equal(10UL, r.Diffs.Single(d => d.Kind == DiffKind.Deleted).HandleA!.Value.Value);
    }

    [Fact]
    [Trait("AC", "AC-62")]
    public void AC62_IdenticalPair_ZeroDiffs()
    {
        var (a, _) = Pair();
        var (a2, _) = Pair();
        var r = Cmp(a, a2);
        Assert.Empty(r.Diffs);
        Assert.Empty(r.LayerDiffs);
    }
}
