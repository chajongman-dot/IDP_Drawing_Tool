using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using static IdpDrawingTool.Core.Tests.TestData;

namespace IdpDrawingTool.Core.Tests;

public class EditCommandTests
{
    [Fact]
    [Trait("AC", "AC-89")]
    public void AC89_Delete_RemovesEntities_UndoRestoresInOriginalOrder()
    {
        var (s, m) = Open(Line(1), Line(2), Line(3), Line(4));
        Assert.True(s.Stack.Execute(new DeleteCommand([H(2), H(4)])).IsSuccess);
        Assert.Equal([1UL, 3UL], m.ModelSpace.Select(e => e.Handle.Value));

        s.Stack.Undo();
        Assert.Equal([1UL, 2UL, 3UL, 4UL], m.ModelSpace.Select(e => e.Handle.Value));
        s.Stack.Redo();
        Assert.Equal([1UL, 3UL], m.ModelSpace.Select(e => e.Handle.Value));
    }

    [Fact]
    [Trait("AC", "AC-89")]
    public void AC89_Delete_EmptySelection_RejectedEmptyTarget_NothingRecorded()
    {
        var (s, m) = Open(Line(1));
        var r = s.Stack.Execute(new DeleteCommand([]));
        Assert.Equal(ErrorCode.EmptyTarget, r.Error);
        Assert.False(s.Stack.CanUndo);
        Assert.False(s.IsDirty);
        Assert.Empty(s.PendingSaveHandles);
        Assert.Single(m.ModelSpace);
    }

    [Fact]
    [Trait("AC", "AC-89")]
    public void AC89_Delete_UnknownHandle_Rejected()
    {
        var (s, _) = Open(Line(1));
        Assert.Equal(ErrorCode.EmptyTarget, s.Stack.Execute(new DeleteCommand([H(99)])).Error);
    }

    [Fact]
    [Trait("AC", "AC-89")]
    public void AC89_Delete_DuplicateHandles_DeletedOnce_InsertAttribsTouched()
    {
        var (s, m) = Open(Insert(1, 2), Line(3));
        Assert.True(s.Stack.Execute(new DeleteCommand([H(1), H(1)])).IsSuccess);
        Assert.Equal([3UL], m.ModelSpace.Select(e => e.Handle.Value));
        Assert.Contains(H(2), s.PendingSaveHandles);
    }

    [Fact]
    [Trait("AC", "AC-90")]
    public void AC90_Move_DisplacesGeometry_OtherPropertiesSame()
    {
        var (s, m) = Open(Line(1, Wall), Text(2, "hi", Wall));
        s.Stack.Execute(new MoveCommand([H(1), H(2)], new Vector2(3, -4)));

        var line = Assert.IsType<LineEntity>(m.Find(H(1)));
        Assert.Equal(new Point2(3, -4), line.Start);
        Assert.Equal(new Point2(13, -4), line.End);
        Assert.Equal(Line(1, Wall) with { Start = line.Start, End = line.End }, line);

        var text = Assert.IsType<TextEntity>(m.Find(H(2)));
        Assert.Equal(new Point2(8, 1), text.Insert);
        Assert.Equal("hi", text.Text);
        Assert.Equal(2.5, text.Height);
    }

    public static TheoryData<Entity> AllKinds() => new()
    {
        Line(1),
        new CircleEntity(H(1), "0", CadColor.ByLayer, "x", new Point2(1, 1), 2),
        new ArcEntity(H(1), "0", CadColor.ByLayer, "x", new Point2(1, 1), 2, 0, 1),
        new PolylineEntity(H(1), "0", CadColor.ByLayer, "x", [new PolylineVertex(new Point2(1, 1), 0.5), new PolylineVertex(new Point2(2, 2), 0)], true, PolylineSource.LightWeight, 0),
        new EllipseEntity(H(1), "0", CadColor.ByLayer, "x", new Point2(1, 1), new Vector2(5, 0), 0.5, 0, 6),
        new SplineEntity(H(1), "0", CadColor.ByLayer, "x", 3, [new Point2(1, 1), new Point2(2, 2)], [0, 1], null, [new Point2(1, 1)], false),
        Text(1, "t"),
        MText(1, "m"),
        Insert(1, 2),
        new HatchEntity(H(1), "0", CadColor.ByLayer, "x", "SOLID", true, [[new Point2(0, 0), new Point2(1, 0)]]),
        new DimensionEntity(H(1), "0", CadColor.ByLayer, "x", "Linear", [new Point2(0, 0), new Point2(4, 0)], 4, null, "*D1", Vector2.Zero),
        new UnsupportedEntity(H(1), "0", CadColor.ByLayer, "x", "ACAD_PROXY", new Extents2(new Point2(0, 0), new Point2(1, 1))),
    };

    [Theory]
    [MemberData(nameof(AllKinds))]
    [Trait("AC", "AC-90")]
    public void AC90_Move_EachKind_ThenUndo_RestoresExactly(Entity entity)
    {
        var (s, m) = Open(entity);
        s.Stack.Execute(new MoveCommand([entity.Handle], new Vector2(10, 20)));
        Assert.NotEqual(entity, m.Find(entity.Handle));
        Assert.Equal(entity.Layer, m.Find(entity.Handle)!.Layer);
        Assert.Equal(entity.Kind, m.Find(entity.Handle)!.Kind);
        s.Stack.Undo();
        Assert.Equal(entity, m.Find(entity.Handle));
    }

    [Fact]
    [Trait("AC", "AC-90")]
    public void AC90_Move_ZeroDelta_StillSucceedsAndEntityEqual()
    {
        var (s, m) = Open(Line(1));
        Assert.True(s.Stack.Execute(new MoveCommand([H(1)], Vector2.Zero)).IsSuccess);
        Assert.Equal(Line(1), m.Find(H(1)));
    }

    [Fact]
    [Trait("AC", "AC-90")]
    public void AC90_Move_NaNDelta_Rejected_ModelUnchanged()
    {
        var (s, m) = Open(Line(1));
        Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(new MoveCommand([H(1)], new Vector2(double.NaN, 0))).Error);
        Assert.Equal(Line(1), m.Find(H(1)));
    }

    [Fact]
    [Trait("AC", "AC-90")]
    public void AC90_Move_DimensionBlockOffsetFollows()
    {
        var dim = new DimensionEntity(H(1), "0", CadColor.ByLayer, "x", "Linear", [new Point2(0, 0)], 4, null, "*D1", Vector2.Zero);
        var (s, m) = Open(dim);
        s.Stack.Execute(new MoveCommand([H(1)], new Vector2(2, 3)));
        Assert.Equal(new Vector2(2, 3), ((DimensionEntity)m.Find(H(1))!).BlockOffset);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_Copy_NewTempIds_SameProperties_OriginalUnchanged()
    {
        var (s, m) = Open(Line(1, Wall));
        var cmd = new CopyCommand(s, [H(1)], new Vector2(5, 5));
        Assert.True(s.Stack.Execute(cmd).IsSuccess);

        Assert.Equal(2, m.ModelSpace.Count);
        Assert.Equal(Line(1, Wall), m.Find(H(1)));
        var copy = Assert.IsType<LineEntity>(m.ModelSpace[1]);
        Assert.True(copy.Handle.IsTemporary);
        Assert.Equal(Wall, copy.Layer);
        Assert.Equal(Line(1, Wall).Color, copy.Color);
        Assert.Equal(new Point2(5, 5), copy.Start);
        Assert.Contains(copy.Handle, s.PendingSaveHandles);
        Assert.DoesNotContain(H(1), s.PendingSaveHandles);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_Copy_InsertWithAttributes_AttribNewTempIds()
    {
        var (s, m) = Open(Insert(1, 2));
        s.Stack.Execute(new CopyCommand(s, [H(1)], new Vector2(1, 0)));
        var copy = Assert.IsType<InsertEntity>(m.ModelSpace[1]);
        Assert.True(copy.Handle.IsTemporary);
        var attrib = Assert.Single(copy.Attributes);
        Assert.True(attrib.Shape.Handle.IsTemporary);
        Assert.NotEqual(copy.Handle, attrib.Shape.Handle);
        Assert.Equal(new Point2(1, 0), attrib.Shape.Insert - new Vector2(5, 5));
        Assert.Equal("v", attrib.Value);
        Assert.Contains(attrib.Shape.Handle, s.PendingSaveHandles);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_Copy_UndoRedo_KeepsSameTempIds()
    {
        var (s, m) = Open(Line(1));
        s.Stack.Execute(new CopyCommand(s, [H(1), H(1)], Vector2.Zero));
        var id = m.ModelSpace[1].Handle;
        Assert.Equal(2, m.ModelSpace.Count);
        s.Stack.Undo();
        Assert.Single(m.ModelSpace);
        s.Stack.Redo();
        Assert.Equal(id, m.ModelSpace[1].Handle);
    }

    [Fact]
    [Trait("AC", "AC-93")]
    public void AC93_AddLine_OnCurrentLayer_WithTempId()
    {
        var (s, m) = Open();
        s.SetCurrentLayer("wall"); // 대소문자 무시, 이름은 정의된 표기로
        var r = s.Stack.Execute(new AddLineCommand(s, new Point2(0, 0), new Point2(3, 4)));
        Assert.True(r.IsSuccess);
        var line = Assert.IsType<LineEntity>(Assert.Single(m.ModelSpace));
        Assert.Equal(Wall, line.Layer);
        Assert.True(line.Handle.IsTemporary);
        Assert.Equal(new Point2(3, 4), line.End);
        s.Stack.Undo();
        Assert.Empty(m.ModelSpace);
    }

    [Fact]
    [Trait("AC", "AC-93")]
    public void AC93_AddLine_ZeroLengthOrNaN_Rejected()
    {
        var (s, m) = Open();
        Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(new AddLineCommand(s, new Point2(1, 1), new Point2(1, 1))).Error);
        Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(new AddLineCommand(s, new Point2(double.NaN, 1), new Point2(1, 1))).Error);
        Assert.Empty(m.ModelSpace);
        Assert.False(s.IsDirty);
    }

    [Fact]
    [Trait("AC", "AC-93")]
    public void AC93_AddLine_CurrentLayerLocked_Rejected()
    {
        var (s, m) = Open();
        s.SetCurrentLayer(Locked);
        Assert.Equal(ErrorCode.LayerLocked, s.Stack.Execute(new AddLineCommand(s, new Point2(0, 0), new Point2(1, 1))).Error);
        Assert.Empty(m.ModelSpace);
    }

    [Fact]
    [Trait("AC", "AC-235")]
    [Trait("AC", "AC-238")]
    public void AC235_AC238_EditText_OnlyContentChanges_ForTextAndMText()
    {
        var (s, m) = Open(Text(1, "원본"), MText(2, "raw\\P"));
        s.Stack.Execute(new EditTextCommand(H(1), "한글 수정"));
        s.Stack.Execute(new EditTextCommand(H(2), "새 내용"));
        Assert.Equal(Text(1, "한글 수정"), m.Find(H(1)));
        Assert.Equal(MText(2, "새 내용"), m.Find(H(2)));
        s.Stack.Undo();
        s.Stack.Undo();
        Assert.Equal(Text(1, "원본"), m.Find(H(1)));
        Assert.Equal(MText(2, "raw\\P"), m.Find(H(2)));
    }

    [Fact]
    [Trait("AC", "AC-236")]
    public void AC236_EditText_Unchanged_NoChange_NotRecorded()
    {
        var (s, _) = Open(Text(1, "same"));
        Assert.Equal(ErrorCode.NoChange, s.Stack.Execute(new EditTextCommand(H(1), "same")).Error);
        Assert.False(s.Stack.CanUndo);
    }

    [Fact]
    [Trait("AC", "AC-237")]
    [Trait("AC", "AC-239")]
    public void AC237_AC239_EditText_NonTextOrMissing_Rejected_EmptyTextRejected_EmptyMTextAllowed()
    {
        var (s, m) = Open(Line(1), Text(2, "x"), MText(3, "y"));
        Assert.Equal(ErrorCode.InvalidTarget, s.Stack.Execute(new EditTextCommand(H(1), "a")).Error);
        Assert.Equal(ErrorCode.EmptyTarget, s.Stack.Execute(new EditTextCommand(H(9), "a")).Error);
        Assert.Equal(ErrorCode.TextEmpty, s.Stack.Execute(new EditTextCommand(H(2), "  ")).Error);
        Assert.Equal("x", ((TextEntity)m.Find(H(2))!).Text);
        Assert.True(s.Stack.Execute(new EditTextCommand(H(3), string.Empty)).IsSuccess);
        Assert.Equal(string.Empty, ((MTextEntity)m.Find(H(3))!).RawText);
    }

    [Fact]
    [Trait("AC", "AC-99")]
    public void AC99_ChangeLayer_OnlyLayerChanges_UndoRestores()
    {
        var (s, m) = Open(Line(1), Line(2, Wall));
        s.Stack.Execute(new ChangeLayerCommand([H(1), H(2)], Wall));
        Assert.Equal(Line(1) with { Layer = Wall }, m.Find(H(1)));
        Assert.Contains(H(1), s.PendingSaveHandles);
        s.Stack.Undo();
        Assert.Equal(Line(1), m.Find(H(1)));
        Assert.Equal(Line(2, Wall), m.Find(H(2)));
    }

    [Fact]
    [Trait("AC", "AC-99")]
    public void AC99_ChangeLayer_ToLockedLayer_Allowed()
    {
        var (s, m) = Open(Line(1));
        Assert.True(s.Stack.Execute(new ChangeLayerCommand([H(1)], Locked)).IsSuccess);
        Assert.Equal(Locked, m.Find(H(1))!.Layer);
    }

    [Fact]
    [Trait("AC", "AC-99")]
    public void AC99_ChangeLayer_UnknownLayerOrSameLayer_Rejected()
    {
        var (s, _) = Open(Line(1));
        Assert.Equal(ErrorCode.LayerNotFound, s.Stack.Execute(new ChangeLayerCommand([H(1)], "NOPE")).Error);
        Assert.Equal(ErrorCode.EmptyTarget, s.Stack.Execute(new ChangeLayerCommand([H(1)], "0")).Error);
    }

    [Fact]
    [Trait("AC", "AC-99")]
    public void AC99_SetCurrentLayer_NotUndoable_NotDirty_UnknownRejected()
    {
        var (s, m) = Open();
        Assert.True(s.SetCurrentLayer(Wall).IsSuccess);
        Assert.Equal(Wall, s.CurrentLayer);
        Assert.Equal(Wall, m.Header.CurrentLayer);
        Assert.False(s.Stack.CanUndo);
        Assert.False(s.IsDirty);
        Assert.Equal(ErrorCode.LayerNotFound, s.SetCurrentLayer("NOPE").Error);
        Assert.Equal(Wall, s.CurrentLayer);
    }

    [Fact]
    [Trait("AC", "AC-27")]
    public void AC27_LockedLayerObjects_RejectedByAllCommands_ModelUnchanged()
    {
        var (s, m) = Open(Line(1, Locked), Text(2, "t", Locked));
        var before = m.ModelSpace.ToList();

        Assert.Equal(ErrorCode.EmptyTarget, s.Stack.Execute(new DeleteCommand([H(1)])).Error);
        Assert.Equal(ErrorCode.EmptyTarget, s.Stack.Execute(new MoveCommand([H(1)], new Vector2(1, 1))).Error);
        Assert.Equal(ErrorCode.EmptyTarget, s.Stack.Execute(new CopyCommand(s, [H(1)], new Vector2(1, 1))).Error);
        Assert.Equal(ErrorCode.EmptyTarget, s.Stack.Execute(new EditTextCommand(H(2), "x")).Error);
        Assert.Equal(ErrorCode.EmptyTarget, s.Stack.Execute(new ChangeLayerCommand([H(1)], Wall)).Error);

        Assert.Equal(before, m.ModelSpace.ToList());
        Assert.False(s.IsDirty);
        Assert.Empty(s.PendingSaveHandles);
    }

    [Fact]
    [Trait("AC", "AC-27")]
    public void AC27_MixedSelection_OnlyUnlockedAffected()
    {
        var (s, m) = Open(Line(1, Locked), Line(2));
        var r = s.Stack.Execute(new MoveCommand([H(1), H(2)], new Vector2(1, 0)));
        Assert.True(r.IsSuccess);
        Assert.Equal(Line(1, Locked), m.Find(H(1)));
        Assert.Equal(new Point2(1, 0), ((LineEntity)m.Find(H(2))!).Start);
        Assert.DoesNotContain(H(1), s.PendingSaveHandles);
    }
}
