// SP-16: 7종 스냅(교차점 200구간 상한)의 커서 1회 계산 시간. 가상 데이터만. dotnet run -c Release --project spikes/SP-16-snap
using System.Diagnostics;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;

var header = new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 4, "Degrees"), "0", new Handle(0x10000), "ANSI_949");
Layer[] layers = [new("0", CadColor.FromAci(7), "Continuous", true, false, false, new Handle(0x10))];
ulong next = 1;
Handle H() => new(next++);
Entity Line(double x1, double y1, double x2, double y2) => new LineEntity(H(), "0", CadColor.ByLayer, "ByLayer", new(x1, y1), new(x2, y2));
Entity Circle(double x, double y, double r) => new CircleEntity(H(), "0", CadColor.ByLayer, "ByLayer", new(x, y), r);
Entity Mixed(int i, double x, double y) => (i % 3) switch { 0 => Line(x, y, x + 12, y + 7), 1 => Circle(x + 5, y + 5, 6), _ => Line(x, y + 8, x + 11, y - 2) };

var rng = new Random(1);
// S1 균일 10만
var uniform = new DrawingModel(header, layers, Enumerable.Range(0, 100_000).Select(i => Mixed(i, i % 316 * 10.0, i / 316 * 10.0)).ToList());
// S2 밀집: 9만 5천 균일 + 한 점을 지나는 선 5천
var dense = new DrawingModel(header, layers, Enumerable.Range(0, 95_000).Select(i => Mixed(i, i % 316 * 10.0, i / 316 * 10.0))
    .Concat(Enumerable.Range(0, 5000).Select(i => { var a = i * Math.PI / 5000; return Line(1500 - 40 * Math.Cos(a), 1500 - 40 * Math.Sin(a), 1500 + 40 * Math.Cos(a), 1500 + 40 * Math.Sin(a)); })).ToList());

// S3 블록: 객체 5만 개짜리 블록 1개 삽입
var bigEntities = Enumerable.Range(0, 50_000).Select(i => Mixed(i, i % 224 * 10.0, i / 224 * 10.0)).ToList();
var blockDef = new BlockDefinition("BIG", new(0, 0), false, false, null, new EntityCollection(bigEntities), H());
var block = new DrawingModel(header, layers, new Entity[] { new InsertEntity(H(), "0", CadColor.ByLayer, "ByLayer", "BIG", new(0, 0), new(1, 1), 0, []) }, blocks: [blockDef]);

double[] Run(DrawingModel m, double tol, Func<Random, Point2> cursor, int n, out int maxCurves, out int maxItems)
{
    var index = new SceneIndex(m);
    _ = index.Count;
    var shapes = new EntityShapes(m, ApproxTextMetrics.Instance);
    var r = new Random(7);
    var ms = new double[n];
    var mc = 0;
    var mi = 0;
    var prims = new List<Prim>();
    var near = new List<(double D, Prim P)>();
    for (var k = -5; k < n; k++)
    {
        var c = cursor(r);
        var sw = Stopwatch.StartNew();
        var items = index.Query(new Extents2(new(c.X - tol, c.Y - tol), new(c.X + tol, c.Y + tol)));
        near.Clear();
        double best = double.MaxValue;
        foreach (var item in items)
        {
            prims.Clear();
            shapes.Emit(item.Entity, null, prims);
            foreach (var p in prims)
            {
                var d = p.DistanceTo(c);
                // 끝점·중점·중심·사분점 후보 평가를 대신하는 거리 계산
                if (p is SegPrim s) { best = Math.Min(best, Math.Min(Dist(s.A, c), Math.Min(Dist(s.B, c), Dist(new((s.A.X + s.B.X) / 2, (s.A.Y + s.B.Y) / 2), c)))); }
                else if (p is ArcPrim a) { for (var q = 0; q < 4; q++) { best = Math.Min(best, Dist(a.PointAt(q * Math.PI / 2), c)); } best = Math.Min(best, Dist(a.C, c)); }
                if (d <= tol) { near.Add((d, p)); }
            }
        }

        if (near.Count > 200) { near.Sort((a, b) => a.D.CompareTo(b.D)); near.RemoveRange(200, near.Count - 200); }
        for (var i = 0; i < near.Count; i++)
        {
            for (var j = i + 1; j < near.Count; j++)
            {
                Intersect(near[i].P, near[j].P, c, tol, ref best);
            }
        }

        sw.Stop();
        if (k >= 0) { ms[k] = sw.Elapsed.TotalMilliseconds; mc = Math.Max(mc, near.Count); mi = Math.Max(mi, items.Count); }
    }

    maxCurves = mc;
    maxItems = mi;
    Array.Sort(ms);
    return ms;
}

static double Dist(Point2 a, Point2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

static void Intersect(Prim a, Prim b, Point2 c, double tol, ref double best)
{
    if (a is SegPrim s && b is SegPrim t)
    {
        double rx = s.B.X - s.A.X, ry = s.B.Y - s.A.Y, qx = t.B.X - t.A.X, qy = t.B.Y - t.A.Y, den = rx * qy - ry * qx;
        if (Math.Abs(den) < 1e-12) { return; }
        var u = ((t.A.X - s.A.X) * qy - (t.A.Y - s.A.Y) * qx) / den;
        var v = ((t.A.X - s.A.X) * ry - (t.A.Y - s.A.Y) * rx) / den;
        if (u is >= 0 and <= 1 && v is >= 0 and <= 1) { var d = Dist(new(s.A.X + u * rx, s.A.Y + u * ry), c); if (d <= tol) { best = Math.Min(best, d); } }
    }
    else if (a is SegPrim seg && b is ArcPrim arc) { SegArc(seg, arc, c, tol, ref best); }
    else if (a is ArcPrim arc2 && b is SegPrim seg2) { SegArc(seg2, arc2, c, tol, ref best); }
    else if (a is ArcPrim p && b is ArcPrim q)
    {
        double dx = q.C.X - p.C.X, dy = q.C.Y - p.C.Y, d = Math.Sqrt(dx * dx + dy * dy);
        if (d < 1e-12 || d > p.R + q.R || d < Math.Abs(p.R - q.R)) { return; }
        var x = (d * d + p.R * p.R - q.R * q.R) / (2 * d);
        var h = Math.Sqrt(Math.Max(0, p.R * p.R - x * x));
        for (var sign = -1; sign <= 1; sign += 2)
        {
            Point2 ip = new(p.C.X + (x * dx - sign * h * dy) / d, p.C.Y + (x * dy + sign * h * dx) / d);
            var dist = Dist(ip, c);
            if (dist <= tol && p.ContainsAngle(Math.Atan2(ip.Y - p.C.Y, ip.X - p.C.X)) && q.ContainsAngle(Math.Atan2(ip.Y - q.C.Y, ip.X - q.C.X))) { best = Math.Min(best, dist); }
        }
    }
}

static void SegArc(SegPrim s, ArcPrim a, Point2 c, double tol, ref double best)
{
    double dx = s.B.X - s.A.X, dy = s.B.Y - s.A.Y, fx = s.A.X - a.C.X, fy = s.A.Y - a.C.Y;
    double A = dx * dx + dy * dy, B = 2 * (fx * dx + fy * dy), C = fx * fx + fy * fy - a.R * a.R, disc = B * B - 4 * A * C;
    if (A == 0 || disc < 0) { return; }
    var sq = Math.Sqrt(disc);
    for (var sign = -1; sign <= 1; sign += 2)
    {
        var u = (-B + sign * sq) / (2 * A);
        if (u is < 0 or > 1) { continue; }
        Point2 ip = new(s.A.X + u * dx, s.A.Y + u * dy);
        var d = Dist(ip, c);
        if (d <= tol && a.ContainsAngle(Math.Atan2(ip.Y - a.C.Y, ip.X - a.C.X))) { best = Math.Min(best, d); }
    }
}

void Report(string name, DrawingModel m, double tol, Func<Random, Point2> cur, int n = 500)
{
    var t = Run(m, tol, cur, n, out var curves, out var items);
    Console.WriteLine($"{name,-52} p50={t[n / 2],8:F3} p95={t[(int)(n * 0.95) - 1],8:F3} max={t[n - 1],8:F3} ms  items<={items} curves<={curves}");
}

Point2 Any(Random r) => new(r.NextDouble() * 3160, r.NextDouble() * 3160);
Console.WriteLine($"SP-16 (Mac 참고값) {Environment.OSVersion} cpus={Environment.ProcessorCount}");
Report("S1 uniform, tol=0.5 (zoomed in)", uniform, 0.5, Any);
Report("S1 uniform, tol=30 (full view)", uniform, 30, Any);
Report("S1 uniform, tol=150 (far out)", uniform, 150, Any, 200);
Report("S1 uniform, tol=2000 (all objects in box)", uniform, 2000, Any, 50);
Report("S2 dense hub 5000 lines, tol=2", dense, 2, r => new(1500 + r.NextDouble() - 0.5, 1500 + r.NextDouble() - 0.5));
Report("S3 one block of 50k, tol=0.5", block, 0.5, r => new(r.NextDouble() * 2240, r.NextDouble() * 2240), 200);

// 호 중심 색인(경계 밖 중심) 만드는 비용 대용: 10만 개를 X 순 정렬
var sw2 = Stopwatch.StartNew();
var centers = uniform.ModelSpace.Select((e, i) => (C: new Point2(rng.NextDouble() * 3160, rng.NextDouble() * 3160), i)).OrderBy(x => x.C.X).ToArray();
Console.WriteLine($"center index sort {centers.Length}: {sw2.Elapsed.TotalMilliseconds:F1} ms");
