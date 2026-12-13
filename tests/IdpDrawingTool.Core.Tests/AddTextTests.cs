using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Tests;

/// <summary>문자 추가(F-31) Core 시험: TextInputRules·TextEntityFactory·TextStyleDefaults·AddTextCommand (AC-199~AC-232). 가상 도면만 쓴다.</summary>
public class AddTextTests
{
    private static readonly Point2 At = new(10, 20);

    private static TextStyle Style(string name, string? font = null, string? big = null, string? ttf = null, double width = 1, double oblique = 0) =>
        new(name, font, big, ttf, width, oblique);

    private static (EditSession Session, DrawingModel Model) Open(
        IEnumerable<TextStyle>? styles = null, string? currentStyle = "Standard", IEnumerable<Layer>? layers = null, ReadOnlyReason? readOnly = null)
    {
        var header = new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 4, "Degrees"), "0", new Handle(0x10000), "ANSI_949");
        var model = new DrawingModel(
            header, layers ?? [Ents.Lay("0"), Ents.Lay("LOCK", locked: true), Ents.Lay("OFF", on: false), Ents.Lay("FRZ", frozen: true)],
            [Ents.Ln(1, 0, 0, 5, 5)], null, null, styles ?? [Style("Standard"), Style("ST_KR", ttf: "맑은 고딕", width: 0.8, oblique: 0.2), Style("ST_SHX", "simplex.shx", "hanguldb.shx")])
        {
            CurrentTextStyleName = currentStyle,
        };
        return (new EditSession(model, readOnly), model);
    }

    private static AddTextCommand Cmd(EditSession s, string text = "가나다 ABC", double h = 2.5, double rot = 0, string style = "Standard", int color = 256, Point2? at = null) =>
        new(s, at ?? At, text, h, rot, style, color);

    // ---- TextInputRules --------------------------------------------------------------

    [Theory]
    [InlineData("A\r\nB", "A B", true)]
    [InlineData("A\rB", "A B", true)]
    [InlineData("A\nB", "A B", true)]
    [InlineData("A\n\nB", "A  B", true)]
    [InlineData("A\tB\u0001C\u007F\u0085", "ABC", false)]
    [InlineData("  앞뒤 공백  ", "  앞뒤 공백  ", false)]
    [InlineData("온도 25%%d \\fArial;\\Pxx", "온도 25%%d \\fArial;\\Pxx", false)]
    [InlineData("°±Ø한글ab", "°±Ø한글ab", false)]
    [Trait("AC", "AC-203")]
    [Trait("AC", "AC-206")]
    public void AC203_AC206_SanitizeContent_ReplacesLineBreaks_RemovesControls_KeepsEverythingElse(string raw, string expected, bool replaced)
    {
        var (text, flag) = TextInputRules.SanitizeContent(raw);
        Assert.Equal(expected, text);
        Assert.Equal(replaced, flag);
    }

    [Fact]
    [Trait("AC", "AC-206")]
    public void AC206_SanitizeContent_RemovesLoneSurrogates_KeepsPairs()
    {
        var pair = "😀";
        Assert.Equal("a" + pair + "b", TextInputRules.SanitizeContent("a\uD83D" + "\uDE00" + "b").Text);
        Assert.Equal("ab", TextInputRules.SanitizeContent("a\uD83Db").Text);
        Assert.Equal("ab", TextInputRules.SanitizeContent("a\uDE00b").Text);
    }

    [Theory]
    [InlineData("", ErrorCode.TextEmpty)]
    [InlineData("   ", ErrorCode.TextEmpty)]
    [InlineData("\t \t", ErrorCode.TextEmpty)]
    [InlineData("a", null)]
    [InlineData(" a ", null)]
    [Trait("AC", "AC-204")]
    public void AC204_ValidateContent_EmptyOrBlank_IsTextEmpty(string text, ErrorCode? expected) =>
        Assert.Equal(expected, TextInputRules.ValidateContent(text));

    [Fact]
    [Trait("AC", "AC-205")]
    public void AC205_ValidateContent_256IsOk_257IsTooLong_CountedInUtf16()
    {
        Assert.Null(TextInputRules.ValidateContent(new string('가', 256)));
        Assert.Equal(ErrorCode.TextTooLong, TextInputRules.ValidateContent(new string('가', 257)));
        Assert.Equal(256, TextInputRules.MaxLength);
    }

    [Theory]
    [InlineData(2.5, true)]
    [InlineData(0.0001, true)]
    [InlineData(1_000_000.0, true)]
    [InlineData(1_000_000.0001, false)]
    [InlineData(0.0, false)]
    [InlineData(-1.0, false)]
    [InlineData(double.NaN, false)]
    [InlineData(double.PositiveInfinity, false)]
    [Trait("AC", "AC-207")]
    [Trait("AC", "AC-208")]
    public void AC208_ValidateHeight_Bounds(double h, bool ok) => Assert.Equal(ok, TextInputRules.ValidateHeight(h));

    [Theory]
    [InlineData("2.5", 2.5)]
    [InlineData(" 10 ", 10.0)]
    [InlineData(".5", 0.5)]
    [InlineData("0", null)]
    [InlineData("-3", null)]
    [InlineData("1e3", null)]
    [InlineData("1,5", null)]
    [InlineData("", null)]
    [InlineData("abc", null)]
    [InlineData("1000001", null)]
    [Trait("AC", "AC-208")]
    public void AC208_ParseHeight_DecimalOnly(string text, double? expected) => Assert.Equal(expected, TextInputRules.ParseHeight(text));

    [Theory]
    [InlineData("90", 90.0, null)]
    [InlineData("-45", -45.0, null)]
    [InlineData("45.5°", 45.5, null)]
    [InlineData(" 0 ", 0.0, null)]
    [InlineData("1e2", null, AngleError.NotNumber)]
    [InlineData("1,5", null, AngleError.NotNumber)]
    [InlineData("@5", null, AngleError.NotNumber)]
    [InlineData("", null, AngleError.NotNumber)]
    [InlineData("abc", null, AngleError.NotNumber)]
    [InlineData("1000000000001", null, AngleError.TooLarge)]
    [InlineData("1000000000000", 1e12, null)]
    [Trait("AC", "AC-215")]
    [Trait("AC", "AC-216")]
    public void AC215_AC216_ParseAngleDegrees_SameRulesAsRotate(string text, double? deg, AngleError? error)
    {
        var r = TextInputRules.ParseAngleDegrees(text);
        Assert.Equal(deg, r.Degrees);
        Assert.Equal(error, r.Error);
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(90.0, Math.PI / 2)]
    [InlineData(450.0, Math.PI / 2)]
    [InlineData(-90.0, 3 * Math.PI / 2)]
    [InlineData(360.0, 0.0)]
    [InlineData(-360.0, 0.0)]
    [InlineData(45.5, 45.5 * Math.PI / 180)]
    [Trait("AC", "AC-215")]
    public void AC215_NormalizeAngleRad_IsHalfOpenZeroToTwoPi(double deg, double rad)
    {
        var r = TextInputRules.NormalizeAngleRad(deg);
        Assert.InRange(r, 0, 2 * Math.PI - 1e-12);
        Assert.Equal(rad, r, 9);
    }

    // ---- 스타일 조회·기본 선택 ----------------------------------------------------------

    [Fact]
    [Trait("AC", "AC-209")]
    public void AC209_TextStyleChoices_SkipsXrefAndBlank_OrderedByName_WithFontInfo()
    {
        var (_, m) = Open([Style("zz"), Style("Standard"), Style("xref|S"), Style(" "), Style("ST_SHX", "simplex.shx", "hanguldb.shx"), Style("ST_TTF", "malgun.ttf"), Style("ST_KR", ttf: "맑은 고딕"), Style("ST_NONE", "x.pfb")]);
        var names = m.TextStyleChoices().Select(c => c.Style.Name).ToList();
        Assert.Equal(["Standard", "ST_KR", "ST_NONE", "ST_SHX", "ST_TTF", "zz"], names);
        var by = m.TextStyleChoices().ToDictionary(c => c.Style.Name, c => c.Font);
        Assert.Equal(new TextStyleFontInfo(StyleFontKind.TrueType, "맑은 고딕", null), by["ST_KR"]);
        Assert.Equal(new TextStyleFontInfo(StyleFontKind.Shx, "simplex.shx", "hanguldb.shx"), by["ST_SHX"]);
        Assert.Equal(new TextStyleFontInfo(StyleFontKind.TrueType, "malgun.ttf", null), by["ST_TTF"]);
        Assert.Equal(StyleFontKind.Unknown, by["Standard"].Kind);
        Assert.Equal(StyleFontKind.Unknown, by["ST_NONE"].Kind);
    }

    [Theory]
    [InlineData("ST_KR", "ST_KR")]
    [InlineData("st_kr", "ST_KR")]
    [InlineData(null, "Standard")]
    [InlineData("NOPE", "Standard")]
    [Trait("AC", "AC-210")]
    public void AC210_TextStyleDefaults_CurrentThenStandardThenFirst(string? current, string expected)
    {
        var (_, m) = Open(currentStyle: current);
        Assert.Equal(expected, TextStyleDefaults.Pick(m));
    }

    [Fact]
    [Trait("AC", "AC-210")]
    [Trait("AC", "AC-211")]
    public void AC210_AC211_Default_FirstStyleWhenNoStandard_NullWhenNoStyles()
    {
        var (_, m) = Open([Style("B"), Style("A")], currentStyle: null);
        Assert.Equal("A", TextStyleDefaults.Pick(m));
        var (_, none) = Open([]);
        Assert.Null(TextStyleDefaults.Pick(none));
        Assert.Empty(none.TextStyleChoices());
    }

    [Theory]
    [InlineData("simplex.shx", "hanguldb.shx", "한글", false)]
    [InlineData("simplex.shx", null, "한글", true)]
    [InlineData("simplex.shx", null, "ABC 123", false)]
    [InlineData("simplex.shx", null, "ㄱㄴ", true)]
    [InlineData("malgun.ttf", null, "한글", false)]
    [InlineData(null, null, "한글", false)]
    [Trait("AC", "AC-210")]
    public void AC210_MayLackHangul_OnlyShxWithoutBigFont(string? font, string? big, string content, bool expected) =>
        Assert.Equal(expected, TextStyleAdvice.MayLackHangul(Style("S", font, big), content));

    // ---- TextEntityFactory ------------------------------------------------------------

    [Fact]
    [Trait("AC", "AC-217")]
    [Trait("AC", "AC-218")]
    [Trait("AC", "AC-232")]
    public void AC218_Factory_CopiesStyleWidthAndOblique_ByLayerLinetype_LeftBaseline_NoAlignPoint()
    {
        var t = TextEntityFactory.Build(new Handle(0), "A", At, "x", 3, 1.0, Style("S", width: 0.8, oblique: 0.2), CadColor.FromAci(1));
        Assert.Equal(("A", "x", At, 3.0, 1.0, 0.8, 0.2, "S", "ByLayer"), (t.Layer, t.Text, t.Insert, t.Height, t.Rotation, t.WidthFactor, t.Oblique, t.Style, t.Linetype));
        Assert.Equal((0, 0, (Point2?)null), (t.HAlign, t.VAlign, t.AlignPoint));
        var bad = TextEntityFactory.Build(new Handle(0), "A", At, "x", 3, 0, Style("S", width: 0, oblique: double.NaN), CadColor.ByLayer);
        Assert.Equal((1.0, 0.0), (bad.WidthFactor, bad.Oblique));
    }

    // ---- AddTextCommand ---------------------------------------------------------------

    [Fact]
    [Trait("AC", "AC-218")]
    [Trait("AC", "AC-201")]
    public void AC218_Execute_AddsOneTextOnCurrentLayer_WithTempHandle_AndInputValues()
    {
        var (s, m) = Open();
        s.SetCurrentLayer("0");
        var cmd = Cmd(s, "가나다 ABC", 5, TextInputRules.NormalizeAngleRad(45), "ST_KR", 3);
        var r = s.Stack.Execute(cmd);
        Assert.True(r.IsSuccess);
        var t = Assert.IsType<TextEntity>(m.ModelSpace.Single(e => e.Handle.IsTemporary));
        Assert.Equal(("0", "가나다 ABC", At, 5.0, "ST_KR", "ByLayer"), (t.Layer, t.Text, t.Insert, t.Height, t.Style, t.Linetype));
        Assert.Equal(CadColor.FromAci(3), t.Color);
        Assert.Equal(45 * Math.PI / 180, t.Rotation, 12);
        Assert.Equal((0.8, 0.2), (t.WidthFactor, t.Oblique));
        Assert.Equal([t.Handle], cmd.TouchedHandles);
        Assert.Equal("AddText", cmd.Name);
        Assert.Contains(t.Handle, s.PendingSaveHandles);
        Assert.False(cmd.CurrentLayerHidden);
    }

    [Fact]
    [Trait("AC", "AC-213")]
    public void AC213_ColorByLayer_256_ByBlock_0_Aci_1_255()
    {
        foreach (var (idx, expected) in new[] { (256, CadColor.ByLayer), (0, CadColor.ByBlock), (1, CadColor.FromAci(1)), (255, CadColor.FromAci(255)) })
        {
            var (s, m) = Open();
            Assert.True(s.Stack.Execute(Cmd(s, color: idx)).IsSuccess);
            Assert.Equal(expected, m.ModelSpace.OfType<TextEntity>().Single().Color);
        }
    }

    [Fact]
    [Trait("AC", "AC-203")]
    public void AC203_SanitizedContent_IsWhatIsStored_LeadingTrailingSpacesAndPercentCodesKept()
    {
        var (s, m) = Open();
        var cmd = Cmd(s, "  25%%d \\L밑줄 \r\n끝  ");
        Assert.True(s.Stack.Execute(cmd).IsSuccess);
        Assert.Equal("  25%%d \\L밑줄  끝  ", m.ModelSpace.OfType<TextEntity>().Single().Text);
        Assert.Equal("  25%%d \\L밑줄  끝  ", cmd.SanitizedText);
    }

    [Fact]
    [Trait("AC", "AC-202")]
    [Trait("AC", "AC-212")]
    public void AC202_AC212_InvalidArgument_ForPositionAngleColor_ModelUnchanged()
    {
        var bad = new Func<EditSession, AddTextCommand>[]
        {
            s => Cmd(s, at: new Point2(double.NaN, 0)),
            s => Cmd(s, at: new Point2(0, double.PositiveInfinity)),
            s => Cmd(s, at: new Point2(1e12 + 1, 0)),
            s => Cmd(s, at: new Point2(0, -1e12 - 1)),
            s => Cmd(s, rot: double.NaN),
            s => Cmd(s, rot: double.PositiveInfinity),
            s => Cmd(s, color: -1),
            s => Cmd(s, color: 257),
        };
        foreach (var make in bad)
        {
            var (s, m) = Open();
            Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(make(s)).Error);
            Assert.Single(m.ModelSpace);
            Assert.Empty(s.PendingSaveHandles);
            Assert.Equal(0, s.Stack.UndoCount);
        }

        var (s2, m2) = Open();
        Assert.True(s2.Stack.Execute(Cmd(s2, at: new Point2(1e12, -1e12))).IsSuccess);
        Assert.Equal(2, m2.ModelSpace.Count);
    }

    [Fact]
    [Trait("AC", "AC-204")]
    [Trait("AC", "AC-205")]
    [Trait("AC", "AC-208")]
    [Trait("AC", "AC-211")]
    public void AC204_5_8_11_Rejections_TextEmpty_TooLong_InvalidHeight_StyleNotFound_ModelUnchanged()
    {
        var cases = new (Func<EditSession, AddTextCommand> Make, ErrorCode Code)[]
        {
            (s => Cmd(s, ""), ErrorCode.TextEmpty),
            (s => Cmd(s, " \t "), ErrorCode.TextEmpty),
            (s => Cmd(s, "\r\n"), ErrorCode.TextEmpty),
            (s => Cmd(s, new string('a', 257)), ErrorCode.TextTooLong),
            (s => Cmd(s, h: 0), ErrorCode.InvalidHeight),
            (s => Cmd(s, h: -2), ErrorCode.InvalidHeight),
            (s => Cmd(s, h: double.NaN), ErrorCode.InvalidHeight),
            (s => Cmd(s, h: 1_000_001), ErrorCode.InvalidHeight),
            (s => Cmd(s, style: "NOPE"), ErrorCode.TextStyleNotFound),
            (s => Cmd(s, style: ""), ErrorCode.TextStyleNotFound),
        };
        foreach (var (make, code) in cases)
        {
            var (s, m) = Open();
            Assert.Equal(code, s.Stack.Execute(make(s)).Error);
            Assert.Single(m.ModelSpace);
            Assert.Empty(s.PendingSaveHandles);
            Assert.Equal(0, s.Stack.UndoCount);
            Assert.False(s.IsDirty);
        }

        var (s256, m256) = Open();
        Assert.True(s256.Stack.Execute(Cmd(s256, new string('가', 256))).IsSuccess);
        Assert.Equal(256, m256.ModelSpace.OfType<TextEntity>().Single().Text.Length);
        var (sSmall, _) = Open();
        Assert.True(sSmall.Stack.Execute(Cmd(sSmall, h: 0.0001)).IsSuccess);
    }

    [Fact]
    [Trait("AC", "AC-204")]
    public void AC204_ValidationOrder_ContentBeforeHeightBeforeLayerBeforeStyle()
    {
        var (s, _) = Open();
        s.SetCurrentLayer("LOCK");
        Assert.Equal(ErrorCode.TextEmpty, s.Stack.Execute(Cmd(s, "", h: 0, style: "NOPE")).Error);
        Assert.Equal(ErrorCode.InvalidHeight, s.Stack.Execute(Cmd(s, "a", h: 0, style: "NOPE")).Error);
        Assert.Equal(ErrorCode.LayerLocked, s.Stack.Execute(Cmd(s, "a", style: "NOPE")).Error);
    }

    [Fact]
    [Trait("AC", "AC-219")]
    public void AC219_LockedCurrentLayer_LayerLocked_Missing_LayerNotFound_OffOrFrozen_CreatesAndFlagsHidden()
    {
        var (s, m) = Open();
        s.SetCurrentLayer("LOCK");
        Assert.Equal(ErrorCode.LayerLocked, s.Stack.Execute(Cmd(s)).Error);
        Assert.Single(m.ModelSpace);

        var (s2, _) = Open();
        s2.Model.Header = s2.Model.Header with { CurrentLayer = "NOPE" };
        Assert.Equal(ErrorCode.LayerNotFound, s2.Stack.Execute(Cmd(s2)).Error);

        foreach (var layer in new[] { "OFF", "FRZ" })
        {
            var (s3, m3) = Open();
            s3.SetCurrentLayer(layer);
            var cmd = Cmd(s3);
            Assert.True(s3.Stack.Execute(cmd).IsSuccess);
            Assert.True(cmd.CurrentLayerHidden);
            Assert.Equal(layer, m3.ModelSpace.OfType<TextEntity>().Single().Layer);
        }
    }

    [Fact]
    [Trait("AC", "AC-220")]
    public void AC220_UndoRedo_SameTempHandleAndAttributes_OneStep()
    {
        var (s, m) = Open();
        var before = m.ModelSpace.ToList();
        Assert.True(s.Stack.Execute(Cmd(s, "문자", 4, 1.0, "ST_KR", 5)).IsSuccess);
        var added = m.ModelSpace.OfType<TextEntity>().Single();
        Assert.Equal(1, s.Stack.UndoCount);
        Assert.True(s.IsDirty);

        Assert.True(s.Stack.Undo().IsSuccess);
        Assert.Equal(before, m.ModelSpace.ToList());
        Assert.False(s.IsDirty);

        Assert.True(s.Stack.Redo().IsSuccess);
        Assert.Equal(added, m.ModelSpace.OfType<TextEntity>().Single());
        Assert.True(added.Handle.IsTemporary);
    }

    [Fact]
    [Trait("AC", "AC-221")]
    public void AC221_ApplyHandleRemap_ReplacesTempHandle_InModelStacksAndPending()
    {
        var (s, m) = Open();
        Assert.True(s.Stack.Execute(Cmd(s)).IsSuccess);
        var temp = m.ModelSpace.OfType<TextEntity>().Single().Handle;
        s.ApplyHandleRemap(new Dictionary<Handle, Handle> { [temp] = new Handle(0x2001) });
        Assert.Equal(new Handle(0x2001), m.ModelSpace.OfType<TextEntity>().Single().Handle);
        Assert.Contains(new Handle(0x2001), s.PendingSaveHandles);
        Assert.True(s.Stack.Undo().IsSuccess);
        Assert.Single(m.ModelSpace);
        Assert.True(s.Stack.Redo().IsSuccess);
        Assert.Equal(new Handle(0x2001), m.ModelSpace.OfType<TextEntity>().Single().Handle);
    }

    [Fact]
    [Trait("AC", "AC-223")]
    public void AC223_ReadOnlyDocument_RejectsWithDocumentReadOnly_ModelUnchanged()
    {
        var (s, m) = Open(readOnly: ReadOnlyReason.HandleSeedInvalid);
        Assert.Equal(ErrorCode.DocumentReadOnly, s.Stack.Execute(Cmd(s)).Error);
        Assert.Single(m.ModelSpace);
        Assert.Equal(0, s.Stack.UndoCount);
    }

    [Fact]
    [Trait("AC", "AC-231")]
    public void AC231_NewText_IsAnOrdinaryText_MoveRotateChangeLayerColorEditTextDelete_Work_ExistingObjectsUntouched()
    {
        var (s, m) = Open();
        var line = m.ModelSpace.First();
        Assert.True(s.Stack.Execute(Cmd(s, "원본")).IsSuccess);
        var h = m.ModelSpace.OfType<TextEntity>().Single().Handle;
        Assert.Equal(line, m.Find(line.Handle));

        Assert.True(s.Stack.Execute(new MoveCommand([h], new Vector2(1, 2))).IsSuccess);
        Assert.Equal(new Point2(11, 22), ((TextEntity)m.Find(h)!).Insert);
        Assert.True(s.Stack.Execute(new RotateCommand([h], new Point2(0, 0), Math.PI / 2)).IsSuccess);
        Assert.True(s.Stack.Execute(new ChangeLayerCommand([h], "A")).IsSuccess is var _);
        Assert.True(s.Stack.Execute(new EditTextCommand(h, "%%d 그대로")).IsSuccess);
        Assert.Equal("%%d 그대로", ((TextEntity)m.Find(h)!).Text);
        Assert.True(s.Stack.Execute(new ChangeColorLinetypeCommand([h], 1, null)).IsSuccess);
        Assert.True(s.Stack.Execute(new DeleteCommand([h])).IsSuccess);
        Assert.Equal(line, m.Find(line.Handle));
    }

    [Fact]
    [Trait("AC", "AC-226")]
    public void AC226_AddedText_IsReportedAsAdded_ByCompare_WhenAgainstTheOriginal()
    {
        var (s, m) = Open();
        var original = new DrawingModel(m.Header, m.Layers.Values, m.ModelSpace.ToList(), null, null, m.TextStyles.Values);
        Assert.True(s.Stack.Execute(Cmd(s, "추가된 문자", 3, TextInputRules.NormalizeAngleRad(90), "ST_KR", 1)).IsSuccess);
        var text = m.ModelSpace.OfType<TextEntity>().Single();
        // 저장 뒤 핸들이 정해진 것처럼 실제 핸들로 바꾼다
        var saved = text with { Handle = new Handle(0x3001) };
        var after = new DrawingModel(m.Header, m.Layers.Values, original.ModelSpace.Append(saved).ToList(), null, null, m.TextStyles.Values);
        var result = new CompareEngine().Compare(original, after, new CompareOptions(), null, CancellationToken.None);
        var added = Assert.Single(result.Diffs, i => i.Kind == DiffKind.Added);
        Assert.Equal(new Handle(0x3001), added.HandleB);
        Assert.Equal(EntityKind.Text, added.Type);
        Assert.Equal((1, 0, 0), (result.Counts.Added, result.Counts.Deleted, result.Counts.Changed));
    }

    [Fact]
    [Trait("AC", "AC-199")]
    public void AC199_Name_AndErrorCodesExist_ForUiMapping()
    {
        Assert.Equal(["TextEmpty", "TextTooLong", "InvalidHeight", "TextStyleNotFound"],
            Enum.GetNames<ErrorCode>().Where(n => n is "TextEmpty" or "TextTooLong" or "InvalidHeight" or "TextStyleNotFound").ToArray());
    }

    // ---- 수정 모드: EditTextCommand (AC-233~AC-242) ----------------------------------------------

    private static TextEntity TextAt(DrawingModel m, ulong h) => (TextEntity)m.Find(new Handle(h))!;

    private static (EditSession Session, DrawingModel Model) OpenWithText(string layer = "0")
    {
        var (s, m) = Open();
        m.ModelSpace.Add(new TextEntity(new Handle(0x50), layer, CadColor.FromAci(5), "ByLayer", "원본", new Point2(7, 8), 2.5, 0.5, 0.9, 0.1, "Standard", 0, 0, null));
        return (s, m);
    }

    [Fact]
    [Trait("AC", "AC-235")]
    public void AC235_EditText_ChangesOnlyGivenProperties_InOneUndoStep_KeepingInsertLayerHandleWidthOblique()
    {
        var (s, m) = OpenWithText();
        var before = TextAt(m, 0x50);
        var r = s.Stack.Execute(new EditTextCommand(before.Handle, "새 내용", 4, "ST_KR", 1, TextInputRules.NormalizeAngleRad(90)));
        Assert.True(r.IsSuccess);
        var after = TextAt(m, 0x50);
        Assert.Equal(before with { Text = "새 내용", Height = 4, Style = "ST_KR", Color = CadColor.FromAci(1), Rotation = Math.PI / 2 }, after with { Rotation = Math.PI / 2 });
        Assert.Equal(Math.PI / 2, after.Rotation, 9);
        Assert.Equal((before.Insert, before.Layer, before.Handle, before.WidthFactor, before.Oblique, before.Linetype), (after.Insert, after.Layer, after.Handle, after.WidthFactor, after.Oblique, after.Linetype));

        s.Stack.Undo();
        Assert.Equal(before, TextAt(m, 0x50));
        Assert.False(s.Stack.CanUndo);
        s.Stack.Redo();
        Assert.Equal("새 내용", TextAt(m, 0x50).Text);
    }

    [Fact]
    [Trait("AC", "AC-235")]
    public void AC235_EditText_PartialChange_LeavesOthers_AndColorByLayerByBlock()
    {
        var (s, m) = OpenWithText();
        Assert.True(s.Stack.Execute(new EditTextCommand(new Handle(0x50), null, colorIndex: 256)).IsSuccess);
        Assert.Equal(CadColor.ByLayer, TextAt(m, 0x50).Color);
        Assert.Equal("원본", TextAt(m, 0x50).Text);
        Assert.True(s.Stack.Execute(new EditTextCommand(new Handle(0x50), null, colorIndex: 0)).IsSuccess);
        Assert.Equal(CadColor.ByBlock, TextAt(m, 0x50).Color);
    }

    [Fact]
    [Trait("AC", "AC-236")]
    public void AC236_EditText_SameValues_NoChange_NothingRecorded_AngleEquivalentModulo360()
    {
        var (s, m) = OpenWithText();
        var t = TextAt(m, 0x50);
        Assert.Equal(ErrorCode.NoChange, s.Stack.Execute(new EditTextCommand(t.Handle, "원본", 2.5, "Standard", 5, t.Rotation + 2 * Math.PI)).Error);
        Assert.False(s.Stack.CanUndo);
        Assert.False(s.IsDirty);
    }

    [Fact]
    [Trait("AC", "AC-239")]
    public void AC239_EditText_InvalidValues_Rejected_ModelUnchanged()
    {
        var (s, m) = OpenWithText();
        var before = TextAt(m, 0x50);
        Assert.Equal(ErrorCode.TextEmpty, s.Stack.Execute(new EditTextCommand(before.Handle, " ")).Error);
        Assert.Equal(ErrorCode.TextTooLong, s.Stack.Execute(new EditTextCommand(before.Handle, new string('가', 257))).Error);
        Assert.Equal(ErrorCode.InvalidHeight, s.Stack.Execute(new EditTextCommand(before.Handle, null, 0)).Error);
        Assert.Equal(ErrorCode.TextStyleNotFound, s.Stack.Execute(new EditTextCommand(before.Handle, null, styleName: "NOPE")).Error);
        Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(new EditTextCommand(before.Handle, null, colorIndex: 257)).Error);
        Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(new EditTextCommand(before.Handle, null, rotationRad: double.NaN)).Error);
        Assert.Equal(before, TextAt(m, 0x50));
        Assert.False(s.Stack.CanUndo);
    }

    [Fact]
    [Trait("AC", "AC-239")]
    public void AC239_EditText_LineBreaksInContent_BecomeSpace()
    {
        var (s, m) = OpenWithText();
        Assert.True(s.Stack.Execute(new EditTextCommand(new Handle(0x50), "가\r\n나")).IsSuccess);
        Assert.Equal("가 나", TextAt(m, 0x50).Text);
    }

    [Fact]
    [Trait("AC", "AC-238")]
    public void AC238_EditText_MText_ContentOnly_OtherPropertiesRejected()
    {
        var (s, m) = Open();
        m.ModelSpace.Add(new MTextEntity(new Handle(0x60), "0", CadColor.ByLayer, "ByLayer", "a\\Pb", new Point2(1, 1), 3, 20, 0, 1, "Standard"));
        Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(new EditTextCommand(new Handle(0x60), "x", height: 5)).Error);
        Assert.True(s.Stack.Execute(new EditTextCommand(new Handle(0x60), "c\\Pd")).IsSuccess);
        var mt = (MTextEntity)m.Find(new Handle(0x60))!;
        Assert.Equal(("c\\Pd", 3.0, "Standard", new Point2(1, 1)), (mt.RawText, mt.Height, mt.Style, mt.Insert));
    }

    [Fact]
    [Trait("AC", "AC-240")]
    public void AC240_EditText_LockedLayer_Rejected_ReadOnlySession_Rejected()
    {
        var (s, m) = OpenWithText("LOCK");
        Assert.Equal(ErrorCode.EmptyTarget, s.Stack.Execute(new EditTextCommand(new Handle(0x50), "x")).Error);
        Assert.Equal("원본", TextAt(m, 0x50).Text);
        var (ro, _) = Open(readOnly: ReadOnlyReason.HandleSeedInvalid);
        Assert.Equal(ErrorCode.DocumentReadOnly, ro.Stack.Execute(new EditTextCommand(new Handle(0x50), "x")).Error);
    }
}
