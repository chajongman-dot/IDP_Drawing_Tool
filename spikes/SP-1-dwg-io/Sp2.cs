using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Objects;
using ACadSharp.Tables;
using CSMath;

static class Sp2
{
    // 문서 안 모든 CadObject 핸들 (엔티티, 블록 레코드, 테이블 항목, 사전/객체)
    static Dictionary<string, ulong> AllHandles(CadDocument d)
    {
        var m = new Dictionary<string, ulong>();
        foreach (var br in d.BlockRecords)
        {
            m[$"BLOCKREC:{br.Name}"] = br.Handle;
            int i = 0;
            foreach (var e in br.Entities) m[$"ENT:{br.Name}#{i++}:{e.ObjectName}"] = e.Handle;
        }
        foreach (var l in d.Layers) m[$"LAYER:{l.Name}"] = l.Handle;
        foreach (var l in d.TextStyles) m[$"TSTYLE:{l.Name}"] = l.Handle;
        foreach (var l in d.DimensionStyles) m[$"DSTYLE:{l.Name}"] = l.Handle;
        foreach (var l in d.LineTypes) m[$"LTYPE:{l.Name}"] = l.Handle;
        foreach (var l in d.Layouts) m[$"LAYOUT:{l.Name}"] = l.Handle;
        return m;
    }

    static (int total, int diff, int missing, int extra) Cmp2(Dictionary<string, ulong> a, Dictionary<string, ulong> b, List<string>? ex = null)
    {
        int diff = 0, miss = 0;
        foreach (var (k, v) in a)
        {
            if (!b.TryGetValue(k, out var w)) { miss++; ex?.Add($"없음 {k}"); continue; }
            if (v != w) { diff++; if (ex != null && ex.Count < 10) ex.Add($"{k}: {v:X} -> {w:X}"); }
        }
        return (a.Count, diff, miss, b.Keys.Except(a.Keys).Count());
    }

    public static void Run()
    {
        using var t = new Tee(U.Rep("sp2-handles.md"));
        t.L("# SP-2 핸들 실험 (ACadSharp 3.8.67, 가상 도면)");

        // ---------- 1단계 ----------
        t.L("\n## 1단계: 핸들 왕복");
        t.L("- 모든 객체 핸들 = 블록 레코드 + 블록 안 엔티티(순서대로) + 레이어·문자 스타일·치수 스타일·선종류·레이아웃. 키는 `종류:이름/순번`.");
        t.L("| 경로 | FX | 판 | 비교 객체 수 | 핸들 불일치 | 없어짐 | 새로 생김 | 예시 |");
        t.L("|---|---|---|---|---|---|---|---|");
        foreach (var (fx, f) in new (string, Func<ACadVersion, CadDocument>)[] { ("basic", v => Fixtures.Basic(v)), ("nested", v => Fixtures.Nested(v)) })
            foreach (var v in U.AllVers)
            {
                // (a) 메모리 생성 -> 쓰기 -> 읽기 : 메모리 핸들과 파일 핸들
                var mem = f(v);
                var h0 = AllHandles(mem);
                string p1 = U.Out("sp2", $"{fx}-{v}-mem.dwg");
                U.Write(mem, p1);
                var h0after = AllHandles(mem);                           // 쓰기가 메모리 문서의 핸들을 바꾸는지
                var r1 = U.Read(p1).Doc!;
                var h1 = AllHandles(r1);
                var ex = new List<string>();
                var c1 = Cmp2(h0, h1, ex);
                t.L($"| (a) 메모리 생성 -> 쓰기 -> 읽기 | {fx} | {v} | {c1.total} | {c1.diff} | {c1.missing} | {c1.extra} | {string.Join("; ", ex.Take(3))} |");
                var cw = Cmp2(h0, h0after);
                t.L($"| (a') 쓰기 전후 메모리 문서의 핸들 | {fx} | {v} | {cw.total} | {cw.diff} | {cw.missing} | {cw.extra} | |");
                // (b) 읽은 문서 -> 쓰기 -> 읽기 (같은 판)
                string p2 = U.Out("sp2", $"{fx}-{v}-rw.dwg");
                U.Write(r1, p2);
                var r2 = U.Read(p2).Doc!;
                var ex2 = new List<string>();
                var c2 = Cmp2(h1, AllHandles(r2), ex2);
                t.L($"| (b) 읽기 -> 쓰기 -> 읽기 | {fx} | {v} | {c2.total} | {c2.diff} | {c2.missing} | {c2.extra} | {string.Join("; ", ex2.Take(3))} |");
                // (c) 읽은 문서(AC1032) -> 다른 판으로 쓰기 -> 읽기
                if (v == ACadVersion.AC1032)
                    foreach (var tv in U.AllVers.Where(x => x != v))
                    {
                        var src = U.Read(p1).Doc!;
                        string p3 = U.Out("sp2", $"{fx}-AC1032-to-{tv}.dwg");
                        U.Write(src, p3, tv);
                        var r3 = U.Read(p3).Doc!;
                        var ex3 = new List<string>();
                        var c3 = Cmp2(h1, AllHandles(r3), ex3);
                        t.L($"| (c) AC1032 읽기 -> {tv}로 쓰기 -> 읽기 | {fx} | {tv} | {c3.total} | {c3.diff} | {c3.missing} | {c3.extra} | {string.Join("; ", ex3.Take(3))} |");
                    }
            }

        // ---------- 2단계 ----------
        t.L("\n## 2단계: 새 객체 핸들");
        string srcPath = U.Out("sp2", "basic-AC1032-mem.dwg");
        var doc = U.Read(srcPath).Doc!;
        var all0 = AllHandles(doc).Values.ToHashSet();
        ulong maxH = all0.Max();
        t.L($"- 읽은 문서(basic-AC1032): HandleSeed(헤더)={doc.Header.HandleSeed:X}, 기존 객체 핸들 최대={maxH:X}, 기존 핸들 수={all0.Count}");
        var line = new Line { StartPoint = new XYZ(1, 1, 0), EndPoint = new XYZ(2, 2, 0) };
        t.L($"- `new Line()` 직후 Handle={line.Handle:X} (문서에 넣기 전)");
        doc.Entities.Add(line);
        t.L($"- `doc.Entities.Add(line)` 직후 Handle={line.Handle:X}, 헤더 HandleSeed={doc.Header.HandleSeed:X}");
        var src1 = doc.Entities.OfType<Circle>().First();
        var copy = (Circle)src1.Clone();
        t.L($"- `circle.Clone()` 직후 Handle={copy.Handle:X} (원본 {src1.Handle:X})");
        copy.Center = new XYZ(copy.Center.X + 10, copy.Center.Y, 0);
        doc.Entities.Add(copy);
        t.L($"- 복제본을 문서에 넣은 뒤 Handle={copy.Handle:X}, HandleSeed={doc.Header.HandleSeed:X}");
        // 속성 있는 INSERT 복사 (nested)
        var nd = U.Read(U.Out("sp2", "nested-AC1032-mem.dwg")).Doc!;
        var ins = nd.Entities.OfType<Insert>().First();
        var attrHandlesBefore = ins.Attributes.Select(a => a.Handle).ToList();
        var insCopy = (Insert)ins.Clone();
        t.L($"- INSERT(속성 {ins.Attributes.Count()}개) 복제 직후: 복제본 Handle={insCopy.Handle:X}, 속성 Handle={string.Join(",", insCopy.Attributes.Select(a => a.Handle.ToString("X")))} (원본 속성 {string.Join(",", attrHandlesBefore.Select(h => h.ToString("X")))})");
        nd.Entities.Add(insCopy);
        t.L($"- 복제 INSERT를 문서에 넣은 뒤: Handle={insCopy.Handle:X}, 속성 Handle={string.Join(",", insCopy.Attributes.Select(a => a.Handle.ToString("X")))}, HandleSeed={nd.Header.HandleSeed:X}");

        // 삭제 후 추가: 핸들 재사용?
        var victim = doc.Entities.OfType<Line>().First();
        ulong vh = victim.Handle;
        doc.Entities.Remove(victim);
        var line2 = new Line { StartPoint = new XYZ(3, 3, 0), EndPoint = new XYZ(4, 4, 0) };
        doc.Entities.Add(line2);
        t.L($"- 삭제한 객체 핸들 {vh:X}, 삭제 뒤 새로 추가한 객체 핸들 {line2.Handle:X} (재사용 {(line2.Handle == vh ? "함" : "안 함")})");
        // 대량 추가: 충돌 검사
        var newOnes = new List<Entity>();
        for (int i = 0; i < 2000; i++) { var l = new Line { StartPoint = new XYZ(i, 0, 0), EndPoint = new XYZ(i, 1, 0) }; doc.Entities.Add(l); newOnes.Add(l); }
        var after = AllHandles(doc);
        int dup = after.Count - after.Values.Distinct().Count();
        t.L($"- 2000개 추가 후 문서 전체 핸들 {after.Count}개 중 중복 {dup}개, 새 핸들 범위 {newOnes.Min(x => x.Handle):X}~{newOnes.Max(x => x.Handle):X}, 기존 최대 {maxH:X}, 새 핸들이 기존 최대보다 큰가: {newOnes.All(x => x.Handle > maxH)}, HandleSeed={doc.Header.HandleSeed:X}");

        // 쓰기 후
        var expect = newOnes.Select(x => x.Handle).Concat(new[] { line.Handle, copy.Handle, line2.Handle }).ToList();
        var seedBefore = doc.Header.HandleSeed;
        string pw = U.Out("sp2", "basic-added.dwg");
        U.Write(doc, pw);
        var rr = U.Read(pw).Doc!;
        var rrAll = AllHandles(rr).Values.ToHashSet();
        t.L($"- 쓰기 후 메모리 HandleSeed={doc.Header.HandleSeed:X} (쓰기 전 {seedBefore:X}); 다시 읽은 문서 HandleSeed={rr.Header.HandleSeed:X}");
        t.L($"- Core가 알던(= 추가 직후 ACadSharp가 부여한) 핸들 {expect.Count}개 중 다시 읽은 파일에 같은 핸들로 존재: {expect.Count(h => rrAll.Contains(h))}개");
        var rrNewLines = rr.Entities.OfType<Line>().Where(l => expect.Contains(l.Handle)).Count();
        t.L($"- 다시 읽은 문서에서 같은 핸들을 가진 LINE: {rrNewLines}개");
        // 삭제한 핸들은 파일에 없는가
        t.L($"- 삭제한 핸들 {vh:X}가 다시 읽은 파일에 있는가: {rrAll.Contains(vh)}");

        // Handle 직접 지정 가능성
        var hp = typeof(CadObject).GetProperty("Handle")!;
        t.L($"- `CadObject.Handle` 쓰기: {(hp.SetMethod!.IsPublic ? "공개 setter" : "공개 setter 없음(internal)")} -> Core가 지정한 핸들을 ACadSharp에 직접 넣는 공개 방법은 없음. 리플렉션으로 넣는 것은 제품에 쓰지 않음.");

        // RestoreHandles 효과
        var rd = U.Read(U.Out("sp2", "nested-AC1032-mem.dwg")).Doc!;
        var rh0 = AllHandles(rd);
        try { rd.RestoreHandles(); } catch (Exception ex) { t.L($"- RestoreHandles 예외: {ex.GetType().Name}: {ex.Message}"); }
        var rh1 = AllHandles(rd);
        var crh = Cmp2(rh0, rh1);
        t.L($"- `CadDocument.RestoreHandles()` 호출 전후(읽은 nested 문서): 비교 {crh.total}개 중 핸들 변경 {crh.diff}개");

        // 충돌 시험: HANDSEED가 실제 최대 핸들보다 낮은 파일(손상·조작·타 프로그램 저장본 가정). 시험용으로만 리플렉션 사용.
        var cd = U.Read(U.Out("sp2", "basic-AC1032-mem.dwg")).Doc!;
        var hsProp = typeof(ACadSharp.Header.CadHeader).GetProperty("HandleSeed")!;
        var hsExisting = AllHandles(cd).Values.ToHashSet();
        ulong realMax = hsExisting.Max();
        hsProp.SetMethod!.Invoke(cd.Header, new object[] { (ulong)0x10 });
        var lowL = new Line { StartPoint = new XYZ(0, 0, 0), EndPoint = new XYZ(1, 1, 0) };
        string lowRes;
        try
        {
            cd.Entities.Add(lowL);
            lowRes = $"새 객체 Handle={lowL.Handle:X}, 기존 핸들과 겹침={hsExisting.Contains(lowL.Handle)}, 이후 HandleSeed={cd.Header.HandleSeed:X}";
        }
        catch (Exception ex) { lowRes = $"예외 {ex.GetType().Name}: {ex.Message}"; }
        t.L($"- [충돌 시험] HANDSEED를 0x10(실제 최대 {realMax:X})으로 낮추고 객체 추가: {lowRes}");
        // 같은 시험을 여러 개
        try
        {
            var more = new List<Line>();
            for (int i = 0; i < 300; i++) { var l = new Line { StartPoint = new XYZ(i, 0, 0), EndPoint = new XYZ(i, 1, 0) }; cd.Entities.Add(l); more.Add(l); }
            int clash = more.Count(l => hsExisting.Contains(l.Handle));
            t.L($"  - 300개 더 추가: 기존 핸들과 겹친 새 객체 {clash}개, 새 객체끼리 중복 {more.Count - more.Select(l => l.Handle).Distinct().Count()}개");
        }
        catch (Exception ex) { t.L($"  - 더 추가 중 예외 {ex.GetType().Name}: {ex.Message}"); }
        // 재시도 방식 시험 (1): 같은 객체로 다시 Add / (2): 실패한 객체가 문서에 남았는지 보고, 새 객체로 다시 Add
        {
            var cd2 = U.Read(U.Out("sp2", "basic-AC1032-mem.dwg")).Doc!;
            hsProp.SetMethod!.Invoke(cd2.Header, new object[] { (ulong)0x10 });
            int before = cd2.Entities.Count();
            var probe = new Line { StartPoint = new XYZ(0, 0, 0), EndPoint = new XYZ(1, 1, 0) };
            try { cd2.Entities.Add(probe); } catch (ArgumentException) { }
            t.L($"- [실패한 Add의 뒤처리] 충돌로 Add가 예외를 던진 뒤: 모형 공간 객체 수 {before} -> {cd2.Entities.Count()}, 해당 객체가 문서 컬렉션에 들어 있는가={cd2.Entities.Contains(probe)}, 그 객체 Handle={probe.Handle:X}, Document 연결={(probe.Document != null)}");
        }
        {
            var cd2 = U.Read(U.Out("sp2", "basic-AC1032-mem.dwg")).Doc!;
            var ex2 = AllHandles(cd2).Values.ToHashSet();
            hsProp.SetMethod!.Invoke(cd2.Header, new object[] { (ulong)0x10 });
            int modelBefore = cd2.Entities.Count(), retries = 0; string removeErr = "";
            var added = new List<Line>();
            for (int i = 0; i < 300; i++)
            {
                for (int tries = 0; tries < 1000; tries++)
                {
                    var l = new Line { StartPoint = new XYZ(i, 0, 0), EndPoint = new XYZ(i, 1, 0) };
                    try { cd2.Entities.Add(l); added.Add(l); break; }
                    catch (ArgumentException) { retries++; try { cd2.Entities.Remove(l); } catch (Exception rex) { removeErr = rex.GetType().Name; } }
                }
            }
            var all2 = AllHandles(cd2);
            string wp = U.Out("sp2", "basic-lowseed-retry.dwg");
            string res;
            try { U.Write(cd2, wp); var rr2 = U.Read(wp).Doc!; res = $"쓰기·읽기 후 모형 공간 객체 {rr2.Entities.Count()}개, 읽은 HandleSeed={rr2.Header.HandleSeed:X}"; }
            catch (Exception ex) { res = $"쓰기 예외 {ex.GetType().Name}: {ex.Message}"; }
            t.L($"- [재시도 시험: 실패한 객체를 Remove하고 새 객체로 다시 Add] HANDSEED 0x10에서 300개 추가: 성공 {added.Count}개, 재시도 {retries}회, 실패 객체 Remove 중 예외={(removeErr == "" ? "없음" : removeErr)}, 모형 공간 객체 수 {modelBefore} -> {cd2.Entities.Count()} (기대 {modelBefore + 300}), 전체 핸들 중복 {all2.Count - all2.Values.Distinct().Count()}개, 기존 핸들과 겹친 새 객체 {added.Count(l => ex2.Contains(l.Handle))}개, {res}");
        }
        // nested 문서 중복 검사
        var dupN = AllHandles(nd);
        t.L($"- nested 문서에 복제 INSERT 추가 후 전체 핸들 {dupN.Count}개 중 중복 {dupN.Count - dupN.Values.Distinct().Count()}개");
    }
}
