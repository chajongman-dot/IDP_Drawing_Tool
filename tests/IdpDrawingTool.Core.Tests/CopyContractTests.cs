using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using static IdpDrawingTool.Core.Tests.Ents;

namespace IdpDrawingTool.Core.Tests;

public class CopyContractTests
{
    private static DimensionEntity Dim(ulong h) =>
        new(H(h), "0", CadColor.ByLayer, "ByLayer", "Aligned", [new Point2(0, 0), new Point2(10, 0)], 10, null, "*D1", Vector2.Zero);

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_CopySources_RecordOriginalHandle_UndoRemovesRedoRestores()
    {
        var m = Doc(Ln(1, 0, 0, 1, 1), Ci(2, 5, 5, 1));
        var s = new EditSession(m);
        var copy = new CopyCommand(s, [H(1), H(2)], new Vector2(3, 3));
        Assert.True(s.Stack.Execute(copy).IsSuccess);
        Assert.Equal(2, s.CopySources.Count);
        foreach (var c in copy.Copies)
        {
            Assert.True(c.Handle.IsTemporary);
            Assert.Contains(s.CopySources[c.Handle], new[] { H(1), H(2) });
        }

        Assert.Equal(H(1), s.CopySources[copy.Copies[0].Handle]);
        Assert.Equal(H(2), s.CopySources[copy.Copies[1].Handle]);
        s.Stack.Undo();
        Assert.Empty(s.CopySources);
        s.Stack.Redo();
        Assert.Equal(2, s.CopySources.Count);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_CopySources_ClearedWhenHandlesConfirmed_AndSourceRemapped()
    {
        var m = Doc(Ln(1, 0, 0, 1, 1));
        var s = new EditSession(m);
        var first = new CopyCommand(s, [H(1)], new Vector2(1, 0));
        s.Stack.Execute(first);
        var second = new CopyCommand(s, [first.Copies[0].Handle], new Vector2(1, 0)); // 저장 전 사본의 사본
        s.Stack.Execute(second);
        var firstTemp = first.Copies[0].Handle;
        var secondTemp = second.Copies[0].Handle;
        Assert.Equal(firstTemp, s.CopySources[secondTemp]);

        s.ApplyHandleRemap(new Dictionary<Handle, Handle> { [firstTemp] = H(0x50) });

        Assert.False(s.CopySources.ContainsKey(firstTemp));
        Assert.Equal(H(0x50), s.CopySources[secondTemp]);
        s.ApplyHandleRemap(new Dictionary<Handle, Handle> { [secondTemp] = H(0x51) });
        Assert.Empty(s.CopySources);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_CopyOfDimension_KeepsBlockAndAccumulatesOffset_DisplayFollowsOffset()
    {
        var block = Blk("*D1", Ln(100, 0, 0, 10, 0));
        var m = Doc([Dim(1)], [block], null);
        var s = new EditSession(m);
        var copy = new CopyCommand(s, [H(1)], new Vector2(5, 7));
        s.Stack.Execute(copy);
        var c = (DimensionEntity)copy.Copies[0];
        Assert.Equal("*D1", c.BlockName);
        Assert.Equal(new Vector2(5, 7), c.BlockOffset);
        // 표시·선택은 오프셋 기준: 사본의 도형은 (5,7)-(15,7)
        var t = new HitTester(m);
        Assert.Equal(c.Handle, t.Pick(new Point2(10, 7), 0.1, VisibilityFilter.ForSelection(m)));
        Assert.Equal(H(1), t.Pick(new Point2(5, 0), 0.1, VisibilityFilter.ForSelection(m)));
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_ApplyDimensionBlocks_ReplacesNameResetsOffset_UpdatesModelBlocksAndCommand()
    {
        var m = Doc([Dim(1)], [Blk("*D1", Ln(100, 0, 0, 10, 0))], null);
        var s = new EditSession(m);
        var copy = new CopyCommand(s, [H(1)], new Vector2(5, 7));
        s.Stack.Execute(copy);
        var temp = copy.Copies[0].Handle;
        var newBlock = Blk("*D2", Ln(200, 5, 7, 15, 7));

        s.ApplyDimensionBlocks(new Dictionary<Handle, DimensionBlockInfo> { [temp] = new(newBlock) });
        s.ApplyHandleRemap(new Dictionary<Handle, Handle> { [temp] = H(0x60) });

        var saved = (DimensionEntity)m.Find(H(0x60))!;
        Assert.Equal("*D2", saved.BlockName);
        Assert.Equal(Vector2.Zero, saved.BlockOffset);
        Assert.Equal(newBlock, m.Blocks["*D2"]);
        Assert.Equal("*D1", ((DimensionEntity)m.Find(H(1))!).BlockName); // 원본은 그대로
        Assert.Equal(H(0x60), new HitTester(m).Pick(new Point2(10, 7), 0.1, VisibilityFilter.ForSelection(m)));

        // Undo → Redo 해도 사본은 새 블록 이름을 유지(저장 뒤 상태)
        s.Stack.Undo();
        s.Stack.Redo();
        var again = (DimensionEntity)m.Find(H(0x60))!;
        Assert.Equal("*D2", again.BlockName);
        Assert.Equal(Vector2.Zero, again.BlockOffset);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_ApplyDimensionBlocks_UnknownHandleOrNonDimension_Ignored()
    {
        var m = Doc(Ln(1, 0, 0, 1, 1));
        var s = new EditSession(m);
        s.ApplyDimensionBlocks(new Dictionary<Handle, DimensionBlockInfo> { [H(1)] = new(Blk("*D9")), [H(99)] = new(Blk("*D8")) });
        Assert.IsType<LineEntity>(m.Find(H(1)));
        Assert.False(s.IsDirty);
    }
}
