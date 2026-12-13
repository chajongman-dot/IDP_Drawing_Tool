using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Symbols;

namespace IdpDrawingTool.Core.Tests;

/// <summary>사용자 심볼(F-44) Core 시험: 이름 규칙, 선택에서 만들기, 원본 교체 명령, 라이브러리 파일 읽기 검증 (AC-309~AC-324). 가상 도면만 쓴다.</summary>
public class UserSymbolTests
{
    private static (EditSession Session, DrawingModel Model) Open(IEnumerable<Entity> entities, bool lockedLayer = false)
    {
        var header = new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 4, "Degrees"), "0", new Handle(0x10000), "ANSI_949");
        var model = new DrawingModel(header, [Ents.Lay("0"), Ents.Lay("A"), Ents.Lay("LOCK", locked: lockedLayer)], entities);
        return (new EditSession(model), model);
    }

    private static Entity[] Sample() =>
    [
        Ents.Ln(1, 0, 0, 10, 0),
        Ents.Ci(2, 5, 5, 2),
        Ents.Ar(3, 20, 0, 4, 0, 90),
        Ents.Pl(4, false, "A", (0, 10, 0), (10, 10, 0), (10, 20, 0)),
        Ents.Tx(5, "AB", 2, 2),
    ];

    // ---- AC-313 이름 규칙 -----------------------------------------------------------------------

    [Theory]
    [InlineData("", NameError.Empty)]
    [InlineData("   ", NameError.Empty)]
    [InlineData("abcdefghijklmnopqrstuvwxyz0123456", NameError.TooLong)]
    [InlineData("a<b", NameError.InvalidChar)]
    [InlineData("a/b", NameError.InvalidChar)]
    [InlineData("a,b", NameError.InvalidChar)]
    [InlineData("내 심볼", null)]
    [InlineData("  Door_1-a  ", null)]
    [InlineData("abcdefghijklmnopqrstuvwxyz01234", null)]
    [Trait("AC", "AC-313")]
    public void AC313_NameRules_LengthAndCharacters(string raw, NameError? expected) =>
        Assert.Equal(expected, SymbolNameRules.Validate(raw, []));

    [Fact]
    [Trait("AC", "AC-313")]
    public void AC313_NameRules_DuplicateIgnoresCase_AndBuiltinNamesInBothLanguages()
    {
        Assert.Equal(NameError.Duplicate, SymbolNameRules.Validate("door", ["DOOR"]));
        Assert.Equal(NameError.Duplicate, SymbolNameRules.Validate(" Door ", ["door"]));
        Assert.Equal(NameError.BuiltinName, SymbolNameRules.Validate("화살표", [], ["화살표", "Arrow"]));
        Assert.Equal(NameError.BuiltinName, SymbolNameRules.Validate("ARROW", [], ["화살표", "Arrow"]));
        Assert.Null(SymbolNameRules.Validate("Arrow2", [], ["화살표", "Arrow"]));
        Assert.Equal("a b", SymbolNameRules.Normalize("  a b "));
    }

    // ---- AC-311·AC-314 선택에서 만들기 -----------------------------------------------------------

    [Fact]
    [Trait("AC", "AC-311")]
    [Trait("AC", "AC-314")]
    public void AC311_Build_SupportedKinds_ExcludesOthers_CountsThem_DefaultBaseIsCenter()
    {
        var (_, model) = Open([.. Sample(), Ents.El(6, 0, 0, 5, 0.5, 0, 6.28), Ents.Ins(7, "X", 0, 0)]);
        var handles = model.ModelSpace.Select(e => e.Handle).ToList();
        var def = SymbolFromSelection.Build(model, handles, new Point2(0, 0), "내 심볼");

        Assert.NotNull(def.Definition);
        Assert.Equal(5, def.Definition!.Shapes.Count);
        Assert.Equal(2, def.ExcludedCount);
        Assert.Equal(5, def.Used.Count);
        Assert.Equal("IDP_USR_내 심볼", def.Definition.BlockBaseName);
        Assert.Equal(SymbolSource.User, def.Definition.Source);
        Assert.Equal((5, 2), SymbolFromSelection.Count(model, handles));

        var center = SymbolFromSelection.DefaultBase(model, handles);
        Assert.InRange(center.X, 10 - 1e-6, 12 + 1e-6); // 경계 상자 x 0..24 부근의 중심
        Assert.InRange(center.Y, 0, 10);
    }

    [Fact]
    [Trait("AC", "AC-313")]
    [Trait("AC", "AC-314")]
    public void AC314_Build_CoordinatesRelativeToBase_ByBlockLayerZero_ModelUntouched()
    {
        var (_, model) = Open(Sample());
        var before = model.ModelSpace.ToList();
        var result = SymbolFromSelection.Build(model, model.ModelSpace.Select(e => e.Handle).ToList(), new Point2(10, 5), "S");
        var line = Assert.IsType<LineEntity>(result.Definition!.Shapes[0]);
        Assert.Equal(new Point2(-10, -5), line.Start);
        Assert.Equal(new Point2(0, -5), line.End);
        Assert.All(result.Definition.Shapes, e =>
        {
            Assert.Equal("0", e.Layer);
            Assert.Equal(ColorKind.ByBlock, e.Color.Kind);
            Assert.Equal("ByBlock", e.Linetype);
        });
        Assert.Equal(before, model.ModelSpace.ToList()); // 만들기만으로 도면은 바뀌지 않는다(AC-310·AC-324)
        Assert.DoesNotContain(model.Blocks.Keys, k => k.StartsWith("IDP_USR_", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("AC", "AC-311")]
    public void AC311_Build_NoSupportedObjects_EmptyTarget_AndTooManyIsRejected()
    {
        var (_, model) = Open([Ents.El(1, 0, 0, 5, 0.5, 0, 6.28), Ents.Ins(2, "X", 0, 0)]);
        var none = SymbolFromSelection.Build(model, [Ents.H(1), Ents.H(2)], new Point2(0, 0), "S");
        Assert.Equal(ErrorCode.EmptyTarget, none.Error);
        Assert.Equal(2, none.ExcludedCount);

        var many = Enumerable.Range(1, 1001).Select(i => (Entity)Ents.Ln((ulong)i, i, 0, i, 1)).ToList();
        var (_, big) = Open(many);
        Assert.Equal(ErrorCode.SymbolTooLarge, SymbolFromSelection.Build(big, big.ModelSpace.Select(e => e.Handle).ToList(), new Point2(0, 0), "S").Error);
        var ok = Open(many.Take(1000));
        Assert.NotNull(SymbolFromSelection.Build(ok.Model, ok.Model.ModelSpace.Select(e => e.Handle).ToList(), new Point2(0, 0), "S").Definition);
    }

    [Fact]
    [Trait("AC", "AC-311")]
    public void AC311_Build_InvalidShapes_ReportInvalidShape_NotNameError_EvenWithBadName()
    {
        TextEntity T(string text, double height) => TestData.Text(1, text) with { Text = text, Height = height };
        foreach (var bad in new[] { T("", 2.5), T("x", 0), T(new string('가', 4097), 2.5), TestData.Text(1, "x") with { Insert = new Point2(2e12, 0) }, TestData.Text(1, "x") with { WidthFactor = 0 } })
        {
            var (_, model) = Open([bad]);
            foreach (var name in new[] { "정상", "x/y", string.Empty })
            {
                var r = SymbolFromSelection.Build(model, [Ents.H(1)], new Point2(0, 0), name);
                Assert.Null(r.Definition);
                Assert.Equal(ErrorCode.SymbolInvalidShape, r.Error);
            }
        }
    }

    [Fact]
    [Trait("AC", "AC-314")]
    public void AC314_Build_NonFiniteBase_InvalidArgument()
    {
        var (_, model) = Open(Sample());
        var r = SymbolFromSelection.Build(model, [Ents.H(1)], new Point2(double.NaN, 0), "S");
        Assert.Equal(ErrorCode.InvalidArgument, r.Error);
    }

    // ---- AC-312·AC-316 원본 교체 ---------------------------------------------------------------

    [Fact]
    [Trait("AC", "AC-312")]
    [Trait("AC", "AC-316")]
    public void AC312_ReplaceCommand_OneUndoStep_DeletesOriginals_AddsInsertAtBase_PreservesGeometry()
    {
        var (s, model) = Open([.. Sample(), Ents.El(6, 0, 0, 5, 0.5, 0, 6.28)]);
        var handles = Sample().Select(e => e.Handle).ToList();
        var built = SymbolFromSelection.Build(model, handles, new Point2(10, 5), "내 심볼");
        var cmd = new CreateSymbolReplaceCommand(s, built.Definition!, built.Used, new Point2(10, 5), "0");

        Assert.True(s.Stack.Execute(cmd).IsSuccess);
        Assert.Equal(1, s.Stack.UndoCount);
        Assert.Equal("IDP_USR_내 심볼", cmd.BlockName);
        Assert.Equal(2, model.ModelSpace.Count); // 제외된 타원 + INSERT
        var insert = Assert.Single(model.ModelSpace.OfType<InsertEntity>());
        Assert.Equal(new Point2(10, 5), insert.Insert);
        Assert.Equal(1.0, insert.Scale.X);
        Assert.Equal(0.0, insert.Rotation);
        Assert.True(model.Blocks.ContainsKey("IDP_USR_내 심볼"));
        Assert.Contains("IDP_USR_내 심볼", s.PendingBlocks);

        // 정의를 INSERT 위치로 옮기면 원본 좌표가 나온다.
        var placed = SymbolGeometry.Instantiate(built.Definition!, insert.Insert, 1, 0);
        var line = Assert.IsType<LineEntity>(placed[0]);
        Assert.Equal(0, line.Start.X, 9);
        Assert.Equal(0, line.Start.Y, 9);

        Assert.True(s.Stack.Undo().IsSuccess);
        Assert.Equal(6, model.ModelSpace.Count);
        Assert.DoesNotContain(model.Blocks.Keys, k => k.StartsWith("IDP_USR_", StringComparison.Ordinal));
        Assert.DoesNotContain(s.PendingBlocks, b => b.StartsWith("IDP_USR_", StringComparison.Ordinal));
        Assert.True(s.Stack.Redo().IsSuccess);
        Assert.Single(model.ModelSpace.OfType<InsertEntity>());
    }

    [Fact]
    [Trait("AC", "AC-312")]
    public void AC312_ReplaceCommand_LockedLayerObject_RejectsEverything_ModelUnchanged()
    {
        var (s, model) = Open([Ents.Ln(1, 0, 0, 5, 0), Ents.Ln(2, 0, 1, 5, 1, "LOCK")], lockedLayer: true);
        var built = SymbolFromSelection.Build(model, [Ents.H(1), Ents.H(2)], new Point2(0, 0), "S");
        var result = s.Stack.Execute(new CreateSymbolReplaceCommand(s, built.Definition!, built.Used, new Point2(0, 0), "0"));
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCode.LayerLocked, result.Error);
        Assert.Equal(2, model.ModelSpace.Count);
        Assert.Equal(0, s.Stack.UndoCount);
        Assert.Empty(model.Blocks);
    }

    [Fact]
    [Trait("AC", "AC-312")]
    public void AC312_ChooseLayer_MostFrequent_TieUsesCurrentLayer()
    {
        var (_, model) = Open([Ents.Ln(1, 0, 0, 1, 1, "A"), Ents.Ln(2, 0, 0, 1, 1, "A"), Ents.Ln(3, 0, 0, 1, 1, "0")]);
        Assert.Equal("A", SymbolFromSelection.ChooseLayer(model, [Ents.H(1), Ents.H(2), Ents.H(3)], "0"));
        Assert.Equal("0", SymbolFromSelection.ChooseLayer(model, [Ents.H(1), Ents.H(3)], "0"));
    }

    [Fact]
    [Trait("AC", "AC-315")]
    public void AC315_UserSymbol_InsertedByAddSymbolCommand_UsesUsrBlockName_AndSecondUseReusesDefinition()
    {
        var (s, model) = Open(Sample());
        var built = SymbolFromSelection.Build(model, model.ModelSpace.Select(e => e.Handle).ToList(), new Point2(0, 0), "내 심볼");
        var first = new AddSymbolCommand(s, built.Definition!, new Point2(100, 100), 2, 0, "0");
        Assert.True(s.Stack.Execute(first).IsSuccess);
        var second = new AddSymbolCommand(s, built.Definition!, new Point2(200, 100), 1, Math.PI / 2, "0");
        Assert.True(s.Stack.Execute(second).IsSuccess);
        Assert.Equal("IDP_USR_내 심볼", first.BlockName);
        Assert.True(first.CreatedDefinition);
        Assert.False(second.CreatedDefinition);
        Assert.Single(model.Blocks.Keys, k => k.StartsWith("IDP_USR_", StringComparison.Ordinal));
    }

    // ---- AC-320 라이브러리 파일 읽기 검증 -----------------------------------------------------------

    private static UserSymbolRecord Rec(string id = "id-1", string name = "A", int shapes = 1) => new()
    {
        Id = id,
        Name = name,
        CreatedUtc = "2026-12-14T00:00:00.0000000Z",
        Shapes = [.. Enumerable.Range(0, shapes).Select(i => new ShapeRecord { Kind = "line", X1 = i, Y1 = 0, X2 = i, Y2 = 1 })],
    };

    [Fact]
    [Trait("AC", "AC-313")]
    [Trait("AC", "AC-320")]
    public void AC320_Codec_RoundTrip_AllKinds_ThroughDefinition()
    {
        var (_, model) = Open(Sample());
        var built = SymbolFromSelection.Build(model, model.ModelSpace.Select(e => e.Handle).ToList(), new Point2(1, 2), "한글 이름");
        var record = UserSymbolCodec.ToRecord(built.Definition!, new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc));
        var json = UserSymbolCodec.Serialize(new UserSymbolFile { Symbols = [record] });
        var parsed = UserSymbolCodec.Parse(json);
        Assert.Equal(LibraryState.Ok, parsed.State);
        Assert.Equal(0, parsed.Skipped);
        var def = UserSymbolCodec.ToDefinition(Assert.Single(parsed.Records));
        Assert.Equal("한글 이름", def.UserName);
        Assert.Equal(built.Definition!.Id, def.Id);
        Assert.True(SymbolBlockResolver.SameContent(built.Definition.Shapes, def.Shapes));
        Assert.Contains("\"version\": 1", json);
    }

    [Theory]
    [InlineData("", LibraryState.Corrupt)]
    [InlineData("{\"version\":1,\"symbols\":[", LibraryState.Corrupt)]
    [InlineData("[]", LibraryState.Corrupt)]
    [InlineData("{\"symbols\":[]}", LibraryState.Corrupt)]
    [InlineData("{\"version\":0,\"symbols\":[]}", LibraryState.Corrupt)]
    [InlineData("{\"version\":2,\"symbols\":[]}", LibraryState.NewerVersion)]
    [InlineData("{\"version\":99,\"extra\":true}", LibraryState.NewerVersion)]
    [InlineData("{\"version\":1,\"symbols\":[]}", LibraryState.Ok)]
    [Trait("AC", "AC-320")]
    public void AC320_Parse_States(string json, LibraryState expected) => Assert.Equal(expected, UserSymbolCodec.Parse(json).State);

    [Fact]
    [Trait("AC", "AC-320")]
    public void AC320_Parse_DropsInvalidSymbols_KeepsValid_CountsSkipped()
    {
        var file = new UserSymbolFile
        {
            Symbols =
            [
                Rec("ok", "정상"),
                Rec("ok", "중복 Id"),
                Rec("dup-name", "정상"),
                Rec("bad-name", "a<b"),
                Rec("empty", "빈", shapes: 0),
                Rec("big", "큰", shapes: 1001),
                Rec("far", "먼") with { Shapes = [new ShapeRecord { Kind = "line", X1 = 1e13, X2 = 0, Y1 = 0, Y2 = 1 }] },
                Rec("unk", "모름") with { Shapes = [new ShapeRecord { Kind = "spline" }] },
                Rec("ok2", "둘째"),
            ],
        };
        var parsed = UserSymbolCodec.Parse(UserSymbolCodec.Serialize(file));
        Assert.Equal(LibraryState.Ok, parsed.State);
        Assert.Equal(["ok", "ok2"], parsed.Records.Select(r => r.Id));
        Assert.Equal(7, parsed.Skipped);
    }

    [Fact]
    [Trait("AC", "AC-320")]
    public void AC320_Parse_TooManySymbolsOrOversizedFile_IsCorrupt()
    {
        var many = new UserSymbolFile { Symbols = [.. Enumerable.Range(0, 501).Select(i => Rec("i" + i, "n" + i))] };
        Assert.Equal(LibraryState.Corrupt, UserSymbolCodec.Parse(UserSymbolCodec.Serialize(many)).State);
        Assert.Equal(LibraryState.Corrupt, UserSymbolCodec.Parse(new string(' ', UserSymbolCodec.MaxFileBytes + 1)).State);
    }

    [Fact]
    [Trait("AC", "AC-320")]
    public void AC320_Parse_NonFiniteNumbersCannotBeRepresented_NaNLiteralIsCorrupt()
    {
        var json = "{\"version\":1,\"symbols\":[{\"id\":\"a\",\"name\":\"A\",\"shapes\":[{\"kind\":\"line\",\"x1\":NaN,\"y1\":0,\"x2\":1,\"y2\":1}]}]}";
        Assert.Equal(LibraryState.Corrupt, UserSymbolCodec.Parse(json).State);
    }
}
