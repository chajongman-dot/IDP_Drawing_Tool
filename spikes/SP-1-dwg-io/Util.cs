using System.Diagnostics;
using System.Text;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;

static class U
{
    public static readonly string Root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
    public static string Out(params string[] p) { var d = Path.Combine(new[] { Root, "spikes", "out" }.Concat(p).ToArray()); Directory.CreateDirectory(Path.GetDirectoryName(d)!); return d; }
    public static string Rep(string name) { var d = Path.Combine(Root, "spikes", "reports"); Directory.CreateDirectory(d); return Path.Combine(d, name); }
    public static readonly ACadVersion[] AllVers = { ACadVersion.AC1015, ACadVersion.AC1018, ACadVersion.AC1021, ACadVersion.AC1024, ACadVersion.AC1027, ACadVersion.AC1032 };
    public static readonly ACadVersion[] PlanVers = { ACadVersion.AC1015, ACadVersion.AC1018, ACadVersion.AC1024, ACadVersion.AC1027, ACadVersion.AC1032 };

    public static void Write(CadDocument doc, string path, ACadVersion? v = null)
    {
        if (v.HasValue) doc.Header.Version = v.Value;
        using var w = new DwgWriter(path, doc);
        w.Write();
    }

    public record ReadResult(CadDocument? Doc, List<string> Notifs, string? Error, long Ms);
    public static ReadResult Read(string path)
    {
        var notifs = new List<string>();
        var sw = Stopwatch.StartNew();
        try
        {
            var d = DwgReader.Read(path, (s, e) => notifs.Add($"{e.NotificationType}: {e.Message}" + (e.Exception != null ? $" [{e.Exception.GetType().Name}]" : "")));
            return new ReadResult(d, notifs, null, sw.ElapsedMilliseconds);
        }
        catch (Exception ex) { return new ReadResult(null, notifs, ex.GetType().Name + ": " + ex.Message, sw.ElapsedMilliseconds); }
    }

    public static IEnumerable<Entity> AllEntities(CadDocument d) => d.BlockRecords.SelectMany(b => b.Entities);

    public static Dictionary<string, int> KindCounts(CadDocument d, bool modelOnly = false)
    {
        var src = modelOnly ? d.Entities : AllEntities(d);
        return src.GroupBy(e => e.ObjectName).OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.Count());
    }
}

class Tee : IDisposable
{
    readonly StreamWriter w; readonly TextWriter c = Console.Out;
    public Tee(string path) { w = new StreamWriter(path, false, new UTF8Encoding(false)); }
    public void L(string s = "") { c.WriteLine(s); w.WriteLine(s); }
    public void Dispose() => w.Dispose();
}
