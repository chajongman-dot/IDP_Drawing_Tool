using System.Reflection;
using IdpDrawingTool.Core.Files;

namespace IdpDrawingTool.Dwg.Tests;

public class AdapterContractTests
{
    private static readonly AcadDrawingFileService Service = new();

    [Fact]
    [Trait("AC", "AC-1")]
    public void Dwg_assembly_exposes_only_the_file_service_and_no_ACadSharp_type_in_public_signatures()
    {
        var asm = typeof(AcadDrawingFileService).Assembly;

        var exported = asm.GetExportedTypes();

        Assert.Equal([typeof(AcadDrawingFileService)], exported);
        var publicTypes = exported.SelectMany(t => t.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .SelectMany(MemberTypes)
            .Where(t => t.Namespace?.StartsWith("ACadSharp", StringComparison.Ordinal) == true || t.Namespace?.StartsWith("CSMath", StringComparison.Ordinal) == true);
        Assert.Empty(publicTypes);
    }

    private static IEnumerable<Type> MemberTypes(MemberInfo m) => m switch
    {
        MethodBase mb => mb.GetParameters().Select(p => p.ParameterType).Concat(mb is MethodInfo mi ? [mi.ReturnType] : []),
        PropertyInfo p => [p.PropertyType],
        FieldInfo f => [f.FieldType],
        _ => [],
    };

    [Fact]
    [Trait("AC", "AC-3")]
    public async Task AC3_open_reports_probe_read_and_convert_progress_ending_at_one()
    {
        using var dir = new TempDir();
        var path = dir.File("p.dwg");
        Fixtures.Write(Fixtures.Basic(), path);
        var seen = new List<ProgressInfo>();
        var progress = new SyncProgress(seen);

        var r = await Service.OpenAsync(path, new OpenOptions(), progress, CancellationToken.None);

        Assert.IsType<OpenResult.Success>(r);
        Assert.Equal([ProgressStage.Probe, ProgressStage.Read], seen.Take(2).Select(p => p.Stage));
        Assert.Null(seen.First(p => p.Stage == ProgressStage.Read).Fraction);
        var convert = seen.Where(p => p.Stage == ProgressStage.Convert).ToList();
        Assert.NotEmpty(convert);
        Assert.Equal(1.0, convert[^1].Fraction);
        Assert.All(convert, p => Assert.InRange(p.Fraction!.Value, 0.0, 1.0));
    }

    [Fact]
    [Trait("AC", "AC-79")]
    public async Task AC79_a_cancelled_save_does_not_touch_the_file()
    {
        using var dir = new TempDir();
        var path = dir.File("p.dwg");
        Fixtures.Write(Fixtures.Basic(), path);
        var hash = Fixtures.Sha256(path);
        var ok = await TestSupport.OpenOk(Service, path);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var save = await Service.SaveAsync(ok.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), cts.Token);

        Assert.Equal(ErrorCode.Cancelled, Assert.IsType<SaveResult.Failure>(save).Code);
        Assert.Equal(hash, Fixtures.Sha256(path));
        Assert.Single(Directory.GetFiles(dir.Path));
    }

    private sealed class SyncProgress(List<ProgressInfo> sink) : IProgress<ProgressInfo>
    {
        public void Report(ProgressInfo value)
        {
            lock (sink)
            {
                sink.Add(value);
            }
        }
    }
}
