using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>QA 실행 단계에서 추가한 시험: 인수 조건과 시험 코드를 대조해 비어 있던 AC(16·18·28·29)를 채운다.</summary>
public class GapTests
{
    private static async Task<Harness> OpenedAsync(DrawingModel? model = null)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("보기.dwg", Sample.Doc(model ?? Sample.TwelveKinds())));
        Harness.Pump();
        return h;
    }

    [Fact]
    [Trait("AC", "AC-16")]
    public void AC16_Pan_DragRight_ContentFollowsDragDirection()
    {
        var vp = new Viewport();
        vp.SetSize(800, 600);
        vp.SetView(new Point2(0, 0), 2);
        var p = new Point2(10, 10);
        var (x0, y0) = vp.ToScreen(p);
        vp.Pan(30, -20); // 오른쪽 30, 위로 20 끌기
        var (x1, y1) = vp.ToScreen(p);
        Assert.Equal(30, x1 - x0, 9);
        Assert.Equal(-20, y1 - y0, 9);
        Assert.Equal(2, vp.PixelsPerUnit); // 배율은 그대로
    }

    [Fact]
    [Trait("AC", "AC-16")]
    public void AC16_Pan_ZeroDrag_NoChange_AndManySmallDragsEqualOneLargeDrag()
    {
        var a = new Viewport(); a.SetSize(500, 400); a.SetView(new Point2(5, 5), 3);
        var b = new Viewport(); b.SetSize(500, 400); b.SetView(new Point2(5, 5), 3);
        a.Pan(0, 0);
        Assert.Equal(new Point2(5, 5), a.Center);
        for (var i = 0; i < 10; i++) { a.Pan(1, 2); }
        b.Pan(10, 20);
        Assert.Equal(b.Center.X, a.Center.X, 9);
        Assert.Equal(b.Center.Y, a.Center.Y, 9);
    }

    [AvaloniaTheory]
    [Trait("AC", "AC-18")]
    [InlineData(0, "12", "-5")]
    [InlineData(3, "12.346", "-5.000")]
    [InlineData(8, "12.34567891", "-5.00000000")]
    public async Task S4_AC18_PointerMove_StatusShowsWorldXY_WithDrawingPrecision(int decimals, string x, string y)
    {
        var model = Sample.Model([Sample.Line(1, 0, 0, 10, 0)], decimals);
        using var h = await OpenedAsync(model);
        var d = h.Vm.Drawing!;
        d.UpdateCursor(new Point2(12.345678912, -5));
        Assert.Contains(x, d.CursorText, StringComparison.Ordinal);
        Assert.Contains(y, d.CursorText, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-18")]
    public async Task S4_AC18_PointerLeavesCanvas_ShowsDash()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.UpdateCursor(new Point2(1, 2));
        Assert.NotEqual(Strings.Get("status.cursorNone"), d.CursorText);
        d.UpdateCursor(null);
        Assert.Equal(Strings.Get("status.cursorNone"), d.CursorText);
    }

    [AvaloniaTheory]
    [Trait("AC", "AC-28")]
    [InlineData(1UL, new[] { "prop.startPoint", "prop.endPoint", "prop.length" })]
    [InlineData(2UL, new[] { "prop.center", "prop.radius" })]
    [InlineData(3UL, new[] { "prop.center", "prop.radius", "prop.startAngle", "prop.endAngle" })]
    [InlineData(4UL, new[] { "prop.vertexCount", "prop.closed", "prop.length" })]
    [InlineData(7UL, new[] { "prop.text", "prop.insert", "prop.height" })]
    [InlineData(9UL, new[] { "prop.blockName", "prop.insert", "prop.scale", "prop.rotation" })]
    [InlineData(11UL, new[] { "prop.dimKind", "prop.measurement" })]
    public async Task S4_AC28_SingleSelection_ShowsCommonAndKindProperties(ulong handle, string[] geometryKeys)
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(handle)]);
        d.Properties.Refresh(d.Session.Selection.Handles);
        var names = d.Properties.Rows.Select(r => r.Name).ToList();
        foreach (var key in new[] { "prop.layer", "prop.color", "prop.linetype", "prop.handle" }.Concat(geometryKeys))
        {
            Assert.Contains(Strings.Get(key), names);
        }

        Assert.Equal(handle.ToString("X"), d.Properties.Rows.Single(r => r.ValueAutomationId == "S4.Props.Handle").Value);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-28")]
    public async Task S4_AC28_LineLength_ShownInPanel()
    {
        var model = Sample.Model([Sample.Line(1, 0, 0, 3, 4)]);
        using var h = await OpenedAsync(model);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        d.Properties.Refresh(d.Session.Selection.Handles);
        Assert.Equal("5.000", d.Properties.Rows.Single(r => r.Name == Strings.Get("prop.length")).Value);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-29")]
    public async Task S4_AC29_MultiSelection_ShowsCountAndPerKindCounts()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1), Sample.H(2), Sample.H(3), Sample.H(7)]);
        d.Properties.Refresh(d.Session.Selection.Handles);
        Assert.Equal(Strings.Format("prop.selectionCount", ("n", 4)), d.Properties.Header);
        var summary = d.Properties.Rows.Single().Value;
        foreach (var kind in new[] { EntityKind.Line, EntityKind.Circle, EntityKind.Arc, EntityKind.Text })
        {
            Assert.Contains(Strings.Format("prop.kindCount", ("kind", Strings.Get("label.entityKind." + kind)), ("n", 1)), summary, StringComparison.Ordinal);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-29")]
    public async Task S4_AC29_SameKindMulti_AggregatesCount()
    {
        var model = Sample.Model([Sample.Line(1, 0, 0, 1, 0), Sample.Line(2, 0, 1, 1, 1), Sample.Line(3, 0, 2, 1, 2)]);
        using var h = await OpenedAsync(model);
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1), Sample.H(2), Sample.H(3)]);
        d.Properties.Refresh(d.Session.Selection.Handles);
        Assert.Contains(Strings.Format("prop.kindCount", ("kind", Strings.Get("label.entityKind." + EntityKind.Line)), ("n", 3)), d.Properties.Rows.Single().Value, StringComparison.Ordinal);
    }
}
