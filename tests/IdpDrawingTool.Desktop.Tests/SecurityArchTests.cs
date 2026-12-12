using System.Reflection;
using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>QA 실행 단계 추가: test-plan 2.5 보안·견고성 항목(아키텍처·문구 사전 누락 방지).</summary>
public class SecurityArchTests
{
    private static readonly string[] NetworkAssemblies =
        ["System.Net.Http", "System.Net.Sockets", "System.Net.Requests", "System.Net.WebClient", "System.Net.WebSockets", "System.Net.Mail", "System.Net.Security"];

    private static IEnumerable<Assembly> ProductAssemblies()
    {
        yield return typeof(IdpDrawingTool.Core.Files.ErrorCode).Assembly;
        yield return typeof(Strings).Assembly;
        yield return Assembly.Load("IdpDrawingTool.Dwg");
    }

    [Fact]
    [Trait("Category", "Security")]
    public void Arch_NoNetworkApis_InAnyProductAssembly()
    {
        foreach (var asm in ProductAssemblies())
        {
            var refs = asm.GetReferencedAssemblies().Select(a => a.Name!).ToList();
            Assert.DoesNotContain(refs, r => NetworkAssemblies.Contains(r, StringComparer.Ordinal));
        }
    }

    [Fact]
    [Trait("Category", "Security")]
    public void Arch_CoreAndDesktop_NoAcadSharpReference()
    {
        foreach (var asm in new[] { typeof(IdpDrawingTool.Core.Files.ErrorCode).Assembly, typeof(Strings).Assembly })
        {
            Assert.DoesNotContain(asm.GetReferencedAssemblies(), a => a.Name!.StartsWith("ACadSharp", StringComparison.Ordinal));
        }
    }

    [AvaloniaFact]
    public void ErrorCode_UserFacingCodes_HaveMessageKeyInDictionary()
    {
        // 사용자에게 대화상자·인라인으로 보이는 코드는 사전에 문구가 있어야 한다(키가 그대로 보이면 누락).
        var shown = new[]
        {
            ErrorCode.UnsupportedVersion, ErrorCode.CorruptFile, ErrorCode.FileNotFound, ErrorCode.OpenTimeout,
            ErrorCode.OutOfMemoryGuard, ErrorCode.SaveFailed, ErrorCode.SaveTargetReadOnly, ErrorCode.SessionCorrupted, ErrorCode.Unexpected,
        };
        foreach (var code in shown)
        {
            var key = "error." + code;
            var text = Strings.Get(key);
            Assert.NotEqual(key, text);
        }

        Assert.NotEqual("error.FileLocked.open", Strings.Get("error.FileLocked.open"));
        Assert.NotEqual("error.FileLocked.save", Strings.Get("error.FileLocked.save"));
    }
}
