using ACadSharp;
using ACadSharp.Entities;

/// <summary>한글이 코드 페이지가 있는 형식(AC1015·AC1018)에서 어떻게 되는지 (SP-4 일부와 겹치지만 쓰기 결과이므로 여기서 확인)</summary>
static class Step2b
{
    static bool Has(byte[] h, byte[] n) { for (int i = 0; i + n.Length <= h.Length; i++) { int j = 0; while (j < n.Length && h[i + j] == n[j]) j++; if (j == n.Length) return true; } return false; }
    public static void Run()
    {
        using var t = new Tee(U.Rep("step2b-korean-codepage.md"));
        t.L("# SP-1 2단계 보충: 한글 문자열 쓰기 시 코드 페이지");
        t.L("| 대상 판 | 쓰기 전 Header.CodePage | 지정한 CodePage | 재읽기 Header.CodePage | 한글 TEXT 원문 일치 | 재읽기 값 | 파일 속 한글 바이트 |");
        t.L("|---|---|---|---|---|---|---|");
        foreach (var v in new[] { ACadVersion.AC1015, ACadVersion.AC1018, ACadVersion.AC1021, ACadVersion.AC1032 })
            foreach (var cp in new[] { "(기본 그대로)", "ANSI_949", "ansi_949", "ANSI_1252", "ANSI_932", "UTF8" })
            {
                var d = Fixtures.Korean(v);
                string before = d.Header.CodePage;
                if (cp != "(기본 그대로)") d.Header.CodePage = cp;
                string orig = d.Entities.OfType<TextEntity>().First().Value;
                string p = U.Out("korean-cp", $"korean-{v}-{cp.Replace("(", "").Replace(")", "").Replace(" ", "")}.dwg");
                try { U.Write(d, p); } catch (Exception ex) { t.L($"| {v} | {before} | {cp} | 쓰기 예외 {ex.GetType().Name}: {ex.Message} | | | |"); continue; }
                var r = U.Read(p).Doc!;
                string val = r.Entities.OfType<TextEntity>().First().Value;
                var raw = File.ReadAllBytes(p);
                string enc = Has(raw, new byte[]{0xC7,0xD1,0xB1,0xDB}) ? "cp949 바이트" : Has(raw, new byte[]{0xED,0x95,0x9C,0xEA,0xB8,0x80}) ? "UTF-8 바이트" : Has(raw, new byte[]{0x3F,0x3F,0x20}) ? "'?' 치환" : "UTF-16 또는 확인불가";
                t.L($"| {v} | {before} | {cp} | {r.Header.CodePage} | {(val == orig ? "일치" : "불일치")} | {val} | {enc} |");
            }
    }
}
