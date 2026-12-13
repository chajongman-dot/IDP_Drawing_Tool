using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Symbols;

namespace IdpDrawingTool.Core.Tests;

/// <summary>심볼(F-43) Core 시험: 내장 10종, 입력 규칙, 이름 확정, 삽입·수정 명령, 실행 취소 (AC-283~AC-308). 가상 도면만 쓴다.</summary>
public class SymbolTests
{
    private static readonly string[] Codes = ["ARROW", "NORTH", "CROSS", "TARGET", "WARN", "CHECK", "BOXX", "GROUND", "RESISTOR", "LEVEL"];

    private static (EditSession Session, DrawingModel Model) Open(
        IEnumerable<BlockDefinition>? blocks = null, ReadOnlyReason? readOnly = null, IEnumerable<Entity>? entities = null)
    {
        var header = new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 4, "Degrees"), "0", new Handle(0x10000), "ANSI_949");
        var model = new DrawingModel(
            header, [Ents.Lay("0"), Ents.Lay("LOCK", locked: true), Ents.Lay("OFF", on: false), Ents.Lay("FRZ", frozen: true), Ents.Lay("L2")],
            entities ?? [Ents.Ln(1, 0, 0, 5, 5)], blocks);
        return (new EditSession(model, readOnly), model);
    }

    private static SymbolDefinition Def(string code) => BuiltinSymbols.FindByCode(code)!;

    private static AddSymbolCommand Add(EditSession s, string code = "ARROW", double scale = 1, double rot = 0, string layer = "0", Point2? at = null) =>
        new(s, Def(code), at ?? new Point2(10, 20), scale, rot, layer);

    // ---- 내장 10종 (AC-283, AC-306) ---------------------------------------------------------

    [Fact]
    [Trait("AC", "AC-283")]
    public void AC283_Builtin_HasTenSymbols_UniqueCodes_BlockNamesAndNameKeys()
    {
        Assert.Equal(Codes, BuiltinSymbols.All.Select(s => s.Id));
        Assert.Equal(10, BuiltinSymbols.All.Select(s => s.BlockBaseName).Distinct().Count());
        Assert.Equal(10, BuiltinSymbols.All.Select(s => s.NameKey).Distinct().Count());
        Assert.All(BuiltinSymbols.All, s =>
        {
            Assert.Equal(SymbolSource.Builtin, s.Source);
            Assert.Equal("IDP_SYM_" + s.Id, s.BlockBaseName);
            Assert.Equal("sym." + s.Id, s.NameKey);
            Assert.NotEmpty(s.Shapes);
        });
    }

    [Fact]
    [Trait("AC", "AC-283")]
    public void AC283_Builtin_AllShapesWithinHalfUnit_NoTextNoAttributes_ByBlockLayerZero_FiniteNumbers()
    {
        foreach (var s in BuiltinSymbols.All)
        {
            Assert.InRange(s.Extent.Min.X, -0.5 - 1e-9, 0.5);
            Assert.InRange(s.Extent.Min.Y, -0.5 - 1e-9, 0.5);
            Assert.InRange(s.Extent.Max.X, -0.5, 0.5 + 1e-9);
            Assert.InRange(s.Extent.Max.Y, -0.5, 0.5 + 1e-9);
            Assert.All(s.Shapes, e =>
            {
                Assert.True(e is LineEntity or CircleEntity or ArcEntity or PolylineEntity, s.Id);
                Assert.Equal("0", e.Layer);
                Assert.Equal(CadColor.ByBlock, e.Color);
                Assert.Equal("ByBlock", e.Linetype);
            });
            Assert.Equal(s.Shapes.Count, s.Shapes.Select(e => e.Handle).Distinct().Count());
            foreach (var p in Points(s))
            {
                Assert.InRange(p.X, -0.5 - 1e-9, 0.5 + 1e-9);
                Assert.InRange(p.Y, -0.5 - 1e-9, 0.5 + 1e-9);
            }
        }
    }

    private static IEnumerable<Point2> Points(SymbolDefinition s)
    {
        foreach (var e in s.Shapes)
        {
            switch (e)
            {
                case LineEntity l:
                    yield return l.Start;
                    yield return l.End;
                    break;
                case CircleEntity c:
                    yield return new Point2(c.Center.X - c.Radius, c.Center.Y - c.Radius);
                    yield return new Point2(c.Center.X + c.Radius, c.Center.Y + c.Radius);
                    break;
                case PolylineEntity p:
                    foreach (var v in p.Vertices)
                    {
                        yield return v.Point;
                    }

                    break;
            }
        }
    }

    [Fact]
    [Trait("AC", "AC-302")]
    public void AC302_FindByBlockName_RecognizesAppSymbols_WithSuffix_AndRejectsOthers()
    {
        Assert.Equal("ARROW", BuiltinSymbols.FindByBlockName("IDP_SYM_ARROW")!.Id);
        Assert.Equal("ARROW", BuiltinSymbols.FindByBlockName("IDP_SYM_ARROW_2")!.Id);
        Assert.Null(BuiltinSymbols.FindByBlockName("IDP_SYM_NOPE"));
        Assert.Null(BuiltinSymbols.FindByBlockName("DOOR"));
    }

    [Fact]
    [Trait("AC", "AC-288")]
    public void AC288_Instantiate_AppliesScaleRotationAndPosition_WithoutHandles()
    {
        var def = Def("ARROW");
        var shapes = SymbolGeometry.Instantiate(def, new Point2(10, 20), 2, Math.PI / 2);
        var line = Assert.IsType<LineEntity>(shapes[0]);
        Assert.Equal(Handle.None, line.Handle);
        // (-0.5,0)·2 → (-1,0) → 90° 회전 (0,-1) → +위치 (10,19). (0.5,0) → (10,21)
        Assert.Equal(10, line.Start.X, 9);
        Assert.Equal(19, line.Start.Y, 9);
        Assert.Equal(10, line.End.X, 9);
        Assert.Equal(21, line.End.Y, 9);
        var circle = Assert.IsType<CircleEntity>(SymbolGeometry.Instantiate(Def("TARGET"), new Point2(1, 1), 4, 0)[0]);
        Assert.Equal(1.2, circle.Radius, 9);
    }

    // ---- 입력 규칙 (AC-292, AC-293) ----------------------------------------------------------

    [Theory]
    [InlineData("1", 1.0)]
    [InlineData("0.001", 0.001)]
    [InlineData("1000", 1000.0)]
    [InlineData(" 2.5 ", 2.5)]
    [InlineData(".5", 0.5)]
    [InlineData("0", null)]
    [InlineData("0.0009", null)]
    [InlineData("1000.1", null)]
    [InlineData("-1", null)]
    [InlineData("abc", null)]
    [InlineData("", null)]
    [InlineData("1e2", null)]
    [InlineData("1,5", null)]
    [Trait("AC", "AC-292")]
    public void AC292_ParseScale_AcceptsPositiveRangeOnly(string text, double? expected) =>
        Assert.Equal(expected, SymbolInputRules.ParseScale(text));

    [Theory]
    [InlineData("450", 90)]
    [InlineData("-90", 270)]
    [InlineData("0", 0)]
    [InlineData("360", 0)]
    [Trait("AC", "AC-293")]
    public void AC293_Angle_NormalizesLikeTextAdd(string text, double expectedDegrees)
    {
        var parsed = TextInputRules.ParseAngleDegrees(text);
        Assert.Equal(expectedDegrees * Math.PI / 180, TextInputRules.NormalizeAngleRad(parsed.Degrees!.Value), 9);
        Assert.Equal(AngleError.NotNumber, TextInputRules.ParseAngleDegrees("가").Error);
    }

    // ---- 이름 확정 (AC-295) ------------------------------------------------------------------

    [Fact]
    [Trait("AC", "AC-295")]
    public void AC295_Resolve_NoBlock_CreatesBaseName()
    {
        var (_, model) = Open();
        Assert.Equal(("IDP_SYM_ARROW", true), SymbolBlockResolver.Resolve(model, Def("ARROW")));
    }

    [Fact]
    [Trait("AC", "AC-295")]
    public void AC295_Resolve_SameContentBlock_IsReused_CaseInsensitive()
    {
        var (_, model) = Open([new BlockDefinition("idp_sym_arrow", new Point2(0, 0), false, false, null, new EntityCollection(Def("ARROW").Shapes), new Handle(0x500))]);
        Assert.Equal(("idp_sym_arrow", false), SymbolBlockResolver.Resolve(model, Def("ARROW")));
    }

    [Fact]
    [Trait("AC", "AC-295")]
    public void AC295_Resolve_DifferentContentBlock_UsesSuffix_AndKeepsUserBlock()
    {
        var user = Ents.Blk("IDP_SYM_ARROW", Ents.Ln(0x901, 0, 0, 9, 9));
        var (_, model) = Open([user]);
        Assert.Equal(("IDP_SYM_ARROW_2", true), SymbolBlockResolver.Resolve(model, Def("ARROW")));
        Assert.Same(user, model.Blocks["IDP_SYM_ARROW"]);
    }

    [Fact]
    [Trait("AC", "AC-295")]
    public void AC295_Resolve_ReusesSuffixedBlockWithSameContent_AndFailsWhenAll99Taken()
    {
        var blocks = new List<BlockDefinition> { Ents.Blk("IDP_SYM_ARROW", Ents.Ln(0x901, 0, 0, 9, 9)) };
        blocks.Add(new BlockDefinition("IDP_SYM_ARROW_2", new Point2(0, 0), false, false, null, new EntityCollection(Def("ARROW").Shapes), new Handle(0x502)));
        var (_, model) = Open(blocks);
        Assert.Equal(("IDP_SYM_ARROW_2", false), SymbolBlockResolver.Resolve(model, Def("ARROW")));

        var all = new List<BlockDefinition> { Ents.Blk("IDP_SYM_ARROW", Ents.Ln(0x901, 0, 0, 9, 9)) };
        for (var n = 2; n <= 99; n++)
        {
            all.Add(Ents.Blk("IDP_SYM_ARROW_" + n, Ents.Ln((ulong)(0x1000 + n), 0, 0, n, 1)));
        }

        var (_, full) = Open(all);
        Assert.Null(SymbolBlockResolver.Resolve(full, Def("ARROW")).Name);
    }

    private static TextEntity Txt(string style = "Standard", double rot = 0, double wf = 1, double obl = 0, int h = 0, int v = 0, Point2? align = null) =>
        new(Handle.Temporary((1UL << 40) + 1), "0", CadColor.ByBlock, "ByBlock", "A", new Point2(0, 0), 2.5, rot, wf, obl, style, h, v, align);

    [Theory]
    [InlineData("style")]
    [InlineData("rotation")]
    [InlineData("width")]
    [InlineData("oblique")]
    [InlineData("halign")]
    [InlineData("align")]
    [InlineData("layer")]
    [InlineData("color")]
    [Trait("AC", "AC-295")]
    public void AC295_Resolve_SameNameDifferentTextAttributes_GetsNewSuffixedName(string what)
    {
        var baseText = Txt();
        var other = what switch
        {
            "style" => Txt(style: "Other"),
            "rotation" => Txt(rot: 0.5),
            "width" => Txt(wf: 0.8),
            "oblique" => Txt(obl: 0.2),
            "halign" => Txt(h: 1),
            "align" => Txt(align: new Point2(1, 1)),
            "layer" => baseText with { Layer = "L2" },
            _ => baseText with { Color = CadColor.FromAci(1) },
        };
        var existing = new BlockDefinition("IDP_USR_T", new Point2(0, 0), false, false, null, new EntityCollection([baseText]), new Handle(0x600));
        var (_, model) = Open([existing]);
        var def = new SymbolDefinition("id-t", SymbolSource.User, "IDP_USR_T", null, "T", [other], SymbolBounds.Of([other]));

        Assert.False(SymbolBlockResolver.SameContent([baseText], [other]));
        Assert.Equal(("IDP_USR_T_2", true), SymbolBlockResolver.Resolve(model, def));
        Assert.True(SymbolBlockResolver.SameContent([baseText], [baseText with { Handle = Handle.Temporary((1UL << 40) + 9) }]));
    }

    // ---- AddSymbolCommand (AC-288~AC-299) ----------------------------------------------------

    [Fact]
    [Trait("AC", "AC-288")]
    [Trait("AC", "AC-296")]
    public void AC296_Add_CreatesDefinitionAndInsert_OneUndoStep_UndoRemovesBoth_RedoRestores()
    {
        var (s, m) = Open();
        var cmd = Add(s, scale: 2, rot: Math.PI / 2);
        var result = s.Stack.Execute(cmd);
        Assert.True(result.IsSuccess);
        Assert.Equal(1, s.Stack.UndoCount);
        Assert.True(cmd.CreatedDefinition);
        Assert.Equal("IDP_SYM_ARROW", cmd.BlockName);
        Assert.Contains("IDP_SYM_ARROW", s.PendingBlocks);
        var ins = Assert.IsType<InsertEntity>(m.Find(cmd.TouchedHandles.Single()));
        Assert.Equal(new Point2(10, 20), ins.Insert);
        Assert.Equal(new Vector2(2, 2), ins.Scale);
        Assert.Equal(Math.PI / 2, ins.Rotation, 9);
        Assert.Equal("0", ins.Layer);
        Assert.True(ins.Handle.IsTemporary);
        Assert.True(m.Blocks.ContainsKey("IDP_SYM_ARROW"));
        Assert.True(s.IsDirty);

        Assert.True(s.Stack.Undo().IsSuccess);
        Assert.False(m.Blocks.ContainsKey("IDP_SYM_ARROW"));
        Assert.Empty(s.PendingBlocks);
        Assert.Null(m.Find(ins.Handle));

        Assert.True(s.Stack.Redo().IsSuccess);
        Assert.True(m.Blocks.ContainsKey("IDP_SYM_ARROW"));
        Assert.Equal(ins.Handle, m.ModelSpace.OfType<InsertEntity>().Single().Handle);
        Assert.Contains("IDP_SYM_ARROW", s.PendingBlocks);
    }

    [Fact]
    [Trait("AC", "AC-295")]
    [Trait("AC", "AC-296")]
    public void AC295_Add_SecondPlacement_ReusesDefinition_UndoKeepsDefinition()
    {
        var (s, m) = Open();
        Assert.True(s.Stack.Execute(Add(s)).IsSuccess);
        var second = Add(s, at: new Point2(30, 40));
        Assert.True(s.Stack.Execute(second).IsSuccess);
        Assert.False(second.CreatedDefinition);
        Assert.Equal(1, m.Blocks.Count(b => b.Key.StartsWith("IDP_SYM_", StringComparison.Ordinal)));
        Assert.Equal(2, m.ModelSpace.OfType<InsertEntity>().Count());

        Assert.True(s.Stack.Undo().IsSuccess); // 두 번째만 취소: 정의는 첫 배치가 쓰고 있어 남는다
        Assert.True(m.Blocks.ContainsKey("IDP_SYM_ARROW"));
        Assert.Single(m.ModelSpace.OfType<InsertEntity>());
    }

    [Fact]
    [Trait("AC", "AC-291")]
    public void AC291_Add_DoesNotChangeSelection()
    {
        var (s, _) = Open();
        s.Selection.Set([new Handle(1)]);
        Assert.True(s.Stack.Execute(Add(s)).IsSuccess);
        Assert.Equal([new Handle(1)], s.Selection.Handles);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(0.0009)]
    [InlineData(1000.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [Trait("AC", "AC-292")]
    public void AC292_Add_InvalidScale_RejectedWithInvalidScale_NoChange(double scale)
    {
        var (s, m) = Open();
        var result = s.Stack.Execute(Add(s, scale: scale));
        Assert.Equal(ErrorCode.InvalidScale, result.Error);
        Assert.Equal(0, s.Stack.UndoCount);
        Assert.Empty(m.Blocks);
        Assert.Empty(s.PendingBlocks);
        Assert.False(s.IsDirty);
    }

    [Fact]
    [Trait("AC", "AC-292")]
    public void AC292_Add_ScaleBoundaries_Accepted()
    {
        var (s, _) = Open();
        Assert.True(s.Stack.Execute(Add(s, scale: 0.001)).IsSuccess);
        Assert.True(s.Stack.Execute(Add(s, scale: 1000)).IsSuccess);
    }

    [Fact]
    [Trait("AC", "AC-294")]
    public void AC294_Add_LockedLayerRejected_MissingLayerRejected_HiddenLayerAllowedWithFlag()
    {
        var (s, m) = Open();
        Assert.Equal(ErrorCode.LayerLocked, s.Stack.Execute(Add(s, layer: "LOCK")).Error);
        Assert.Equal(ErrorCode.LayerNotFound, s.Stack.Execute(Add(s, layer: "NOPE")).Error);
        Assert.Empty(m.Blocks);
        var off = Add(s, layer: "OFF");
        Assert.True(s.Stack.Execute(off).IsSuccess);
        Assert.True(off.LayerHidden);
        var frz = Add(s, layer: "FRZ");
        Assert.True(s.Stack.Execute(frz).IsSuccess);
        Assert.True(frz.LayerHidden);
        var visible = Add(s, layer: "L2");
        Assert.True(s.Stack.Execute(visible).IsSuccess);
        Assert.False(visible.LayerHidden);
    }

    [Theory]
    [InlineData(double.NaN, 0.0)]
    [InlineData(1e13, 0.0)]
    [InlineData(1.0, double.NaN)]
    [Trait("AC", "AC-290")]
    public void AC290_Add_InvalidPositionOrAngle_RejectedWithInvalidArgument(double x, double rot)
    {
        var (s, _) = Open();
        Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(Add(s, rot: rot, at: new Point2(x, 0))).Error);
    }

    [Fact]
    [Trait("AC", "AC-295")]
    public void AC295_Add_AllNamesTaken_RejectedWithSymbolNameConflict()
    {
        var all = new List<BlockDefinition> { Ents.Blk("IDP_SYM_ARROW", Ents.Ln(0x901, 0, 0, 9, 9)) };
        for (var n = 2; n <= 99; n++)
        {
            all.Add(Ents.Blk("IDP_SYM_ARROW_" + n, Ents.Ln((ulong)(0x1000 + n), 0, 0, n, 1)));
        }

        var (s, m) = Open(all);
        Assert.Equal(ErrorCode.SymbolNameConflict, s.Stack.Execute(Add(s)).Error);
        Assert.Empty(m.ModelSpace.OfType<InsertEntity>());
        Assert.Equal(99, m.Blocks.Count);
    }

    [Fact]
    [Trait("AC", "AC-304")]
    public void AC304_Add_ReadOnlySession_RejectedByStack()
    {
        var (s, m) = Open(readOnly: ReadOnlyReason.HandleSeedInvalid);
        Assert.Equal(ErrorCode.DocumentReadOnly, s.Stack.Execute(Add(s)).Error);
        Assert.Empty(m.Blocks);
    }

    [Fact]
    [Trait("AC", "AC-299")]
    public void AC299_Add_HundredsOfPlacements_OneDefinition()
    {
        var (s, m) = Open();
        for (var i = 0; i < 300; i++)
        {
            Assert.True(s.Stack.Execute(Add(s, at: new Point2(i, 0))).IsSuccess);
        }

        Assert.Single(m.Blocks);
        Assert.Equal(300, m.ModelSpace.OfType<InsertEntity>().Count());
    }

    [Fact]
    [Trait("AC", "AC-297")]
    public void AC297_HandleRemap_ReplacesInsertHandle_AndDefinitionHandlesApplied()
    {
        var (s, m) = Open();
        var cmd = Add(s);
        Assert.True(s.Stack.Execute(cmd).IsSuccess);
        var temp = cmd.TouchedHandles.Single();
        s.ApplyHandleRemap(new Dictionary<Handle, Handle> { [temp] = new Handle(0x7777) });
        Assert.Equal(new Handle(0x7777), cmd.TouchedHandles.Single());
        Assert.NotNull(m.Find(new Handle(0x7777)));
        var real = m.Blocks["IDP_SYM_ARROW"] with { Handle = new Handle(0x800) };
        s.ApplyBlockDefinitions([real]);
        Assert.Equal(new Handle(0x800), m.Blocks["IDP_SYM_ARROW"].Handle);
        s.ApplyBlockDefinitions([real with { Name = "NOT_IN_MODEL" }]);
        Assert.False(m.Blocks.ContainsKey("NOT_IN_MODEL"));
        s.MarkSaved();
        Assert.Empty(s.PendingBlocks);
    }

    // ---- 기존 명령과의 동작 (AC-298) ---------------------------------------------------------

    [Fact]
    [Trait("AC", "AC-298")]
    public void AC298_MoveCopyRotateDelete_WorkOnSymbolInsert_CopyKeepsSameDefinition()
    {
        var (s, m) = Open();
        var add = Add(s);
        Assert.True(s.Stack.Execute(add).IsSuccess);
        var h = add.TouchedHandles.Single();
        Assert.True(s.Stack.Execute(new MoveCommand([h], new Vector2(5, 0))).IsSuccess);
        Assert.Equal(new Point2(15, 20), ((InsertEntity)m.Find(h)!).Insert);
        var copy = new CopyCommand(s, [h], new Vector2(0, 7));
        Assert.True(s.Stack.Execute(copy).IsSuccess);
        Assert.All(m.ModelSpace.OfType<InsertEntity>(), i => Assert.Equal("IDP_SYM_ARROW", i.BlockName));
        Assert.Single(m.Blocks);
        Assert.True(s.Stack.Execute(new RotateCommand([h], new Point2(15, 20), Math.PI / 2)).IsSuccess);
        Assert.Equal(Math.PI / 2, ((InsertEntity)m.Find(h)!).Rotation, 9);
        Assert.True(s.Stack.Execute(new DeleteCommand([h])).IsSuccess);
        Assert.Single(m.Blocks); // 정의는 남는다
    }

    // ---- EditInsertCommand (AC-301~AC-303) ---------------------------------------------------

    private static (EditSession S, DrawingModel M, Handle H) WithInsert(double sx = 1, double sy = 1, string layer = "0", params AttributeRef[] attrs)
    {
        var ins = Ents.Ins(50, "DOOR", 3, 4, sx, sy, 10, layer, attrs);
        var (s, m) = Open([Ents.Blk("DOOR", Ents.Ln(0x901, 0, 0, 1, 1))], entities: [ins]);
        return (s, m, ins.Handle);
    }

    [Fact]
    [Trait("AC", "AC-301")]
    [Trait("AC", "AC-303")]
    public void AC303_EditInsert_ChangesScaleAngleLayer_KeepsInsertPointHandleAndBlock_UndoRestores()
    {
        var (s, m, h) = WithInsert();
        var before = (InsertEntity)m.Find(h)!;
        Assert.True(s.Stack.Execute(new EditInsertCommand(h, 2.5, 450 * Math.PI / 180, "L2")).IsSuccess);
        var after = (InsertEntity)m.Find(h)!;
        Assert.Equal(new Vector2(2.5, 2.5), after.Scale);
        Assert.Equal(90 * Math.PI / 180, after.Rotation, 9);
        Assert.Equal("L2", after.Layer);
        Assert.Equal(before.Insert, after.Insert);
        Assert.Equal(before.BlockName, after.BlockName);
        Assert.Equal(h, after.Handle);
        Assert.Equal(1, s.Stack.UndoCount);
        Assert.True(s.Stack.Undo().IsSuccess);
        Assert.Equal(before, m.Find(h));
        Assert.True(s.Stack.Redo().IsSuccess);
        Assert.Equal(after, m.Find(h));
    }

    [Fact]
    [Trait("AC", "AC-303")]
    public void AC303_EditInsert_SameValues_NoChange_NoUndoStep()
    {
        var (s, _, h) = WithInsert();
        var rot = 10 * Math.PI / 180;
        var result = s.Stack.Execute(new EditInsertCommand(h, 1, rot + (2 * Math.PI), "0"));
        Assert.Equal(ErrorCode.NoChange, result.Error);
        Assert.Equal(0, s.Stack.UndoCount);
        Assert.False(s.IsDirty);
    }

    [Fact]
    [Trait("AC", "AC-303")]
    public void AC303_EditInsert_LayerOnly_DoesNotTouchDefinition()
    {
        var (s, m, h) = WithInsert();
        var def = m.Blocks["DOOR"];
        Assert.True(s.Stack.Execute(new EditInsertCommand(h, null, null, "L2")).IsSuccess);
        Assert.Same(def, m.Blocks["DOOR"]);
        Assert.Equal(new Vector2(1, 1), ((InsertEntity)m.Find(h)!).Scale);
    }

    [Fact]
    [Trait("AC", "AC-302")]
    public void AC302_EditInsert_NonUniformScale_RejectsScale_AllowsAngleAndLayer()
    {
        var (s, m, h) = WithInsert(2, 0.5);
        Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(new EditInsertCommand(h, 3, null, null)).Error);
        Assert.True(s.Stack.Execute(new EditInsertCommand(h, null, 1.0, "L2")).IsSuccess);
        Assert.Equal(new Vector2(2, 0.5), ((InsertEntity)m.Find(h)!).Scale);
    }

    [Fact]
    [Trait("AC", "AC-302")]
    public void AC302_EditInsert_WithAttributes_AllowsLayerOnly()
    {
        var attr = new AttributeRef("TAG", "값", Ents.Tx(51, "값", 3, 4));
        var (s, m, h) = WithInsert(1, 1, "0", attr);
        Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(new EditInsertCommand(h, 2, null, null)).Error);
        Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(new EditInsertCommand(h, null, 1.0, null)).Error);
        Assert.True(s.Stack.Execute(new EditInsertCommand(h, null, null, "L2")).IsSuccess);
        var after = (InsertEntity)m.Find(h)!;
        Assert.Equal("L2", after.Layer);
        Assert.Equal("값", Assert.Single(after.Attributes).Value);
    }

    [Fact]
    [Trait("AC", "AC-301")]
    public void AC301_EditInsert_Validation_ScaleLockedLayerMissingTargetKind()
    {
        var (s, _, h) = WithInsert();
        Assert.Equal(ErrorCode.InvalidScale, s.Stack.Execute(new EditInsertCommand(h, 0, null, null)).Error);
        Assert.Equal(ErrorCode.InvalidScale, s.Stack.Execute(new EditInsertCommand(h, 2000, null, null)).Error);
        Assert.Equal(ErrorCode.LayerLocked, s.Stack.Execute(new EditInsertCommand(h, null, null, "LOCK")).Error);
        Assert.Equal(ErrorCode.LayerNotFound, s.Stack.Execute(new EditInsertCommand(h, null, null, "NOPE")).Error);
        Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(new EditInsertCommand(h, null, double.NaN, null)).Error);
        Assert.Equal(ErrorCode.EmptyTarget, s.Stack.Execute(new EditInsertCommand(new Handle(999), 2, null, null)).Error);
        Assert.Equal(0, s.Stack.UndoCount);

        var (s2, _) = Open();
        Assert.Equal(ErrorCode.InvalidTarget, s2.Stack.Execute(new EditInsertCommand(new Handle(1), 2, null, null)).Error);
    }

    [Fact]
    [Trait("AC", "AC-301")]
    public void AC301_EditInsert_InsertOnLockedLayer_Rejected()
    {
        var (s, _, h) = WithInsert(layer: "LOCK");
        Assert.Equal(ErrorCode.LayerLocked, s.Stack.Execute(new EditInsertCommand(h, 2, null, null)).Error);
    }

    [Fact]
    [Trait("AC", "AC-304")]
    public void AC304_EditInsert_ReadOnly_Rejected()
    {
        var ins = Ents.Ins(50, "DOOR", 3, 4);
        var (s, _) = Open([Ents.Blk("DOOR", Ents.Ln(0x901, 0, 0, 1, 1))], ReadOnlyReason.HandleSeedInvalid, [ins]);
        Assert.Equal(ErrorCode.DocumentReadOnly, s.Stack.Execute(new EditInsertCommand(ins.Handle, 2, null, null)).Error);
    }

    [Fact]
    [Trait("AC", "AC-297")]
    public void AC297_EditInsert_HandleRemap_Follows()
    {
        var (s, m) = Open();
        var add = Add(s);
        Assert.True(s.Stack.Execute(add).IsSuccess);
        var temp = add.TouchedHandles.Single();
        var edit = new EditInsertCommand(temp, 3, null, null);
        Assert.True(s.Stack.Execute(edit).IsSuccess);
        s.ApplyHandleRemap(new Dictionary<Handle, Handle> { [temp] = new Handle(0x7001) });
        Assert.Equal(new Handle(0x7001), edit.TouchedHandles.Single());
        Assert.True(s.Stack.Undo().IsSuccess);
        Assert.Equal(new Vector2(1, 1), ((InsertEntity)m.Find(new Handle(0x7001))!).Scale);
    }
}
