using ACadSharp;
using ACadSharp.Entities;

static class Step2
{
    public static void Run()
    {
        using var t = new Tee(U.Rep("step2-roundtrip.md"));
        t.L("# SP-1 2단계: 읽기 -> 쓰기 -> 다시 읽기 비교 (허용 오차 1e-9)");
        t.L("원본 = 1단계가 쓴 AC1032 파일을 읽은 문서. 대상 판으로 `Header.Version`을 바꿔 쓰고 다시 읽어 비교.");
        t.L();
        string[] fxs = { "basic", "nested", "korean", "rich" };
        Table(t, "A. AC1032 원본 -> 각 판으로 쓰기", fxs, (fx, v) => (U.Out("fx", $"{fx}-AC1032.dwg"), v));
        Table(t, "B. 각 판 원본 -> 같은 판으로 쓰기(같은 판 왕복)", fxs, (fx, v) => (U.Out("fx", $"{fx}-{v}.dwg"), v));
    }

    static void Table(Tee t, string title, string[] fxs, Func<string, ACadVersion, (string src, ACadVersion target)> map)
    {
        t.L($"## {title}");
        t.L("| FX | 대상 판 | 쓰기 | 재읽기 | 객체 수 A->B | 종류/수 불일치 | 레이어 | 좌표 | 문자 | 블록 | 색 | 기타속성 | 핸들 | 핸들 집합 같음 | 블록 집합 차이 | 테이블 차이 | 최대 좌표 차 |");
        t.L("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
        var details = new List<string>();
        foreach (var fx in fxs)
            foreach (var v in U.AllVers)
            {
                var (src, target) = map(fx, v);
                var a = U.Read(src).Doc!;
                var sa = Snapshotter.Take(a);
                string outp = U.Out("roundtrip", $"{fx}-from-{Path.GetFileNameWithoutExtension(src).Split('-').Last()}-to-{target}.dwg");
                string wr = "OK";
                try { U.Write(a, outp, target); } catch (Exception ex) { wr = "예외 " + ex.GetType().Name + ": " + ex.Message; }
                if (wr != "OK") { t.L($"| {fx} | {target} | {wr} | - | - | - | - | - | - | - | - | - | - | - | - | - | - |"); continue; }
                var rb = U.Read(outp);
                if (rb.Doc == null) { t.L($"| {fx} | {target} | OK | 실패: {rb.Error} | | | | | | | | | | | | | |"); continue; }
                var sb = Snapshotter.Take(rb.Doc);
                var r = Cmp.Compare(sa, sb);
                t.L($"| {fx} | {target} | OK | {rb.Doc.Header.Version} | {r.EntitiesA}->{r.EntitiesB} | {r.KindDiff} | {r.LayerDiff} | {r.CoordDiff} | {r.TextDiff} | {r.BlockDiff} | {r.ColorDiff} | {r.OtherPropDiff} | {r.HandleDiff} | {r.HandleSetEqual} | {r.BlockSetDiff} | {r.TableDiff} | {r.MaxCoordDelta:E1} |");
                if (r.Notes.Count > 0 || r.Agg.Count > 0 || rb.Notifs.Count > 0)
                {
                    details.Add($"### {fx} -> {target} ({Path.GetFileName(src)}) 알림 {rb.Notifs.Count}건");
                    foreach (var n in rb.Notifs.Take(5)) details.Add($"- 읽기 알림: {n}");
                    foreach (var n in r.Notes.Take(25)) details.Add($"- {n}");
                    foreach (var (k, v2) in r.Agg) details.Add($"- [집계] {k}: {v2.n}건 (예 {v2.ex.Replace("\n", "\\n")})");
                }
            }
        t.L();
        t.L($"### {title} 상세");
        foreach (var d in details) t.L(d);
        t.L();
    }
}
