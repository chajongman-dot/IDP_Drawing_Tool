using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Objects;
using ACadSharp.Tables;
using CSMath;

/// <summary>SP-9: 색·선종류 쓰기. 제품 ColorMap 규칙(IsByBlock → ByBlock, TrueColor, 1..255 ACI, 그 밖은 ByLayer)을 복제해 Core 표현으로 본다.</summary>
static class Sp9
{
    static string CoreColor(Color c) =>
        c.IsByBlock ? "ByBlock" : c.IsTrueColor ? $"TrueColor({c.R},{c.G},{c.B})" : c.Index is >= 1 and <= 255 ? $"Aci({c.Index})" : "ByLayer";

    static void WriteDoc(CadDocument d, string p, ACadVersion v)
    {
        d.Header.Version = v;
        using var w = new DwgWriter(p, d);
        w.Write();
    }

    public static double LtScale = 1;

    static void AddLineTypes(CadDocument doc)
    {
        LineType Mk(string name, string desc, params double[] segs)
        {
            var lt = new LineType(name) { Description = desc };
            foreach (var s in segs) lt.AddSegment(new LineType.Segment { Length = s * LtScale });
            return lt;
        }
        doc.LineTypes.Add(Mk("DASHED", "Dashed __ __ __", 0.5, -0.25));
        doc.LineTypes.Add(Mk("CENTER", "Center ____ _ ____", 1.25, -0.25, 0.25, -0.25));
        doc.LineTypes.Add(Mk("HIDDEN", "Hidden __ __ __", 0.25, -0.125));
    }

    /// <summary>FX-STYLE: 선종류 3개 + 색 샘플 + 블록·속성·치수·해치.</summary>
    public static CadDocument BuildStyle(bool withLineTypes = true)
    {
        var doc = new CadDocument();
        doc.Header.Version = ACadVersion.AC1032;
        Fixtures.AddLayers(doc);
        if (withLineTypes) AddLineTypes(doc);

        // 0..4: 색 샘플 선 (ByBlock, ACI1, ACI255, ByLayer, TrueColor)
        var colors = new[] { Color.ByBlock, new Color(1), new Color(255), Color.ByLayer, new Color(255, 128, 0) };
        for (int i = 0; i < colors.Length; i++)
            doc.Entities.Add(new Line { StartPoint = new XYZ(0, i * 10, 0), EndPoint = new XYZ(50, i * 10, 0), Color = colors[i], Layer = doc.Layers["LY_OUTLINE"] });

        // 5: 트루컬러 + 색 이름(ColorBook) 잔여 확인용
        var tc = new Circle { Center = new XYZ(80, 20, 0), Radius = 5, Color = new Color(10, 200, 30), Layer = doc.Layers["LY_OUTLINE"] };
        doc.Entities.Add(tc);

        // 블록: BYBLOCK 선·원, ATTDEF
        var br = new BlockRecord("BLK_STYLE");
        br.Entities.Add(new Line { StartPoint = new XYZ(0, 0, 0), EndPoint = new XYZ(10, 0, 0), Color = Color.ByBlock });
        br.Entities.Add(new Circle { Center = new XYZ(5, 5, 0), Radius = 3, Color = Color.ByBlock, LineType = LineType.ByBlock });
        br.Entities.Add(new Line { StartPoint = new XYZ(0, 10, 0), EndPoint = new XYZ(10, 10, 0), Color = new Color(2) });
        var ad = new AttributeDefinition { Tag = "TAG1", Prompt = "P", Value = "v", InsertPoint = new XYZ(0, -3, 0), Height = 2 };
        br.Entities.Add(ad);
        doc.BlockRecords.Add(br);
        var ins = new Insert(br) { InsertPoint = new XYZ(100, 0, 0), Layer = doc.Layers["LY_OUTLINE"] };
        doc.Entities.Add(ins);
        foreach (var a in ins.Attributes) { a.Value = "AttrValue"; a.Color = new Color(3); }

        // 치수(선형)
        var dim = new DimensionLinear { FirstPoint = new XYZ(0, 60, 0), SecondPoint = new XYZ(50, 60, 0), DefinitionPoint = new XYZ(50, 70, 0), Offset = 10, Style = doc.DimensionStyles["Standard"], Layer = doc.Layers["LY_OUTLINE"] };
        doc.Entities.Add(dim);
        dim.UpdateBlock();

        // 해치 (연관 경계 폴리선 + ANSI31 무늬선)
        var bound = new LwPolyline { IsClosed = true, Layer = doc.Layers["LY_OUTLINE"] };
        foreach (var (x, y) in new[] { (0.0, 100.0), (30.0, 100.0), (30.0, 130.0), (0.0, 130.0) }) bound.Vertices.Add(new LwPolyline.Vertex(new XY(x, y)));
        doc.Entities.Add(bound);
        var pat = new HatchPattern("ANSI31");
        pat.Lines.Add(new HatchPattern.Line { Angle = Math.PI / 4, BasePoint = new XY(0, 0), Offset = new XY(-2.2, 2.2) });
        var h = new Hatch { Pattern = pat, IsSolid = false, IsAssociative = true, PatternAngle = 0, PatternScale = 1, Layer = doc.Layers["LY_OUTLINE"] };
        var path = new Hatch.BoundaryPath();
        var pe = new Hatch.BoundaryPath.Polyline { IsClosed = true };
        foreach (var v in bound.Vertices) pe.Vertices.Add(new XYZ(v.Location.X, v.Location.Y, 0));
        path.Edges.Add(pe);
        path.Entities.Add(bound);
        h.Paths.Add(path);
        doc.Entities.Add(h);

        // TEXT / MTEXT
        doc.Entities.Add(new TextEntity { Value = "T", InsertPoint = new XYZ(0, 150, 0), Height = 5, Layer = doc.Layers["LY_OUTLINE"] });
        doc.Entities.Add(new MText { Value = "M", InsertPoint = new XYZ(0, 170, 0), Height = 5, Layer = doc.Layers["LY_OUTLINE"] });
        return doc;
    }

    static int fail;
    static void Check(Tee t, string what, bool ok, string detail = "")
    {
        if (!ok) fail++;
        t.L($"| {what} | {(ok ? "통과" : "실패")} | {detail} |");
    }

    public static void Run()
    {
        fail = 0;
        using var t = new Tee(U.Rep("sp9-style.md"));
        t.L("# SP-9 실행 로그: 색·선종류 쓰기");
        t.L($"- 실행: {DateTime.Now:yyyy-MM-dd HH:mm}, ACadSharp 3.8.67");
        string outDir = Path.GetDirectoryName(U.Out("sp9", "x"))!;
        var allVers = new[] { ACadVersion.AC1032, ACadVersion.AC1027, ACadVersion.AC1024, ACadVersion.AC1021, ACadVersion.AC1018, ACadVersion.AC1015 };

        // ---------- 0. 기본 사실: 새 문서의 LineTypes
        t.L("\n## 0. LineTypes 테이블 기본 사실");
        var d0 = BuildStyle();
        t.L($"- 새 문서 `LineTypes` 이름: {string.Join(", ", d0.LineTypes.Select(l => l.Name))} (개수 {d0.LineTypes.Count})");
        var p0 = Path.Combine(outDir, "fx-style-AC1032.dwg"); WriteDoc(d0, p0, ACadVersion.AC1032);
        var r0 = U.Read(p0).Doc!;
        t.L($"- 저장·재열기 후 `LineTypes`: {string.Join(", ", r0.LineTypes.Select(l => l.Name))} (개수 {r0.LineTypes.Count}) → **기존 도면 읽기에서 목록을 얻을 수 있음**");
        t.L($"- 대소문자 조회: TryGetValue(\"dashed\")={r0.LineTypes.TryGetValue("dashed", out var lcase)} (이름 '{lcase?.Name}'), TryGetValue(\"DASHED\")={r0.LineTypes.TryGetValue("DASHED", out _)}, Contains(\"dashed\")={r0.LineTypes.Contains("dashed")}, 인덱서 [\"dashed\"]={(r0.LineTypes.TryGetValue("dashed", out var x) ? x.Name : "없음")}");
        t.L($"- 기본 세 가지: ByLayer={r0.LineTypes.TryGetValue("ByLayer", out _)}, ByBlock={r0.LineTypes.TryGetValue("ByBlock", out _)}, Continuous={r0.LineTypes.TryGetValue("Continuous", out _)}; 정적 `LineType.ByLayer`={LineType.ByLayer.Name}, `ByBlock`={LineType.ByBlock.Name}, `Continuous`={LineType.Continuous.Name}");
        t.L($"- 기본 두 가지(ByLayer·ByBlock)를 빼고 Continuous까지 목록에 있음: 아키텍처 5.4.1 '기본 두 가지는 제외'는 ByLayer·ByBlock을 뜻하는지 Continuous를 포함하는지 모호 → 어댑터는 Continuous·ByLayer·ByBlock 셋을 제외하면 안전 (AvailableLinetypes가 세 가지를 항상 더함)");
        var onlyCont = BuildStyle(withLineTypes: false);
        t.L($"- 선종류 정의가 Continuous뿐인 판: 이름 {string.Join(", ", onlyCont.LineTypes.Select(l => l.Name))}");

        // ---------- 1. 색 값
        t.L("\n## 1. 색 0(BYBLOCK)·1·255·256(BYLAYER) 저장·재열기");
        t.L("| 항목 | 판정 | 상세 |");
        t.L("|---|---|---|");
        foreach (var v in allVers)
        {
            var d = BuildStyle();
            var lines = d.Entities.OfType<Line>().ToList();
            var want = new[] { 0, 1, 255, 256 };
            var objs = want.Select(i => new Line { StartPoint = new XYZ(0, 200 + i, 0), EndPoint = new XYZ(10, 200 + i, 0), Color = i == 0 ? Color.ByBlock : i == 256 ? Color.ByLayer : new Color((short)i) }).ToList();
            foreach (var o in objs) d.Entities.Add(o);
            string p = Path.Combine(outDir, $"fx-style-colors-{v}.dwg"); WriteDoc(d, p, v);
            var rd = U.Read(p).Doc!;
            var rl = rd.Entities.OfType<Line>().Where(l => l.StartPoint.Y >= 200).OrderBy(l => l.StartPoint.Y).ToList();
            var got = rl.Select(l => CoreColor(l.Color)).ToArray();
            var exp = new[] { "ByBlock", "Aci(1)", "Aci(255)", "ByLayer" };
            Check(t, $"{v} 색 0·1·255·256", got.SequenceEqual(exp), string.Join(" ", got));
        }
        {
            // 색 번호 경계: Color 생성자의 동작(어댑터는 접근하지 않음, 사실 기록)
            string Try(short i) { try { var c = new Color(i); return $"index={c.Index}, ByLayer={c.IsByLayer}, ByBlock={c.IsByBlock}"; } catch (Exception e) { return "예외 " + e.GetType().Name; } }
            t.L($"- 참고(명령이 -1·257을 거부하므로 어댑터는 접근하지 않음): new Color(-1) → {Try(-1)}; new Color(257) → {Try(257)}; new Color(256) → {Try(256)}; new Color(0) → {Try(0)}");
        }

        // ---------- 2. 선종류 참조
        t.L("\n## 2. 선종류 참조 연결·유지");
        t.L("| 항목 | 판정 | 상세 |");
        t.L("|---|---|---|");
        foreach (var v in allVers)
        {
            var d = BuildStyle();
            var l1 = d.Entities.OfType<Line>().ToList();
            // 기존(Update 경로) 객체 변경: DASHED, CENTER, ByLayer(원래), ByBlock, Continuous 명시
            l1[0].LineType = d.LineTypes["DASHED"];
            l1[1].LineType = d.LineTypes["CENTER"];
            l1[2].LineType = LineType.ByBlock;
            l1[3].LineType = d.LineTypes["Continuous"];
            // l1[4]는 ByLayer 그대로
            string p = Path.Combine(outDir, $"fx-style-lt-{v}.dwg"); WriteDoc(d, p, v);
            var rd = U.Read(p).Doc!;
            var rl = rd.Entities.OfType<Line>().Take(5).ToList();
            var names = rl.Select(l => l.LineType?.Name ?? "null").ToArray();
            var exp = new[] { "DASHED", "CENTER", "ByBlock", "Continuous", "ByLayer" };
            bool refSame = ReferenceEquals(rl[0].LineType, rd.LineTypes["DASHED"]) && ReferenceEquals(rl[1].LineType, rd.LineTypes["CENTER"]);
            Check(t, $"{v} 이름 유지(DASHED, CENTER, ByBlock, Continuous 명시, ByLayer)", names.SequenceEqual(exp), string.Join(" ", names));
            Check(t, $"{v} 참조가 문서 LineTypes의 같은 객체", refSame, "");
        }
        {
            var d = BuildStyle();
            var l = d.Entities.OfType<Line>().First();
            l.LineType = d.LineTypes["dashed"]; // 소문자 조회
            t.L($"- 소문자 `dashed`로 조회해 연결한 선종류의 저장 이름: {l.LineType.Name} (목록 표기로 정규화됨 = 목록 객체를 그대로 쓰므로 표기는 정의 이름)");
        }

        // ---------- 3. 도면에 없는 이름
        t.L("\n## 3. 도면에 없는 선종류 이름");
        {
            var d = BuildStyle();
            int before = d.LineTypes.Count;
            bool found = d.LineTypes.TryGetValue("NOPE", out _);
            t.L($"- 조회: `LineTypes.TryGetValue(\"NOPE\")` = {found} → 어댑터는 이 결과로 Update 이전(준비 단계)에 거절 가능. 인덱서 `LineTypes[\"NOPE\"]` 는 {(Try(() => d.LineTypes["NOPE"]))}");
            t.L($"- 준비 단계 검증은 읽기뿐이므로 `LineTypes.Count` 불변: 전 {before}, 후 {d.LineTypes.Count}");

            // ACadSharp 자동 생성 경로: 객체 LineType 속성에 문서에 없는 객체를 대입
            var ghost = new LineType("GHOST_LT");
            var l = d.Entities.OfType<Line>().First();
            l.LineType = ghost; // 이미 문서에 있는 객체에 대입
            t.L($"- (a) 이미 문서에 있는 Line.LineType = new LineType(\"GHOST_LT\") 직후 `LineTypes.Count` 전 {before} 후 {d.LineTypes.Count}, 포함={d.LineTypes.Contains("GHOST_LT")}");
            string pa = Path.Combine(outDir, "fx-style-ghost-update.dwg");
            string saveErr = "";
            try { WriteDoc(d, pa, ACadVersion.AC1032); } catch (Exception e) { saveErr = e.GetType().Name + ": " + e.Message; }
            t.L($"- (a) 저장: 예외={(saveErr == "" ? "없음" : saveErr)}");
            if (saveErr == "")
            {
                var rd = U.Read(pa).Doc!;
                t.L($"- (a) 재열기: `LineTypes` {string.Join(",", rd.LineTypes.Select(x => x.Name))}, 첫 선 선종류 = {rd.Entities.OfType<Line>().First().LineType?.Name} (GHOST_LT가 도면에 생겼나: {rd.LineTypes.Contains("GHOST_LT")})");
            }

            // (b) 새 객체를 문서에 Add 할 때
            var d2 = BuildStyle();
            int b2 = d2.LineTypes.Count;
            var nl = new Line { StartPoint = new XYZ(0, 0, 0), EndPoint = new XYZ(1, 1, 0), LineType = new LineType("GHOST_ADD") };
            d2.Entities.Add(nl);
            t.L($"- (b) 새 Line(LineType=GHOST_ADD)을 `Entities.Add` 후 `LineTypes.Count` 전 {b2} 후 {d2.LineTypes.Count}, 포함={d2.LineTypes.Contains("GHOST_ADD")} → {(d2.LineTypes.Contains("GHOST_ADD") ? "**Add가 선종류를 자동 등록한다(차단 필요)**" : "자동 등록 안 함")}");
            string pb = Path.Combine(outDir, "fx-style-ghost-add.dwg");
            saveErr = "";
            try { WriteDoc(d2, pb, ACadVersion.AC1032); } catch (Exception e) { saveErr = e.GetType().Name + ": " + e.Message; }
            t.L($"- (b) 저장: 예외={(saveErr == "" ? "없음" : saveErr)}");
            if (saveErr == "") { var rd = U.Read(pb).Doc!; t.L($"- (b) 재열기: GHOST_ADD가 도면에 생김 = {rd.LineTypes.Contains("GHOST_ADD")}, `LineTypes` 개수 {rd.LineTypes.Count}"); }

            // (c) 이름만 같은 동명 객체(복제) 대입: 다른 객체이지만 같은 이름 DASHED
            var d3 = BuildStyle();
            var l3 = d3.Entities.OfType<Line>().First();
            l3.LineType = new LineType("DASHED");
            string pc = Path.Combine(outDir, "fx-style-samename.dwg");
            saveErr = ""; try { WriteDoc(d3, pc, ACadVersion.AC1032); } catch (Exception e) { saveErr = e.GetType().Name + ": " + e.Message; }
            var rd3 = saveErr == "" ? U.Read(pc).Doc : null;
            t.L($"- (c) 문서에 있는 DASHED와 같은 이름의 새 객체 대입 저장: 예외={(saveErr == "" ? "없음" : saveErr)}; 재열기 선종류={rd3?.Entities.OfType<Line>().First().LineType?.Name}, `LineTypes` 개수 {rd3?.LineTypes.Count} (원래 {d3.LineTypes.Count}), 정의 길이(DASHED 세그먼트) {rd3?.LineTypes["DASHED"].Segments.Count()}");
            t.L("- 결론: 어댑터는 항상 `doc.LineTypes.TryGetValue(name)`으로 얻은 **문서 소유 객체**만 대입해야 한다. 이름만 만든 새 `LineType`을 대입하면 위 (a)(b)(c) 결과대로 동작이 달라지므로 금지. 도면에 없는 이름은 준비 단계에서 `TryGetValue` 실패로 거절한다.");
            Check(t, "도면에 없는 이름 거절(준비 단계 TryGetValue=false, 읽기만이라 문서 불변)", !found, $"found={found}");
        }

        // ---------- 4. 종류별 반영
        t.L("\n## 4. 종류별 반영 (AC1032)");
        t.L("| 항목 | 판정 | 상세 |");
        t.L("|---|---|---|");
        {
            // 치수
            var d = BuildStyle();
            var dim = d.Entities.OfType<Dimension>().First();
            string Sig(IEnumerable<Entity> es) => string.Join(" ", es.Select(e => $"{e.ObjectName}:{CoreColor(e.Color)}/{e.LineType?.Name}"));
            string before = Sig(dim.Block!.Entities);
            t.L($"- 치수 `*D` 블록 내부(색 변경 전, {dim.Block!.Name}): {before}");
            dim.Color = new Color(1); dim.LineType = d.LineTypes["DASHED"];
            string noUpdate = Sig(dim.Block!.Entities);
            Check(t, "치수: 색·선종류만 바꾸면 *D 블록 내부는 그대로(참조 변경은 BYBLOCK 도형에만 영향)", before == noUpdate, $"블록 변경 없음={before == noUpdate}");
            string bn0 = dim.Block!.Name; int cnt0 = dim.Block!.Entities.Count();
            dim.UpdateBlock();
            string afterUpd = Sig(dim.Block!.Entities);
            t.L($"- `UpdateBlock()` 후 블록 {dim.Block!.Name}(전 {bn0}, 도형 {dim.Block!.Entities.Count()}개, 전 {cnt0}개): {afterUpd}");
            string p = Path.Combine(outDir, "fx-style-dim-AC1032.dwg"); WriteDoc(d, p, ACadVersion.AC1032);
            var rd = U.Read(p).Doc!;
            var rdim = rd.Entities.OfType<Dimension>().First();
            Check(t, "치수: 재열기 후 치수 객체 색 1·선종류 DASHED", CoreColor(rdim.Color) == "Aci(1)" && rdim.LineType?.Name == "DASHED", $"{CoreColor(rdim.Color)} / {rdim.LineType?.Name}");
            t.L($"- 재열기 `*D` 블록 내부: {Sig(rdim.Block!.Entities)}");
            bool follow = rdim.Block!.Entities.All(e => e.Color.IsByBlock || e.Color.IsByLayer);
            t.L($"- `*D` 내부 도형 색이 모두 ByBlock/ByLayer이면 치수 색을 따른다: {follow} (ByBlock이어야 치수 객체 색 1이 도형에 적용됨; ByLayer이면 레이어 색)");
            int nByBlock = rdim.Block!.Entities.Count(e => e.Color.IsByBlock);
            t.L($"- `*D` 내부 ByBlock 도형 {nByBlock}개 / ByLayer {rdim.Block!.Entities.Count(e => e.Color.IsByLayer)}개 / 명시 색 {rdim.Block!.Entities.Count(e => !e.Color.IsByBlock && !e.Color.IsByLayer)}개");
            // 블록을 다시 만들면 색이 사라지는지: Block=null 후 UpdateBlock
            var d2 = BuildStyle();
            var dim2 = d2.Entities.OfType<Dimension>().First();
            dim2.Color = new Color(1);
            dim2.Block = null!; dim2.UpdateBlock();
            Check(t, "치수: Block=null 후 UpdateBlock 해도 치수 객체 색 유지", CoreColor(dim2.Color) == "Aci(1)", $"{CoreColor(dim2.Color)}, 새 블록 {dim2.Block?.Name} {Sig(dim2.Block!.Entities)}");
        }
        {
            // 치수: *D 내부 도형을 ByBlock으로 맞추는 대안(어댑터 처리안)
            var d = BuildStyle();
            var dim = d.Entities.OfType<Dimension>().First();
            dim.Color = new Color(1); dim.LineType = d.LineTypes["DASHED"];
            foreach (var e in dim.Block!.Entities) { e.Color = Color.ByBlock; e.LineType = LineType.ByBlock; }
            string p = Path.Combine(outDir, "fx-style-dim-forcebyblock-AC1032.dwg"); WriteDoc(d, p, ACadVersion.AC1032);
            var rd = U.Read(p).Doc!; var rdim = rd.Entities.OfType<Dimension>().First();
            int n = rdim.Block!.Entities.Count(); int nb = rdim.Block!.Entities.Count(e => e.Color.IsByBlock && e.LineType?.Name == "ByBlock");
            Check(t, "치수 대안: 색·선종류 변경 시 *D 내부 도형 전부를 ByBlock으로 두면 저장·재열기 유지", n == nb && CoreColor(rdim.Color) == "Aci(1)", $"내부 {n}개 중 ByBlock {nb}개, 치수 {CoreColor(rdim.Color)}/{rdim.LineType?.Name}");
            t.L("- 위 대안은 치수 선·화살촉·문자 전부가 치수 객체의 색·선종류를 따르게 한다(ACadSharp가 만드는 `*D` 기본값은 선 3개만 ByBlock, 문자·화살촉·점 7개는 ByLayer라 치수 객체 색을 따르지 않는다). **ZWCAD 표시는 사람 확인 항목(H4-6)**.");
        }
        {
            // 해치
            var d = BuildStyle();
            var h = d.Entities.OfType<Hatch>().First();
            var bound = d.Entities.OfType<LwPolyline>().First();
            h.Color = new Color(5); h.LineType = d.LineTypes["HIDDEN"];
            string p = Path.Combine(outDir, "fx-style-hatch-AC1032.dwg"); WriteDoc(d, p, ACadVersion.AC1032);
            var rd = U.Read(p).Doc!;
            var rh = rd.Entities.OfType<Hatch>().First(); var rb = rd.Entities.OfType<LwPolyline>().First();
            Check(t, "해치: 해치 객체 색 5·선종류 HIDDEN 유지, 연관 경계 폴리선은 별도 객체로 영향 없음", CoreColor(rh.Color) == "Aci(5)" && rh.LineType?.Name == "HIDDEN" && CoreColor(rb.Color) == CoreColor(bound.Color) && rb.LineType?.Name == bound.LineType?.Name,
                $"해치 {CoreColor(rh.Color)}/{rh.LineType?.Name}, 경계 {CoreColor(rb.Color)}/{rb.LineType?.Name}, 무늬선 {rh.Pattern.Lines.Count}개, 연관={rh.IsAssociative}, 경계 참조 {rh.Paths.FirstOrDefault()?.Entities.Count()}개");
            t.L("- 해치는 한 객체라 색·선종류 하나가 경계 선·무늬 선·채움에 모두 적용된다(ZWCAD 표시는 사람 확인). 연관 경계 객체(폴리선)는 자기 색을 유지하므로, 앱이 해치 색을 바꿔도 경계 폴리선이 따로 보이면 색이 다르게 보일 수 있음(AC-157 문구 참고).");
        }
        {
            // INSERT + 속성
            var d = BuildStyle();
            var ins = d.Entities.OfType<Insert>().First();
            var blk = ins.Block;
            string BSig() => string.Join(" ", blk.Entities.Select(e => $"{e.ObjectName}:{CoreColor(e.Color)}/{e.LineType?.Name}"));
            string b0 = BSig(); var attColors0 = ins.Attributes.Select(a => CoreColor(a.Color)).ToList();
            ins.Color = new Color(1); ins.LineType = d.LineTypes["CENTER"];
            string p = Path.Combine(outDir, "fx-style-insert-AC1032.dwg"); WriteDoc(d, p, ACadVersion.AC1032);
            var rd = U.Read(p).Doc!;
            var rins = rd.Entities.OfType<Insert>().First();
            string rb = string.Join(" ", rins.Block.Entities.Select(e => $"{e.ObjectName}:{CoreColor(e.Color)}/{e.LineType?.Name}"));
            Check(t, "INSERT: 참조 자신 색 1·선종류 CENTER, 블록 정의 내부 불변", CoreColor(rins.Color) == "Aci(1)" && rins.LineType?.Name == "CENTER" && rb == b0, $"블록 전 `{b0}` / 후 `{rb}`");
            Check(t, "ATTRIB: 참조 색 변경 시 속성 자체 색(ACI 3) 불변", rins.Attributes.All(a => CoreColor(a.Color) == "Aci(3)") && attColors0.All(c => c == "Aci(3)"), string.Join(",", rins.Attributes.Select(a => CoreColor(a.Color))));
            t.L($"- 블록 내부 BYBLOCK 객체(선·원)는 정의에 BYBLOCK 그대로 저장되어 ZWCAD가 참조 색(1)을 따라 그린다. 이 앱 렌더러는 이미 ByBlock 상속(AC-9)을 구현해야 함: {rb}");
        }
        {
            // TEXT / MTEXT 단순 확인
            var d = BuildStyle();
            var tx = d.Entities.OfType<TextEntity>().First(); var mt = d.Entities.OfType<MText>().First();
            tx.Color = new Color(1); tx.LineType = d.LineTypes["DASHED"]; mt.Color = new Color(2); mt.LineType = d.LineTypes["CENTER"];
            string p = Path.Combine(outDir, "fx-style-text-AC1032.dwg"); WriteDoc(d, p, ACadVersion.AC1032);
            var rd = U.Read(p).Doc!;
            var rt = rd.Entities.OfType<TextEntity>().First(); var rm = rd.Entities.OfType<MText>().First();
            Check(t, "TEXT·MTEXT 색·선종류 유지", CoreColor(rt.Color) == "Aci(1)" && rt.LineType?.Name == "DASHED" && CoreColor(rm.Color) == "Aci(2)" && rm.LineType?.Name == "CENTER", $"{CoreColor(rt.Color)}/{rt.LineType?.Name}, {CoreColor(rm.Color)}/{rm.LineType?.Name}");
        }

        // ---------- 5. 트루컬러 덮어쓰기
        t.L("\n## 5. 트루컬러 객체에 ACI 덮어쓰기");
        foreach (var v in new[] { ACadVersion.AC1032, ACadVersion.AC1021, ACadVersion.AC1018 })
        {
            var d = BuildStyle();
            string p0x = Path.Combine(outDir, $"fx-style-true-before-{v}.dwg"); WriteDoc(d, p0x, v);
            var rd0 = U.Read(p0x).Doc!; var rc0 = rd0.Entities.OfType<Circle>().First(c0 => c0.Color.IsTrueColor || c0.Radius == 5);
            string readTrue = CoreColor(rc0.Color);
            rc0.Color = new Color(1);
            string inMem = $"IsTrueColor={rc0.Color.IsTrueColor}, Index={rc0.Color.Index}";
            string p1 = Path.Combine(outDir, $"fx-style-true-after-{v}.dwg"); WriteDoc(rd0, p1, v);
            var rd1 = U.Read(p1).Doc!; var rc1 = rd1.Entities.OfType<Circle>().First(c0 => c0.Radius == 5);
            bool ok = CoreColor(rc1.Color) == "Aci(1)" && !rc1.Color.IsTrueColor;
            Check(t, $"{v} 트루컬러 읽음 → ACI 1 덮어쓰기 → 재열기", readTrue.StartsWith("TrueColor") && ok, $"읽은 값 {readTrue}; 메모리 {inMem}; 재열기 {CoreColor(rc1.Color)}, IsTrueColor={rc1.Color.IsTrueColor}, 트루컬러 값(raw)={rc1.Color.TrueColor}, R,G,B={rc1.Color.R},{rc1.Color.G},{rc1.Color.B}");
        }
        // 색 이름(ColorBook) 잔여: 쓰기·읽기 가능 여부와 덮어쓰기 후 상태
        {
            var d = BuildStyle();
            var c = d.Entities.OfType<Circle>().First(c0 => c0.Radius == 5);
            string res;
            try
            {
                c.BookColor = new BookColor("DIC COLOR GUIDE(R)", "DIC 100");
                string pb = Path.Combine(outDir, "fx-style-bookcolor.dwg"); WriteDoc(d, pb, ACadVersion.AC1032);
                var rr = U.Read(pb);
                var rc = rr.Doc!.Entities.OfType<Circle>().FirstOrDefault(c0 => c0.Radius == 5);
                res = rc is null ? $"재열기에서 원이 사라짐(읽기 알림: {string.Join(" | ", rr.Notifs.Take(3))})" : $"재열기: 색 {CoreColor(rc.Color)}, BookColor={(rc.BookColor == null ? "없음" : rc.BookColor.Name)}";
                if (rc != null)
                {
                    rc.Color = new Color(1);
                    string pb2 = Path.Combine(outDir, "fx-style-bookcolor2.dwg"); WriteDoc(rr.Doc!, pb2, ACadVersion.AC1032);
                    var rc2 = U.Read(pb2).Doc!.Entities.OfType<Circle>().FirstOrDefault(c0 => c0.Radius == 5);
                    res += $"; ACI 덮어쓴 뒤: 색 {(rc2 == null ? "원 없음" : CoreColor(rc2.Color))}, BookColor={(rc2?.BookColor == null ? "없음" : rc2.BookColor.Name)}";
                }
            }
            catch (Exception e) { res = "예외 " + e.GetType().Name + ": " + e.Message; }
            t.L($"- 색 이름(BookColor) 쓰기 시험: {res}");
        }
        t.L("- 참고: `Color` 구조체가 값 형식이라 `entity.Color = new Color(index)` 한 줄로 RGB가 통째로 대체된다(R·G·B 잔여 없음은 `IsTrueColor=false`로 확인). 색 이름(ColorBook)은 별도 속성이라 자동으로 지워지지 않을 수 있음 → 위 상세의 `BookColor` 항목 참조. 잔여가 보이면 어댑터가 ACI 적용 때 `BookColor = null`을 명시해야 함.");

        // ---------- 6. 비교 엔진
        t.L("\n## 6. 비교 엔진(5.5)으로 원본 vs 색·선종류만 바꾼 도면 (제품 `CompareEngine` 실제 호출)");
        {
            var dA = BuildStyle();
            string pA = Path.Combine(outDir, "cmp-A.dwg"); WriteDoc(dA, pA, ACadVersion.AC1032);
            var dB = U.Read(pA).Doc!;
            var ls = dB.Entities.OfType<Line>().ToList();
            ls[1].Color = new Color(7); ls[2].LineType = dB.LineTypes["DASHED"];
            dB.Entities.OfType<Circle>().First().Color = new Color(1);
            string pB = Path.Combine(outDir, "cmp-B.dwg"); WriteDoc(dB, pB, ACadVersion.AC1032);
            var rFull = Prod.Compare(pA, pB, geometryOnly: false);
            var rGeo = Prod.Compare(pA, pB, geometryOnly: true);
            Check(t, "비교: 전체 비교에서 색·선종류만 바꾼 3개가 '변경'", rFull is { } rf && rf.Counts.Changed == 3 && rf.Counts.Added == 0 && rf.Counts.Deleted == 0, rFull is null ? "열기 실패" : $"{Prod.Summ(rFull)} | {Prod.ChangeList(rFull)}");
            Check(t, "비교: GeometryOnly에서 모두 '동일'(변경 0)", rGeo is { } rg && rg.Counts.Changed == 0 && rg.Counts.Added == 0 && rg.Counts.Deleted == 0, rGeo is null ? "열기 실패" : Prod.Summ(rGeo));
        }

        t.L($"\n## 결과: 실패 {fail}개");
        Console.WriteLine($"SP-9 fail={fail}");
    }

    static string Try(Func<object> f) { try { f(); return "예외 없음"; } catch (Exception e) { return "예외 " + e.GetType().Name; } }
}
