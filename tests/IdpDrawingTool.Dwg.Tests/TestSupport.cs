using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Dwg.Tests;

internal static class TestSupport
{
    public static readonly IProgress<ProgressInfo> NoProgress = new Progress<ProgressInfo>(_ => { });

    public static async Task<OpenResult.Success> OpenOk(
        AcadDrawingFileService svc, string path, OpenOptions? options = null, CancellationToken ct = default)
    {
        var r = await svc.OpenAsync(path, options ?? new OpenOptions(), NoProgress, ct);
        var ok = Assert.IsType<OpenResult.Success>(r);
        return ok;
    }

    public static Task<OpenResult> Open(AcadDrawingFileService svc, string path, OpenOptions? options = null, CancellationToken ct = default) =>
        svc.OpenAsync(path, options ?? new OpenOptions(), NoProgress, ct);

    public static SaveRequest Overwrite(string path, DwgVersion version) => new(path, version, IsSaveAs: false, LossWarningAccepted: false);

    public static SaveRequest SaveAs(string path, DwgVersion version) => new(path, version, IsSaveAs: true, LossWarningAccepted: false);

    public static Dictionary<EntityKind, int> KindCounts(DrawingModel model) =>
        model.ModelSpace.GroupBy(e => e.Kind).ToDictionary(g => g.Key, g => g.Count());

    /// <summary>저장소 루트(IdpDrawingTool.sln 이 있는 폴더). tests/fixtures 접근용.</summary>
    public static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IdpDrawingTool.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }
}
