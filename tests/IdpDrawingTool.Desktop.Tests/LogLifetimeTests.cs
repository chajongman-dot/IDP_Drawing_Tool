using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace IdpDrawingTool.Desktop.Tests;

public sealed class LogLifetimeTests
{
    [AvaloniaFact]
    [Trait("AC", "AC-36")]
    public void AC36_DisposingServices_ClosesLogFile()
    {
        using var h = Harness.Create();
        var log = h.Services.GetRequiredService<ILogger>();
        log.Information("before-dispose");
        h.Services.Dispose();
        log.Information("after-dispose");

        var text = string.Concat(Directory.GetFiles(h.Paths.LogDirectory).Select(File.ReadAllText));
        Assert.Contains("before-dispose", text, StringComparison.Ordinal);
        Assert.DoesNotContain("after-dispose", text, StringComparison.Ordinal);
    }
}
