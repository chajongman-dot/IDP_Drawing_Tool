using ACadSharp;
using ACadSharp.Blocks;
using ACadSharp.Entities;
using ACadSharp.Tables;
using CSMath;
using System.Text;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Dwg;

// SP-14: 심볼(F-43/F-44) 기술 검증. BlockRecord+블록 내 엔티티+INSERT 저장·재열기, 재사용, 이름 규칙, 이름 충돌, 비균등 배율, 앱 읽기 어댑터.
System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
var sb = new StringBuilder();
int pass = 0, fail = 0;
void Chk(string name, bool ok, string detail = "") { if (ok) pass++; else fail++; var l = $"{(ok ? "PASS" : "FAIL")} {name} {detail}"; Console.WriteLine(l); sb.AppendLine(l); }
bool Eq(double a, double b, double t = 1e-9) => Math.Abs(a - b) <= t;

BlockRecord MakeBlock(CadDocument doc, string name)
{
    var br = new BlockRecord(name);
    doc.BlockRecords.Add(br);
    br.Entities.Add(new Line { StartPoint = new XYZ(-0.5, 0, 0), EndPoint = new XYZ(0.5, 0, 0), Color = Color.ByBlock });
    br.Entities.Add(new Circle { Center = new XYZ(0, 0, 0), Radius = 0.25, Color = Color.ByBlock });
    br.Entities.Add(new Arc { Center = new XYZ(0, 0, 0), Radius = 0.4, StartAngle = 0.2, EndAngle = 2.0, Color = Color.ByBlock });
    var lw = new LwPolyline { Color = Color.ByBlock };
    lw.Vertices.Add(new LwPolyline.Vertex(new XY(-0.5, -0.5)));
    lw.Vertices.Add(new LwPolyline.Vertex(new XY(0.5, -0.5)) { Bulge = 0.5 });
    lw.Vertices.Add(new LwPolyline.Vertex(new XY(0, 0.5)));
    lw.IsClosed = true;
    br.Entities.Add(lw);
    br.Entities.Add(new TextEntity { Value = "한글T", InsertPoint = new XYZ(0.1, 0.1, 0), Height = 0.1, Color = Color.ByBlock });
    return br;
}

var outDir = Path.GetDirectoryName(U.Out("sp14", "x"))!;
string[] names = { "IDP_SYM_ARROW", "IDP_USR_내 심볼-A 1" };
Insert Ins(CadDocument d, string n, double x, double y, double sx, double sy, double rot, Layer lay)
{
    var ins = new Insert(d.BlockRecords[n]) { InsertPoint = new XYZ(x, y, 0), XScale = sx, YScale = sy, ZScale = 1, Rotation = rot, Layer = lay };
    d.Entities.Add(ins);
    return ins;
}

foreach (var v in new[] { ACadVersion.AC1021, ACadVersion.AC1032 })
{
    var tag = v.ToString();
    foreach (var fromExisting in new[] { false, true })
    {
        var label = $"{tag}{(fromExisting ? "-existing" : "-new")}";
        var doc = new CadDocument(); doc.Header.Version = v;
        var lay = new Layer("LY_SYM") { Color = new Color(5) }; doc.Layers.Add(lay);
        string basePath = Path.Combine(outDir, $"sp14_base_{tag}.dwg");
        if (fromExisting)
        {
            doc.Entities.Add(new Line { StartPoint = new XYZ(0, 0, 0), EndPoint = new XYZ(5, 5, 0) });
            U.Write(doc, basePath, v);
            var r0 = U.Read(basePath); doc = r0.Doc!;
            lay = doc.Layers["LY_SYM"];
        }
        foreach (var n in names) MakeBlock(doc, n);
        int blocksBefore = doc.BlockRecords.Count;
        // (b) 같은 정의 3개 INSERT, (a) 배율·회전
        Ins(doc, names[0], 10, 20.5, 2.0, 2.0, 30 * Math.PI / 180, lay);
        Ins(doc, names[0], 30, 20.5, 0.001, 0.001, 0, lay);
        Ins(doc, names[0], 40, 20.5, 1000, 1000, 3.0, lay);
        Ins(doc, names[1], 50, 60, 1.5, 1.5, 0, lay);
        Ins(doc, names[0], 70, 20, 2.0, 0.5, 0.5, lay); // (e) 비균등
        var p = Path.Combine(outDir, $"sp14_{label}.dwg");
        try { U.Write(doc, p, v); } catch (Exception ex) { Chk($"{label} write", false, ex.Message); continue; }
        var rr = U.Read(p);
        if (rr.Doc is null) { Chk($"{label} read", false, rr.Error ?? ""); continue; }
        var d2 = rr.Doc;
        Chk($"{label} read", true, $"errors={rr.Notifs.Count(n => n.StartsWith("Error") || n.Contains("Exception"))}");
        foreach (var n in names)
        {
            Chk($"{label} block '{n}' 존재·1개", d2.BlockRecords.Count(b => b.Name == n) == 1);
            var br = d2.BlockRecords[n];
            var kinds = br.Entities.Select(e => e.ObjectName).OrderBy(x => x).ToList();
            Chk($"{label} block '{n}' 엔티티 5종", kinds.SequenceEqual(new[] { "ARC", "CIRCLE", "LINE", "LWPOLYLINE", "TEXT" }), string.Join(",", kinds));
            Chk($"{label} block '{n}' 색 BYBLOCK", br.Entities.All(e => e.Color.IsByBlock));
            var ln = br.Entities.OfType<Line>().First();
            Chk($"{label} block '{n}' 선 좌표", Eq(ln.StartPoint.X, -0.5) && Eq(ln.EndPoint.X, 0.5));
            var ar = br.Entities.OfType<Arc>().First();
            Chk($"{label} block '{n}' 호", Eq(ar.Radius, 0.4) && Eq(ar.StartAngle, 0.2) && Eq(ar.EndAngle, 2.0));
            var lw = br.Entities.OfType<LwPolyline>().First();
            Chk($"{label} block '{n}' lwpoly", lw.Vertices.Count == 3 && lw.IsClosed && Eq(lw.Vertices[1].Bulge, 0.5));
            Chk($"{label} block '{n}' TEXT 한글", br.Entities.OfType<TextEntity>().First().Value == "한글T");
        }
        var inss = d2.Entities.OfType<Insert>().ToList();
        Chk($"{label} INSERT 5개", inss.Count == 5, inss.Count.ToString());
        var i1 = inss.First(i => i.XScale == 2.0 && i.YScale == 2.0);
        Chk($"{label} INSERT 이름·점·배율·회전·레이어", i1.Block.Name == names[0] && Eq(i1.InsertPoint.X, 10) && Eq(i1.InsertPoint.Y, 20.5) && Eq(i1.Rotation, 30 * Math.PI / 180, 1e-9) && i1.Layer.Name == "LY_SYM");
        Chk($"{label} 배율 0.001/1000", inss.Any(i => Eq(i.XScale, 0.001)) && inss.Any(i => Eq(i.XScale, 1000) && Eq(i.Rotation, 3.0)));
        Chk($"{label} 한글·공백·- 이름 INSERT", inss.Any(i => i.Block.Name == names[1] && Eq(i.XScale, 1.5)));
        // (b) 재사용: 같은 BlockRecord 객체 참조
        var same = inss.Where(i => i.Block.Name == names[0]).Select(i => i.Block).Distinct().Count();
        Chk($"{label} (b) 정의 재사용(블록 1개를 INSERT 4개가 공유)", same == 1);
        var ns = inss.First(i => Eq(i.XScale, 2.0) && Eq(i.YScale, 0.5));
        Chk($"{label} (e) 비균등 배율 읽기", Eq(ns.XScale, 2.0) && Eq(ns.YScale, 0.5) && Eq(ns.Rotation, 0.5));
        if (fromExisting) Chk($"{label} 기존 LINE 유지", d2.Entities.OfType<Line>().Count() == 1);
        Chk($"{label} 블록 정의 수 {blocksBefore}", d2.BlockRecords.Count == blocksBefore, d2.BlockRecords.Count.ToString());

        // (f) 앱 읽기 어댑터
        var svc = new AcadDrawingFileService();
        var res = await svc.OpenAsync(p, new OpenOptions(), new Progress<ProgressInfo>(), CancellationToken.None);
        if (res is OpenResult.Success s)
        {
            var m = s.Document.Model;
            var ci = m.ModelSpace.OfType<IdpDrawingTool.Core.Model.InsertEntity>().ToList();
            Chk($"{label} (f) 앱 어댑터 INSERT 5개", ci.Count == 5, ci.Count.ToString());
            var c1 = ci.FirstOrDefault(i => i.BlockName == names[0] && Eq(i.Scale.X, 2.0) && Eq(i.Scale.Y, 2.0));
            Chk($"{label} (f) 앱 INSERT 삽입점·회전·레이어", c1 is not null && Eq(c1.Insert.X, 10) && Eq(c1.Insert.Y, 20.5) && Eq(c1.Rotation, 30 * Math.PI / 180, 1e-9) && c1.Layer == "LY_SYM");
            Chk($"{label} (f) 앱 Blocks에 정의 2개 존재·엔티티 5개", m.Blocks.TryGetValue(names[0], out var b0) && b0.Entities.Count == 5 && m.Blocks.ContainsKey(names[1]), "");
            Chk($"{label} (f) 앱 비균등 배율", ci.Any(i => Eq(i.Scale.X, 2.0) && Eq(i.Scale.Y, 0.5)));
        }
        else Chk($"{label} (f) 앱 열기", false, res.GetType().Name);

        // 두 번째 저장·재열기(읽은 문서를 다시 저장)에서도 정의 중복 없음
        var p2 = Path.Combine(outDir, $"sp14_{label}_resave.dwg");
        U.Write(d2, p2, v);
        var r2 = U.Read(p2);
        Chk($"{label} 재저장 후 정의·INSERT 수 동일", r2.Doc is not null && r2.Doc.BlockRecords.Count == blocksBefore && r2.Doc.Entities.OfType<Insert>().Count() == 5);
    }
}

// (d) 기존 도면에 같은 이름 블록(다른 내용) 있을 때
{
    var doc = new CadDocument(); doc.Header.Version = ACadVersion.AC1032;
    var user = new BlockRecord("IDP_SYM_ARROW");
    doc.BlockRecords.Add(user);
    user.Entities.Add(new Line { StartPoint = new XYZ(0, 0, 0), EndPoint = new XYZ(9, 9, 0) });
    var pth = Path.Combine(outDir, "sp14_collide.dwg"); U.Write(doc, pth, ACadVersion.AC1032);
    var d2 = U.Read(pth).Doc!;
    Chk("(d) 같은 이름 조회 가능(Contains)", d2.BlockRecords.Contains("IDP_SYM_ARROW"));
    bool threw = false;
    try { d2.BlockRecords.Add(new BlockRecord("IDP_SYM_ARROW")); } catch (Exception ex) { threw = true; Console.WriteLine("  dup add: " + ex.GetType().Name); }
    Chk("(d) 같은 이름 Add는 예외(앱이 사전에 Contains로 막아야 함)", threw);
    // 대소문자 다른 이름
    Chk("(d) 대소문자 무시 조회", d2.BlockRecords.Contains("idp_sym_arrow"));
    var alt = MakeBlock(d2, "IDP_SYM_ARROW_2");
    Chk("(d) _2 접미 이름 추가 가능", d2.BlockRecords.Contains("IDP_SYM_ARROW_2") && d2.BlockRecords["IDP_SYM_ARROW"].Entities.Count == 1);
    d2.Entities.Add(new Insert(alt) { InsertPoint = new XYZ(1, 1, 0) });
    var pth2 = Path.Combine(outDir, "sp14_collide2.dwg"); U.Write(d2, pth2, ACadVersion.AC1032);
    var d3 = U.Read(pth2).Doc!;
    Chk("(d) 저장·재열기: 사용자 블록 불변, _2 신규", d3.BlockRecords["IDP_SYM_ARROW"].Entities.Count == 1 && d3.BlockRecords["IDP_SYM_ARROW_2"].Entities.Count == 5 && d3.Entities.OfType<Insert>().Single().Block.Name == "IDP_SYM_ARROW_2");
}

// (c) 이름 규칙: 긴 이름·특수문자
{
    var doc = new CadDocument(); doc.Header.Version = ACadVersion.AC1021;
    var tests = new[] { "IDP_USR_접지 표시-1", "IDP_USR_" + new string('가', 40), "IDP_USR_a b-c_d" };
    foreach (var n in tests) { MakeBlock(doc, n); doc.Entities.Add(new Insert(doc.BlockRecords[n])); }
    var pth = Path.Combine(outDir, "sp14_names.dwg"); U.Write(doc, pth, ACadVersion.AC1021);
    var d2 = U.Read(pth).Doc!;
    foreach (var n in tests) Chk($"(c) 이름 왕복 '{n.Substring(0, Math.Min(n.Length, 16))}…'({n.Length}자)", d2.BlockRecords.Contains(n) && d2.Entities.OfType<Insert>().Any(i => i.Block.Name == n));
    // 금지 문자 쓰기 동작(앱이 입력 단계에서 거절해야 함): < > / \ " : ; ? * | , = `
    foreach (var bad in new[] { "IDP_USR_a<b", "IDP_USR_a/b", "IDP_USR_a;b" })
    {
        try
        {
            var dd = new CadDocument(); dd.Header.Version = ACadVersion.AC1032; MakeBlock(dd, bad); dd.Entities.Add(new Insert(dd.BlockRecords[bad]));
            var pp = Path.Combine(outDir, "sp14_bad.dwg"); U.Write(dd, pp, ACadVersion.AC1032);
            var ok = U.Read(pp).Doc!.BlockRecords.Contains(bad);
            Console.WriteLine($"  금지문자 '{bad}' ACadSharp는 거절 안 함 왕복={ok} (ZWCAD 호환 불명 → 앱이 입력 단계에서 금지)");
        }
        catch (Exception ex) { Console.WriteLine($"  금지문자 '{bad}' 예외 {ex.GetType().Name}"); }
    }
}
sb.AppendLine($"TOTAL pass={pass} fail={fail}");
Console.WriteLine($"TOTAL pass={pass} fail={fail}");
File.WriteAllText(U.Rep("sp14-symbols.md"), sb.ToString());
