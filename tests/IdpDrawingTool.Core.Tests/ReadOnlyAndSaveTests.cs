using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using static IdpDrawingTool.Core.Tests.TestData;

namespace IdpDrawingTool.Core.Tests;

public class ReadOnlyAndSaveTests
{
    private static EditSession ReadOnly(DrawingModel m, ReadOnlyReason r = ReadOnlyReason.HandleSeedInvalid) => new(m, r);

    private static IEnumerable<IEditCommand> AllCommands(EditSession s) =>
    [
        new DeleteCommand([H(1)]),
        new MoveCommand([H(1)], new Vector2(1, 1)),
        new CopyCommand(s, [H(1)], new Vector2(1, 1)),
        new AddLineCommand(s, new Point2(0, 0), new Point2(1, 1)),
        new EditTextCommand(H(2), "x"),
        new ChangeLayerCommand([H(1)], Wall),
    ];

    [Theory]
    [Trait("AC", "AC-112")]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void AC112_CommandStack_Execute_ReadOnly_RejectedDocumentReadOnly_ModelUnchanged(int index)
    {
        var m = NewModel(Line(1), Text(2, "t"));
        var before = m.ModelSpace.ToList();
        var s = ReadOnly(m);
        var changes = 0;
        s.Stack.Changed += (_, _) => changes++;

        var r = s.Stack.Execute(AllCommands(s).ElementAt(index));

        Assert.Equal(ErrorCode.DocumentReadOnly, r.Error);
        Assert.Equal(before, m.ModelSpace.ToList());
        Assert.Empty(s.PendingSaveHandles);
        Assert.False(s.Stack.CanUndo);
        Assert.Equal(0, changes);
        Assert.False(s.IsDirty);
    }

    [Fact]
    [Trait("AC", "AC-112")]
    public void AC112_SetCurrentLayer_ReadOnly_Rejected_LayerUnchanged()
    {
        var s = ReadOnly(NewModel());
        Assert.Equal(ErrorCode.DocumentReadOnly, s.SetCurrentLayer(Wall).Error);
        Assert.Equal("0", s.CurrentLayer);
    }

    [Fact]
    [Trait("AC", "AC-112")]
    public void AC112_UndoRedo_ReadOnly_NoOp_CanUndoFalse()
    {
        var s = ReadOnly(NewModel(Line(1)), ReadOnlyReason.HandleCheckFailed);
        Assert.False(s.Stack.CanUndo);
        Assert.False(s.Stack.CanRedo);
        Assert.Equal(ErrorCode.DocumentReadOnly, s.Stack.Undo().Error);
        Assert.Equal(ErrorCode.DocumentReadOnly, s.Stack.Redo().Error);
        Assert.Equal(ReadOnlyReason.HandleCheckFailed, s.ReadOnlyReason);
    }

    [Fact]
    [Trait("AC", "AC-110")]
    public void AC110_ReadOnlySession_ViewOperationsStillWork()
    {
        var m = NewModel(Line(1));
        var s = ReadOnly(m);
        s.Selection.Set([H(1)]);
        Assert.True(s.IsReadOnly);
        Assert.Single(s.Selection.Handles);
        Assert.NotNull(m.Find(H(1)));
    }

    [Fact]
    [Trait("AC", "AC-113")]
    public void AC113_ReadOnlySession_EditAttempts_ThenIsDirtyFalse_ModelAndPendingUnchanged()
    {
        var m = NewModel(Line(1), Text(2, "t"));
        var s = ReadOnly(m);
        foreach (var c in AllCommands(s))
        {
            s.Stack.Execute(c);
        }

        s.Stack.Undo();
        s.Stack.Redo();
        Assert.False(s.IsDirty);
        Assert.Empty(s.PendingSaveHandles);
        Assert.Equal([Line(1), (Entity)Text(2, "t")], m.ModelSpace.ToList());
        Assert.Equal("0", m.Header.CurrentLayer);
    }

    private static DrawingDocument Doc(EditSession s) =>
        new(s.Model, new SourceInfo("/virtual/a.dwg", DwgVersion.AC1032, DateTime.UnixEpoch), s);

    [Fact]
    [Trait("AC", "AC-113")]
    public void AC113_SavePreconditions_ReadOnly_FailureDocumentReadOnly()
    {
        var doc = Doc(ReadOnly(NewModel()));
        var r = SavePreconditions.Check(doc, new SaveRequest("/virtual/a.dwg", DwgVersion.AC1032, false, false));
        Assert.Equal(ErrorCode.DocumentReadOnly, r?.Code);
        // 저장 버전이 잘못돼도 읽기 전용이 먼저다(순서 0)
        r = SavePreconditions.Check(doc, new SaveRequest("/virtual/a.dwg", DwgVersion.AC1015, true, false));
        Assert.Equal(ErrorCode.DocumentReadOnly, r?.Code);
    }

    [Theory]
    [Trait("AC", "AC-78")]
    [InlineData(DwgVersion.AC1015)]
    [InlineData(DwgVersion.AC1018)]
    public void AC78_SavePreconditions_NonWritableVersion_FailureUnsupportedSaveVersion(DwgVersion v)
    {
        var doc = Doc(Open().Session);
        var r = SavePreconditions.Check(doc, new SaveRequest("/virtual/a.dwg", v, false, false));
        Assert.Equal(ErrorCode.UnsupportedSaveVersion, r?.Code);
    }

    [Theory]
    [Trait("AC", "AC-78")]
    [InlineData(DwgVersion.AC1021)]
    [InlineData(DwgVersion.AC1024)]
    [InlineData(DwgVersion.AC1027)]
    [InlineData(DwgVersion.AC1032)]
    public void AC78_SavePreconditions_WritableVersion_Passes(DwgVersion v)
    {
        var doc = Doc(Open().Session);
        Assert.Null(SavePreconditions.Check(doc, new SaveRequest("/virtual/a.dwg", v, false, false)));
    }

    [Fact]
    [Trait("AC", "AC-78")]
    public void AC78_WritableVersions_Exactly_AC1021_AC1024_AC1027_AC1032_NoLegacy()
    {
        Assert.Equal([DwgVersion.AC1021, DwgVersion.AC1024, DwgVersion.AC1027, DwgVersion.AC1032], SaveVersionPolicy.WritableVersions);
        Assert.DoesNotContain(DwgVersion.AC1015, SaveVersionPolicy.WritableVersions);
        Assert.DoesNotContain(DwgVersion.AC1018, SaveVersionPolicy.WritableVersions);
        Assert.Contains(SaveVersionPolicy.DefaultSaveVersion, SaveVersionPolicy.WritableVersions);
    }

    [Theory]
    [Trait("AC", "AC-78")]
    [InlineData(DwgVersion.AC1021, false)]
    [InlineData(DwgVersion.AC1024, false)]
    [InlineData(DwgVersion.AC1027, true)]
    [InlineData(DwgVersion.AC1032, true)]
    public void AC78_SaveVersionPolicy_WritableSource_SameVersion_NoChoice_EvenForSaveAs(DwgVersion source, bool isSaveAs)
    {
        var d = SaveVersionPolicy.Resolve(source, isSaveAs);
        Assert.Equal(source, d.InitialVersion);
        Assert.False(d.NeedsVersionChoice);
        Assert.False(d.ShowDowngradeNotice);
    }

    [Theory]
    [Trait("AC", "AC-107")]
    [InlineData(DwgVersion.AC1015, false)]
    [InlineData(DwgVersion.AC1015, true)]
    [InlineData(DwgVersion.AC1018, false)]
    [InlineData(DwgVersion.AC1018, true)]
    public void AC107_SaveVersionPolicy_LegacySource_NeedsChoice_ShowsNotice_InitialAc1032(DwgVersion source, bool isSaveAs)
    {
        var d = SaveVersionPolicy.Resolve(source, isSaveAs);
        Assert.Equal(DwgVersion.AC1032, d.InitialVersion);
        Assert.True(d.NeedsVersionChoice);
        Assert.True(d.ShowDowngradeNotice);
    }

    [Fact]
    [Trait("AC", "AC-108")]
    public void AC108_AfterSavingLegacySourceAsAc1032_PolicyNoLongerAsksForChoice()
    {
        // 저장 성공 뒤 Source.Version을 갱신하면(어댑터·UI 몫) 다음 Ctrl+S는 선택 창 없이 같은 버전이다.
        var doc = Doc(Open().Session);
        doc.Source = doc.Source with { Version = DwgVersion.AC1015 };
        Assert.True(SaveVersionPolicy.Resolve(doc.Source.Version, false).NeedsVersionChoice);
        doc.Source = doc.Source with { Version = DwgVersion.AC1032 };
        Assert.False(SaveVersionPolicy.Resolve(doc.Source.Version, false).NeedsVersionChoice);
    }

    [Theory]
    [Trait("AC", "AC-110")]
    [InlineData(0x100UL, 0x100UL, ReadOnlyReason.HandleSeedInvalid)] // 같음 = 비정상
    [InlineData(0x50UL, 0x100UL, ReadOnlyReason.HandleSeedInvalid)] // 낮춤
    [InlineData(0x101UL, 0x100UL, null)] // 최대 + 1 = 정상
    [InlineData(1UL, 0UL, null)]
    public void AC110_HandleSeedCheck_Boundary(ulong seed, ulong max, ReadOnlyReason? expected) =>
        Assert.Equal(expected, HandleSeedCheck.Evaluate(new Handle(seed), new Handle(max)));

    [Theory]
    [Trait("AC", "AC-78")]
    [InlineData("AC1015", true, DwgVersion.AC1015)]
    [InlineData("AC1032", true, DwgVersion.AC1032)]
    [InlineData("AC1014", false, default(DwgVersion))]
    [InlineData("AC1033", false, default(DwgVersion))]
    [InlineData("1032", false, default(DwgVersion))]
    [InlineData(null, false, default(DwgVersion))]
    public void AC78_DwgVersion_TryParseCode(string? code, bool ok, DwgVersion expected)
    {
        Assert.Equal(ok, DwgVersionExtensions.TryParseCode(code, out var v));
        Assert.Equal(expected, v);
    }

    [Fact]
    [Trait("AC", "AC-112")]
    public void AC112_ErrorCodes_ContainContractCodes()
    {
        foreach (var name in new[] { "DocumentReadOnly", "SessionCorrupted", "UnsupportedSaveVersion", "SameFile", "Unexpected" })
        {
            Assert.True(Enum.IsDefined(typeof(ErrorCode), name), name);
        }
    }
}
