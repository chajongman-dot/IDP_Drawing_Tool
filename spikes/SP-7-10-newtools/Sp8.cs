using System.Globalization;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using CSMath;

/// <summary>architecture 5.4.1 ArcGeometry.FromThreePoints 를 문서 그대로 옮긴 스파이크 구현.</summary>
static class ArcGeo
{
    public const double TwoPi = 2 * Math.PI;
    public readonly record struct Arc3(double Cx, double Cy, double R, double Start, double End);

    public static double Norm(double a)
    {
        a %= TwoPi;
        if (a < 0) a += TwoPi;
        return a;
    }

    public static Arc3? FromThreePoints((double X, double Y) A, (double X, double Y) B, (double X, double Y) C,
        double collinearTol = 0.001, double maxRadius = 1e9)
    {
        // 1) A를 원점으로
        double bx = B.X - A.X, by = B.Y - A.Y, cx = C.X - A.X, cy = C.Y - A.Y;
        if (!new[] { bx, by, cx, cy }.All(double.IsFinite)) return null;
        double lb = Math.Sqrt(bx * bx + by * by), lc = Math.Sqrt(cx * cx + cy * cy), lbc = Math.Sqrt((cx - bx) * (cx - bx) + (cy - by) * (cy - by));
        // 2) 퇴화
        if (lb <= collinearTol || lc <= collinearTol || lbc <= collinearTol) return null;
        double cross = bx * cy - by * cx;
        if (Math.Abs(cross) / lb <= collinearTol) return null;
        // 3) 외심
        double d = 2 * cross;
        double b2 = bx * bx + by * by, c2 = cx * cx + cy * cy;
        double ux = (cy * b2 - by * c2) / d;
        double uy = (bx * c2 - cx * b2) / d;
        double r = Math.Sqrt(ux * ux + uy * uy);
        if (!double.IsFinite(r) || r > maxRadius) return null;
        // 4) 각도
        double aA = Norm(Math.Atan2(-uy, -ux));
        double aC = Norm(Math.Atan2(cy - uy, cx - ux));
        bool ccw = cross > 0;
        return ccw ? new Arc3(A.X + ux, A.Y + uy, r, aA, aC) : new Arc3(A.X + ux, A.Y + uy, r, aC, aA);
    }

    /// <summary>Core EntityShapes.ArcSweep 와 같은 규칙: 끝각-시작각을 [0,2π)로, 0이면 2π(전체 원).</summary>
    public static double Sweep(double start, double end) { var d = Norm(end - start); return d == 0 ? TwoPi : d; }

    /// <summary>Core ArcPrim.ContainsAngle 규칙.</summary>
    public static bool Contains(double start, double sweep, double ang)
    {
        if (sweep >= TwoPi - 1e-12) return true;
        var d = Norm(ang - start);
        return d <= sweep + 1e-12 || d >= TwoPi - 1e-12;
    }

    public static (double X, double Y) At(Arc3 a, double ang) => (a.Cx + a.R * Math.Cos(ang), a.Cy + a.R * Math.Sin(ang));
}

static class Sp8
{
    record Case(string Id, string Name, (double X, double Y) A, (double X, double Y) B, (double X, double Y) C, bool ExpectNull, double ExpectSweepDeg);

    static double Ulp(double v) => Math.BitIncrement(Math.Abs(v)) - Math.Abs(v);
    static double Dist((double X, double Y) p, (double X, double Y) q) => Math.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y));

    static List<Case> Cases()
    {
        var l = new List<Case>
        {
            new("1", "반시계 180도 (10,0)(0,10)(-10,0)", (10, 0), (0, 10), (-10, 0), false, 180),
            new("2", "시계 입력 (-10,0)(0,10)(10,0)", (-10, 0), (0, 10), (10, 0), false, 180),
            new("3", "270도 (10,0)(0,-10)(0,10)", (10, 0), (0, -10), (0, 10), false, 270),
            // 350도에 가까운 호: 원 위 각도 0, 175, 350
            new("4", "350도 근접", (10, 0), (10 * Math.Cos(Math.PI * 175 / 180), 10 * Math.Sin(Math.PI * 175 / 180)), (10 * Math.Cos(Math.PI * 350 / 180), 10 * Math.Sin(Math.PI * 350 / 180)), false, 350),
        };
        foreach (var off in new[] { 1e6, 1e9 })
            l.Add(new($"5-{off:0e0}", $"먼 좌표 이동 {off:0e0} (사례 ③ 이동)", (10 + off, off), (off, -10 + off), (off, 10 + off), false, 270));
        l.Add(new("6a", "아주 작은 호 반지름 0.01 (90도)", (0.01, 0), (0.01 * Math.Cos(Math.PI / 4), 0.01 * Math.Sin(Math.PI / 4)), (0, 0.01), false, 90));
        l.Add(new("6b", "큰 반지름 1e8 (90도)", (1e8, 0), (1e8 * Math.Cos(Math.PI / 4), 1e8 * Math.Sin(Math.PI / 4)), (0, 1e8), false, 90));
        l.Add(new("7a", "한 직선 (0,0)(5,0)(10,0)", (0, 0), (5, 0), (10, 0), true, 0));
        l.Add(new("7b", "점 겹침 A=B", (1, 1), (1, 1), (5, 5), true, 0));
        l.Add(new("7c", "점 겹침 A=C", (1, 1), (5, 5), (1, 1), true, 0));
        l.Add(new("7d", "반지름 > 1e9 (거의 직선)", (0, 0), (5e8, 1), (1e9, 0), true, 0));
        l.Add(new("7e", "직선과의 거리 0.0005 (<=0.001)", (0, 0), (5, 0.0005), (10, 0), true, 0));
        l.Add(new("7f", "직선과의 거리 0.01 (유효, 큰 반지름)", (0, 0), (5, 0.01), (10, 0), false, double.NaN));
        l.Add(new("7g", "NaN 입력", (0, 0), (double.NaN, 1), (10, 0), true, 0));
        return l;
    }

    public static void Run()
    {
        using var t = new Tee(U.Rep("sp8-arc.md"));
        t.L("# SP-8 실행 로그: ARC 표현 (3점 → 호, 왕복)");
        t.L($"- 실행: {DateTime.Now:yyyy-MM-dd HH:mm}, ACadSharp 3.8.67, .NET {Environment.Version}");
        int fail = 0;
        var outDir = U.Out("sp8", "x"); outDir = Path.GetDirectoryName(outDir)!;

        // 1) 3점 → 호, 검증
        t.L("\n## 1. FromThreePoints 검증 (기대: 세 점이 중심에서 r±1e-9·r, 경유점이 호 안, 시계·반시계 입력이 같은 호)");
        t.L("| 사례 | 결과 | r | 중심 | 시작각(도) | 끝각(도) | 호 길이(도) | max|dist-r|/r | ulp 허용(4·ulp(좌표)/r) | 판정 |");
        t.L("|---|---|---|---|---|---|---|---|---|---|");
        var good = new List<(Case C, ArcGeo.Arc3 G)>();
        foreach (var c in Cases())
        {
            var g = ArcGeo.FromThreePoints(c.A, c.B, c.C);
            if (c.ExpectNull)
            {
                bool ok = g is null; if (!ok) fail++;
                t.L($"| {c.Id} {c.Name} | {(g is null ? "null" : "값 있음")} | - | - | - | - | - | - | - | {(ok ? "통과(null)" : "실패(null이어야 함)")} |");
                continue;
            }
            if (g is null) { fail++; t.L($"| {c.Id} {c.Name} | null | | | | | | | | 실패(값이 있어야 함) |"); continue; }
            var a = g.Value;
            double maxRel = new[] { c.A, c.B, c.C }.Max(p => Math.Abs(Dist(p, (a.Cx, a.Cy)) - a.R) / a.R);
            double coordMax = new[] { Math.Abs(c.A.X), Math.Abs(c.A.Y), Math.Abs(c.B.X), Math.Abs(c.B.Y), Math.Abs(c.C.X), Math.Abs(c.C.Y) }.Max();
            double ulpRel = 4 * Ulp(coordMax) / a.R;
            double sweep = ArcGeo.Sweep(a.Start, a.End);
            double angB = ArcGeo.Norm(Math.Atan2(c.B.Y - a.Cy, c.B.X - a.Cx));
            bool bIn = ArcGeo.Contains(a.Start, sweep, angB);
            // 시계·반시계 같은 호 (A,C 교환)
            var g2 = ArcGeo.FromThreePoints(c.C, c.B, c.A);
            bool same = g2 is { } b2 && Math.Abs(b2.Cx - a.Cx) <= 1e-6 * a.R + 4 * Ulp(coordMax) && Math.Abs(b2.R - a.R) <= 1e-9 * a.R + 4 * Ulp(coordMax)
                && Math.Abs(ArcGeo.Norm(b2.Start - a.Start + Math.PI) - Math.PI) < 1e-9 + 4 * Ulp(coordMax) / a.R && Math.Abs(ArcGeo.Norm(b2.End - a.End + Math.PI) - Math.PI) < 1e-9 + 4 * Ulp(coordMax) / a.R;
            bool dOk = maxRel <= Math.Max(1e-9, ulpRel);
            bool sweepOk = double.IsNaN(c.ExpectSweepDeg) || Math.Abs(sweep * 180 / Math.PI - c.ExpectSweepDeg) < 1e-6 + 1e-3 * ulpRel;
            bool pass = dOk && bIn && same && sweepOk;
            if (!pass) fail++;
            t.L($"| {c.Id} {c.Name} | 값 | {a.R:G6} | ({a.Cx:G9}, {a.Cy:G9}) | {a.Start * 180 / Math.PI:F6} | {a.End * 180 / Math.PI:F6} | {sweep * 180 / Math.PI:F6} | {maxRel:E2} | {ulpRel:E2} | {(pass ? "통과" : $"실패(dist={dOk}, 경유점={bIn}, 같은호={same}, 호길이={sweepOk})")} |");
            good.Add((c, a));
        }

        // 2) ACadSharp Arc 쓰기 → 저장 → 재읽기
        t.L("\n## 2. ACadSharp Arc 저장 왕복 (각도 단위 라디안, 끝<시작 값 포함)");
        var versions = new[] { ACadVersion.AC1032, ACadVersion.AC1027, ACadVersion.AC1024, ACadVersion.AC1021, ACadVersion.AC1018, ACadVersion.AC1015 };
        t.L("| 버전 | 사례 | 쓴 (시작,끝) | 읽은 (시작,끝) | 중심·반지름 최대 오차 | 각도 오차(rad) | 3점 복원 오차/r | 판정 |");
        t.L("|---|---|---|---|---|---|---|---|");
        foreach (var v in versions)
        {
            var doc = new CadDocument { };
            doc.Header.Version = v;
            var map = new List<(Case C, ArcGeo.Arc3 G, Arc Obj)>();
            foreach (var (c, g) in good)
            {
                var arc = new Arc { Center = new XYZ(g.Cx, g.Cy, 0), Radius = g.R, StartAngle = g.Start, EndAngle = g.End };
                doc.Entities.Add(arc);
                map.Add((c, g, arc));
            }
            string path = Path.Combine(outDir, $"fx-arc-{v}.dwg");
            using (var w = new DwgWriter(path, doc)) w.Write();
            var rd = U.Read(path);
            if (rd.Doc is null) { fail++; t.L($"| {v} | - | - | - | - | - | - | 읽기 실패 {rd.Error} |"); continue; }
            var arcs = rd.Doc.Entities.OfType<Arc>().ToList();
            for (int i = 0; i < map.Count; i++)
            {
                var (c, g, _) = map[i];
                var r = arcs[i];
                double e1 = Math.Max(Math.Max(Math.Abs(r.Center.X - g.Cx), Math.Abs(r.Center.Y - g.Cy)), Math.Abs(r.Radius - g.R));
                double e2 = Math.Max(Math.Abs(r.StartAngle - g.Start), Math.Abs(r.EndAngle - g.End));
                double coordMax = new[] { Math.Abs(g.Cx), Math.Abs(g.Cy) }.Max() + g.R;
                // 읽은 값으로 3점 복원
                double sw = ArcGeo.Sweep(r.StartAngle, r.EndAngle);
                var rg = new ArcGeo.Arc3(r.Center.X, r.Center.Y, r.Radius, r.StartAngle, r.EndAngle);
                var p1 = ArcGeo.At(rg, r.StartAngle); var p3 = ArcGeo.At(rg, r.StartAngle + sw);
                // 입력 A,C 와 (시작,끝) 점이 같은 집합인지 (시계면 교환)
                double dd = Math.Min(Dist(p1, c.A) + Dist(p3, c.C), Dist(p1, c.C) + Dist(p3, c.A)) / 2;
                double angB = ArcGeo.Norm(Math.Atan2(c.B.Y - rg.Cy, c.B.X - rg.Cx));
                bool bIn = ArcGeo.Contains(r.StartAngle, sw, angB);
                double tolAng = 1e-9; double tolLen = Math.Max(1e-9 * g.R, 4 * Ulp(coordMax));
                bool dec = v < ACadVersion.AC1018 || true;
                bool pass = e1 <= tolLen && e2 <= tolAng && dd <= Math.Max(1e-6 * g.R, 8 * Ulp(coordMax)) && bIn;
                if (!pass) fail++;
                // 표는 AC1032·AC1021 전체 + 나머지 버전은 요약만(실패 시 전부)
                if (v is ACadVersion.AC1032 or ACadVersion.AC1021 || !pass)
                    t.L($"| {v} | {c.Id} | ({g.Start:F6}, {g.End:F6}) | ({r.StartAngle:F6}, {r.EndAngle:F6}) | {e1:E2} | {e2:E2} | {dd / g.R:E2} | {(pass ? "통과" : "실패")} |");
            }
            t.L($"| {v} | (요약) | | | | | | 사례 {map.Count}개 읽음 |");
        }

        // 3) 각도 경계값
        t.L("\n## 3. 각도 경계 (ACadSharp 저장·재읽기가 값을 바꾸는가)");
        t.L("| 쓴 시작 | 쓴 끝 | AC1032 읽은 시작 | AC1032 읽은 끝 | AC1021 읽은 시작 | AC1021 읽은 끝 | 앱 규칙 호 길이(도) | 비고 |");
        t.L("|---|---|---|---|---|---|---|---|");
        var edge = new (double s, double e, string note)[]
        {
            (Math.PI / 2, 0, "끝 < 시작 (시작 90도, 끝 0도)"),
            (0, Math.PI / 2, "일반"),
            (1.0, 1.0, "시작 = 끝 (전체 원으로 해석)"),
            (1.0, 1.0 + 1e-9, "끝이 시작보다 1e-9 큼 (거의 0 길이)"),
            (1.0, 1.0 - 1e-9, "끝이 시작보다 1e-9 작음 (거의 360도)"),
            (0, ArcGeo.TwoPi, "끝 = 2π, 시작 0"),
            (ArcGeo.TwoPi, Math.PI, "시작 = 2π"),
            (0, ArcGeo.TwoPi - 1e-12, "끝 = 2π-1e-12"),
            (-0.5, 0.5, "음수 시작각 (Core는 [0,2π)로 정규화해야 함)"),
            (6.0, 7.0, "끝각 > 2π (7 rad)"),
        };
        foreach (var versionPair in new[] { (ACadVersion.AC1032, ACadVersion.AC1021) })
        {
            var d32 = new CadDocument(); d32.Header.Version = ACadVersion.AC1032;
            var d21 = new CadDocument(); d21.Header.Version = ACadVersion.AC1021;
            foreach (var (s, e, _) in edge)
            {
                d32.Entities.Add(new Arc { Center = new XYZ(0, 0, 0), Radius = 5, StartAngle = s, EndAngle = e });
                d21.Entities.Add(new Arc { Center = new XYZ(0, 0, 0), Radius = 5, StartAngle = s, EndAngle = e });
            }
            string p32 = Path.Combine(outDir, "fx-arc-edge-AC1032.dwg"), p21 = Path.Combine(outDir, "fx-arc-edge-AC1021.dwg");
            using (var w = new DwgWriter(p32, d32)) w.Write();
            using (var w = new DwgWriter(p21, d21)) w.Write();
            var a32 = U.Read(p32).Doc!.Entities.OfType<Arc>().ToList();
            var a21 = U.Read(p21).Doc!.Entities.OfType<Arc>().ToList();
            for (int i = 0; i < edge.Length; i++)
            {
                var (s, e, note) = edge[i];
                t.L($"| {s:R} | {e:R} | {a32[i].StartAngle:R} | {a32[i].EndAngle:R} | {a21[i].StartAngle:R} | {a21[i].EndAngle:R} | {ArcGeo.Sweep(a32[i].StartAngle, a32[i].EndAngle) * 180 / Math.PI:F6} | {note} |");
            }
        }

        // 4) 표시·스냅 규칙(Core 규칙 복제) 270도 호
        t.L("\n## 4. 270도 호에서 표시(ArcPrim)·끝점·중점 규칙 (Core `EntityShapes.ArcSweep`·`ArcPrim`·`SnapService.AddArc` 규칙 복제)");
        var c3 = good.First(x => x.C.Id == "3");
        var g3 = c3.G;
        double sw3 = ArcGeo.Sweep(g3.Start, g3.End);
        var sp = ArcGeo.At(g3, g3.Start); var ep = ArcGeo.At(g3, g3.Start + sw3); var mp = ArcGeo.At(g3, g3.Start + sw3 / 2);
        t.L($"- 사례 ③: 시작각 {g3.Start * 180 / Math.PI:F4}도, 끝각 {g3.End * 180 / Math.PI:F4}도 (끝 < 시작), 앱 규칙 호 길이 {sw3 * 180 / Math.PI:F4}도");
        t.L($"- 시작점 ({sp.X:F6},{sp.Y:F6}), 끝점 ({ep.X:F6},{ep.Y:F6}), 중점 ({mp.X:F6},{mp.Y:F6}) → 입력 A={c3.C.A}, C={c3.C.C}, 경유점 B={c3.C.B}");
        bool snapOk = Dist(sp, c3.C.C) < 1e-9 && Dist(ep, c3.C.A) < 1e-9; // 시계 입력이라 시작=C, 끝=A
        t.L($"- 시계 입력이라 (시작점, 끝점) = (C, A) 이어야 함: {(snapOk ? "일치" : "불일치")}");
        t.L($"- 경유점 B 각도 포함(ContainsAngle): {ArcGeo.Contains(g3.Start, sw3, ArcGeo.Norm(Math.Atan2(c3.C.B.Y - g3.Cy, c3.C.B.X - g3.Cx)))}; 호 밖 점(0,0 방향 대칭점 (-10,... ))의 각도 {ArcGeo.Contains(g3.Start, sw3, Math.PI / 4)} (사분면 중 빠진 쪽 45도, false 이어야 함)");
        if (!snapOk) fail++;

        // 5) Undo/Redo 핸들 교체
        t.L("\n## 5. 임시 핸들 → 실제 핸들 (AC-145): 새 Arc를 문서에 추가하고 저장·재읽기");
        {
            var doc = new CadDocument(); doc.Header.Version = ACadVersion.AC1032;
            var a1 = new Arc { Center = new XYZ(g3.Cx, g3.Cy, 0), Radius = g3.R, StartAngle = g3.Start, EndAngle = g3.End };
            t.L($"- 문서에 넣기 전 핸들 = 0x{a1.Handle:X} (임시, 어댑터가 쓰는 Core 임시 ID와는 무관)");
            doc.Entities.Add(a1);
            t.L($"- 문서에 Add 후 핸들 = 0x{a1.Handle:X} (실제 핸들이 즉시 배정됨 → 어댑터는 Add 직후 읽어 대응표를 만든다)");
            string path = Path.Combine(outDir, "fx-arc-handle.dwg");
            using (var w = new DwgWriter(path, doc)) w.Write();
            var r = U.Read(path).Doc!.Entities.OfType<Arc>().Single();
            bool h = r.Handle == a1.Handle && Math.Abs(r.StartAngle - g3.Start) < 1e-12 && Math.Abs(r.EndAngle - g3.End) < 1e-12;
            t.L($"- 재읽기 핸들 0x{r.Handle:X} (같음={r.Handle == a1.Handle}), 각도 같음={h}");
            if (!h) fail++;
        }

        t.L($"\n## 결과: 실패 항목 {fail}개");
        Console.WriteLine($"SP-8 fail={fail}");
    }
}
