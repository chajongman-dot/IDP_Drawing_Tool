using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Tests;

/// <summary>대칭 기하·명령(F-58, AC-489~AC-494). 가상 도면만 쓴다.</summary>
public class MirrorTests
{
    private static readonly Point2 A = new(0, 0);
    private static readonly Point2 Up = new(0, 1);

    private static T Mirror<T>(T e, Point2? a = null, Point2? b = null)
        where T : Entity => (T)MirrorGeometry.Mirror(e, a ?? A, b ?? Up, ApproxTextMetrics.Instance)!;

    private static void Near(Point2 expected, Point2 actual) =>
        Assert.True(CurveMath.Distance(expected, actual) < 1e-9, $"{expected} != {actual}");

    [Fact]
    public void AC491_Line_MirroredAcrossVerticalAxis()
    {
        var l = Mirror(Ents.Ln(1, 10, 0, 20, 5));
        Near(new(-10, 0), l.Start);
        Near(new(-20, 5), l.End);
    }

    [Fact]
    public void AC491_Arc_And_Bulge_ReverseDirection()
    {
        var arc = Mirror(Ents.Ar(1, 10, 0, 5, 0, 90));
        Near(new(-10, 0), arc.Center);
        Assert.Equal(Ents.Rad(90), arc.StartAngle, 9);
        Assert.Equal(Ents.Rad(180), arc.EndAngle, 9);

        var pl = Mirror(Ents.Pl(2, true, "0", (0, 0, 0.5), (10, 0, 0), (10, 10, -0.25)));
        Assert.Equal([-0.5, 0, 0.25], pl.Vertices.Select(v => v.Bulge));
        Assert.True(pl.IsClosed);
        Near(new(-10, 10), pl.Vertices[2].Point);
    }

    [Fact]
    public void AC492_Text_StaysReadable_CenterReflected()
    {
        var t = Ents.Tx(1, "AB", 10, 0, height: 2);
        var m = Mirror(t);
        Assert.Equal(0, m.Rotation, 9); // 수평 문자는 뒤집지 않는다.
        var width = ApproxTextMetrics.Instance.MeasureWidth("AB", "Standard", 2, 1);
        Near(new(-10 - width, 0), m.Insert);

        var vertical = Mirror(t with { Rotation = Ents.Rad(90) });
        Assert.Equal(Ents.Rad(90), vertical.Rotation, 9);
    }

    [Fact]
    public void AC489_SamePoints_And_AC493_UnsupportedKinds_ReturnNull()
    {
        Assert.Null(MirrorGeometry.Mirror(Ents.Ln(1, 0, 0, 1, 1), A, new(0.001, 0), ApproxTextMetrics.Instance));
        Assert.Null(MirrorGeometry.Mirror(Ents.El(2, 0, 0, 5, 0.5, 0, 6), A, Up, ApproxTextMetrics.Instance));
    }

    [Fact]
    public void AC490_AC494_Command_OneUndoStep_AddKeepsOriginal_ReplaceKeepsHandle()
    {
        var (session, model) = TestData.Open(TestData.Line(1, "0", 10, 0, 20, 5));
        var original = (LineEntity)model.Find(TestData.H(1))!;
        var copy = new ModifyEntitiesCommand(session, "Mirror", add: [new DerivedEntity(Mirror(original), original.Handle, DeriveKind.Clone)]);
        Assert.True(session.Stack.Execute(copy).IsSuccess);
        Assert.Equal(2, model.ModelSpace.Count);
        var added = copy.Added.Single().Handle;
        Assert.True(added.IsTemporary);
        Assert.Equal(original.Handle, session.CopySources[added]);
        Assert.True(session.Stack.Undo().IsSuccess);
        Assert.Single(model.ModelSpace);
        Assert.Empty(session.CopySources);
        Assert.True(session.Stack.Redo().IsSuccess);
        Assert.NotNull(model.Find(added));

        Assert.True(session.Stack.Execute(new ModifyEntitiesCommand(session, "Mirror", replace: [Mirror(original)])).IsSuccess);
        Assert.Equal(-10, ((LineEntity)model.Find(original.Handle)!).Start.X);
        Assert.True(session.Stack.Undo().IsSuccess);
        Assert.Equal(original, model.Find(original.Handle));
    }

    [Fact]
    public void AC488_Command_LockedTarget_Rejected_NothingChanges()
    {
        var (session, model) = TestData.Open(TestData.Line(1, TestData.Locked));
        var e = model.Find(TestData.H(1))!;
        var result = session.Stack.Execute(new ModifyEntitiesCommand(session, "Mirror", replace: [Mirror(e)]));
        Assert.Equal(ErrorCode.LayerLocked, result.Error);
        Assert.Equal(e, model.Find(TestData.H(1)));
        Assert.Equal(0, session.Stack.UndoCount);
    }
}
