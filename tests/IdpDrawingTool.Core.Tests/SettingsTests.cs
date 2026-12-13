using IdpDrawingTool.Core.Settings;

namespace IdpDrawingTool.Core.Tests;

public class SettingsTests
{
    private static readonly WorkArea[] Screens = [new WorkArea(0, 0, 1920, 1080)];

    private static AppSettings Sanitize(AppSettings s) => AppSettingsValidator.Sanitize(s, Screens);

    [Fact]
    [Trait("Spec", "settings-and-window")]
    public void Spec_Defaults_MatchArchitecture58()
    {
        var s = new AppSettings();
        Assert.Equal(1, s.SchemaVersion);
        Assert.Equal(Background.Black, s.Background);
        Assert.Equal(0.001, s.Compare.Tolerance);
        Assert.False(s.Compare.GeometryOnly);
        Assert.True(s.Snap.Enabled);
        Assert.True(s.Snap.Endpoint);
        Assert.True(s.Snap.Midpoint);
        Assert.Equal(240, s.Window.LayerPanel.Width);
        Assert.Equal(280, s.Window.PropertyPanel.Width);
        Assert.Equal(380, s.Window.DiffListPanel.Width);
        Assert.False(s.Window.IsMaximized);
        Assert.Null(s.Window.Bounds);
        Assert.Equal("Information", s.LogLevel);
    }

    [Fact]
    [Trait("Spec", "settings-and-window")]
    public void Spec_Sanitize_ValidSettings_Unchanged()
    {
        var s = new AppSettings
        {
            FontMappings = [new FontMapping("sample_kr.shx", "Sample Sans")],
            Window = new WindowLayout { Bounds = new WindowBounds(100, 100, 1400, 900), IsMaximized = true },
            LogLevel = "Debug",
        };
        var r = Sanitize(s);
        Assert.Equal(s.Window, r.Window);
        Assert.Equal(s.LogLevel, r.LogLevel);
        Assert.Equal(s.FontMappings, r.FontMappings);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(1000.0001)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [Trait("Spec", "settings-and-window")]
    public void Spec_Sanitize_ToleranceOutOfRange_FallsBackToDefault(double tolerance)
    {
        var r = Sanitize(new AppSettings { Compare = new CompareDefaults { Tolerance = tolerance, GeometryOnly = true } });
        Assert.Equal(0.001, r.Compare.Tolerance);
        Assert.True(r.Compare.GeometryOnly); // 나머지 필드는 유지
    }

    [Theory]
    [InlineData(1000.0)]
    [InlineData(0.0000001)]
    [Trait("Spec", "settings-and-window")]
    public void Spec_Sanitize_ToleranceBoundaryInside_Kept(double tolerance) =>
        Assert.Equal(tolerance, Sanitize(new AppSettings { Compare = new CompareDefaults { Tolerance = tolerance } }).Compare.Tolerance);

    [Fact]
    [Trait("Spec", "settings-and-window")]
    public void Spec_Sanitize_BoundsOffAllScreens_Dropped_PartiallyVisibleKept()
    {
        var off = Sanitize(new AppSettings { Window = new WindowLayout { Bounds = new WindowBounds(5000, 0, 1200, 800) } });
        Assert.Null(off.Window.Bounds);
        var touching = Sanitize(new AppSettings { Window = new WindowLayout { Bounds = new WindowBounds(1920, 0, 1200, 800) } });
        Assert.Null(touching.Window.Bounds); // 경계만 닿으면 보이지 않음
        var partly = Sanitize(new AppSettings { Window = new WindowLayout { Bounds = new WindowBounds(1900, 0, 1200, 800) } });
        Assert.NotNull(partly.Window.Bounds);
    }

    [Fact]
    [Trait("Spec", "settings-and-window")]
    public void Spec_Sanitize_BoundsSmallerThanMinimum_ClampedUp_NaNDropped()
    {
        var small = Sanitize(new AppSettings { Window = new WindowLayout { Bounds = new WindowBounds(0, 0, 300, 200) } });
        Assert.Equal(1024, small.Window.Bounds!.Width);
        Assert.Equal(680, small.Window.Bounds.Height);
        Assert.Null(Sanitize(new AppSettings { Window = new WindowLayout { Bounds = new WindowBounds(double.NaN, 0, 1200, 800) } }).Window.Bounds);
        Assert.Null(Sanitize(new AppSettings { Window = new WindowLayout { Bounds = new WindowBounds(0, 0, -5, 800) } }).Window.Bounds);
    }

    [Fact]
    [Trait("Spec", "settings-and-window")]
    public void Spec_Sanitize_NoScreens_BoundsDropped() =>
        Assert.Null(AppSettingsValidator.Sanitize(
            new AppSettings { Window = new WindowLayout { Bounds = new WindowBounds(0, 0, 1200, 800) } }, []).Window.Bounds);

    [Theory]
    [InlineData(100, 200)] // 200~400
    [InlineData(5000, 400)]
    [InlineData(200, 200)]
    [InlineData(400, 400)]
    [InlineData(-3, 240)] // 음수 → 기본값
    [InlineData(double.NaN, 240)]
    [Trait("Spec", "settings-and-window")]
    public void Spec_Sanitize_LayerPanelWidth_ClampedOrDefault(double width, double expected)
    {
        var r = Sanitize(new AppSettings { Window = new WindowLayout { LayerPanel = new PanelState(width, true) } });
        Assert.Equal(expected, r.Window.LayerPanel.Width);
        Assert.True(r.Window.LayerPanel.IsCollapsed);
    }

    [Fact]
    [Trait("Spec", "settings-and-window")]
    public void Spec_Sanitize_PropertyAndDiffPanelRanges()
    {
        var r = Sanitize(new AppSettings
        {
            Window = new WindowLayout { PropertyPanel = new PanelState(10), DiffListPanel = new PanelState(9999) },
        });
        Assert.Equal(240, r.Window.PropertyPanel.Width);
        Assert.Equal(560, r.Window.DiffListPanel.Width);
    }

    [Fact]
    [Trait("Spec", "settings-and-window")]
    public void Spec_Sanitize_InvalidEnumAndLogLevel_FallBackToDefault()
    {
        var r = Sanitize(new AppSettings { Background = (Background)7, LogLevel = "Trace" });
        Assert.Equal(Background.Black, r.Background);
        Assert.Equal("Information", r.LogLevel);
    }

    [Theory]
    [InlineData(@"C:\Fonts\evil.ttf")]
    [InlineData("/Library/Fonts/x")]
    [InlineData("evil.ttf")]
    [InlineData("EVIL.OTF")]
    [InlineData("")]
    [InlineData("  ")]
    [Trait("Spec", "settings-and-window")]
    public void Spec_Sanitize_FontMapping_PathOrFontFileReplacement_Dropped(string replacement)
    {
        var good = new FontMapping("a.shx", "Sample Sans");
        var r = Sanitize(new AppSettings { FontMappings = [new FontMapping("sample_kr.shx", replacement), good] });
        Assert.Equal([good], r.FontMappings);
    }

    [Fact]
    [Trait("Spec", "settings-and-window")]
    public void Spec_Sanitize_DefaultFontPath_ReplacedByDefault() =>
        Assert.Equal(AppSettings.DefaultFontName, Sanitize(new AppSettings { DefaultFont = "../x.ttf" }).DefaultFont);

    [Fact]
    [Trait("Spec", "settings-and-window")]
    public void Spec_Sanitize_LegacyBundledFontName_IsRecognized_AndSavedAsLanguageNeutralMarker()
    {
        var r = Sanitize(new AppSettings
        {
            DefaultFont = AppSettings.LegacyDefaultFontName,
            FontMappings = [new FontMapping("a.shx", AppSettings.LegacyDefaultFontName)],
        });
        Assert.Equal("bundled", r.DefaultFont);
        Assert.Equal([new FontMapping("a.shx", "bundled")], r.FontMappings);
        Assert.True(AppSettings.IsBundledFont(AppSettings.LegacyDefaultFontName));
        Assert.True(AppSettings.IsBundledFont("bundled"));
        Assert.False(AppSettings.IsBundledFont("Sample Sans"));
    }

    [Theory]
    [Trait("Spec", "settings-and-window")]
    [InlineData("ko", "ko")]
    [InlineData("en", "en")]
    [InlineData("KO", null)]
    [InlineData("fr", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Spec_Sanitize_Language_OnlyKoOrEnIsKept(string? value, string? expected) =>
        Assert.Equal(expected, Sanitize(new AppSettings { Language = value }).Language);

    [Theory]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [Trait("Spec", "settings-and-window")]
    public void Spec_IsSupportedSchema_FutureOrInvalidRejected(int version, bool expected) =>
        Assert.Equal(expected, AppSettingsValidator.IsSupportedSchema(version));

    [Fact]
    [Trait("AC", "AC-88")]
    public void AC88_Sanitize_DoesNotMutateInput_SnapDefaultsKept()
    {
        var s = new AppSettings { Snap = new SnapDefaults { Enabled = false, Endpoint = true, Midpoint = false }, LogLevel = "x" };
        var r = Sanitize(s);
        Assert.Equal("x", s.LogLevel);
        Assert.Equal(s.Snap, r.Snap);
    }
}
