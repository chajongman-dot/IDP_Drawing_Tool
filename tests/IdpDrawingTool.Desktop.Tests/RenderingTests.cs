using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.Tests;

public class RenderingTests
{
    private static DrawingCanvas Canvas(Harness h) => h.Find<DrawingCanvas>("Canvas.Main");

    private static async Task<int> DrawnPixels(Harness h, Background bg)
    {
        Harness.Pump();
        h.Window.CaptureRenderedFrame()?.Dispose(); // 첫 프레임은 레이아웃·렌더 순서 경쟁이 있어 한 번 버린다(시험 안정화).
        Harness.Pump();
        using var frame = h.Window.CaptureRenderedFrame()!;
        var color = bg == Background.Black ? Avalonia.Media.Colors.Black : Avalonia.Media.Colors.White;
        await Task.Yield();
        return Pixels.CountNot(frame, color);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-8")]
    public async Task S4_AC8_TwelveKinds_RenderSmoke_CaptureNotEmpty()
    {
        using var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("열두종.dwg", Sample.Doc(Sample.TwelveKinds())));
        Harness.Pump();
        var canvas = Canvas(h);
        Assert.True(await DrawnPixels(h, Background.Black) > 500);
        Assert.True(canvas.DrawnItems >= 9, "visible items " + canvas.DrawnItems);
    }

    public static IEnumerable<object[]> Kinds()
    {
        var m = Sample.TwelveKinds();
        foreach (var e in m.ModelSpace)
        {
            yield return [e.Kind.ToString(), e.Handle.Value];
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    [Trait("AC", "AC-8")]
    public async Task S4_AC8_EachKind_DrawsPixels(string kind, ulong handle)
    {
        using var h = Harness.Create();
        var source = Sample.TwelveKinds();
        var only = Sample.Model([source.ModelSpace.First(e => e.Handle.Value == handle)], blocks: source.Blocks.Values, styles: source.TextStyles.Values);
        await h.Vm.OpenPathAsync(h.OpenFake("하나.dwg", Sample.Doc(only)));
        Harness.Pump();
        Assert.Equal(1, h.Vm.Drawing!.Display.ItemCount);
        Assert.True(await DrawnPixels(h, Background.Black) > 20, kind);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-47")]
    public async Task S4_AC47_BackgroundToggle_ImmediatelyAppliesTokensAndPersists()
    {
        using var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("배경.dwg", Sample.Doc(Sample.TwelveKinds())));
        Harness.Pump();
        var black = CanvasPalette.For(Background.Black);
        Assert.Equal(new SkiaSharp.SKColor(0, 0, 0), black.CanvasBg);
        Assert.Equal(new SkiaSharp.SKColor(0x60, 0xA5, 0xFA), black.Selection);
        Assert.True(await DrawnPixels(h, Background.Black) > 500);

        h.Window.KeyPress(Avalonia.Input.Key.B, Avalonia.Input.RawInputModifiers.Control, Avalonia.Input.PhysicalKey.B, "b");
        Harness.Pump();
        Assert.Equal(Background.White, h.Vm.Drawing!.Background);
        var white = CanvasPalette.For(Background.White);
        Assert.Equal(new SkiaSharp.SKColor(255, 255, 255), white.CanvasBg);
        Assert.Equal(new SkiaSharp.SKColor(0x1D, 0x4E, 0xD8), white.Selection);
        Assert.True(await DrawnPixels(h, Background.White) > 500);
        Assert.Contains("White", File.ReadAllText(h.Paths.SettingsFile), StringComparison.Ordinal);
        Assert.Equal(Strings.Get("status.background.White"), h.Find<Avalonia.Controls.TextBlock>("S4.Status.Background").Text);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-47")]
    [Trait("AC", "AC-10")]
    public void AC47_ColorResolver_Aci7_FollowsBackground_ByLayerByBlockResolved()
    {
        var model = Sample.Model([]);
        var white7 = ColorResolver.FromAci(7);
        Assert.Equal(SkiaSharp.SKColors.White, white7.ToSkia(Background.Black));
        Assert.Equal(SkiaSharp.SKColors.Black, white7.ToSkia(Background.White));
        Assert.Equal(new SkiaSharp.SKColor(255, 0, 0), ColorResolver.FromAci(1).ToSkia(Background.White));
        Assert.Equal(new SkiaSharp.SKColor(255, 0, 0), ColorResolver.FromAci(10).ToSkia(Background.White));
        var c11 = ColorResolver.FromAci(11).ToSkia(Background.White);
        Assert.Equal(255, c11.Red);
        Assert.InRange((int)c11.Green, 127, 128);
        Assert.Equal(c11.Green, c11.Blue);
        Assert.Equal(new SkiaSharp.SKColor(255, 255, 255), ColorResolver.FromAci(255).ToSkia(Background.White));
        var byLayer = ColorResolver.Resolve(CadColor.ByLayer, model.Layers[Sample.Outline], null);
        Assert.Equal(new SkiaSharp.SKColor(255, 0, 0), byLayer.ToSkia(Background.Black));
        var blockColor = ColorResolver.FromAci(3);
        Assert.Equal(blockColor, ColorResolver.Resolve(CadColor.ByBlock, null, blockColor));
        Assert.Equal(new SkiaSharp.SKColor(1, 2, 3), ColorResolver.Resolve(CadColor.FromRgb(1, 2, 3), null, null).ToSkia(Background.Black));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-13")]
    public async Task S4_AC13_FarCoordinates_NoJitter_ScreenErrorBelowHalfPixel()
    {
        // FX-FAR 유사: 도면 좌표가 1e7 근처. 로컬 원점을 빼므로 float 정밀도가 유지되어야 한다.
        const double far = 1.2345678e7;
        using var h = Harness.Create();
        var model = Sample.Model(
        [
            Sample.Line(1, far, far, far + 100.123, far + 50.456),
            new CircleEntity(Sample.H(2), Sample.Outline, CadColor.ByLayer, "ByLayer", new Point2(far + 50, far + 25), 20.5),
        ]);
        await h.Vm.OpenPathAsync(h.OpenFake("멀리.dwg", Sample.Doc(model)));
        Harness.Pump();
        var d = h.Vm.Drawing!;
        var item = d.Display.Items[0];
        // 로컬 float 좌표 → 도면 좌표 복원 오차가 최대 확대(1e4 px/단위)에서도 0.5픽셀 미만.
        var op = d.Display.Ops[item.First];
        var p = op.Points[1];
        var world = new Point2(d.Display.LocalOrigin.X + p.X, d.Display.LocalOrigin.Y + p.Y);
        var expected = new Point2(far + 100.123, far + 50.456);
        var ppu = 1e4;
        Assert.True(Math.Abs(world.X - expected.X) * ppu < 0.5, "x error px " + (Math.Abs(world.X - expected.X) * ppu));
        Assert.True(Math.Abs(world.Y - expected.Y) * ppu < 0.5);

        // 1픽셀 이동은 정확히 1픽셀 이동으로 나타난다(떨림 없음).
        d.Viewport.ZoomAt(d.Viewport.Width / 2, d.Viewport.Height / 2, 20);
        var before = d.Viewport.ToScreen(expected);
        d.Viewport.Pan(1, 0);
        var after = d.Viewport.ToScreen(expected);
        Assert.Equal(1.0, after.X - before.X, 3);
        Assert.True(await DrawnPixels(h, Background.Black) > 0);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-45")]
    [Trait("AC", "AC-44")]
    [Trait("AC", "AC-12")]
    public void S9_AC45_FontResolver_Report_SortedDefaultMappedTrueType_AndKoreanFallback()
    {
        var styles = new[]
        {
            new TextStyle("B_MAP", "sample_kr.shx", null, null, 1, 0),
            new TextStyle("A_DEFAULT", "unknown.shx", null, null, 1, 0),
            new TextStyle("C_TTF", null, null, "맑은 고딕", 1, 0),
            new TextStyle("D_TTF_MISSING", null, null, "없는글꼴", 1, 0),
        };
        var settings = new AppSettings { FontMappings = [new FontMapping("SAMPLE_KR", "맑은 고딕")] };
        var fonts = new FontResolver(settings, f => f == "맑은 고딕", bundledStandIn: "번들대체");
        var model = Sample.Model([], styles: styles);
        var rows = fonts.Report(model);
        Assert.Equal(["A_DEFAULT", "D_TTF_MISSING", "B_MAP", "C_TTF"], rows.Select(r => r.StyleName));
        Assert.Equal(FontSource.Default, rows[0].Resolved.Source);
        Assert.Equal("번들대체", rows[0].Resolved.Family);
        Assert.Equal(FontSource.Default, rows[1].Resolved.Source);
        Assert.Equal(new ResolvedFont("맑은 고딕", FontSource.Mapped), rows[2].Resolved);
        Assert.Equal(new ResolvedFont("맑은 고딕", FontSource.TrueType), rows[3].Resolved);
        Assert.Equal("sample_kr", FontResolver.NormalizeName("C:\\fonts\\Sample_KR.SHX").ToLowerInvariant());
    }

    [AvaloniaFact]
    [Trait("AC", "AC-45")]
    public async Task S9_AC45_FontReportCommand_ShowsRows_FontFallbackNotice()
    {
        using var h = Harness.Create();
        var model = Sample.TwelveKinds();
        await h.Vm.OpenPathAsync(h.OpenFake("글꼴.dwg", Sample.Doc(model)));
        Assert.Contains(h.Vm.Notices, n => n.AutomationId == "S4.Notice.FontFallback");
        await h.Vm.ShowFontReportCommand.ExecuteAsync(null);
        var report = Assert.Single(h.Dialogs.FontReports);
        Assert.Equal("글꼴.dwg", report.FileName);
        Assert.Single(report.Rows);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-14")]
    public void AC14_DisplayList_AllLinetypesSolid_AndSolidHatchFilled_DimensionBlockDrawn()
    {
        var model = Sample.TwelveKinds();
        var fonts = new FontResolver(new AppSettings(), _ => true, "x");
        var list = DisplayListBuilder.Build(model, fonts, ApproxTextMetrics.Instance);
        var dim = list.Items.Single(i => i.Handle.Value == 11);
        Assert.Equal(1, dim.Count); // 익명 블록의 선 하나
        Assert.Contains(list.Ops, o => o.Kind == OpKind.Fill);
        // 블록 참조: 블록 안 BYBLOCK 선은 삽입한 쪽 색(ACI 1)을 물려받는다.
        var insert = list.Items.Single(i => i.Handle.Value == 9);
        Assert.Equal(2, insert.Count);
        Assert.Equal(new SkiaSharp.SKColor(255, 0, 0), list.Ops[insert.First].Color.ToSkia(Background.Black));
        // 치수 블록이 없으면 정의점 선만 그린다.
        var missing = Sample.Model(model.ModelSpace.Where(e => e.Handle.Value == 11));
        var l2 = DisplayListBuilder.Build(missing, fonts, ApproxTextMetrics.Instance);
        Assert.Equal(1, l2.Items.Single().Count);
        Assert.Equal(2, l2.Ops[0].Points.Length);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-8")]
    public void AC8_PolylineBulge_ArcPointsOnCircle_SplineEndpointsMatchControlPoints()
    {
        var pl = new PolylineEntity(Sample.H(1), "0", CadColor.ByLayer, "ByLayer", [new PolylineVertex(new Point2(0, 0), 1), new PolylineVertex(new Point2(10, 0), 0)], false, PolylineSource.LightWeight, 0);
        var pts = DisplayListBuilder.PolylinePoints(pl);
        Assert.All(pts.Take(pts.Count - 1), p => Assert.Equal(5.0, Math.Sqrt(((p.X - 5) * (p.X - 5)) + (p.Y * p.Y)), 6));
        Assert.Contains(pts, p => p.Y < -4.9); // 반원(벌지 +1)은 진행 방향 오른쪽으로 부풀어 아래쪽을 지난다
        var sp = new SplineEntity(Sample.H(2), "0", CadColor.ByLayer, "ByLayer", 3, [new Point2(0, 0), new Point2(1, 2), new Point2(2, 2), new Point2(3, 0)], [0, 0, 0, 0, 1, 1, 1, 1], null, null, false);
        var s = DisplayListBuilder.SplinePoints(sp);
        Assert.Equal(0, s[0].X, 6);
        Assert.Equal(3, s[^1].X, 6);
        Assert.Equal(0, s[^1].Y, 6);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-8")]
    public void AC8_MTextFormat_StripsCodes_AndPercentCodes()
    {
        Assert.Equal(["주의", "표면 처리"], MTextFormat.ToLines("{\\fArial|b1;주의}\\P표면 처리"));
        Assert.Equal("Ø10°±1", MTextFormat.Clean("%%c10%%d%%p1"));
    }
}
