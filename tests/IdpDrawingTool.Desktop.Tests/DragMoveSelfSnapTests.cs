using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Snapping;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>끌어서 이동 중에는 끌기 대상이 스냅 후보가 아니다(AC-452, 리뷰 R1). 가상 도면만.</summary>
public class DragMoveSelfSnapTests
{
    private static async Task<Harness> OpenedAsync()
    {
        var h = Harness.Create();
        Entity[] entities =
        [
            new CircleEntity(Sample.H(1), "0", CadColor.ByLayer, "ByLayer", new Point2(0, 0), 100),
            Sample.Line(2, 300, 0, 400, 0),
        ];
        await h.Vm.OpenPathAsync(h.OpenFake("끌기스냅.dwg", Sample.Doc(Sample.Model(entities))));
        Harness.Pump();
        h.Vm.Drafting.SnapEnabled = true;
        h.Vm.Drafting.Ortho = false;
        h.Vm.Drawing!.Session.Selection.Set([Sample.H(1)]);
        return h;
    }

    [AvaloniaTheory]
    [InlineData(45)] // 원 위에서 잡은 원래 중심
    [InlineData(90)] // 원 사분점
    [Trait("AC", "AC-452")]
    public async Task AC452_DragMove_DoesNotSnapToDraggedObject(double degrees)
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var step = d.Viewport.ToWorldLength(2);
        var angle = degrees * Math.PI / 180;
        var press = new Point2(100 * Math.Cos(angle), 100 * Math.Sin(angle));
        var cursor = new Point2(press.X + step, press.Y);

        Assert.True(d.BeginDragMove(press));
        d.UpdateDragMove(cursor);

        Assert.Equal(cursor - press, d.DragDelta);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-452")]
    public async Task AC452_DragMove_StillSnapsToOtherObjects()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var press = new Point2(100, 0);

        Assert.True(d.BeginDragMove(press));
        d.UpdateDragMove(new Point2(300 + d.Viewport.ToWorldLength(2), 0));

        Assert.Equal(new Point2(300, 0) - press, d.DragDelta);
    }
}
