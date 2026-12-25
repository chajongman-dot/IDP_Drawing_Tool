// SP-17: 기존 객체의 꼭짓점 수 변경·분할·원→호 저장 검증. 가상 도면만 (버리는 코드).
using ACadSharp;
using ACadSharp.IO;
using ACadSharp.XData;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Dwg;
using Cad = ACadSharp.Entities;
using Xy = CSMath.XY;
using Xyz = CSMath.XYZ;

var outDir = args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "sp17");
Directory.CreateDirectory(outDir);
var service = new AcadDrawingFileService();
var results = new SortedDictionary<string, List<string>>();
void Check(string name, string tag, bool ok, string extra = "")
{
    if (!results.TryGetValue(name, out var l)) results[name] = l = new();
    l.Add(ok ? "" : $"{tag} {extra}");
}

static CadDocument Read(string p) { using var r = new DwgReader(p); return r.Read(); }
static void Write(string p, CadDocument d) { File.Delete(p); using var w = new DwgWriter(p, d); w.Write(); }
static bool Near(double a, double b) => Math.Abs(a - b) < 1e-9;

static void Decorate(CadDocument doc, Cad.Entity e)
{
    if (!doc.AppIds.TryGetValue("SP17APP", out var app)) { app = new ACadSharp.Tables.AppId("SP17APP"); doc.AppIds.Add(app); }
    e.ExtendedData.Add(app, new ExtendedData(new List<ExtendedDataRecord> { new ExtendedDataString("keep-me"), new ExtendedDataReal(42.5) }));
    var dict = e.CreateExtendedDictionary();
    var x = new ACadSharp.Objects.XRecord("SP17REC");
    x.CreateEntry(1, "dict-keep");
    dict.Add(x);
}
static string Extra(Cad.Entity e)
{
    var xd = string.Join(",", e.ExtendedData.SelectMany(kv => kv.Value.Records).Select(r => r.RawValue?.ToString()));
    var xr = e.XDictionary is { } d && d.TryGetEntry<ACadSharp.Objects.XRecord>("SP17REC", out var rec) ? string.Join(",", rec.Entries.Select(x => x.Value)) : "-";
    return $"xd[{xd}] dict[{xr}] layer={e.Layer.Name} color={e.Color.Index} lt={e.LineType.Name} lts={e.LineTypeScale} lw={e.LineWeight}";
}

foreach (var (version, target) in new[]
{
    (ACadVersion.AC1021, DwgVersion.AC1021), (ACadVersion.AC1024, DwgVersion.AC1024), (ACadVersion.AC1027, DwgVersion.AC1027),
    (ACadVersion.AC1032, DwgVersion.AC1032), (ACadVersion.AC1015, DwgVersion.AC1032), (ACadVersion.AC1018, DwgVersion.AC1032),
})
{
    var tag = $"{version}";
    var path = Path.Combine(outDir, $"sp17-{version}.dwg");
    File.Delete(path + ".bak");
    var seed = new CadDocument();
    seed.Header.Version = version;
    var lw = new Cad.LwPolyline { Thickness = 2, Flags = Cad.LwPolylineFlags.Plinegen, LineTypeScale = 2.5, Color = new Color(3), Elevation = 5 };
    for (var i = 0; i < 4; i++)
        lw.Vertices.Add(new Cad.LwPolyline.Vertex(new Xy(i * 10, 0)) { Bulge = i == 1 ? 0.5 : 0, StartWidth = i + 1, EndWidth = i + 1.5 });
    var cw = new Cad.LwPolyline { ConstantWidth = 0.75 };
    cw.Vertices.Add(new Cad.LwPolyline.Vertex(new Xy(0, 20))); cw.Vertices.Add(new Cad.LwPolyline.Vertex(new Xy(10, 20))); cw.Vertices.Add(new Cad.LwPolyline.Vertex(new Xy(10, 30)));
    var p2 = new Cad.Polyline2D();
    for (var i = 0; i < 3; i++) p2.Vertices.Add(new Cad.Vertex2D(new Xyz(i * 10, 40, 0)) { StartWidth = 1, EndWidth = 2 });
    var line = new Cad.Line { StartPoint = new Xyz(0, 60, 7), EndPoint = new Xyz(100, 60, 7), Color = new Color(1), LineTypeScale = 3, Thickness = 1 };
    var circle = new Cad.Circle { Center = new Xyz(0, 100, 3), Radius = 10, Color = new Color(5) };
    var arc = new Cad.Arc { Center = new Xyz(50, 100, 0), Radius = 10, StartAngle = 0, EndAngle = Math.PI };
    var mir = new Cad.LwPolyline();
    mir.Vertices.Add(new Cad.LwPolyline.Vertex(new Xy(0, 130)) { Bulge = 0.5, StartWidth = 1, EndWidth = 3 }); mir.Vertices.Add(new Cad.LwPolyline.Vertex(new Xy(10, 130)));
    var all = new Cad.Entity[] { lw, cw, p2, line, circle, arc, mir };
    foreach (var e in all) seed.Entities.Add(e);
    foreach (var e in all) Decorate(seed, e);
    var ids = all.Select(e => e.Handle).ToArray();
    Write(path, seed);

    var baseDoc = Read(path);
    var before = ids.Select(h => Extra(baseDoc.GetCadObject<Cad.Entity>(h))).ToArray();
    Check("00 seed roundtrip xdata+xdict", tag, before.All(s => s.Contains("keep-me") && s.Contains("dict-keep")), before[0]);
    var l0 = baseDoc.GetCadObject<Cad.LwPolyline>(ids[0]);
    Check("00 seed roundtrip widths", tag, Near(l0.Vertices[2].StartWidth, 3) && Near(l0.Vertices[2].EndWidth, 3.5), $"{l0.Vertices[2].StartWidth}");
    Check("00 seed roundtrip constwidth", tag, Near(baseDoc.GetCadObject<Cad.LwPolyline>(ids[1]).ConstantWidth, 0.75), $"{baseDoc.GetCadObject<Cad.LwPolyline>(ids[1]).ConstantWidth}");

    // A. ACadSharp 직접: 기존 객체의 꼭짓점 목록 교체(증가·감소), 2D 폴리선 증감
    {
        var d = Read(path);
        var a = d.GetCadObject<Cad.LwPolyline>(ids[0]);
        a.Vertices.RemoveAt(3); a.Vertices.RemoveAt(0); a.Vertices[0].Location = new Xy(12, 0); a.Vertices[0].Bulge = 0.25;
        var b = d.GetCadObject<Cad.LwPolyline>(ids[1]);
        b.Vertices.Insert(1, new Cad.LwPolyline.Vertex(new Xy(5, 20)));
        var c = d.GetCadObject<Cad.Polyline2D>(ids[2]);
        c.Vertices.Remove(c.Vertices.Last());
        var out1 = Path.Combine(outDir, $"a1-{version}.dwg"); Write(out1, d);
        var r = Read(out1);
        var ra = r.GetCadObject<Cad.LwPolyline>(ids[0]);
        Check("A1 lw shrink: count/handle/bulge", tag, ra.Vertices.Count == 2 && Near(ra.Vertices[0].Bulge, 0.25) && Near(ra.Vertices[0].Location.X, 12));
        Check("A1 lw shrink: per-vertex width", tag, Near(ra.Vertices[0].StartWidth, 2) && Near(ra.Vertices[1].EndWidth, 3.5));
        Check("A1 lw shrink: xdata/xdict/common", tag, Extra(ra) == before[0], Extra(ra));
        Check("A1 lw shrink: elevation/thickness/plinegen", tag, Near(ra.Elevation, 5) && Near(ra.Thickness, 2) && ra.Flags.HasFlag(Cad.LwPolylineFlags.Plinegen), $"{ra.Elevation} {ra.Thickness} {ra.Flags}");
        var rb = r.GetCadObject<Cad.LwPolyline>(ids[1]);
        Check("A1 lw grow", tag, rb.Vertices.Count == 4 && Near(rb.ConstantWidth, 0.75) && Extra(rb) == before[1], $"{rb.Vertices.Count} {rb.ConstantWidth}");
        var rc = r.GetCadObject<Cad.Polyline2D>(ids[2]);
        Check("A2 2d polyline shrink", tag, rc.Vertices.Count() == 2 && Extra(rc) == before[2], $"{rc.Vertices.Count()} {Extra(rc)}");
        var d2 = Read(path);
        d2.GetCadObject<Cad.Polyline2D>(ids[2]).Vertices.Add(new Cad.Vertex2D(new Xyz(30, 40, 0)));
        try { var o2 = Path.Combine(outDir, $"a2-{version}.dwg"); Write(o2, d2); var n = Read(o2).GetCadObject<Cad.Polyline2D>(ids[2]).Vertices.Count(); Check("A2 2d polyline grow", tag, n == 4, $"{n}"); }
        catch (Exception ex) { Check("A2 2d polyline grow", tag, false, ex.GetType().Name); }
    }

    // A3. 닫힘 -> 열림 + 꼭짓점 목록 전체 다시 쓰기 (자르기의 닫힌 폴리선)
    {
        var d = Read(path);
        var a = d.GetCadObject<Cad.LwPolyline>(ids[0]);
        a.IsClosed = true; var s1 = Path.Combine(outDir, $"a3-{version}.dwg"); Write(s1, d);
        d = Read(s1); a = d.GetCadObject<Cad.LwPolyline>(ids[0]);
        a.IsClosed = false; a.Vertices.Clear();
        for (var i = 0; i < 5; i++) a.Vertices.Add(new Cad.LwPolyline.Vertex(new Xy(i, i)) { Bulge = i == 0 ? -0.3 : 0 });
        var s2 = Path.Combine(outDir, $"a3b-{version}.dwg"); Write(s2, d);
        var r = Read(s2).GetCadObject<Cad.LwPolyline>(ids[0]);
        Check("A3 closed->open + clear/rebuild", tag, !r.IsClosed && r.Vertices.Count == 5 && Near(r.Vertices[0].Bulge, -0.3) && r.Flags.HasFlag(Cad.LwPolylineFlags.Plinegen) && Extra(r) == before[0], $"{r.IsClosed} {r.Vertices.Count} {r.Flags}");
    }

    // B. 분할: Clone(속성 상속) + 원본 갱신. 원 삭제 + 호 추가.
    {
        var d = Read(path);
        var ln = d.GetCadObject<Cad.Line>(ids[3]);
        var piece = (Cad.Line)ln.Clone();
        Check("B0 clone handle is 0", tag, piece.Handle == 0, $"{piece.Handle}");
        ln.EndPoint = new Xyz(40, 60, 7); piece.StartPoint = new Xyz(60, 60, 7); d.Entities.Add(piece);
        var pl = d.GetCadObject<Cad.LwPolyline>(ids[0]);
        var pp = (Cad.LwPolyline)pl.Clone();
        pl.Vertices.RemoveRange(2, 2); pp.Vertices.RemoveRange(0, 2); d.Entities.Add(pp);
        var ci = d.GetCadObject<Cad.Circle>(ids[4]);
        var na = new Cad.Arc { Center = ci.Center, Radius = ci.Radius, StartAngle = 0, EndAngle = 1, Layer = ci.Layer, Color = ci.Color, LineType = ci.LineType };
        d.Entities.Remove(ci); d.Entities.Add(na);
        var o = Path.Combine(outDir, $"b-{version}.dwg"); Write(o, d);
        var r = Read(o);
        var hs = r.Entities.Select(e => e.Handle).ToList();
        Check("B1 handles unique / new real", tag, hs.Distinct().Count() == hs.Count && piece.Handle != 0 && pp.Handle != 0 && na.Handle != 0);
        var rp = r.GetCadObject<Cad.Line>(piece.Handle);
        Check("B2 line split: kept", tag, Near(r.GetCadObject<Cad.Line>(ids[3]).EndPoint.X, 40) && Extra(r.GetCadObject<Cad.Line>(ids[3])) == before[3]);
        Check("B2 line split: piece common props + z", tag, Near(rp.StartPoint.Z, 7) && rp.Color.Index == 1 && Near(rp.LineTypeScale, 3) && Near(rp.Thickness, 1), Extra(rp));
        Check("B3 clone piece copies xdata", tag, Extra(rp).Contains("keep-me"), Extra(rp));
        Check("B3 clone piece copies xdict", tag, Extra(rp).Contains("dict-keep"), Extra(rp));
        var q = r.GetCadObject<Cad.LwPolyline>(pp.Handle);
        Check("B4 lw split piece widths", tag, q.Vertices.Count == 2 && Near(q.Vertices[0].StartWidth, 3), $"{q.Vertices.Count}");
        Check("B5 circle->arc", tag, !r.TryGetCadObject<Cad.Entity>(ids[4], out _) && r.GetCadObject<Cad.Arc>(na.Handle) is { Radius: 10, Center.Z: 3 });
    }

    // C. 제품 어댑터 현재 동작 (EntityWriter.Update 를 그대로 탄다)
    {
        var o = Path.Combine(outDir, $"c-{version}.dwg"); File.Copy(path, o, true); File.Delete(o + ".bak");
        var opened = await service.OpenAsync(o, new OpenOptions(), new Progress<ProgressInfo>(), default);
        var doc = ((OpenResult.Success)opened).Document;
        var h0 = new Handle(ids[0]); var hm = new Handle(ids[6]); var ha = new Handle(ids[5]); var hl = new Handle(ids[3]);
        var p = (PolylineEntity)doc.Model.Find(h0)!;
        var m = (PolylineEntity)doc.Model.Find(hm)!;
        var a = (ArcEntity)doc.Model.Find(ha)!;
        var l = (LineEntity)doc.Model.Find(hl)!;
        doc.Edit.Stack.Execute(new Rep(p with { Vertices = p.Vertices.Take(2).ToArray() }));
        doc.Edit.Stack.Execute(new Rep(m with { Vertices = m.Vertices.Select(v => new PolylineVertex(new Point2(-v.Point.X, v.Point.Y), -v.Bulge)).ToArray() }));
        doc.Edit.Stack.Execute(new Rep(a with { StartAngle = 0.5, EndAngle = 2 }));
        doc.Edit.Stack.Execute(new Rep(l with { End = new Point2(55, 60) }));
        var saved = await service.SaveAsync(doc, new SaveRequest(o, target, false, true), default);
        Check("C0 adapter save succeeds", tag, saved is SaveResult.Success, saved.ToString());
        var r = Read(o);
        var rp = r.GetCadObject<Cad.LwPolyline>(ids[0]);
        Check("C1 adapter: vertex count change written", tag, rp.Vertices.Count == 2, $"count={rp.Vertices.Count}");
        var rm = r.GetCadObject<Cad.LwPolyline>(ids[6]);
        Check("C2 adapter: mirrored bulge written", tag, Near(rm.Vertices[0].Bulge, -0.5), $"bulge={rm.Vertices[0].Bulge}");
        Check("C3 adapter: mirrored location/width kept", tag, Near(rm.Vertices[1].Location.X, -10) && Near(rm.Vertices[0].EndWidth, 3) && Extra(rm) == before[6]);
        var rc = r.GetCadObject<Cad.Arc>(ids[5]);
        Check("C4 adapter: arc angles", tag, Near(rc.StartAngle, 0.5) && Near(rc.EndAngle, 2) && Extra(rc) == before[5]);
        var rl = r.GetCadObject<Cad.Line>(ids[3]);
        Check("C5 adapter: line endpoint + z + extras", tag, Near(rl.EndPoint.X, 55) && Near(rl.EndPoint.Z, 7) && Extra(rl) == before[3]);
    }
}
foreach (var (name, l) in results)
{
    var bad = l.Where(s => s.Length > 0).ToList();
    Console.WriteLine($"{(bad.Count == 0 ? "PASS" : "FAIL")} {name} {l.Count - bad.Count}/{l.Count} {(bad.Count > 0 ? bad[0] : "")}");
}

sealed class Rep(Entity next) : IEditCommand
{
    private Entity? _old;
    public string Name => "Sp17Replace";
    public IReadOnlyCollection<Handle> TouchedHandles => [next.Handle];
    public EditResult Execute(DrawingModel model) { _old = model.Find(next.Handle); model.ModelSpace.Replace(next); return EditResult.Ok(TouchedHandles); }
    public void Undo(DrawingModel model) => model.ModelSpace.Replace(_old!);
    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map) { }
}
