using IdpDrawingTool.Core.Files;

namespace IdpDrawingTool.Core.Tests;

public class SourceVersionTests
{
    [Fact]
    [Trait("AC", "AC-108")]
    public void AC108_SetSourceVersion_changes_only_the_source_version_of_the_header()
    {
        var model = TestData.NewModel();
        var before = model.Header;

        model.SetSourceVersion(DwgVersion.AC1027);

        Assert.Equal(DwgVersion.AC1027, model.Header.SourceVersion);
        Assert.Equal(before with { SourceVersion = DwgVersion.AC1027 }, model.Header);
    }
}
