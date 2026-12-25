#define NEWCMD
// 성능 측정 콘솔(가상 데이터만). Mac 값은 참고이며 판정은 기준 PC(docs/test-plan.md 8.1절, M-5).
// 시나리오: ① 5만+5만 비교 ② 5만 객체 SceneIndex 재생성(편집 뒤 첫 질의 포함)
// ③ 선택 1,000개에 새 명령(회전·색선종류·원·호) 실행 시간(Core 명령 실행만, 화면 그리기 제외). 실행: dotnet run -c Release --project tests/IdpDrawingTool.PerfTests -- --runs 5
using System.Diagnostics;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Core.Snapping;

var runs = 5;
for (var i = 0; i < args.Length - 1; i++)
{
    if (args[i] == "--runs" && int.TryParse(args[i + 1], out var r) && r > 0)
    {
        runs = r;
    }
}

const int N = 50_000;
var header = new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 4, "Degrees"), "0", new Handle(0x10000), "ANSI_949");
Layer[] layers = [new("0", CadColor.FromAci(7), "Continuous", true, false, false, new Handle(0x10))];

Entity Make(int i, int handleOffset = 0)
{
    var x = (i % 250) * 10.0;
    var y = (i / 250) * 10.0;
    var h = new Handle((ulong)(i + 1 + handleOffset));
    return (i % 3) switch
    {
        0 => new LineEntity(h, "0", CadColor.FromAci(3), "Continuous", new Point2(x, y), new Point2(x + 5, y + 3)),
        1 => new CircleEntity(h, "0", CadColor.ByLayer, "ByLayer", new Point2(x, y), 2),
        _ => new LineEntity(h, "0", CadColor.ByLayer, "ByLayer", new Point2(x, y), new Point2(x + 2, y + 6)),
    };
}

DrawingModel Model(IEnumerable<Entity> ents) => new(header, layers, ents);
static double P95(List<double> v) { v.Sort(); return v[Math.Min(v.Count - 1, (int)Math.Ceiling(v.Count * 0.95) - 1)]; }
void Report(string name, List<double> ms) =>
    Console.WriteLine($"{name,-58} runs={ms.Count} min={ms.Min():F2}ms median={ms.OrderBy(x => x).ElementAt(ms.Count / 2):F2}ms p95={P95(ms):F2}ms max={ms.Max():F2}ms");

Console.WriteLine($"PerfTests (Mac 참고값, 기준 PC 아님) {DateTime.Now:yyyy-MM-dd HH:mm} OS={Environment.OSVersion} runs={runs}");

// ① 비교
{
    var a = Enumerable.Range(0, N).Select(i => Make(i)).ToList();
    var b = a.Select((e, i) => i % 100 == 0 ? e.Translate(new Vector2(1, 0)) : e).Where((e, i) => i % 100 != 1).ToList();
    var ma = Model(a);
    var mb = Model(b);
    var t = new List<double>();
    for (var k = 0; k < runs; k++)
    {
        var sw = Stopwatch.StartNew();
        _ = new CompareEngine().Compare(ma, mb, new CompareOptions(), null, CancellationToken.None);
        t.Add(sw.Elapsed.TotalMilliseconds);
    }

    Report("compare 50k+50k", t);
}

// ② SceneIndex 재생성
{
    var m = Model(Enumerable.Range(0, N).Select(i => Make(i)));
    var t = new List<double>();
    for (var k = 0; k < runs; k++)
    {
        var sw = Stopwatch.StartNew();
        var idx = new SceneIndex(m);
        _ = idx.Count;
        t.Add(sw.Elapsed.TotalMilliseconds);
    }

    Report("SceneIndex build 50k (new + first query)", t);
}

#if NEWCMD
// ③ 새 명령
{
    DrawingModel M() => Model(Enumerable.Range(0, N).Select(i => Make(i)));
    List<Handle> Sel(DrawingModel m) => m.ModelSpace.Take(1000).Select(e => e.Handle).ToList();
    var tr = new List<double>();
    var tc = new List<double>();
    var to = new List<double>();
    var ta = new List<double>();
    var tx = new List<double>();
    for (var k = 0; k < runs; k++)
    {
        var m = M();
        var s = new EditSession(m);
        var sel = Sel(m);
        var sw = Stopwatch.StartNew();
        var r1 = s.Stack.Execute(new RotateCommand(sel, new Point2(0, 0), Math.PI / 6));
        tr.Add(sw.Elapsed.TotalMilliseconds);
        sw.Restart();
        var r2 = s.Stack.Execute(new ChangeColorLinetypeCommand(sel, 1, null));
        tc.Add(sw.Elapsed.TotalMilliseconds);
        sw.Restart();
        var r3 = s.Stack.Execute(new AddCircleCommand(s, new Point2(5, 5), 10));
        to.Add(sw.Elapsed.TotalMilliseconds);
        sw.Restart();
        var r4 = s.Stack.Execute(new AddArcCommand(s, new Point2(10, 0), new Point2(0, 10), new Point2(-10, 0)));
        ta.Add(sw.Elapsed.TotalMilliseconds);
        sw.Restart();
        var idx = new SceneIndex(m);
        _ = idx.Count;
        tx.Add(sw.Elapsed.TotalMilliseconds);
        if (k == 0)
        {
            Console.WriteLine($"  결과 확인: rotate={r1.Error} color={r2.Error} circle={r3.Error} arc={r4.Error} (비어 있으면 성공)");
        }
    }

    Report("RotateCommand 1000 selected (Core only, 50k model)", tr);
    Report("ChangeColorLinetypeCommand 1000 selected (Core only)", tc);
    Report("AddCircleCommand (Core only)", to);
    Report("AddArcCommand (Core only)", ta);
    Report("SceneIndex rebuild after 4 edits (50k)", tx);
}
#endif

// ④ 객체 스냅 7종(AC-460): 10만 객체. 선·원·호·폴리선(호 구간)을 겹치게 놓아 교차점이 생긴다. 커서는 고정 난수.
{
    Entity Snappy(int i)
    {
        var x = (i % 400) * 10.0;
        var y = (i / 400) * 10.0;
        var h = new Handle((ulong)(i + 1));
        return (i % 4) switch
        {
            0 => new LineEntity(h, "0", CadColor.ByLayer, "ByLayer", new Point2(x - 4, y - 4), new Point2(x + 9, y + 7)),
            1 => new CircleEntity(h, "0", CadColor.ByLayer, "ByLayer", new Point2(x, y), 6),
            2 => new ArcEntity(h, "0", CadColor.ByLayer, "ByLayer", new Point2(x, y), 7, 0.3, 4),
            _ => new PolylineEntity(h, "0", CadColor.ByLayer, "ByLayer",
                [new PolylineVertex(new Point2(x - 5, y + 3), 0), new PolylineVertex(new Point2(x + 5, y + 3), 0.5), new PolylineVertex(new Point2(x + 5, y - 5), 0)],
                false, PolylineSource.LightWeight, 0),
        };
    }

    var m = Model(Enumerable.Range(0, 100_000).Select(Snappy));
    var snap = new SnapService(m);
    var filter = VisibilityFilter.ForDisplay(m, null);
    var first = Stopwatch.StartNew();
    _ = snap.Find(new Point2(100, 100), 1, SnapModes.Endpoint, filter);
    Console.WriteLine($"snap 100k first call (SceneIndex build) {first.Elapsed.TotalMilliseconds:F1}ms");
    first.Restart();
    _ = snap.Find(new Point2(100, 100), 1, SnapModes.All, filter, from: new Point2(0, 0));
    Console.WriteLine($"snap 100k first call with center kind (center index build) {first.Elapsed.TotalMilliseconds:F1}ms");
    foreach (var (name, tol, count) in new[] { ("zoomed in (tol 0.5)", 0.5, 2000), ("mid (tol 5)", 5.0, 2000), ("wide (tol 40)", 40.0, 500), ("extreme: all in 10px (tol 5000)", 5000.0, 20) })
    {
        var random = new Random(1);
        var t = new List<double>();
        for (var k = 0; k < count; k++)
        {
            var at = new Point2(random.NextDouble() * 4000, random.NextDouble() * 2500);
            var sw = Stopwatch.StartNew();
            _ = snap.Find(at, tol, SnapModes.All, filter, from: new Point2(-50, -50));
            t.Add(sw.Elapsed.TotalMilliseconds);
        }

        Report("snap 100k 7 kinds, " + name, t);
    }
}

var proc = Process.GetCurrentProcess();
Console.WriteLine($"peak working set: {proc.PeakWorkingSet64 / 1024 / 1024} MB, GC total memory: {GC.GetTotalMemory(true) / 1024 / 1024} MB");
return 0;
