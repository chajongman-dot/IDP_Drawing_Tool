using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using static IdpDrawingTool.Core.Tests.TestData;

namespace IdpDrawingTool.Core.Tests;

public class UndoRedoTests
{
    [Fact]
    [Trait("AC", "AC-85")]
    public void AC85_UndoThenRedo_RestoresBeforeAndAfterStates()
    {
        var (s, m) = Open(Line(1));
        s.Stack.Execute(new MoveCommand([H(1)], new Vector2(1, 1)));
        var after = m.Find(H(1));
        Assert.True(s.Stack.CanUndo);
        Assert.False(s.Stack.CanRedo);

        s.Stack.Undo();
        Assert.Equal(Line(1), m.Find(H(1)));
        Assert.True(s.Stack.CanRedo);
        s.Stack.Redo();
        Assert.Equal(after, m.Find(H(1)));
    }

    [Fact]
    [Trait("AC", "AC-85")]
    public void AC85_UndoRedo_OnEmptyStacks_RejectedNoThrow()
    {
        var (s, _) = Open(Line(1));
        Assert.False(s.Stack.Undo().IsSuccess);
        Assert.False(s.Stack.Redo().IsSuccess);
    }

    [Fact]
    [Trait("AC", "AC-85")]
    public void AC85_NewCommandAfterUndo_ClearsRedo_AndChangedEventFires()
    {
        var (s, _) = Open(Line(1), Line(2));
        var changes = 0;
        s.Stack.Changed += (_, _) => changes++;
        s.Stack.Execute(new DeleteCommand([H(1)]));
        s.Stack.Undo();
        Assert.True(s.Stack.CanRedo);
        s.Stack.Execute(new DeleteCommand([H(2)]));
        Assert.False(s.Stack.CanRedo);
        Assert.Equal(3, changes);
    }

    [Fact]
    [Trait("AC", "AC-86")]
    public void AC86_Capacity_DefaultIs100_MinimumIs50()
    {
        var (s, _) = Open();
        Assert.Equal(100, s.Stack.Capacity);
        s.Stack.Capacity = 50;
        Assert.Equal(50, s.Stack.Capacity);
        Assert.Throws<ArgumentOutOfRangeException>(() => s.Stack.Capacity = 49);
    }

    [Theory]
    [Trait("AC", "AC-86")]
    [InlineData(50)]
    [InlineData(100)]
    public void AC86_Undo_AtLeast50Steps_ExactlyCapacitySteps_OldestDropped(int capacity)
    {
        var (s, m) = Open(Line(1));
        s.Stack.Capacity = capacity;
        for (var i = 1; i <= capacity + 1; i++)
        {
            Assert.True(s.Stack.Execute(new MoveCommand([H(1)], new Vector2(1, 0))).IsSuccess);
        }

        var undone = 0;
        while (s.Stack.CanUndo)
        {
            s.Stack.Undo();
            undone++;
        }

        Assert.Equal(capacity, undone);
        Assert.Equal(1, ((LineEntity)m.Find(H(1))!).Start.X); // 가장 오래된 1단계는 취소 못 함
    }

    [Fact]
    [Trait("AC", "AC-86")]
    public void AC86_UndoAfterSave_StillPossible_DirtyTracksSavedPoint()
    {
        var (s, m) = Open(Line(1));
        Assert.False(s.IsDirty);
        s.Stack.Execute(new MoveCommand([H(1)], new Vector2(1, 0)));
        Assert.True(s.IsDirty);

        s.MarkSaved();
        Assert.False(s.IsDirty);
        Assert.Empty(s.PendingSaveHandles);
        Assert.True(s.Stack.CanUndo);

        s.Stack.Undo();
        Assert.True(s.IsDirty);
        Assert.Contains(H(1), s.PendingSaveHandles); // 실행 취소한 것도 손댄 핸들
        Assert.Equal(Line(1), m.Find(H(1)));
        s.Stack.Redo();
        Assert.False(s.IsDirty); // 저장 시점 상태로 돌아옴
    }

    [Fact]
    [Trait("AC", "AC-86")]
    public void AC86_SavedStateDroppedFromStack_StaysDirtyAfterUndoingEverything()
    {
        var (s, _) = Open(Line(1));
        for (var i = 0; i < 3; i++)
        {
            s.Stack.Execute(new MoveCommand([H(1)], new Vector2(1, 0)));
        }

        s.MarkSaved();
        for (var i = 0; i < 60; i++)
        {
            s.Stack.Execute(new MoveCommand([H(1)], new Vector2(1, 0)));
        }

        while (s.Stack.CanUndo)
        {
            s.Stack.Undo();
        }

        Assert.True(s.IsDirty);
    }

    [Fact]
    [Trait("AC", "AC-86")]
    public void AC86_NewCommandAfterSaveAndUndo_IsDirtyEvenIfSameCountAsSavedPoint()
    {
        var (s, _) = Open(Line(1));
        s.Stack.Execute(new MoveCommand([H(1)], new Vector2(1, 0)));
        s.MarkSaved();
        s.Stack.Undo();
        s.Stack.Execute(new MoveCommand([H(1)], new Vector2(0, 5)));
        Assert.True(s.IsDirty);
    }

    [Fact]
    [Trait("AC", "AC-86")]
    public void AC86_RejectedCommand_DoesNotClearRedoStack()
    {
        var (s, _) = Open(Line(1));
        s.Stack.Execute(new DeleteCommand([H(1)]));
        s.Stack.Undo();
        s.Stack.Execute(new DeleteCommand([]));
        Assert.True(s.Stack.CanRedo);
    }
}

public class HandleRemapTests
{
    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_ApplyHandleRemap_UpdatesModelUndoRedoPendingAndSelection()
    {
        var (s, m) = Open(Line(1), Insert(5, 6));
        s.Stack.Execute(new CopyCommand(s, [H(1)], new Vector2(1, 0)));
        s.Stack.Execute(new CopyCommand(s, [H(5)], new Vector2(1, 0)));
        s.Stack.Execute(new AddLineCommand(s, new Point2(0, 0), new Point2(1, 1)));
        var temps = m.ModelSpace.SelectMany(e => e.AllHandles()).Where(h => h.IsTemporary).ToList();
        Assert.Equal(4, temps.Count); // 선 사본, 블록 사본, 속성 사본, 새 선
        s.Selection.Set([temps[0], H(1)]);

        var map = temps.Select((t, i) => (t, real: new Handle(0x100UL + (ulong)i))).ToDictionary(x => x.t, x => x.real);
        s.ApplyHandleRemap(map);

        Assert.All(m.ModelSpace.SelectMany(e => e.AllHandles()), h => Assert.False(h.IsTemporary));
        Assert.All(map.Keys, k => Assert.DoesNotContain(k, s.PendingSaveHandles));
        Assert.All(map.Values, v => Assert.Contains(v, s.PendingSaveHandles));
        Assert.Contains(map[temps[0]], s.Selection.Handles);
        Assert.Contains(H(1), s.Selection.Handles);
        Assert.NotNull(m.Find(map[temps[0]])); // 인덱스도 새 핸들로 조회됨

        // Undo 스택: 새 선 Undo 후 Redo가 실제 핸들로 다시 만들어진다
        s.Stack.Undo();
        Assert.Null(m.Find(map[temps[3]]));
        s.Stack.Redo();
        Assert.Equal(map[temps[3]], m.ModelSpace[^1].Handle);
        Assert.Contains(map[temps[3]], s.PendingSaveHandles);

        // 블록 사본 Undo는 속성까지 사라지고 Redo는 실제 핸들(속성 포함)로 돌아온다
        s.Stack.Undo();
        s.Stack.Undo();
        Assert.Null(m.Find(map[temps[1]]));
        s.Stack.Redo();
        var insert = Assert.IsType<InsertEntity>(m.Find(map[temps[1]]));
        Assert.Equal(map[temps[2]], insert.Attributes[0].Shape.Handle);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_ApplyHandleRemap_AfterSave_ThenUndoDeleteOfCopy_UsesRealHandle()
    {
        var (s, m) = Open(Line(1));
        s.Stack.Execute(new CopyCommand(s, [H(1)], new Vector2(1, 0)));
        var temp = m.ModelSpace[1].Handle;
        s.Stack.Execute(new DeleteCommand([temp]));
        s.Stack.Undo();
        s.ApplyHandleRemap(new Dictionary<Handle, Handle> { [temp] = new Handle(0x200) });
        s.MarkSaved();

        s.Stack.Execute(new DeleteCommand([new Handle(0x200)]));
        Assert.Single(m.ModelSpace);
        s.Stack.Undo();
        s.Stack.Undo(); // 복사 취소
        Assert.Null(m.Find(new Handle(0x200)));
        s.Stack.Redo();
        Assert.NotNull(m.Find(new Handle(0x200)));
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_ApplyHandleRemap_UndoneDeleteRedo_UsesRemappedRequestedHandle()
    {
        var (s, m) = Open(Line(1));
        s.Stack.Execute(new CopyCommand(s, [H(1)], new Vector2(1, 0)));
        var temp = m.ModelSpace[1].Handle;
        s.Stack.Execute(new DeleteCommand([temp]));
        s.Stack.Undo();
        s.ApplyHandleRemap(new Dictionary<Handle, Handle> { [temp] = new Handle(0x200) });
        Assert.True(s.Stack.Redo().IsSuccess);
        Assert.Single(m.ModelSpace);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_ApplyHandleRemap_EmptyMap_NoChange_TemporaryTargetRejected()
    {
        var (s, m) = Open(Line(1));
        s.Stack.Execute(new CopyCommand(s, [H(1)], Vector2.Zero));
        var before = m.ModelSpace.ToList();
        s.ApplyHandleRemap(new Dictionary<Handle, Handle>());
        Assert.Equal(before, m.ModelSpace.ToList());
        Assert.Throws<ArgumentException>(() =>
            s.ApplyHandleRemap(new Dictionary<Handle, Handle> { [before[1].Handle] = s.NewTempId() }));
    }
}
