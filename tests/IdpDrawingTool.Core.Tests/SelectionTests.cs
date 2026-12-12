using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using static IdpDrawingTool.Core.Tests.Ents;

namespace IdpDrawingTool.Core.Tests;

public class SelectionTests
{
    private static Extents2 Box(double x1, double y1, double x2, double y2) => new(new Point2(x1, y1), new Point2(x2, y2));

    private static HitTester Tester(DrawingModel m) => new(m);

    private static VisibilityFilter Sel(DrawingModel m, ViewVisibility? v = null) => VisibilityFilter.ForSelection(m, v);

    [Fact]
    [Trait("AC", "AC-23")]
    public void AC23_Pick_Line_WithinToleranceSelected_BeyondNot_BoundaryInclusive()
    {
        var m = Doc(Ln(1, 0, 0, 10, 0));
        var t = Tester(m);

        Assert.Equal(H(1), t.Pick(new Point2(5, 0.5), 0.5, Sel(m)));
        Assert.Equal(H(1), t.Pick(new Point2(5, 0.4999), 0.5, Sel(m)));
        Assert.Null(t.Pick(new Point2(5, 0.5001), 0.5, Sel(m)));
        Assert.Equal(H(1), t.Pick(new Point2(-0.3, 0), 0.5, Sel(m))); // 끝점 바깥 0.3
        Assert.Null(t.Pick(new Point2(-0.6, 0), 0.5, Sel(m)));
    }

    [Fact]
    [Trait("AC", "AC-23")]
    public void AC23_Pick_EmptyDrawing_ReturnsNull_AndInvalidInputIsSafe()
    {
        var m = Doc();
        var t = Tester(m);
        Assert.Null(t.Pick(new Point2(0, 0), 5, Sel(m)));
        Assert.Null(t.Pick(new Point2(double.NaN, 0), 5, Sel(m)));
        Assert.Null(t.Pick(new Point2(0, 0), -1, Sel(m)));
    }

    [Fact]
    [Trait("AC", "AC-23")]
    public void AC23_Pick_Overlapping_ReturnsTopmostInDrawOrder()
    {
        var m = Doc(Ln(1, 0, 0, 10, 0), Ln(2, 0, 0, 10, 0), Ln(3, 0, 5, 10, 5));
        Assert.Equal(H(2), Tester(m).Pick(new Point2(5, 0), 0.1, Sel(m)));
    }

    [Fact]
    [Trait("AC", "AC-23")]
    public void AC23_Pick_CircleArcPolylineEllipse_DistanceByGeometry()
    {
        var m = Doc(
            Ci(1, 0, 0, 10),
            Ar(2, 100, 0, 5, 0, 90),
            Pl(3, false, "0", (200, 0, 0), (210, 0, 1), (220, 0, 0)),
            El(4, 300, 0, 10, 0.5, 0, 2 * Math.PI));
        var t = Tester(m);
        var f = Sel(m);

        Assert.Equal(H(1), t.Pick(new Point2(10.2, 0), 0.3, f));
        Assert.Null(t.Pick(new Point2(0, 0), 0.3, f)); // 원 안쪽(중심)은 선택 아님
        Assert.Equal(H(2), t.Pick(new Point2(100 + (5 * Math.Cos(Rad(45))), 5 * Math.Sin(Rad(45))), 0.1, f));
        Assert.Null(t.Pick(new Point2(100 - 5, 0), 0.1, f)); // 호 범위 밖(180도)
        Assert.Equal(H(3), t.Pick(new Point2(205, 0), 0.1, f));
        Assert.Equal(H(3), t.Pick(new Point2(215, -5), 0.2, f)); // bulge 1: 반원 아래쪽(오른쪽으로 볼록=y<0)
        Assert.Equal(H(4), t.Pick(new Point2(300, 5), 0.1, f));
    }

    [Fact]
    [Trait("AC", "AC-23")]
    public void AC23_Pick_TextByBox_Insert_HatchSolidInterior()
    {
        var solid = new HatchEntity(H(3), "0", CadColor.ByLayer, "ByLayer", "SOLID", true, [[new Point2(100, 0), new Point2(110, 0), new Point2(110, 10), new Point2(100, 10)]]);
        var m = Doc(Tx(1, "ABCD", 0, 0), solid);
        var t = Tester(m);
        Assert.Equal(H(1), t.Pick(new Point2(3, 1), 0.1, Sel(m)));
        Assert.Equal(H(3), t.Pick(new Point2(105, 5), 0.1, Sel(m)));
    }

    [Fact]
    [Trait("AC", "AC-24")]
    public void AC24_Window_OnlyFullyInside_BoundaryInclusive()
    {
        var m = Doc(Ln(1, 1, 1, 9, 1), Ln(2, 5, 5, 15, 5), Ci(3, 5, 5, 2), Ci(4, 5, 5, 6));
        var r = Tester(m).Window(Box(0, 0, 10, 10), crossing: false, Sel(m));
        Assert.Equal([H(1), H(3)], r);

        var edge = Tester(m).Window(Box(1, 1, 9, 1), crossing: false, Sel(m));
        Assert.Equal([H(1)], edge); // 경계 위 포함 [가정]
    }

    [Fact]
    [Trait("AC", "AC-24")]
    public void AC24_Window_InsertUsesBlockInnerGeometry()
    {
        var block = Blk("BLK", Ln(100, 0, 0, 4, 0), Ln(101, 0, 0, 0, 4));
        var m = Doc([Ins(1, "BLK", 10, 10, sx: 2, sy: 2, rotDeg: 90)], [block], null);
        // 삽입점 (10,10), 2배, 90도 회전: (4,0)->(10,18) (0,4)->(2,10)
        var t = Tester(m);
        Assert.Equal([H(1)], t.Window(Box(1, 9, 11, 19), false, Sel(m)));
        Assert.Empty(t.Window(Box(1, 9, 11, 15), false, Sel(m)));
        Assert.Equal([H(1)], t.Window(Box(1, 9, 11, 15), true, Sel(m)));
    }

    [Fact]
    [Trait("AC", "AC-9")]
    public void AC9_NestedInsert_ThreeLevels_CumulativeTransform()
    {
        var l3 = Blk("L3", Ln(300, 0, 0, 1, 0));
        var l2 = Blk("L2", Ins(200, "L3", 1, 0, sx: 2, sy: 2));
        var l1 = Blk("L1", Ins(100, "L2", 0, 1, rotDeg: 90));
        var m = Doc([Ins(1, "L1", 10, 10, sx: -1, sy: 1)], [l1, l2, l3], null);
        // L3 선 (0,0)-(1,0) → L2에서 (1,0)+2배 = (1,0)-(3,0) → L1에서 90도 회전 후 (0,1) 이동: (0,1+1)-(0,1+3) = (0,2)-(0,4)
        // 최상위 x축 반전, (10,10) 이동: (10,12)-(10,14)
        var t = Tester(m);
        Assert.Equal(H(1), t.Pick(new Point2(10, 13), 0.01, Sel(m)));
        Assert.Null(t.Pick(new Point2(10, 15), 0.01, Sel(m)));
        Assert.Null(t.Pick(new Point2(10, 11), 0.01, Sel(m)));
    }

    [Fact]
    [Trait("AC", "AC-9")]
    public void AC9_BlockCycle_Broken_NoStackOverflow()
    {
        var a = Blk("A", Ins(100, "B", 0, 0), Ln(101, 0, 0, 5, 0));
        var b = Blk("B", Ins(200, "A", 0, 0));
        var m = Doc([Ins(1, "A", 0, 0)], [a, b], null);
        Assert.Equal(H(1), Tester(m).Pick(new Point2(2, 0), 0.1, Sel(m)));
    }

    [Fact]
    [Trait("AC", "AC-9")]
    public void AC9_NestingDepthOver32_Stopped()
    {
        var blocks = new List<BlockDefinition>();
        for (var i = 0; i < 40; i++)
        {
            blocks.Add(Blk($"N{i}", Ins((ulong)(100 + i), $"N{i + 1}", 1, 0)));
        }

        blocks.Add(Blk("N40", Ln(500, 0, 0, 1, 0)));
        var m = Doc([Ins(1, "N0", 0, 0)], blocks, null);
        // 깊이 상한(32)에서 끊기므로 끝의 선(40단계 아래)은 판정에 쓰이지 않고 예외도 없다.
        var t = Tester(m);
        Assert.Null(t.Pick(new Point2(41.5, 0), 0.1, Sel(m)));
    }

    [Fact]
    [Trait("AC", "AC-25")]
    public void AC25_Crossing_IntersectingOrInside()
    {
        var m = Doc(Ln(1, -5, 5, 15, 5), Ln(2, 20, 20, 30, 30), Ci(3, 5, 5, 2), Ln(4, 2, 2, 3, 3));
        var r = Tester(m).Window(Box(0, 0, 10, 10), crossing: true, Sel(m));
        Assert.Equal([H(1), H(3), H(4)], r);
    }

    [Fact]
    [Trait("AC", "AC-25")]
    public void AC25_Crossing_LineThroughWindowEndpointsOutside_Selected()
    {
        var m = Doc(Ln(1, -100, -100, 100, 100));
        Assert.Equal([H(1)], Tester(m).Window(Box(-1, -1, 1, 1), true, Sel(m)));
    }

    [Fact]
    [Trait("AC", "AC-25")]
    public void AC25_Crossing_WindowInsideCircleNotTouching_NotSelected()
    {
        var m = Doc(Ci(1, 0, 0, 100));
        Assert.Empty(Tester(m).Window(Box(-1, -1, 1, 1), true, Sel(m)));
        Assert.Equal([H(1)], Tester(m).Window(Box(99, -1, 101, 1), true, Sel(m)));
    }

    [Fact]
    [Trait("AC", "AC-25")]
    public void AC25_Crossing_UnnormalizedRect_Works_AndPartialArcOutsideSweep()
    {
        var m = Doc(Ar(1, 0, 0, 10, 0, 90));
        var t = Tester(m);
        Assert.Equal([H(1)], t.Window(Box(11, 11, 6, 6), true, Sel(m))); // (10cos45=7.07)가 상자 안
        Assert.Empty(t.Window(Box(-11, -11, -6, 6), true, Sel(m)));      // 호가 없는 쪽의 원 둘레
    }

    [Fact]
    [Trait("AC", "AC-26")]
    public void AC26_SelectionSet_Remove_ShiftClick_ClearEsc_RaisesChanged()
    {
        var s = new SelectionSet();
        var n = 0;
        s.Changed += (_, _) => n++;
        s.Add(H(1));
        s.Add(H(2));
        s.Add(H(2));
        Assert.Equal(2, s.Count);
        s.Remove(H(1));
        Assert.Equal([H(2)], s.Handles);
        s.Remove(H(99));
        s.Clear();
        s.Clear();
        Assert.Equal(0, s.Count);
        Assert.Equal(4, n);
    }

    [Fact]
    [Trait("AC", "AC-27")]
    public void AC27_LockedLayer_NotSelectedByClickWindowCrossing()
    {
        var m = Doc(Ln(1, 0, 0, 10, 0, "LOCK"), Ln(2, 0, 2, 10, 2, "A"));
        var t = Tester(m);
        Assert.Null(t.Pick(new Point2(5, 0), 0.1, Sel(m)));
        Assert.Equal([H(2)], t.Window(Box(-1, -1, 11, 3), false, Sel(m)));
        Assert.Equal([H(2)], t.Window(Box(-1, -1, 11, 3), true, Sel(m)));
        Assert.Equal(H(1), t.Pick(new Point2(5, 0), 0.1, VisibilityFilter.ForDisplay(m))); // 표시용 필터는 잠금을 보지 않는다
    }

    [Fact]
    [Trait("AC", "AC-27")]
    [Trait("AC", "AC-11")]
    public void AC27_OffFrozenPanelHidden_NotSelectable()
    {
        var m = Doc(Ln(1, 0, 0, 10, 0, "OFF"), Ln(2, 0, 1, 10, 1, "FRZ"), Ln(3, 0, 2, 10, 2, "A"), Ln(4, 0, 3, 10, 3, "B"));
        var view = new ViewVisibility();
        view.SetLayerHidden("b", true); // 대소문자 무시
        var all = Tester(m).Window(Box(-1, -1, 11, 4), true, Sel(m, view));
        Assert.Equal([H(3)], all);
        view.SetLayerHidden("B", false);
        Assert.Equal([H(3), H(4)], Tester(m).Window(Box(-1, -1, 11, 4), true, Sel(m, view)));
    }

    [Fact]
    [Trait("AC", "AC-11")]
    public void AC11_BlockContentOnFrozenLayer_Hidden_Layer0InheritsInsertLayer()
    {
        var block = Blk("BLK", Ln(100, 0, 0, 10, 0, "FRZ"), Ln(101, 0, 5, 10, 5, "0"));
        var m = Doc([Ins(1, "BLK", 0, 0, layer: "A"), Ins(2, "BLK", 0, 100, layer: "OFF")], [block], null);
        var t = Tester(m);
        Assert.Null(t.Pick(new Point2(5, 0), 0.1, Sel(m)));      // 동결 레이어 내용
        Assert.Equal(H(1), t.Pick(new Point2(5, 5), 0.1, Sel(m))); // 레이어 0 → 삽입 레이어 A
        Assert.Null(t.Pick(new Point2(5, 105), 0.1, Sel(m)));    // 삽입 레이어가 꺼짐
    }

    [Fact]
    [Trait("AC", "AC-30")]
    public void AC30_ReadOnlyDocument_StillSelectable()
    {
        var m = Doc(Ln(1, 0, 0, 10, 0));
        var session = new IdpDrawingTool.Core.Editing.EditSession(m, IdpDrawingTool.Core.Files.ReadOnlyReason.HandleSeedInvalid);
        var t = new HitTester(session.Model);
        session.Selection.Set([t.Pick(new Point2(5, 0), 0.1, Sel(m))!.Value]);
        Assert.Single(session.Selection.Handles);
    }

    [Fact]
    [Trait("AC", "AC-24")]
    public void AC24_Index_FollowsEdits_AndHandlesManyEntities()
    {
        var list = new List<Entity>();
        for (var i = 0; i < 2000; i++)
        {
            list.Add(Ln((ulong)(i + 1), i * 10, 0, (i * 10) + 5, 0));
        }

        var m = Doc(list.ToArray());
        var session = new IdpDrawingTool.Core.Editing.EditSession(m);
        var t = new HitTester(m);
        Assert.Equal(H(501), t.Pick(new Point2((500 * 10) + 2, 0), 0.1, Sel(m)));
        session.Stack.Execute(new IdpDrawingTool.Core.Editing.MoveCommand([H(501)], new Vector2(0, 100)));
        Assert.Null(t.Pick(new Point2((500 * 10) + 2, 0), 0.1, Sel(m)));
        Assert.Equal(H(501), t.Pick(new Point2((500 * 10) + 2, 100), 0.1, Sel(m)));
        Assert.Equal(11, t.Window(Box(4995, -1, 5105, 1), true, Sel(m)).Count);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public void AC91_N2_handle_remap_raises_selection_Changed_only_when_a_selected_handle_actually_changes()
    {
        var (session, _) = TestData.Open(Ln(1, 0, 0, 10, 0), Ln(2, 0, 5, 10, 5));
        session.Selection.Set([H(1)]);
        var changed = 0;
        session.Selection.Changed += (_, _) => changed++;

        session.ApplyHandleRemap(new Dictionary<Handle, Handle> { [H(9)] = H(10) }); // 선택과 무관
        Assert.Equal(0, changed);

        session.ApplyHandleRemap(new Dictionary<Handle, Handle> { [H(1)] = H(11) });
        Assert.Equal(1, changed);
        Assert.Equal(H(11), Assert.Single(session.Selection.Handles));
    }
}
