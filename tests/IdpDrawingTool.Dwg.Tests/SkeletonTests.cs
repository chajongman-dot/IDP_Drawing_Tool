using System.Reflection;

namespace IdpDrawingTool.Dwg.Tests;

// devops 1차 골격 확인용. 실제 테스트(형식 판별, 왕복 등)는 docs/test-plan.md 에 따라 추가한다.
public class SkeletonTests
{
    [Fact]
    public void Dwg_adapter_assembly_loads()
    {
        var dwg = Assembly.Load("IdpDrawingTool.Dwg");

        Assert.Equal("IdpDrawingTool.Dwg", dwg.GetName().Name);
    }
}
