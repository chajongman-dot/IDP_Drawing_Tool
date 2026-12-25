using IdpDrawingTool.Core.Geometry;

namespace IdpDrawingTool.Core.Tests;

/// <summary>정확히 찍기 기하(F-52·F-53). 가상 좌표만.</summary>
public class PrecisionGeometryTests
{
    [Theory]
    [InlineData(10, 3, 10, 0)]
    [InlineData(3, -10, 0, -10)]
    [InlineData(5, 5, 5, 0)]
    [InlineData(-5, 5, -5, 0)]
    [Trait("AC", "AC-436")]
    public void AC436_Ortho_KeepsLargerAxis_TieIsHorizontal(double x, double y, double ex, double ey) =>
        Assert.Equal(new Point2(ex, ey), PointConstraint.Ortho(new Point2(0, 0), new Point2(x, y)));
}
