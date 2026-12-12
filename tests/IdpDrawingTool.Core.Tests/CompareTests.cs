using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using static IdpDrawingTool.Core.Tests.Ents;

namespace IdpDrawingTool.Core.Tests;

public class CompareTests
{
    private static CompareResult Cmp(DrawingModel a, DrawingModel b, CompareOptions? o = null) =>
        new CompareEngine().Compare(a, b, o ?? new CompareOptions(), null, CancellationToken.None);

    private static IReadOnlySet<string> Ex(params string[] names) => new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);

    [Fact]
    [Trait("AC", "AC-55")]
    public void AC55_Classify_AddedDeletedChangedUnchanged()
    {
        var a = Doc(Ln(1, 0, 0, 10, 0), Ln(2, 0, 5, 10, 5), Ln(3, 0, 9, 10, 9));
        var b = Doc(Ln(1, 0, 0, 10, 0), Ln(2, 0, 5, 12, 5), Ln(4, 50, 50, 60, 60));
        var r = Cmp(a, b);

        Assert.Equal(new DiffCounts(Added: 1, Deleted: 1, Changed: 1, Unchanged: 1), r.Counts);
        Assert.Equal([DiffKind.Deleted, DiffKind.Added, DiffKind.Changed], r.Diffs.Select(d => d.Kind));
        Assert.Equal(DiffKind.Unchanged, r.StatusA[H(1)]);
        Assert.Equal(DiffKind.Changed, r.StatusB[H(2)]);
        Assert.Equal(DiffKind.Deleted, r.StatusA[H(3)]);
        Assert.Equal(DiffKind.Added, r.StatusB[H(4)]);
        Assert.True(r.PaperSpaceIgnored);
    }

    [Fact]
    [Trait("AC", "AC-55")]
    public void AC55_EmptyDrawings_ZeroDiffs_OneSideEmpty_AllAddedOrDeleted()
    {
        Assert.Empty(Cmp(Doc(), Doc()).Diffs);
        var onlyB = Cmp(Doc(), Doc(Ln(1, 0, 0, 1, 1), Ci(2, 0, 0, 1)));
        Assert.Equal(2, onlyB.Counts.Added);
        var onlyA = Cmp(Doc(Ln(1, 0, 0, 1, 1)), Doc());
        Assert.Equal(1, onlyA.Counts.Deleted);
    }

    [Fact]
    [Trait("AC", "AC-56")]
    public void AC56_SameHandleSameKind_Matched()
    {
        var r = Cmp(Doc(Ln(1, 0, 0, 10, 0)), Doc(Ln(1, 100, 100, 110, 100)));
        Assert.Equal(1, r.Counts.Changed);
        Assert.Equal(H(1), r.Matches.AToB[H(1)]);
        Assert.Equal(H(1), r.Matches.BToA[H(1)]);
    }

    [Fact]
    [Trait("AC", "AC-56")]
    public void AC56_SameHandleDifferentKind_NotMatched_DeletedAndAdded()
    {
        var r = Cmp(Doc(Ln(1, 0, 0, 10, 0)), Doc(Ci(1, 100, 100, 5)));
        Assert.Equal(new DiffCounts(1, 1, 0, 0), r.Counts);
        Assert.Equal(0, r.Matches.Count);
    }

    [Fact]
    [Trait("AC", "AC-56")]
    public void AC56_HandleChangedIdenticalCopy_GeometryFallbackUnchanged()
    {
        var r = Cmp(Doc(Ln(1, 0, 0, 10, 0), Ci(2, 5, 5, 3)), Doc(Ln(0x51, 0, 0, 10, 0), Ci(0x52, 5, 5, 3)));
        Assert.Empty(r.Diffs);
        Assert.Equal(2, r.Counts.Unchanged);
        Assert.Equal(H(0x51), r.Matches.AToB[H(1)]);
    }

    [Fact]
    [Trait("AC", "AC-56")]
    public void AC56_GeometryFallback_NeverProducesChanged()
    {
        // 핸들이 다르고 기하가 조금 다르면 변경이 아니라 삭제+추가
        var r = Cmp(Doc(Ln(1, 0, 0, 10, 0)), Doc(Ln(0x51, 0, 0, 10.5, 0)));
        Assert.Equal(new DiffCounts(1, 1, 0, 0), r.Counts);
    }

    [Fact]
    [Trait("AC", "AC-56")]
    public void AC56_GeometryFallback_DifferentLayer_NotMatched()
    {
        var r = Cmp(Doc(Ln(1, 0, 0, 10, 0, "A")), Doc(Ln(0x51, 0, 0, 10, 0, "B")));
        Assert.Equal(new DiffCounts(1, 1, 0, 0), r.Counts);
    }

    [Fact]
    [Trait("AC", "AC-56")]
    public void AC56_GeometryFallback_Duplicates_OneToOneByHandleOrder()
    {
        // A 에 같은 선 3개, B 에 같은 선 2개(핸들 모두 다름) → 2쌍 대응, A 의 가장 큰 핸들이 삭제
        var a = Doc(Ln(3, 0, 0, 1, 0), Ln(1, 0, 0, 1, 0), Ln(2, 0, 0, 1, 0));
        var b = Doc(Ln(0x20, 0, 0, 1, 0), Ln(0x10, 0, 0, 1, 0));
        var r = Cmp(a, b);
        Assert.Equal(new DiffCounts(0, 1, 0, 2), r.Counts);
        Assert.Equal(H(0x10), r.Matches.AToB[H(1)]);
        Assert.Equal(H(0x20), r.Matches.AToB[H(2)]);
        Assert.Equal(H(3), r.Diffs.Single().HandleA);
    }

    [Fact]
    [Trait("AC", "AC-56")]
    public void AC56_HandleCollision_KindMismatchEntityStillFindsGeometricTwin()
    {
        // B 의 핸들 1 은 원(종류 다름). A 의 선(핸들 1)은 B 의 같은 선(핸들 9)과 기하로 대응된다.
        var a = Doc(Ln(1, 0, 0, 10, 0));
        var b = Doc(Ci(1, 100, 100, 5), Ln(9, 0, 0, 10, 0));
        var r = Cmp(a, b);
        Assert.Equal(new DiffCounts(1, 0, 0, 1), r.Counts);
        Assert.Equal(H(9), r.Matches.AToB[H(1)]);
    }

    [Fact]
    [Trait("AC", "AC-56")]
    public void AC56_GeometryFallback_ToleranceBucketBoundary_StillMatches()
    {
        // 버킷 칸 경계를 가로지르는 허용 오차 이내의 쌍
        var o = new CompareOptions { Tolerance = 0.5 };
        var r = Cmp(Doc(Ci(1, 0.999, 0, 1)), Doc(Ci(7, 1.001, 0, 1)), o);
        Assert.Equal(1, r.Counts.Unchanged);
    }

    public static TheoryData<string, Func<Entity>, Func<Entity>, PropertyKey> EachProperty => new()
    {
        { "geometry", () => Ln(1, 0, 0, 10, 0), () => Ln(1, 0, 0, 11, 0), PropertyKey.Geometry },
        { "radius", () => Ci(1, 0, 0, 5), () => Ci(1, 0, 0, 6), PropertyKey.Radius },
        { "layer", () => Ln(1, 0, 0, 10, 0, "A"), () => Ln(1, 0, 0, 10, 0, "B"), PropertyKey.Layer },
        { "color", () => Ln(1, 0, 0, 10, 0), () => Ln(1, 0, 0, 10, 0) with { Color = CadColor.FromAci(1) }, PropertyKey.Color },
        { "linetype", () => Ln(1, 0, 0, 10, 0), () => Ln(1, 0, 0, 10, 0) with { Linetype = "DASHED" }, PropertyKey.Linetype },
        { "text", () => Tx(1, "가나", 0, 0), () => Tx(1, "가나다", 0, 0), PropertyKey.TextContent },
        { "textheight", () => Tx(1, "t", 0, 0), () => Tx(1, "t", 0, 0, height: 3), PropertyKey.TextHeight },
        { "blockname", () => Ins(1, "A", 0, 0), () => Ins(1, "B", 0, 0), PropertyKey.BlockName },
        { "insertpoint", () => Ins(1, "A", 0, 0), () => Ins(1, "A", 5, 0), PropertyKey.InsertPoint },
        { "scale", () => Ins(1, "A", 0, 0), () => Ins(1, "A", 0, 0, sx: 2), PropertyKey.Scale },
        { "rotation", () => Ins(1, "A", 0, 0), () => Ins(1, "A", 0, 0, rotDeg: 30), PropertyKey.Rotation },
        {
            "attribute",
            () => Ins(1, "A", 0, 0, attrs: new AttributeRef("T", "v1", Tx(0x70, "v1", 0, 0))),
            () => Ins(1, "A", 0, 0, attrs: new AttributeRef("T", "v2", Tx(0x70, "v2", 0, 0))),
            PropertyKey.AttributeValue
        },
    };

    [Theory]
    [MemberData(nameof(EachProperty))]
    [Trait("AC", "AC-57")]
    public void AC57_EachProperty_ChangeRecordedWithKey(string name, Func<Entity> before, Func<Entity> after, PropertyKey key)
    {
        _ = name;
        var blocks = new[] { Blk("A"), Blk("B") };
        var r = Cmp(Doc([before()], blocks, null), Doc([after()], blocks, null));
        var diff = Assert.Single(r.Diffs);
        Assert.Equal(DiffKind.Changed, diff.Kind);
        Assert.Contains(diff.Changes, c => c.Key == key);
        Assert.NotNull(diff.BoundsA);
        Assert.NotNull(diff.BoundsB);
    }

    [Fact]
    [Trait("AC", "AC-57")]
    public void AC57_MultipleChanges_AllRecorded_BeforeAfterValues()
    {
        var a = Ci(1, 0, 0, 5, "A") with { Color = CadColor.FromAci(1) };
        var b = Ci(1, 0, 0, 6, "B") with { Color = CadColor.FromAci(3) };
        var d = Assert.Single(Cmp(Doc(a), Doc(b)).Diffs);
        Assert.Equal([PropertyKey.Layer, PropertyKey.Color, PropertyKey.Radius], d.Changes.Select(c => c.Key));
        Assert.Equal(("5", "6"), (d.Changes[2].Before, d.Changes[2].After));
        Assert.Equal(("A", "B"), (d.Changes[0].Before, d.Changes[0].After));
        Assert.Equal("B", d.Layer);
    }

    [Fact]
    [Trait("AC", "AC-57")]
    public void AC57_OtherKinds_PolylineEllipseSplineHatchDimensionMTextUnsupported_DetectChanges()
    {
        static SplineEntity Sp(double x) => new(H(4), "0", CadColor.ByLayer, "ByLayer", 2, [new Point2(0, 0), new Point2(x, 5), new Point2(10, 0)], [0, 0, 0, 1, 1, 1], null, null, false);
        static HatchEntity Ht(double x) => new(H(5), "0", CadColor.ByLayer, "ByLayer", "SOLID", true, [[new Point2(0, 0), new Point2(x, 0), new Point2(x, 5)]]);
        static DimensionEntity Dm(double m) => new(H(6), "0", CadColor.ByLayer, "ByLayer", "DimensionLinear", [new Point2(0, 0), new Point2(10, 0)], m, null, "*D1", new Vector2(0, 0));
        static MTextEntity Mt(string t) => new(H(7), "0", CadColor.ByLayer, "ByLayer", t, new Point2(1, 1), 3, 20, 0, 1, "Standard");
        static UnsupportedEntity Un(double x) => new(H(8), "0", CadColor.ByLayer, "ByLayer", "Solid3d", new Extents2(new Point2(0, 0), new Point2(x, 1)));

        var a = Doc(Pl(1, false, "0", (0, 0, 0), (10, 0, 0)), El(2, 0, 0, 10, 0.5, 0, Math.PI), Sp(5), Ht(10), Dm(10), Mt("a"), Un(1));
        var b = Doc(Pl(1, false, "0", (0, 0, 0), (10, 1, 0)), El(2, 0, 0, 10, 0.6, 0, Math.PI), Sp(6), Ht(11), Dm(11), Mt("b"), Un(2));
        var r = Cmp(a, b);
        Assert.Equal(7, r.Counts.Changed);
        Assert.Equal(0, r.Counts.Added + r.Counts.Deleted);

        var same = Cmp(a, Doc(Pl(1, false, "0", (0, 0, 0), (10, 0, 0)), El(2, 0, 0, 10, 0.5, 0, Math.PI), Sp(5), Ht(10), Dm(10), Mt("a"), Un(1)));
        Assert.Empty(same.Diffs);
    }

    [Fact]
    [Trait("AC", "AC-58")]
    public void AC58_DiffBelowTolerance_Same_EqualBoundary_Same_AboveChanged()
    {
        Assert.Empty(Cmp(Doc(Ci(1, 5, 5, 1)), Doc(Ci(1, 5.0009, 5, 1))).Diffs);
        Assert.Empty(Cmp(Doc(Ci(1, 5, 5, 1)), Doc(Ci(1, 5.001, 5, 1))).Diffs); // 같음(경계) + 부동소수 잡음 허용
        Assert.Single(Cmp(Doc(Ci(1, 5, 5, 1)), Doc(Ci(1, 5.0011, 5, 1))).Diffs);
        Assert.Empty(Cmp(Doc(Ci(1, 1e6, 1e6, 1)), Doc(Ci(1, 1e6 + 0.001, 1e6, 1))).Diffs);
    }

    [Fact]
    [Trait("AC", "AC-58")]
    public void AC58_ArcAngle_ComparedViaEndpoints()
    {
        // 반지름 1000 에서 각도 차이 5e-7 rad → 끝점 차이 5e-4 (< 0.001) 같음, 2e-6 rad → 2e-3 변경
        var a = Doc(Ar(1, 0, 0, 1000, 0, 90));
        var same = Doc(new ArcEntity(H(1), "0", CadColor.ByLayer, "ByLayer", new Point2(0, 0), 1000, 5e-7, Math.PI / 2));
        var diff = Doc(new ArcEntity(H(1), "0", CadColor.ByLayer, "ByLayer", new Point2(0, 0), 1000, 2e-6, Math.PI / 2));
        Assert.Empty(Cmp(a, same).Diffs);
        Assert.Single(Cmp(a, diff).Diffs);
        // 반지름 1 이면 같은 각도 차이도 같음
        Assert.Empty(Cmp(Doc(Ar(1, 0, 0, 1, 0, 90)), Doc(new ArcEntity(H(1), "0", CadColor.ByLayer, "ByLayer", new Point2(0, 0), 1, 2e-6, Math.PI / 2))).Diffs);
    }

    [Fact]
    [Trait("AC", "AC-58")]
    public void AC58_TextRotation_AndPolylineBulge_ViaPoints()
    {
        Assert.Single(Cmp(Doc(Tx(1, "a", 0, 0, rot: 0)), Doc(Tx(1, "a", 0, 0, rot: 0.1))).Diffs);
        Assert.Empty(Cmp(Doc(Tx(1, "a", 0, 0, rot: 0)), Doc(Tx(1, "a", 0, 0, rot: 1e-6))).Diffs);
        Assert.Single(Cmp(Doc(Pl(1, false, "0", (0, 0, 0.5), (10, 0, 0))), Doc(Pl(1, false, "0", (0, 0, -0.5), (10, 0, 0)))).Diffs);
        Assert.Empty(Cmp(Doc(Pl(1, false, "0", (0, 0, 0.5), (10, 0, 0))), Doc(Pl(1, false, "0", (0, 0, 0.5), (10, 0, 0)))).Diffs);
    }

    [Fact]
    [Trait("AC", "AC-59")]
    public void AC59_DrawOrderOnly_ZeroDiffs()
    {
        var a = Doc(Ln(1, 0, 0, 1, 1), Ci(2, 5, 5, 1), Ln(3, 7, 7, 8, 8));
        var b = Doc(Ln(3, 7, 7, 8, 8), Ln(1, 0, 0, 1, 1), Ci(2, 5, 5, 1));
        Assert.Empty(Cmp(a, b).Diffs);
        Assert.Equal(3, Cmp(a, b).Counts.Unchanged);
    }

    [Fact]
    [Trait("AC", "AC-60")]
    public void AC60_PaperSpaceEntities_NotCompared_FlagSet()
    {
        var header = Doc().Header;
        var paperA = new Layout("Layout1", 1, new EntityCollection([Ln(0x80, 0, 0, 1, 1)]));
        var a = new DrawingModel(header, [Lay("0")], [Ln(1, 0, 0, 1, 1)], null, [paperA]);
        var b = new DrawingModel(header, [Lay("0")], [Ln(1, 0, 0, 1, 1)]);
        var r = Cmp(a, b);
        Assert.Empty(r.Diffs);
        Assert.True(r.PaperSpaceIgnored);
    }

    [Fact]
    [Trait("AC", "AC-61")]
    public void AC61_BlockDefinitionChanged_InsertChanged_WithBlockDefinitionKey()
    {
        var a = Doc([Ins(1, "BLK", 0, 0), Ins(2, "OTHER", 50, 0)], [Blk("BLK", Ln(100, 0, 0, 5, 0)), Blk("OTHER", Ln(200, 0, 0, 5, 0))], null);
        var b = Doc([Ins(1, "BLK", 0, 0), Ins(2, "OTHER", 50, 0)], [Blk("BLK", Ln(100, 0, 0, 6, 0)), Blk("OTHER", Ln(200, 0, 0, 5, 0))], null);
        var r = Cmp(a, b);
        var d = Assert.Single(r.Diffs);
        Assert.Equal(H(1), d.HandleA);
        Assert.Equal([PropertyKey.BlockDefinition], d.Changes.Select(c => c.Key));
        Assert.Equal("블록 정의 변경", new KoreanDiffTextFormatter().Summarize(d.Changes, false));
    }

    [Fact]
    [Trait("AC", "AC-61")]
    public void AC61_NestedBlockChanged_PropagatesToOuterInsert()
    {
        BlockDefinition[] Blocks(double len) =>
        [
            Blk("INNER", Ln(100, 0, 0, len, 0)),
            Blk("OUTER", Ins(200, "INNER", 0, 0)),
        ];
        var r = Cmp(Doc([Ins(1, "OUTER", 0, 0)], Blocks(5), null), Doc([Ins(1, "OUTER", 0, 0)], Blocks(6), null));
        Assert.Contains(Assert.Single(r.Diffs).Changes, c => c.Key == PropertyKey.BlockDefinition);
    }

    [Fact]
    [Trait("AC", "AC-61")]
    public void AC61_AnonymousDimensionBlock_NotPropagated_AndSameBlocksNoChange_CycleSafe()
    {
        var dimA = new DimensionEntity(H(1), "0", CadColor.ByLayer, "ByLayer", "Aligned", [new Point2(0, 0), new Point2(10, 0)], 10, null, "*D1", new Vector2(0, 0));
        var a = Doc([dimA, Ins(2, "*D1", 0, 0), Ins(3, "CYC", 0, 0)], [Blk("*D1", Ln(100, 0, 0, 5, 0)), Blk("CYC", Ins(300, "CYC", 0, 0))], null);
        var b = Doc([dimA, Ins(2, "*D1", 0, 0), Ins(3, "CYC", 0, 0)], [Blk("*D1", Ln(100, 0, 0, 9, 0)), Blk("CYC", Ins(300, "CYC", 0, 0))], null);
        Assert.Empty(Cmp(a, b).Diffs); // *D 블록 내용이 달라도 전파하지 않는다. 순환 블록도 종료한다.
    }

    [Fact]
    [Trait("AC", "AC-61")]
    public void AC61_BlockOnlyInOneSide_NoPropagation_BasePointChange_Propagates()
    {
        var withBase = new BlockDefinition("BLK", new Point2(1, 0), false, false, null, new EntityCollection([Ln(100, 0, 0, 5, 0)]), H(0x910));
        var r = Cmp(Doc([Ins(1, "BLK", 0, 0)], [Blk("BLK", Ln(100, 0, 0, 5, 0))], null), Doc([Ins(1, "BLK", 0, 0)], [withBase], null));
        Assert.Contains(Assert.Single(r.Diffs).Changes, c => c.Key == PropertyKey.BlockDefinition);
        var oneSide = Cmp(Doc([Ins(1, "BLK", 0, 0)], [Blk("BLK", Ln(100, 0, 0, 5, 0))], null), Doc([Ins(1, "BLK", 0, 0)], null, null));
        Assert.Empty(oneSide.Diffs);
    }

    [Fact]
    [Trait("AC", "AC-73")]
    public void AC73_Moved0_01_Tolerance0_001_Changed_Tolerance0_1_Unchanged()
    {
        var a = Doc(Ci(1, 0, 0, 5));
        var b = Doc(Ci(1, 0.01, 0, 5));
        Assert.Single(Cmp(a, b, new CompareOptions { Tolerance = 0.001 }).Diffs);
        Assert.Empty(Cmp(a, b, new CompareOptions { Tolerance = 0.1 }).Diffs);
        Assert.Empty(Cmp(a, b, new CompareOptions { Tolerance = 1000 }).Diffs);
    }

    [Theory]
    [Trait("AC", "AC-73")]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1000.0001)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public async Task AC73_InvalidTolerance_Rejected(double tol)
    {
        var o = new CompareOptions { Tolerance = tol };
        Assert.False(o.IsToleranceValid);
        Assert.Throws<ArgumentOutOfRangeException>(() => new CompareEngine().Compare(Doc(), Doc(), o, null, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => new CompareEngine().CompareAsync(Doc(), Doc(), o, null, CancellationToken.None));
    }

    [Fact]
    [Trait("AC", "AC-74")]
    public void AC74_ExcludedLayer_RemovedFromResultsAndCounts()
    {
        var a = Doc(Ln(1, 0, 0, 1, 1, "A"), Ln(2, 0, 0, 1, 1, "B"), Ln(3, 0, 0, 1, 1, "A"));
        var b = Doc(Ln(1, 0, 0, 1, 1, "A"), Ln(2, 5, 5, 9, 9, "B"), Ln(4, 7, 7, 8, 8, "A"));
        var r = Cmp(a, b, new CompareOptions { ExcludedLayers = Ex("B") });
        Assert.Equal(new DiffCounts(1, 1, 0, 1), r.Counts);
        Assert.DoesNotContain(r.Diffs, d => d.Layer == "B");
        Assert.False(r.StatusB.ContainsKey(H(2)));
    }

    [Fact]
    [Trait("AC", "AC-74")]
    public void AC74_ExcludedOnEitherSide_Removed()
    {
        // 같은 핸들·종류로 대응되는데 A 쪽 레이어만 제외 목록에 있다 → 결과에서 뺀다 [가정]
        var r = Cmp(Doc(Ln(1, 0, 0, 1, 1, "A")), Doc(Ln(1, 0, 0, 1, 1, "B")), new CompareOptions { ExcludedLayers = Ex("A") });
        Assert.Empty(r.Diffs);
        Assert.Equal(new DiffCounts(0, 0, 0, 0), r.Counts);
        var rb = Cmp(Doc(Ln(1, 0, 0, 1, 1, "A")), Doc(Ln(1, 0, 0, 1, 1, "B")), new CompareOptions { ExcludedLayers = Ex("B") });
        Assert.Empty(rb.Diffs);
    }

    [Fact]
    [Trait("AC", "AC-74")]
    public void AC74_ExcludedLayer_CaseInsensitive_AlsoLayerDiffsAndBlockInternals()
    {
        var a = Doc([Ln(1, 0, 0, 1, 1, "Wall"), Ins(2, "BLK", 0, 0)], [Blk("BLK", Ln(100, 0, 0, 5, 0, "wall"))], [Lay("0"), Lay("Wall")]);
        var b = Doc([Ln(1, 5, 5, 9, 9, "WALL"), Ins(2, "BLK", 0, 0)], [Blk("BLK", Ln(100, 0, 0, 9, 0, "WALL"))], [Lay("0"), Lay("WALL", aci: 3)]);
        var r = Cmp(a, b, new CompareOptions { ExcludedLayers = Ex("wall") });
        Assert.Empty(r.Diffs);
        Assert.Empty(r.LayerDiffs);
    }

    [Fact]
    [Trait("AC", "AC-75")]
    public void AC75_GeometryOnly_ColorLinetypeDiff_Unchanged_LayerDiff_StillChanged()
    {
        var a = Doc(Ln(1, 0, 0, 1, 1), Ln(2, 0, 0, 1, 1, "A"));
        var b = Doc(Ln(1, 0, 0, 1, 1) with { Color = CadColor.FromAci(1), Linetype = "DASHED" }, Ln(2, 0, 0, 1, 1, "B"));
        var normal = Cmp(a, b);
        Assert.Equal(2, normal.Counts.Changed);
        var geo = Cmp(a, b, new CompareOptions { GeometryOnly = true });
        Assert.Equal(new DiffCounts(0, 0, 1, 1), geo.Counts);
        Assert.Equal([PropertyKey.Layer], geo.Diffs.Single().Changes.Select(c => c.Key));
    }

    [Fact]
    [Trait("AC", "AC-75")]
    public void AC75_GeometryOnly_FallbackIgnoresColorToo()
    {
        var a = Doc(Ln(1, 0, 0, 1, 1));
        var b = Doc(Ln(9, 0, 0, 1, 1) with { Color = CadColor.FromAci(1) });
        Assert.Equal(new DiffCounts(1, 1, 0, 0), Cmp(a, b).Counts);
        Assert.Equal(new DiffCounts(0, 0, 0, 1), Cmp(a, b, new CompareOptions { GeometryOnly = true }).Counts);
    }

    [Fact]
    [Trait("AC", "AC-105")]
    public void AC105_LayerDiffs_AddDeleteColorLinetypeOnFrozenLocked()
    {
        var a = Doc([], null, [Lay("0"), Lay("DEL"), Lay("COL"), Lay("LT"), Lay("ON"), Lay("FR"), Lay("LK")]);
        var b = Doc([], null, [Lay("0"), Lay("NEW"), Lay("COL", aci: 3), Lay("LT", lt: "DASHED"), Lay("ON", on: false), Lay("FR", frozen: true), Lay("LK", locked: true)]);
        var r = Cmp(a, b);
        Assert.Empty(r.Diffs);
        var by = r.LayerDiffs.ToDictionary(d => d.Name, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(DiffKind.Deleted, by["DEL"].Kind);
        Assert.Equal(DiffKind.Added, by["NEW"].Kind);
        Assert.Equal([PropertyKey.Color], by["COL"].Changes.Select(c => c.Key));
        Assert.Equal([PropertyKey.Linetype], by["LT"].Changes.Select(c => c.Key));
        Assert.Equal([PropertyKey.LayerOn], by["ON"].Changes.Select(c => c.Key));
        Assert.Equal([PropertyKey.LayerFrozen], by["FR"].Changes.Select(c => c.Key));
        Assert.Equal([PropertyKey.LayerLocked], by["LK"].Changes.Select(c => c.Key));
        Assert.Equal(7, r.LayerDiffs.Count);
        Assert.Equal("잠금 꺼짐 → 켜짐", new KoreanDiffTextFormatter().Summarize(by["LK"].Changes, false));
    }

    [Fact]
    [Trait("AC", "AC-105")]
    public void AC105_HeaderSettingsChanged_NotReported()
    {
        var a = Doc(Ln(1, 0, 0, 1, 1));
        var b = Doc([Ln(1, 0, 0, 1, 1)], decimals: 8);
        var r = Cmp(a, b);
        Assert.Empty(r.LayerDiffs);
        Assert.Empty(r.Diffs);
    }

    [Fact]
    [Trait("AC", "AC-105")]
    public void AC105_GeometryOnly_HidesLayerColorLinetypeButNotFlags()
    {
        var a = Doc([], null, [Lay("0"), Lay("X")]);
        var b = Doc([], null, [Lay("0"), Lay("X", aci: 3, locked: true)]);
        var r = Cmp(a, b, new CompareOptions { GeometryOnly = true });
        Assert.Equal([PropertyKey.LayerLocked], r.LayerDiffs.Single().Changes.Select(c => c.Key));
    }

    [Fact]
    [Trait("AC", "AC-71")]
    public void AC71_Sort_DeletedAddedChanged_ThenYDescXAsc_NumberedFromOne()
    {
        var a = Doc(Ln(1, 0, 0, 2, 0), Ln(2, 0, 10, 2, 10), Ln(3, 20, 10, 22, 10), Ln(4, 0, 100, 1, 100));
        var b = Doc(Ln(4, 0, 100, 3, 100), Ln(5, 0, 50, 2, 50), Ln(6, 0, 60, 2, 60));
        var r = Cmp(a, b);
        // 삭제 3건(위치 y: 10, 10, 0), 추가 2건(y: 60, 50), 변경 1건
        Assert.Equal([DiffKind.Deleted, DiffKind.Deleted, DiffKind.Deleted, DiffKind.Added, DiffKind.Added, DiffKind.Changed], r.Diffs.Select(d => d.Kind));
        Assert.Equal([H(2), H(3), H(1)], r.Diffs.Take(3).Select(d => d.HandleA!.Value));
        Assert.Equal([H(6), H(5)], r.Diffs.Skip(3).Take(2).Select(d => d.HandleB!.Value));
        Assert.Equal([1, 2, 3, 4, 5, 6], r.Diffs.Select(d => d.No));
    }

    [Fact]
    [Trait("AC", "AC-71")]
    public void AC71_Location_RepresentativePoints()
    {
        var a = Doc();
        var b = Doc(Ln(1, 0, 0, 10, 4), Ci(2, 5, 6, 1), Ar(3, 7, 8, 1, 0, 90), Tx(4, "x", 3, 4), Ins(5, "Z", 9, 9), Pl(6, false, "0", (0, 0, 0), (10, 20, 0)));
        var loc = Cmp(a, b).Diffs.ToDictionary(d => d.HandleB!.Value, d => d.Location);
        Assert.Equal(new Point2(5, 2), loc[H(1)]);
        Assert.Equal(new Point2(5, 6), loc[H(2)]);
        Assert.Equal(new Point2(7, 8), loc[H(3)]);
        Assert.Equal(new Point2(3, 4), loc[H(4)]);
        Assert.Equal(new Point2(9, 9), loc[H(5)]);
        Assert.Equal(new Point2(5, 10), loc[H(6)]);
    }

    [Fact]
    [Trait("AC", "AC-53")]
    public void AC53_CompareDoesNotModifyInputs()
    {
        var a = Doc(Ln(1, 0, 0, 1, 1), Ci(2, 1, 1, 1));
        var b = Doc(Ln(1, 0, 0, 2, 2), Ln(9, 5, 5, 6, 6));
        var snapA = a.ModelSpace.ToList();
        var snapB = b.ModelSpace.ToList();
        var verA = a.ModelSpace.Version;
        Cmp(a, b);
        Assert.Equal(snapA, a.ModelSpace.ToList());
        Assert.Equal(snapB, b.ModelSpace.ToList());
        Assert.Equal(verA, a.ModelSpace.Version);
    }

    [Fact]
    [Trait("AC", "AC-53")]
    public void AC53_ReadOnlyDocumentsCanBeCompared()
    {
        var a = Doc(Ln(1, 0, 0, 1, 1));
        var b = Doc(Ln(1, 0, 0, 2, 2));
        var sa = new IdpDrawingTool.Core.Editing.EditSession(a, ReadOnlyReason.HandleSeedInvalid);
        var sb = new IdpDrawingTool.Core.Editing.EditSession(b, ReadOnlyReason.HandleCheckFailed);
        Assert.Single(Cmp(sa.Model, sb.Model).Diffs);
        Assert.False(sa.IsDirty);
    }

    [Fact]
    [Trait("AC", "AC-52")]
    public async Task AC52_Progress_ReportsCompareStage_MonotonicAndFinishesAtOne()
    {
        var list = Enumerable.Range(1, 5000).Select(i => (Entity)Ln((ulong)i, i, 0, i + 1, 0)).ToArray();
        var reports = new List<ProgressInfo>();
        var progress = new SyncProgress(reports.Add);
        var r = await new CompareEngine().CompareAsync(Doc(list), Doc(list), new CompareOptions(), progress, CancellationToken.None);
        Assert.Equal(5000, r.Counts.Unchanged);
        Assert.All(reports, p => Assert.Equal(ProgressStage.Compare, p.Stage));
        var fr = reports.Select(p => p.Fraction ?? 0).ToList();
        Assert.True(fr.Count >= 3);
        Assert.Equal(fr.Order().ToList(), fr);
        Assert.Equal(1.0, fr[^1]);
    }

    [Fact]
    [Trait("AC", "AC-52")]
    public async Task AC52_Cancel_ThrowsOperationCanceled()
    {
        var list = Enumerable.Range(1, 5000).Select(i => (Entity)Ln((ulong)i, i, 0, i + 1, 0)).ToArray();
        using var cts = new CancellationTokenSource();
        var progress = new SyncProgress(p => cts.Cancel());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new CompareEngine().CompareAsync(Doc(list), Doc(list), new CompareOptions(), progress, cts.Token));
        using var pre = new CancellationTokenSource();
        await pre.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new CompareEngine().CompareAsync(Doc(list), Doc(list), new CompareOptions(), null, pre.Token));
    }

    [Fact]
    [Trait("AC", "AC-54")]
    public void AC54_Compare50kPlus50k_Smoke_UnderLimit()
    {
        // 5만+5만(B 는 A 의 약 1% 편집·삭제·추가·핸들 변경 복사). 30초 상한(기준 PC). Mac 값은 참고.
        const int n = 50_000;
        var a = new List<Entity>(n);
        var b = new List<Entity>(n);
        for (var i = 0; i < n; i++)
        {
            var x = (i % 250) * 10.0;
            var y = (i / 250) * 10.0;
            var layer = (i % 7) switch { 0 => "A", 1 => "B", _ => "0" };
            Entity e = (i % 3) switch
            {
                0 => Ln((ulong)(i + 1), x, y, x + 5, y + 3, layer),
                1 => Ci((ulong)(i + 1), x, y, 2, layer),
                _ => Tx((ulong)(i + 1), "T" + i, x, y, layer),
            };
            a.Add(e);
            switch (i % 100)
            {
                case 0: // 이동 → 변경
                    b.Add(e.Translate(new Vector2(1, 0)));
                    break;
                case 1: // 삭제
                    break;
                case 2: // 핸들만 바뀐 복사
                    b.Add(e with { Handle = H((ulong)(i + 1) + 1_000_000) });
                    break;
                default:
                    b.Add(e);
                    break;
            }
        }

        for (var k = 0; k < 500; k++)
        {
            b.Add(Ln(2_000_000UL + (ulong)k, -50 - k, -50, -45 - k, -50)); // 추가
        }

        var ma = Doc(a);
        var mb = Doc(b);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var r = Cmp(ma, mb);
        sw.Stop();
        Assert.Equal(500, r.Counts.Added);
        Assert.Equal(500, r.Counts.Deleted);
        Assert.Equal(500, r.Counts.Changed);
        Assert.Equal(n - 1000, r.Counts.Unchanged);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(30), $"elapsed {sw.Elapsed}");
    }

    [Fact]
    [Trait("AC", "AC-54")]
    public void AC54_GeometryFallback_ManyIdenticalDuplicates_NotQuadratic()
    {
        const int n = 20_000;
        var a = Doc(Enumerable.Range(1, n).Select(i => (Entity)Ln((ulong)i, 0, 0, 1, 1)).ToArray());
        var b = Doc(Enumerable.Range(1, n).Select(i => (Entity)Ln((ulong)i + 100_000, 0, 0, 1, 1)).ToArray());
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var r = Cmp(a, b);
        sw.Stop();
        Assert.Equal(n, r.Counts.Unchanged);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(10), $"elapsed {sw.Elapsed}");
    }

    private sealed class SyncProgress(Action<ProgressInfo> onReport) : IProgress<ProgressInfo>
    {
        public void Report(ProgressInfo value) => onReport(value);
    }
}
