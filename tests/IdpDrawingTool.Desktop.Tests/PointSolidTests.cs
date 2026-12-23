using System.Diagnostics;
using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>F-46 POINT·SOLID 화면: 표시 목록·점 표식·솔리드 채움·속성 창·문구·성능 (가상 도면만).</summary>
public class PointSolidTests
{
    private static readonly FontResolver Fonts = new(new AppSettings(), _ => true, "x");

    private static PointEntity Pt(ulong h, double x, double y, string layer = Sample.Outline) =>
        new(Sample.H(h), layer, CadColor.FromAci(1), "ByLayer", new Point2(x, y));

    private static SolidEntity So(ulong h, params (double X, double Y)[] v) =>
        new(Sample.H(h), Sample.Outline, CadColor.FromAci(3), "ByLayer", v.Select(p => new Point2(p.X, p.Y)).ToArray());

    private static DisplayList Build(DrawingModel model) => DisplayListBuilder.Build(model, Fonts, ApproxTextMetrics.Instance);

    private static SKBitmap Render(DisplayList list, double ppu, int size = 100, Point2? center = null)
    {
        var vp = new Viewport();
        vp.SetSize(size, size);
        vp.SetView(center ?? new Point2(0, 0), ppu);
        var bmp = new SKBitmap(size, size);
        using var canvas = new SKCanvas(bmp);
        DisplayPainter.Paint(canvas, list, vp, Background.Black, _ => true, _ => 0, 1, null);
        return bmp;
    }

    private static SKColor Bg => CanvasPalette.For(Background.Black).CanvasBg;

    private static int NonBlack(SKBitmap b)
    {
        var n = 0;
        for (var y = 0; y < b.Height; y++)
        {
            for (var x = 0; x < b.Width; x++)
            {
                if (b.GetPixel(x, y) != Bg)
                {
                    n++;
                }
            }
        }

        return n;
    }

    [AvaloniaFact]
    [Trait("AC", "AC-343")]
    public void S4_AC343_point_markers_follow_pdmode_and_size_and_none_draws_nothing()
    {
        DrawingModel With(PointStyle style)
        {
            var m = Sample.Model([Pt(1, 0, 0)]);
            m.PointStyle = style;
            return m;
        }

        using var cross = Render(Build(With(new PointStyle(2, 0))), 1); // 고정 6픽셀 반폭 십자
        Assert.NotEqual(Bg, cross.GetPixel(50 + 5, 50));
        Assert.Equal(Bg, cross.GetPixel(50 + 8, 50));
        using var none = Render(Build(With(new PointStyle(1, 0))), 1);
        Assert.Equal(0, NonBlack(none));
        using var circleSquare = Render(Build(With(new PointStyle(99, 10))), 4); // 도면 단위 10 = 40픽셀 한 변, 반폭 20
        Assert.True(NonBlack(circleSquare) > NonBlack(cross));
        using var grows = Render(Build(With(new PointStyle(2, 10))), 4);
        using var small = Render(Build(With(new PointStyle(2, 10))), 1);
        Assert.True(NonBlack(grows) > NonBlack(small)); // 도면 단위 크기는 확대하면 커진다
        using var tiny = Render(Build(With(new PointStyle(2, 0.01))), 1); // 1픽셀 미만이어도 사라지지 않는다
        Assert.True(NonBlack(tiny) >= 1);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-366")]
    public void S4_AC366_marker_half_size_is_capped_at_100_pixels_and_negative_size_is_screen_percent()
    {
        Assert.Equal(100, DisplayPainter.MarkerHalfPixels(new PointStyle(2, 1e9), 5, 800));
        Assert.Equal(40, DisplayPainter.MarkerHalfPixels(new PointStyle(2, -10), 1, 800)); // 화면 높이 10% = 80 → 반폭 40
        Assert.Equal(3, DisplayPainter.MarkerHalfPixels(new PointStyle(2, -0.1), 1, 800)); // 최소 3픽셀
        Assert.Equal(6, DisplayPainter.MarkerHalfPixels(new PointStyle(2, 0), 1, 800));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-344")]
    public void S4_AC344_solid_is_filled_in_dxf_order_without_butterfly_and_triangle_and_degenerates_are_visible()
    {
        // 1-2-3-4 순서로 이으면 나비가 되는 입력. 1-2-4-3 이면 채워진 정사각형.
        using var quad = Render(Build(Sample.Model([So(1, (-10, -10), (10, -10), (-10, 10), (10, 10))])), 2);
        Assert.NotEqual(Bg, quad.GetPixel(50, 50)); // 중앙이 채워짐
        Assert.NotEqual(Bg, quad.GetPixel(50 + 15, 50 - 15)); // 나비였다면 비는 위쪽 모서리 근처
        Assert.NotEqual(Bg, quad.GetPixel(50 - 15, 50 + 15));
        using var tri = Render(Build(Sample.Model([So(2, (-10, -10), (10, -10), (0, 10))])), 2);
        Assert.NotEqual(Bg, tri.GetPixel(50, 55));
        Assert.Equal(Bg, tri.GetPixel(50 + 18, 50 - 18));
        using var line = Render(Build(Sample.Model([So(3, (-10, 0), (10, 0), (-10, 0), (10, 0))])), 2);
        Assert.True(NonBlack(line) > 0);
        using var dot = Render(Build(Sample.Model([So(4, (0, 0), (0, 0), (0, 0))])), 2);
        Assert.True(NonBlack(dot) > 0);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-359")]
    public void S4_AC359_thousands_of_overlapping_points_build_and_draw_quickly()
    {
        var model = Sample.Model(Enumerable.Range(1, 5000).Select(i => (Entity)Pt((ulong)i, 1, 1)));
        var sw = Stopwatch.StartNew();
        using var bmp = Render(Build(model), 1);
        Assert.True(sw.ElapsedMilliseconds < 3000);
        Assert.True(NonBlack(bmp) > 0);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-357")]
    public void S4_AC357_fifty_thousand_points_and_twenty_thousand_solids_repaint_within_budget()
    {
        var entities = new List<Entity>();
        for (var i = 0; i < 50_000; i++)
        {
            entities.Add(Pt((ulong)(i + 1), i % 250 * 10.0, i / 250 * 10.0));
        }

        for (var i = 0; i < 20_000; i++)
        {
            var x = i % 200 * 12.0;
            var y = 3000 + (i / 200 * 12.0);
            entities.Add(So((ulong)(100_000 + i), (x, y), (x + 8, y), (x, y + 8), (x + 8, y + 8)));
        }

        var list = Build(Sample.Model(entities));
        Assert.Equal(70_000, list.ItemCount);
        using var warm = Render(list, 0.1, 1000, new Point2(1250, 1500));
        var sw = Stopwatch.StartNew();
        using var bmp = Render(list, 0.1, 1000, new Point2(1250, 1500));
        sw.Stop();
        Assert.True(NonBlack(bmp) > 0);
        Assert.True(sw.ElapsedMilliseconds < 500, $"repaint {sw.ElapsedMilliseconds} ms"); // 기준 PC 100ms 는 M-5 측정, 여기서는 느슨한 회귀 한도
    }

    [AvaloniaFact]
    [Trait("AC", "AC-348")]
    public void S4_AC348_property_panel_shows_kind_name_position_and_vertices_in_both_languages()
    {
        var model = Sample.Model([Pt(1, 1.5, 2.5), So(2, (0, 0), (4, 0), (0, 3), (4, 3)), So(3, (0, 0), (4, 0), (2, 3))]);
        var panel = new PropertyPanelViewModel(model);
        StringTable.Install(AppLanguage.Ko);
        panel.Refresh(new HashSet<Handle> { Sample.H(1) });
        Assert.StartsWith("점 (POINT)", panel.Header, StringComparison.Ordinal);
        Assert.Equal("1.500, 2.500", panel.Rows.Single(r => r.Name == Strings.Get("prop.position")).Value);
        panel.Refresh(new HashSet<Handle> { Sample.H(2) });
        Assert.StartsWith("솔리드 (SOLID)", panel.Header, StringComparison.Ordinal);
        Assert.Equal(4, panel.Rows.Count(r => r.Name.StartsWith("꼭짓점", StringComparison.Ordinal)));
        panel.Refresh(new HashSet<Handle> { Sample.H(3) });
        Assert.Equal(3, panel.Rows.Count(r => r.Name.StartsWith("꼭짓점", StringComparison.Ordinal)));
        StringTable.Install(AppLanguage.En);
        try
        {
            panel.Refresh(new HashSet<Handle> { Sample.H(1) });
            Assert.StartsWith("Point (POINT)", panel.Header, StringComparison.Ordinal);
            Assert.Equal("Solid", LocalizedDiffTextFormatter.Instance.EntityName(EntityKind.Solid));
        }
        finally
        {
            StringTable.Install(AppLanguage.Ko);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-361")]
    public void S0_AC361_point_and_solid_strings_exist_in_both_languages_with_same_keys()
    {
        try
        {
            foreach (var lang in new[] { AppLanguage.Ko, AppLanguage.En })
            {
                StringTable.Install(lang);
                foreach (var key in new[] { "label.entityKind.Point", "label.entityKind.Solid", "entity.kind.Point", "entity.kind.Solid", "prop.position", "prop.vertex" })
                {
                    Assert.False(string.IsNullOrWhiteSpace(Strings.Get(key)), lang + " " + key);
                    Assert.NotEqual(key, Strings.Get(key));
                }
            }
        }
        finally
        {
            StringTable.Install(AppLanguage.Ko);
        }
    }
}
