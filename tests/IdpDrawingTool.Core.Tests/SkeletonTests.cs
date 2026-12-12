using System.Reflection;

namespace IdpDrawingTool.Core.Tests;

// devops 1차 골격 확인용. 실제 테스트는 qa-tester·개발자가 docs/test-plan.md 에 따라 추가한다.
public class SkeletonTests
{
    // architecture 1·3.2절: Core 는 BCL 외 어떤 어셈블리도 참조하지 않는다.
    [Fact]
    public void Core_assembly_references_only_base_class_library()
    {
        var core = Assembly.Load("IdpDrawingTool.Core");

        var nonBcl = core.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .Where(n => !n.StartsWith("System", StringComparison.Ordinal)
                        && !n.StartsWith("Microsoft.", StringComparison.Ordinal)
                        && n != "netstandard" && n != "mscorlib")
            .ToList();

        Assert.Empty(nonBcl);
    }
}
