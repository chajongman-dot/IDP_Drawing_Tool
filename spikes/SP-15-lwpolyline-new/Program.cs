// SP-15: 새 LWPOLYLINE 추가 저장 검증. 제품 어댑터(AcadDrawingFileService)를 그대로 쓰고, 아직 없는 AddPolylineCommand 는 여기서 흉내 낸다. 가상 도면만.
using ACadSharp;
using ACadSharp.IO;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Dwg;
using Cad = ACadSharp.Entities;

var outDir = args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "sp15");
Directory.CreateDirectory(outDir);
int pass = 0, fail = 0;
void Check(string name, bool ok, string extra = "") { if (ok) pass++; else { fail++; Console.WriteLine($"FAIL {name} {extra}"); } }

(double X, double Y)[] open = [(0, 0), (10, 0), (10, 7.5)];
(double X, double Y)[] tri = [(20, 0), (30, 0), (25, 8)];
(double X, double Y)[] rect = [(40, 0), (50, 0), (50, 5), (40, 5)];
(double X, double Y)[] big = [(1e9, -1e9), (1e9 + 0.002, -1e9), (-123456.789012345, 0.000001)];
(double X, double Y)[] many = Enumerable.Range(0, 5000).Select(i => ((double)i, (double)(i % 2))).ToArray();
var shapes = new (string Name, (double X, double Y)[] Pts, bool Closed)[]
{ ("open", open, false), ("tri", tri, true), ("rect", rect, true), ("big", big, false), ("many", many, false) };

var service = new AcadDrawingFileService();
foreach (var (version, target) in new[]
{
    (ACadVersion.AC1021, DwgVersion.AC1021), (ACadVersion.AC1024, DwgVersion.AC1024), (ACadVersion.AC1027, DwgVersion.AC1027),
    (ACadVersion.AC1032, DwgVersion.AC1032), (ACadVersion.AC1015, DwgVersion.AC1032), (ACadVersion.AC1018, DwgVersion.AC1032),
})
{
    var tag = $"{version}->{target}";
    var path = Path.Combine(outDir, $"sp15-{version}.dwg");
    File.Delete(path);
    File.Delete(path + ".bak");
    var seed = new CadDocument();
    seed.Header.Version = version;
    var layer = new ACadSharp.Tables.Layer("PL-LAYER");
    seed.Layers.Add(layer);
    seed.Header.CurrentLayerName = "PL-LAYER";
    seed.Entities.Add(new Cad.Line { StartPoint = new CSMath.XYZ(0, -5, 0), EndPoint = new CSMath.XYZ(5, -5, 0) });
    using (var w = new DwgWriter(path, seed)) w.Write();

    async Task<DrawingDocument> Open()
    {
        var r = await service.OpenAsync(path, new OpenOptions(), new Progress<ProgressInfo>(), default);
        return r is OpenResult.Success s ? s.Document : throw new InvalidOperationException($"open failed {((OpenResult.Failure)r).Code}");
    }
    async Task Save(DrawingDocument d, string step)
    {
        var r = await service.SaveAsync(d, new SaveRequest(path, target, false, true), default);
        Check($"{tag} save {step}", r is SaveResult.Success, r.ToString());
    }

    var doc = await Open();
    Check($"{tag} current layer", doc.Edit.CurrentLayer == "PL-LAYER", doc.Edit.CurrentLayer);
    var cmds = new List<AddPl>();
    foreach (var s in shapes)
    {
        var c = new AddPl(doc.Edit, s.Pts, s.Closed);
        Check($"{tag} exec {s.Name}", doc.Edit.Stack.Execute(c).IsSuccess);
        cmds.Add(c);
    }
    Check($"{tag} temp ids", cmds.All(c => c.Handle.IsTemporary));
    // 저장 전 undo/redo: 같은 임시 ID 복원
    var before = cmds[^1].Handle;
    doc.Edit.Stack.Undo(); doc.Edit.Stack.Redo();
    Check($"{tag} redo same temp id", cmds[^1].Handle == before && doc.Model.Find(before) is PolylineEntity);
    await Save(doc, "1");
    Check($"{tag} real ids", cmds.All(c => !c.Handle.IsTemporary && doc.Model.Find(c.Handle) is PolylineEntity));

    async Task Verify(string step, int expected, double dx = 0)
    {
        var re = await Open();
        var pls = re.Model.ModelSpace.OfType<PolylineEntity>().ToList();
        Check($"{tag} {step} count", pls.Count == expected, $"{pls.Count}");
        using var reader = new DwgReader(path);
        var raw = reader.Read();
        Check($"{tag} {step} version", raw.Header.Version.ToString() == target.ToString(), raw.Header.Version.ToString());
        for (var i = 0; i < expected; i++)
        {
            var s = shapes[i];
            var h = cmds[i].Handle;
            var p = re.Model.Find(h) as PolylineEntity;
            Check($"{tag} {step} {s.Name} found", p is not null, h.ToString());
            if (p is null) continue;
            var shift = i == 0 ? dx : 0;
            Check($"{tag} {step} {s.Name} shape", p.IsClosed == s.Closed && p.Source == PolylineSource.LightWeight && p.Elevation == 0
                && p.Vertices.Count == s.Pts.Length && p.Vertices.Zip(s.Pts).All(z => z.First.Bulge == 0
                    && Math.Abs(z.First.Point.X - (z.Second.X + shift)) <= 1e-9 && Math.Abs(z.First.Point.Y - z.Second.Y) <= 1e-9));
            Check($"{tag} {step} {s.Name} style", p.Layer == "PL-LAYER" && p.Color == CadColor.ByLayer && p.Linetype.Equals("ByLayer", StringComparison.OrdinalIgnoreCase), $"{p.Layer} {p.Color} {p.Linetype}");
        }
        var lws = raw.Entities.OfType<Cad.LwPolyline>().ToList();
        Check($"{tag} {step} raw LWPOLYLINE", lws.Count == expected && lws.All(l => l.ConstantWidth == 0 && l.Vertices.All(v => v.StartWidth == 0 && v.EndWidth == 0)));
        var hs = raw.Entities.Select(e => e.Handle).ToList();
        Check($"{tag} {step} unique handles / seed", hs.Distinct().Count() == hs.Count && raw.Header.HandleSeed > hs.Max(), $"seed {raw.Header.HandleSeed:X} max {hs.Max():X}");
        Check($"{tag} {step} line kept", raw.Entities.OfType<Cad.Line>().Count() == 1);
        Check($"{tag} {step} not read-only", !re.Edit.IsReadOnly);
    }

    await Verify("first", 5);
    // 저장 뒤 이동 -> 갱신 경로(중복 추가 없음)
    Check($"{tag} move", doc.Edit.Stack.Execute(new MoveCommand([cmds[0].Handle], new Vector2(1, 0))).IsSuccess);
    await Save(doc, "2");
    await Verify("moved", 5, 1);
    // 저장 뒤 undo(이동 취소 + 마지막 추가 취소) -> 삭제 반영, redo -> 새 핸들로 다시 추가
    doc.Edit.Stack.Undo(); doc.Edit.Stack.Undo();
    await Save(doc, "3");
    await Verify("undone", 4);
    doc.Edit.Stack.Redo();
    await Save(doc, "4");
    var redone = await Open();
    Check($"{tag} redo after save", redone.Model.ModelSpace.OfType<PolylineEntity>().Count() == 5 && doc.Model.Find(cmds[^1].Handle) is PolylineEntity p5 && !p5.Handle.IsTemporary && redone.Model.Find(cmds[^1].Handle) is PolylineEntity);
    Console.WriteLine($"{tag}: handles {string.Join(",", cmds.Select(c => c.Handle.ToString()))} size {new FileInfo(path).Length}");
}
Console.WriteLine($"PASS {pass} FAIL {fail}");
return fail == 0 ? 0 : 1;

sealed class AddPl(EditSession session, (double X, double Y)[] pts, bool closed) : IEditCommand
{
    private PolylineEntity? _e;
    public Handle Handle => _e!.Handle;
    public string Name => "AddPolyline";
    public IReadOnlyCollection<Handle> TouchedHandles => _e is null ? [] : [_e.Handle];
    public EditResult Execute(DrawingModel m)
    {
        _e ??= new PolylineEntity(session.NewTempId(), session.CurrentLayer, CadColor.ByLayer, "ByLayer",
            pts.Select(p => new PolylineVertex(new Point2(p.X, p.Y), 0)).ToArray(), closed, PolylineSource.LightWeight, 0);
        m.ModelSpace.Add(_e);
        return EditResult.Ok(TouchedHandles);
    }
    public void Undo(DrawingModel m) => m.ModelSpace.RemoveHandles([_e!.Handle]);
    public void RemapHandles(IReadOnlyDictionary<Handle, Handle> map)
    {
        if (_e is not null && map.TryGetValue(_e.Handle, out var h)) _e = _e with { Handle = h };
    }
}
