using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Tests;

public class HandleTests
{
    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_NewTempId_HasTopBitSet_AndRealHandlesDoNot()
    {
        var (s, _) = TestData.Open();
        Assert.True(s.NewTempId().IsTemporary);
        Assert.False(new Handle(0x1F).IsTemporary);
        Assert.False(new Handle(ulong.MaxValue >> 1).IsTemporary);
        Assert.True(new Handle(1UL << 63).IsTemporary);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_NewTempId_NoDuplicatesAcrossManyIds_AndAcrossSessions()
    {
        var (s, _) = TestData.Open();
        var ids = Enumerable.Range(0, 10_000).Select(_ => s.NewTempId()).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(ids, i => Assert.True(i.IsTemporary));
        Assert.Equal(new Handle(Handle.TemporaryBit | 1), TestData.Open().Session.NewTempId());
    }

    [Theory]
    [Trait("AC", "AC-91")]
    [InlineData(0UL)]
    [InlineData(1UL << 63)]
    public void AC91_Temporary_RejectsZeroAndTopBitSequence(ulong sequence) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Handle.Temporary(sequence));

    [Theory]
    [Trait("AC", "AC-91")]
    [InlineData("1F", 0x1FUL, true)]
    [InlineData("ff", 0xFFUL, true)]
    [InlineData("", 0UL, false)]
    [InlineData("zz", 0UL, false)]
    [InlineData(null, 0UL, false)]
    public void AC91_HandleTryParse_HexString(string? text, ulong expected, bool ok)
    {
        Assert.Equal(ok, Handle.TryParse(text, out var h));
        Assert.Equal(expected, h.Value);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_Handle_ToString_IsUpperHex() => Assert.Equal("1F", new Handle(0x1F).ToString());
}
