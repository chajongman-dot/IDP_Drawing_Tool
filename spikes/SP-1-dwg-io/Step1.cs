using ACadSharp;
using ACadSharp.Entities;

static class Step1
{
    public static void Run()
    {
        using var t = new Tee(U.Rep("step1-read.md"));
        t.L("# SP-1 1단계: 판별 읽기 (ACadSharp 3.8.67, 가상 도면 직접 생성)");
        var fxs = new (string name, Func<ACadVersion, CadDocument> f)[]
        {
            ("basic", v => Fixtures.Basic(v)), ("nested", v => Fixtures.Nested(v)), ("korean", v => Fixtures.Korean(v)), ("rich", v => Fixtures.Rich(v)),
        };
        t.L("| 파일 | 크기(B) | 쓰기 | 읽기 판 | 읽기 ms | 읽기 예외 | 알림 수(Warning/Error/기타) | 전체 객체 수(모든 블록) | UnknownEntity | 객체 종류별(전체 블록) |");
        t.L("|---|---|---|---|---|---|---|---|---|---|");
        foreach (var (name, f) in fxs)
            foreach (var v in U.AllVers)
            {
                string p = U.Out("fx", $"{name}-{v}.dwg");
                string wr = "OK";
                try { U.Write(f(v), p); } catch (Exception ex) { wr = "예외 " + ex.GetType().Name + ": " + ex.Message; }
                if (!File.Exists(p)) { t.L($"| {name}-{v}.dwg | - | {wr} | - | - | - | - | - | - | - |"); continue; }
                var r = U.Read(p);
                string kinds = "-"; int total = 0, unk = 0;
                if (r.Doc != null)
                {
                    var kc = U.KindCounts(r.Doc);
                    total = kc.Values.Sum(); unk = kc.Where(k => k.Key.StartsWith("UNKNOWN", StringComparison.OrdinalIgnoreCase)).Sum(k => k.Value);
                    kinds = string.Join(", ", kc.Select(k => $"{k.Key} {k.Value}"));
                }
                int w = r.Notifs.Count(n => n.StartsWith("Warning")), e = r.Notifs.Count(n => n.StartsWith("Error")), o = r.Notifs.Count - w - e;
                t.L($"| {name}-{v}.dwg | {new FileInfo(p).Length} | {wr} | {r.Doc?.Header.Version} | {r.Ms} | {r.Error ?? "없음"} | {w}/{e}/{o} | {total} | {unk} | {kinds} |");
                foreach (var n in r.Notifs.Take(8)) t.L($"|  | | | | | | | | | 알림: {n.Replace("|", "/")} |");
            }
        // AC-8 12종 확인 (basic, AC1032 읽은 문서 기준)
        t.L();
        t.L("## AC-8 객체 12종이 읽은 모델에 들어왔는가 (basic-AC1032.dwg 읽기)");
        var rd = U.Read(U.Out("fx", "basic-AC1032.dwg")).Doc!;
        var ks = U.KindCounts(rd, modelOnly: true);
        foreach (var (label, key) in new[] { ("LINE","LINE"),("CIRCLE","CIRCLE"),("ARC","ARC"),("LWPOLYLINE","LWPOLYLINE"),("POLYLINE(2D)","POLYLINE"),("ELLIPSE","ELLIPSE"),("SPLINE","SPLINE"),("TEXT","TEXT"),("MTEXT","MTEXT"),("INSERT","INSERT"),("HATCH","HATCH"),("DIMENSION","DIMENSION") })
        {
            var alt = ks.Where(k => k.Key.StartsWith(key)).Sum(k => k.Value);
            t.L($"- {label}: 모형 공간 {alt}개 (ObjectName 키 `{string.Join("/", ks.Keys.Where(k => k.StartsWith(key)))}`)");
        }
        t.L("- 모형 공간 전체 종류: " + string.Join(", ", ks.Select(k => $"{k.Key} {k.Value}")));
    }
}
