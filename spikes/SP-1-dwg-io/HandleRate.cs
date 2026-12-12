using ACadSharp;

/// <summary>SP-2 3·4단계 판정 도구: 두 DWG(원본 A, ZWCAD 등에서 고쳐 저장한 B)의 핸들 대응률.</summary>
static class HandleRate
{
    public static void Run(string pa, string pb)
    {
        var ra = U.Read(pa); var rb = U.Read(pb);
        if (ra.Doc == null || rb.Doc == null) { Console.WriteLine($"읽기 실패: A={ra.Error} B={rb.Error}"); return; }
        var sa = Snapshotter.Take(ra.Doc); var sb = Snapshotter.Take(rb.Doc);
        // 치수 익명 블록(*D...) 안 객체는 대응 계산에서 제외(치수 객체 자체로 판단)
        var A = sa.Entities.Where(e => !e.Owner.StartsWith("*D") && !e.Owner.StartsWith("*Paper_Space")).ToList();
        var B = sb.Entities.Where(e => !e.Owner.StartsWith("*D") && !e.Owner.StartsWith("*Paper_Space")).ToList();
        var bByHandle = B.GroupBy(e => e.Handle).ToDictionary(g => g.Key, g => g.First());
        var aHandles = A.Select(e => e.Handle).ToHashSet();
        int sameSame = 0, sameChanged = 0, typeMismatch = 0, reassigned = 0, gone = 0;
        var changedKeys = new Dictionary<string, int>();
        var changedList = new List<string>();
        var unmatchedB = B.Where(e => !aHandles.Contains(e.Handle)).ToList();
        var usedB = new HashSet<EntRec>();
        foreach (var a in A)
        {
            if (bByHandle.TryGetValue(a.Handle, out var b))
            {
                if (a.Type != b.Type) { typeMismatch++; continue; }
                var diffKeys = DiffKeys(a, b);
                if (diffKeys.Count == 0) sameSame++;
                else
                {
                    sameChanged++;
                    foreach (var k in diffKeys) { var kk = System.Text.RegularExpressions.Regex.Replace(k, @"\[\d+\]", "[n]"); changedKeys[$"{a.Type}.{kk}"] = changedKeys.GetValueOrDefault($"{a.Type}.{kk}") + 1; }
                    changedList.Add($"{a.Type}@{a.Handle:X} 달라진 속성: {string.Join(", ", diffKeys.Take(4))}");
                }
            }
            else
            {
                var m = unmatchedB.FirstOrDefault(x => !usedB.Contains(x) && x.Type == a.Type && DiffKeys(a, x).Count == 0);
                if (m != null) { reassigned++; usedB.Add(m); }
                else gone++;
            }
        }
        int added = unmatchedB.Count(x => !usedB.Contains(x));
        Console.WriteLine($"A: {Path.GetFileName(pa)} (판 {ra.Doc.Header.Version}, 객체 {A.Count}), B: {Path.GetFileName(pb)} (판 {rb.Doc.Header.Version}, 객체 {B.Count})");
        Console.WriteLine($"1) 핸들 같고 속성도 같음(손대지 않음, 핸들 유지) : {sameSame}");
        Console.WriteLine($"2) 핸들 같고 속성이 달라짐(이동·수정, 핸들 유지)  : {sameChanged}");
        Console.WriteLine($"3) 핸들은 같은데 종류가 다름                      : {typeMismatch}");
        Console.WriteLine($"4) 핸들이 사라졌고 속성이 같은 객체가 B에 새 핸들로 있음(핸들 재부여 의심): {reassigned}");
        Console.WriteLine($"5) A에만 있음(삭제 또는 핸들 재부여+속성 변경)     : {gone}");
        Console.WriteLine($"6) B에만 있음(추가)                              : {added}");
        int denom = sameSame + reassigned;
        Console.WriteLine($"손대지 않은 객체의 핸들 유지율 = 1) / (1) + 4)) = {(denom == 0 ? "n/a" : $"{100.0 * sameSame / denom:0.0}% ({sameSame}/{denom})")}");
        int keptHandles = sameSame + sameChanged;
        Console.WriteLine($"A 객체 중 핸들이 B에 그대로 있는 비율 = (1)+2)) / A 전체 = {(A.Count == 0 ? "n/a" : $"{100.0 * keptHandles / A.Count:0.0}% ({keptHandles}/{A.Count})")}");
        Console.WriteLine("-- 2) 속성이 달라진 객체 (이동·수정한 것이어야 함) --");
        foreach (var l in changedList.Take(30)) Console.WriteLine("   " + l);
        Console.WriteLine("-- 달라진 속성 이름별 개수 --");
        foreach (var (k, v) in changedKeys.OrderByDescending(x => x.Value).Take(25)) Console.WriteLine($"   {k}: {v}");
        Console.WriteLine($"HANDSEED: A={ra.Doc.Header.HandleSeed:X}, B={rb.Doc.Header.HandleSeed:X}; B 최대 핸들={B.Max(e => e.Handle):X}");
    }

    static List<string> DiffKeys(EntRec a, EntRec b)
    {
        var l = new List<string>();
        foreach (var key in a.Props.Keys.Union(b.Props.Keys))
        {
            a.Props.TryGetValue(key, out var x); b.Props.TryGetValue(key, out var y);
            if (!Cmp.EqVal(x, y, out _)) l.Add(key);
        }
        return l;
    }
}
