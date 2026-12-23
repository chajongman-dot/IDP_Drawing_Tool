using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Core.Snapping;
using static IdpDrawingTool.Core.Tests.Ents;

namespace IdpDrawingTool.Core.Tests;

/// <summary>F-46 POINT·SOLID: 모델·선택·스냅·비교·회전·이동 (가상 데이터).</summary>
public class PointSolidCoreTests
{
    private static EditSession Session(DrawingModel m, ReadOnlyReason? reason = null) => new(m, reason);

    private static PointEntity Pt(ulong h, double x, double y, string layer = "0") => new(H(h), layer, CadColor.ByLayer, "ByLayer", new Point2(x, y));

    private static SolidEntity So(ulong h, params (double X, double Y)[] v) =>
        new(H(h), "0", CadColor.ByLayer, "ByLayer", v.Select(p => new Point2(p.X, p.Y)).ToArray());

    [Fact]
    [Trait("AC", "AC-344")]
    public void AC344_solid_outline_follows_dxf_order_1_2_4_3_and_triangle_has_three_points()
    {
        var quad = So(1, (0, 0), (10, 0), (0, 10), (10, 10));
        Assert.Equal([new Point2(0, 0), new Point2(10, 0), new Point2(10, 10), new Point2(0, 10)], quad.Outline);
        var tri = So(2, (0, 0), (4, 0), (2, 3));
        Assert.Equal(3, tri.Outline.Count);
    }

    [Fact]
    [Trait("AC", "AC-347")]
    public void AC347_pick_point_by_tolerance_and_solid_by_interior_butterfly_ordered_correctly()
    {
        var m = Doc(Pt(1, 5, 5), So(2, (20, 0), (30, 0), (20, 10), (30, 10)));
        var t = new HitTester(m);
        var f = VisibilityFilter.ForSelection(m, null);
        Assert.Equal(H(1), t.Pick(new Point2(5.3, 5), 0.5, f));
        Assert.Null(t.Pick(new Point2(6, 5), 0.5, f));
        Assert.Equal(H(2), t.Pick(new Point2(25, 5), 0.1, f));
        Assert.Equal(H(2), t.Pick(new Point2(21, 9), 0.1, f)); // 나비 순서로 읽으면 비는 곳도 올바른 사각형 안
    }

    [Fact]
    [Trait("AC", "AC-347")]
    public void AC347_window_selects_fully_inside_and_crossing_picks_straddling()
    {
        var m = Doc(Pt(1, 5, 5), So(2, (20, 0), (30, 0), (20, 10), (30, 10)));
        var t = new HitTester(m);
        var f = VisibilityFilter.ForSelection(m, null);
        var box = new Extents2(new Point2(0, 0), new Point2(25, 10));
        Assert.Equal([H(1)], t.Window(box, crossing: false, f));
        Assert.Equal([H(1), H(2)], t.Window(box, crossing: true, f));
    }

    [Fact]
    [Trait("AC", "AC-349")]
    public void AC349_snap_to_point_position_and_solid_vertices_without_duplicates()
    {
        var m = Doc(Pt(1, 5, 5), So(2, (20, 0), (30, 0), (25, 8)));
        var s = new SnapService(m);
        var f = VisibilityFilter.ForDisplay(m, null);
        var p = s.Find(new Point2(5.2, 5.1), 0.5, SnapModes.All, f)!;
        Assert.Equal((new Point2(5, 5), H(1)), (p.Point, p.Source));
        var v = s.Find(new Point2(25.1, 8.2), 0.5, SnapModes.All, f)!;
        Assert.Equal(new Point2(25, 8), v.Point);
        Assert.Null(s.Find(new Point2(25, 4), 0.5, SnapModes.All, f)); // 변의 중점·면 안쪽에는 스냅 없음(새 종류 없음)
    }

    [Fact]
    [Trait("AC", "AC-351")]
    [Trait("AC", "AC-352")]
    public void AC352_translate_and_rotate_keep_vertex_order_and_count()
    {
        var so = So(1, (0, 0), (10, 0), (0, 10), (10, 10));
        var moved = (SolidEntity)so.Translate(new Vector2(1, 2));
        Assert.Equal(new Point2(11, 12), moved.Vertices[3]);
        var rot = (SolidEntity)so.Rotate(new Point2(0, 0), 0, 1); // 90도
        Assert.Equal(4, rot.Vertices.Count);
        Assert.Equal(0, rot.Vertices[1].X, 9);
        Assert.Equal(10, rot.Vertices[1].Y, 9);
        var p = (PointEntity)Pt(2, 10, 0).Rotate(new Point2(0, 0), 0, 1);
        Assert.Equal(0, p.Position.X, 9);
        Assert.Equal(10, p.Position.Y, 9);
    }

    [Fact]
    [Trait("AC", "AC-356")]
    public void AC356_compare_point_and_solid_changed_added_deleted_same_and_names_in_korean()
    {
        var a = Doc(Pt(1, 0, 0), So(2, (0, 0), (1, 0), (0, 1), (1, 1)), Pt(3, 9, 9));
        var b = Doc(Pt(1, 5, 0), So(2, (0, 0), (1, 0), (0, 1), (1, 1.5)), Pt(4, 7, 7));
        var r = new CompareEngine().Compare(a, b, new CompareOptions(), null, CancellationToken.None);
        Assert.Equal(2, r.Counts.Changed);
        Assert.Equal(1, r.Counts.Added);
        Assert.Equal(1, r.Counts.Deleted);
        var shift = r.Diffs.Single(d => d.Type == EntityKind.Point && d.Kind == DiffKind.Changed);
        Assert.Equal(new Vector2(5, 0), shift.Changes[0].Delta);
        var same = new CompareEngine().Compare(a, Doc(Pt(1, 0, 0), So(2, (0, 0), (1, 0), (0, 1), (1, 1)), Pt(3, 9, 9)), new CompareOptions(), null, CancellationToken.None);
        Assert.Empty(same.Diffs);
        var names = new KoreanDiffTextFormatter();
        Assert.Equal(("점", "솔리드"), (names.EntityName(EntityKind.Point), names.EntityName(EntityKind.Solid)));
    }

    [Fact]
    [Trait("AC", "AC-343")]
    public void AC343_point_style_unknown_values_fall_back_and_known_ones_are_kept()
    {
        Assert.Equal(new PointStyle(35, 5), PointStyle.From(35, 5));
        Assert.Equal(new PointStyle(99, -3), PointStyle.From(99, -3));
        foreach (var mode in new[] { 0, 1, 2, 3, 4, 32, 64, 96, 4 + 32, 4 + 64, 4 + 96 })
        {
            Assert.Equal(new PointStyle(mode, 2), PointStyle.From(mode, 2)); // +96 조합(100)까지 알려진 값
        }

        Assert.Equal(PointStyle.Fallback, PointStyle.From(101, 5));
        Assert.Equal(PointStyle.Fallback, PointStyle.From(7, 5));
        Assert.Equal(PointStyle.Fallback, PointStyle.From(0, double.NaN));
        Assert.Equal(PointStyle.Fallback, new DrawingModel(Doc().Header, [], []).PointStyle);
    }

    private static DrawingModel Layered(string layer, bool on, bool frozen, bool locked, params Entity[] e) =>
        new(Doc().Header, [new Layer("0", CadColor.FromAci(7), "Continuous", true, false, false, H(0x10)), new Layer(layer, CadColor.FromAci(1), "Continuous", on, frozen, locked, H(0x11))], e);

    [Fact]
    [Trait("AC", "AC-346")]
    public void AC346_hidden_layers_are_not_snapped_and_locked_layer_is_visible_but_not_editable()
    {
        var m = Layered("L", on: false, frozen: false, locked: false, Pt(1, 5, 5, "L"));
        Assert.Null(new SnapService(m).Find(new Point2(5, 5), 1, SnapModes.All, VisibilityFilter.ForDisplay(m, null)));
        var locked = Layered("L", on: true, frozen: false, locked: true, Pt(2, 5, 5, "L"));
        Assert.NotNull(new SnapService(locked).Find(new Point2(5, 5), 1, SnapModes.All, VisibilityFilter.ForDisplay(locked, null)));
        Assert.Null(new HitTester(locked).Pick(new Point2(5, 5), 1, VisibilityFilter.ForSelection(locked, null)));
    }

    [Fact]
    [Trait("AC", "AC-350")]
    public void AC350_delete_then_undo_restores_same_handle_and_properties()
    {
        var m = Doc(Pt(1, 3, 4), So(2, (0, 0), (4, 0), (2, 3)));
        var s = Session(m);
        Assert.True(s.Stack.Execute(new DeleteCommand([H(1), H(2)])).IsSuccess);
        Assert.Empty(m.ModelSpace);
        s.Stack.Undo();
        Assert.Equal(Pt(1, 3, 4), m.Find(H(1)));
        Assert.Equal(So(2, (0, 0), (4, 0), (2, 3)), m.Find(H(2)), new SolidEq());
    }

    private sealed class SolidEq : IEqualityComparer<Entity?>
    {
        public bool Equals(Entity? x, Entity? y) => x is SolidEntity a && y is SolidEntity b && a.Handle == b.Handle && a.Vertices.SequenceEqual(b.Vertices);

        public int GetHashCode(Entity? obj) => obj?.Handle.GetHashCode() ?? 0;
    }

    [Fact]
    [Trait("AC", "AC-358")]
    public void AC358_read_only_session_rejects_every_edit_on_point_and_solid()
    {
        var m = Doc(Pt(1, 3, 4), So(2, (0, 0), (4, 0), (2, 3)));
        var s = Session(m, ReadOnlyReason.HandleSeedInvalid);
        IEditCommand[] cmds = [new DeleteCommand([H(1)]), new MoveCommand([H(2)], new Vector2(1, 1)), new RotateCommand([H(1)], new Point2(0, 0), 1), new ChangeLayerCommand([H(1)], "0")];
        Assert.All(cmds, c => Assert.Equal(ErrorCode.DocumentReadOnly, s.Stack.Execute(c).Error));
        Assert.NotNull(new HitTester(m).Pick(new Point2(3, 4), 0.5, VisibilityFilter.ForSelection(m, null))); // 보기·선택은 된다
    }

    [Fact]
    [Trait("AC", "AC-360")]
    public void AC360_pdmode_none_point_is_still_pickable_snappable_and_deletable()
    {
        var m = Doc(Pt(1, 3, 4));
        m.PointStyle = new PointStyle(1, 0);
        Assert.Equal(H(1), new HitTester(m).Pick(new Point2(3, 4), 0.5, VisibilityFilter.ForSelection(m, null)));
        Assert.NotNull(new SnapService(m).Find(new Point2(3, 4), 0.5, SnapModes.All, VisibilityFilter.ForDisplay(m, null)));
        Assert.True(Session(m).Stack.Execute(new DeleteCommand([H(1)])).IsSuccess);
    }

    [Fact]
    [Trait("AC", "AC-362")]
    public void AC362_point_and_solid_inside_block_follow_insert_transform_and_are_not_picked_individually()
    {
        var block = Blk("BLK", Pt(100, 1, 0), So(101, (0, 0), (2, 0), (0, 2), (2, 2)));
        var m = Doc([Ins(1, "BLK", 10, 10, sx: 2, sy: 2, rotDeg: 90)], [block], null);
        var f = VisibilityFilter.ForSelection(m, null);
        var t = new HitTester(m);
        // 점 (1,0) → 2배 → 90도 회전 → (0,2) → 이동 → (10,12)
        Assert.Equal(H(1), t.Pick(new Point2(10, 12), 0.3, f));
        Assert.Equal(H(1), new SnapService(m).Find(new Point2(10.1, 12), 0.5, SnapModes.All, VisibilityFilter.ForDisplay(m, null))!.Source);
        var moved = Session(m);
        Assert.True(moved.Stack.Execute(new MoveCommand([H(1)], new Vector2(5, 0))).IsSuccess);
        Assert.Equal(H(1), new HitTester(m).Pick(new Point2(15, 12), 0.3, VisibilityFilter.ForSelection(m, null)));
        Assert.Equal(H(1), new HitTester(m).Pick(new Point2(10 - 1 + 5, 10 + 1), 0.1, VisibilityFilter.ForSelection(m, null))); // 솔리드 면 안(블록 내부 → INSERT 로 선택)
    }

    [Fact]
    [Trait("AC", "AC-363")]
    public void AC363_snap_to_solid_vertex_for_measurement_but_area_by_clicking_inside_is_not_supported()
    {
        var m = Doc(So(1, (0, 0), (10, 0), (0, 10), (10, 10)));
        Assert.Equal(new Point2(10, 10), new SnapService(m).Find(new Point2(9.8, 9.9), 0.5, SnapModes.All, VisibilityFilter.ForDisplay(m, null))!.Point);
        Assert.False(Measure.Area(m.Find(H(1))!).IsClosed);
    }
}
