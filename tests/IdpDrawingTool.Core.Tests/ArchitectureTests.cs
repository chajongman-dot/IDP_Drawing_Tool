using System.Reflection;

namespace IdpDrawingTool.Core.Tests;

public class ArchitectureTests
{
    // architecture 1·3.2절: Core 는 BCL 외 어떤 어셈블리도 참조하지 않는다(ACadSharp·Avalonia·다른 프로젝트 금지).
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
