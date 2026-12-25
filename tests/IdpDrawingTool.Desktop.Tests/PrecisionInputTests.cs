using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>좌표 입력 확장(F-54, AC-453~457). 가상 도면만.</summary>
public class PrecisionInputTests
{
    private static async Task<Harness> OpenedAsync()
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("입력.dwg", Sample.Doc(Sample.Model([Sample.Line(1, 200, 200, 300, 200)]))));
        Harness.Pump();
        h.Vm.Drafting.SnapEnabled = false;
        return h;
    }

    private static DrawingViewModel Start(Harness h, string tool)
    {
        h.Vm.StartEditCommand.Execute(tool);
        Harness.Pump();
        return h.Vm.Drawing!;
    }

    private static List<LineEntity> Drawn(DrawingViewModel d) => [.. d.Model.ModelSpace.OfType<LineEntity>().Where(l => l.Handle.IsTemporary)];

    [Fact]
    [Trait("AC", "AC-453")]
    public void AC453_Polar_WithoutAt_IsFromOrigin_WithAt_FromPrevious()
    {
        Assert.Equal(new Point2(0, 10), PointParser.Parse("10<90", null).Point);
        Assert.Equal(new Point2(0, 10), PointParser.Parse("10<90", new Point2(5, 5)).Point);
        Assert.Equal(new Point2(5, 15), PointParser.Parse("@10<90", new Point2(5, 5)).Point);
    }

    [Theory]
    [InlineData("10<", "prompt.error.pointFormat")]
    [InlineData("<90", "prompt.error.pointFormat")]
    [InlineData("a<90", "prompt.error.pointFormat")]
    [InlineData("1e3<90", "prompt.error.pointFormat")]
    [InlineData("2000000000000<0", "prompt.error.tooLarge")]
    [Trait("AC", "AC-457")]
    public void AC457_BadPolar_IsRejected(string text, string key) => Assert.Equal(key, PointParser.Parse(text, null).ErrorKey);

    [AvaloniaFact]
    [Trait("AC", "AC-454")]
    [Trait("AC", "AC-455")]
    public async Task AC454_AC455_DirectDistance_TowardLastPointer_WithOrtho()
    {
        using var h = await OpenedAsync();
        h.Vm.Drafting.Ortho = true;
        var d = Start(h, "Line");
        d.Click(new Point2(0, 0), false);
        d.UpdateCursor(new Point2(30, 4));
        d.UpdateCursor(null); // 커서가 입력 상자로 옮겨 가도 방향은 유지
        Assert.True(h.Vm.SubmitInput("25"));
        Assert.Equal(new Point2(25, 0), Drawn(d).Single().End);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-455")]
    public async Task AC455_NoDirection_NonPositive_TooLarge_StayInStage()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Line");
        d.Edit.SubmitPoint(new Point2(0, 0));
        foreach (var (text, key) in new[] { ("25", "prompt.error.noDirection"), ("0", "prompt.error.distance"), ("-3", "prompt.error.distance"), ("2000000000000", "prompt.error.tooLarge") })
        {
            Assert.False(h.Vm.SubmitInput(text));
            Assert.Equal(Strings.Get(key), d.Edit.ErrorText);
            Assert.Equal(EditStage.NextPoint, d.Edit.Stage);
        }

        d.UpdateCursor(new Point2(0, 0.0005));
        Assert.False(h.Vm.SubmitInput("5"));
        Assert.Equal(Strings.Get("prompt.error.noDirection"), d.Edit.ErrorText);
        Assert.Empty(Drawn(d));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-456")]
    public async Task AC456_RadiusKeepsMeaning_PointStagesRejectSingleNumber()
    {
        using var h = await OpenedAsync();
        var d = Start(h, "Circle");
        Assert.False(h.Vm.SubmitInput("25"));
        Assert.Equal(Strings.Get("prompt.error.pointFormat"), d.Edit.ErrorText);
        d.Edit.SubmitPoint(new Point2(0, 0));
        Assert.True(h.Vm.SubmitInput("25"));
        Assert.Equal(25, d.Model.ModelSpace.OfType<CircleEntity>().Single().Radius);
        d = Start(h, "Rectangle");
        d.Edit.SubmitPoint(new Point2(0, 0));
        d.UpdateCursor(new Point2(10, 10));
        Assert.False(h.Vm.SubmitInput("25"));
    }
}
