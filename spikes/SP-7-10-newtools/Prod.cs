using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Dwg;

/// <summary>제품 어댑터·비교 엔진을 읽기 전용으로 호출하는 도우미(제품 코드는 고치지 않는다).</summary>
static class Prod
{
    public static DrawingModel? Open(string path, out string? error)
    {
        var svc = new AcadDrawingFileService();
        var r = svc.OpenAsync(path, new OpenOptions(), new Progress<ProgressInfo>(), CancellationToken.None).GetAwaiter().GetResult();
        if (r is OpenResult.Success s) { error = null; return s.Document.Model; }
        error = r.ToString(); return null;
    }

    public static CompareResult? Compare(string a, string b, bool geometryOnly, double tol = 0.001)
    {
        var ma = Open(a, out _); var mb = Open(b, out _);
        if (ma is null || mb is null) return null;
        var opt = new CompareOptions { Tolerance = tol, GeometryOnly = geometryOnly };
        return new CompareEngine().Compare(ma, mb, opt, null, CancellationToken.None);
    }

    public static string Summ(CompareResult r) =>
        $"추가 {r.Counts.Added}, 삭제 {r.Counts.Deleted}, 변경 {r.Counts.Changed}, 동일 {r.Counts.Unchanged}";

    public static string ChangeList(CompareResult r) =>
        string.Join("; ", r.Diffs.Where(d => d.Kind == DiffKind.Changed).Select(d => $"{d.Type}[{string.Join(",", d.Changes.Select(c => c.Key + (c.Before != null ? $"({c.Before}→{c.After})" : "")))}]"));
}
