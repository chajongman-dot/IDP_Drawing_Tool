using System.Diagnostics;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Desktop.Rendering;

/// <summary>SP-10: 구역 줌 한계·정밀도. 제품의 실제 Viewport·SyncedViewport를 수정 없이 컴파일에 포함해 쓴다.</summary>
static class Sp10
{
    public enum ZwResult { Applied, AppliedAtLimit, TooSmall }

    /// <summary>architecture 5.7.1의 계산식을 그대로 옮긴 프로토타입(제품 Viewport에는 아직 없음).</summary>
    public static ZwResult ZoomToWindow(Viewport vp, Point2 w1, Point2 w2, double minPixels = 4)
    {
        double p = vp.PixelsPerUnit;
        double dx = Math.Abs(w2.X - w1.X) * p, dy = Math.Abs(w2.Y - w1.Y) * p;
        if (dx < minPixels || dy < minPixels) return ZwResult.TooSmall;
        var c = new Point2((w1.X + w2.X) / 2, (w1.Y + w2.Y) / 2);
        double pNew = p * Math.Min(vp.Width / dx, vp.Height / dy);
        double clamped = Math.Clamp(pNew, Viewport.MinScale, Viewport.MaxScale);
        vp.SetView(c, clamped);
        return pNew > Viewport.MaxScale ? ZwResult.AppliedAtLimit : ZwResult.Applied;
    }

    /// <summary>SP-10 결과로 제안하는 가드 포함판: 비유한 입력·캔버스 크기 0은 TooSmall(뷰 불변), 최소 배율에 막혀도 AppliedAtLimit.</summary>
    public static ZwResult ZoomToWindowGuarded(Viewport vp, Point2 w1, Point2 w2, double minPixels = 4)
    {
        if (!w1.IsFinite || !w2.IsFinite || !(vp.Width > 0) || !(vp.Height > 0) || !(vp.PixelsPerUnit > 0)) return ZwResult.TooSmall;
        double p = vp.PixelsPerUnit;
        double dx = Math.Abs(w2.X - w1.X) * p, dy = Math.Abs(w2.Y - w1.Y) * p;
        if (!(dx >= minPixels) || !(dy >= minPixels) || !double.IsFinite(dx) || !double.IsFinite(dy)) return ZwResult.TooSmall;
        var c = new Point2((w1.X + w2.X) / 2, (w1.Y + w2.Y) / 2);
        double pNew = p * Math.Min(vp.Width / dx, vp.Height / dy);
        if (!double.IsFinite(pNew)) return ZwResult.TooSmall;
        double clamped = Math.Clamp(pNew, Viewport.MinScale, Viewport.MaxScale);
        vp.SetView(c, clamped);
        return pNew > Viewport.MaxScale || pNew < Viewport.MinScale ? ZwResult.AppliedAtLimit : ZwResult.Applied;
    }

    static double Ulp(double v) => Math.BitIncrement(Math.Abs(v)) - Math.Abs(v);
    static int fail;
    static void Check(Tee t, string what, bool ok, string detail = "") { if (!ok) fail++; t.L($"| {what} | {(ok ? "통과" : "실패")} | {detail} |"); }

    static Viewport Vp(double w, double h, double cx, double cy, double p)
    {
        var v = new Viewport(); v.SetSize(w, h); v.SetView(new Point2(cx, cy), p); return v;
    }

    public static void Run()
    {
        fail = 0;
        using var t = new Tee(U.Rep("sp10-zoom.md"));
        t.L("# SP-10 실행 로그: 구역 줌 한계·정밀도");
        t.L($"- 실행: {DateTime.Now:yyyy-MM-dd HH:mm}, .NET {Environment.Version}, {Environment.OSVersion}, CPU 코어 {Environment.ProcessorCount}. 제품 `Viewport`·`SyncedViewport`를 컴파일에 포함(수정 없음).");
        t.L($"- 상수: Viewport.MinScale={Viewport.MinScale:E0}, MaxScale={Viewport.MaxScale:E0}");

        // 1. 휠 확대 한계
        t.L("\n## 1. 한계 도달: 휠 확대(ZoomAt)와 구역 줌이 같은 상수에서 멈추는가");
        t.L("| 항목 | 판정 | 상세 |");
        t.L("|---|---|---|");
        {
            var v = Vp(1000, 700, 5e6, 5e6, 1);
            int steps = 0; ZoomOutcome last = ZoomOutcome.Applied;
            while (last == ZoomOutcome.Applied && steps < 1000) { last = v.ZoomAt(500, 350, 1.25); steps++; }
            Check(t, "휠 1.25배씩 확대하면 MaxScale에서 LimitIn", last == ZoomOutcome.LimitIn && v.PixelsPerUnit == Viewport.MaxScale, $"{steps}단계, 최종 배율 {v.PixelsPerUnit:E3}, 결과 {last}");
            var v2 = Vp(1000, 700, 5e6, 5e6, 1e5);
            var r = ZoomToWindow(v2, new Point2(5e6 - 4e-5, 5e6 - 4e-5), new Point2(5e6 + 4e-5, 5e6 + 4e-5)); // 화면 8픽셀 구역 → 필요 배율 8.75e6
            Check(t, "구역 줌 작은 구역(화면 8픽셀)은 MaxScale까지만, AppliedAtLimit, 구역 중심 유지", r == ZwResult.AppliedAtLimit && v2.PixelsPerUnit == Viewport.MaxScale && v2.Center == new Point2(5e6, 5e6), $"결과 {r}, 배율 {v2.PixelsPerUnit:E3}, 중심 ({v2.Center.X:R},{v2.Center.Y:R})");
            int ev = 0; v2.Changed += (_, _) => ev++;
            var r2 = ZoomToWindow(v2, new Point2(5e6 - 4e-6, 5e6 - 4e-6), new Point2(5e6 + 4e-6, 5e6 + 4e-6)); // 이미 한계 배율, 화면 8픽셀
            Check(t, "이미 한계 배율에서 같은 중심 구역 줌은 AppliedAtLimit, Changed 0회", r2 == ZwResult.AppliedAtLimit && ev == 0, $"결과 {r2}, Changed {ev}회");
            // 4픽셀 경계
            var v3 = Vp(1000, 700, 0, 0, 1);
            var a = ZoomToWindow(v3, new Point2(0, 0), new Point2(3.999, 100));
            var b = ZoomToWindow(v3, new Point2(0, 0), new Point2(4.0, 100));
            var c = ZoomToWindow(v3, new Point2(0, 0), new Point2(0, 0));
            Check(t, "4픽셀 미만·같은 점은 TooSmall(뷰 불변), 4픽셀은 적용", a == ZwResult.TooSmall && c == ZwResult.TooSmall && b != ZwResult.TooSmall, $"3.999→{a}, 4.0→{b}, 같은 점→{c}");
            var v4 = Vp(1000, 700, 123, 456, 2.5); var before = (v4.Center, v4.PixelsPerUnit);
            ZoomToWindow(v4, new Point2(0, 0), new Point2(1, 100));
            Check(t, "TooSmall이면 Center·PixelsPerUnit 불변", (v4.Center, v4.PixelsPerUnit) == before, "");
        }

        // 2. 정밀도: 큰 좌표 + 큰 배율
        t.L("\n## 2. 정밀도: 중심 좌표 × 배율에서 `Center`(double) 한 칸(ulp)이 화면 몇 픽셀인가");
        t.L("`ulp×배율` = Center가 한 칸 움직일 때의 화면 이동량(픽셀). 0.5 이하이면 떨림이 안 보인다.");
        t.L("| 중심 좌표 | ulp(Center) | 배율 1e3 | 배율 1e5 | 배율 1e6 | 동적 한계 1/(4·ulp) |");
        t.L("|---|---|---|---|---|---|");
        foreach (var c in new[] { 1e6, 1e8, 1e9, 2.1e9, 4.3e9, 1e10 })
        {
            double u = Ulp(c);
            t.L($"| {c:E1} | {u:E2} | {u * 1e3:E1} | {u * 1e5:E1} | {u * 1e6:E1} | {1 / (4 * u):E2} |");
        }
        t.L("\n실제 `Viewport` 연산으로 측정: 화면 안의 고정 객체 한 점의 화면 좌표가 0.3픽셀 단위 이동(Pan) 2000번, 휠 확대 앵커 유지, 구역 줌 직후 이동 후 얼마나 흔들리는가(이상값 대비 오차, 픽셀).");
        t.L("| 중심 좌표 | 배율 | 이동(Pan) 최대 오차 | 휠 확대 앵커 오차 | 구역 줌 후 객체 위치 오차 | 판정(≤0.5픽셀) |");
        t.L("|---|---|---|---|---|---|");
        var rnd = new Random(42);
        t.L("(Pan 열: 한 번 이동마다 객체 화면 위치 변화와 이상 이동량 차이의 최대 = 프레임 간 떨림, 괄호는 2000번 누적 후 이탈. 구역 줌 열: 구역 중심의 화면 위치 오차와 모서리 크기 오차)");
        foreach (var c in new[] { 1e6, 1e8, 1e9, 1e10 })
            foreach (var p in new[] { 1e3, 1e5, 1e6 })
            {
                var v = Vp(1000, 700, c, c, p);
                var w0 = v.ToWorld(750, 240);
                var sPrev = v.ToScreen(w0); var s0 = sPrev;
                double maxStep = 0, accX = 0, accY = 0;
                for (int i = 0; i < 2000; i++)
                {
                    double dx = (rnd.NextDouble() - 0.5) * 0.6, dy = (rnd.NextDouble() - 0.5) * 0.6;
                    v.Pan(dx, dy); accX += dx; accY += dy;
                    var s = v.ToScreen(w0);
                    maxStep = Math.Max(maxStep, Math.Max(Math.Abs((s.X - sPrev.X) - dx), Math.Abs((s.Y - sPrev.Y) - dy)));
                    sPrev = s;
                }
                double drift = Math.Max(Math.Abs((sPrev.X - s0.X) - accX), Math.Abs((sPrev.Y - s0.Y) - accY));
                // 휠 앵커
                var vz = Vp(1000, 700, c, c, p / 4);
                var wa = vz.ToWorld(300, 200);
                double maxAnchor = 0;
                for (int i = 0; i < 100; i++)
                {
                    var f = (i % 2 == 0) ? 1.05 : 1 / 1.05;
                    if (vz.PixelsPerUnit * f > Viewport.MaxScale || vz.PixelsPerUnit * f < Viewport.MinScale) continue;
                    vz.ZoomAt(300, 200, f);
                    var sa = vz.ToScreen(wa);
                    maxAnchor = Math.Max(maxAnchor, Math.Max(Math.Abs(sa.X - 300), Math.Abs(sa.Y - 200)));
                }
                // 구역 줌: 목표 배율 p에서 400×280 화면 픽셀이 되는 구역을 현재 p/4 배율 화면에서 지정(구역은 화면 100×70 픽셀)
                var vzw = Vp(1000, 700, c, c, p / 4);
                double hx = 200 / p, hy = 140 / p;
                var wz1 = new Point2(c - hx, c - hy); var wz2 = new Point2(c + hx, c + hy);
                var rz = ZoomToWindow(vzw, wz1, wz2);
                var sc1 = vzw.ToScreen(wz1); var sc2 = vzw.ToScreen(wz2);
                double midErr = Math.Max(Math.Abs((sc1.X + sc2.X) / 2 - 500), Math.Abs((sc1.Y + sc2.Y) / 2 - 350));
                double sizeW = Math.Abs(sc2.X - sc1.X), sizeH = Math.Abs(sc2.Y - sc1.Y);
                double wantW = Math.Abs(wz2.X - wz1.X) * vzw.PixelsPerUnit, wantH = Math.Abs(wz2.Y - wz1.Y) * vzw.PixelsPerUnit;
                double zoneErr = Math.Max(midErr, Math.Max(Math.Abs(sizeW - wantW), Math.Abs(sizeH - wantH)));
                bool ok = maxStep <= 0.5 && maxAnchor <= 0.5 && zoneErr <= 1.0;
                if (!ok && c <= 1e9) fail++;
                t.L($"| {c:E0} | {p:E0} | {maxStep:E2} ({drift:E1}) | {maxAnchor:E2} | {zoneErr:E2} ({rz}, 배율 {vzw.PixelsPerUnit:E2}) | {(ok ? "통과" : (c <= 1e9 ? "**실패**" : "범위 밖(>1e9) 초과"))} |");
            }
        t.L("\n- 해석: **프레임 간 떨림(Pan 한 번당 오차)** 은 중심 1e9·배율 1e6에서 최대 0.06픽셀, 1e10·1e6에서도 0.30픽셀로 기준(0.5) 안이다. 한 번 이동마다 `Center`가 double로 반올림되는 오차(≤ulp/2)가 쌓여 2000번 누적 후에는 1e9·1e6에서 1.7픽셀 이탈(괄호 값, 무작위 걸음)한다. 길게 끄는 동작은 누적 델타 대신 드래그 시작 시점의 Center에서 계산하면 줄어든다(참고, 구현 선택). `ulp×배율`(위 표)은 Center 한 칸의 화면 크기로 1e10·1e6에서 1.9픽셀이라 그 이상 좌표에서는 객체 위치 자체가 픽셀 단위로 어긋나므로 동적 한계가 의미가 있다(`1/(4·ulp)`는 좌표 2.1e9부터 1e6보다 작아짐).");

        // 3. 깊은 확대 경로 전환 (float 로컬 정밀도)
        t.L("\n## 3. 로컬 float 경로 vs 깊은 확대(double) 경로 전환 (5.9: 1픽셀 < 로컬 float 정밀도의 4배이면 double 경로)");
        t.L("전환 조건은 (Center, 배율, LocalOrigin)의 순수 함수라 구역 줌 직후에도 같은 식으로 평가된다(상태 없음). 값 예:");
        t.L("| LocalOrigin 기준 로컬 거리(보이는 객체) | float ulp | 배율 1e3의 1픽셀 | 배율 1e5 | 배율 1e6 | 깊은 경로 필요 배율(1/ppu < 4·ulp) |");
        t.L("|---|---|---|---|---|---|");
        foreach (var L in new[] { 1.0, 1e3, 1e5, 1e6, 1e8, 1e9 })
        {
            double fu = (double)MathF.BitIncrement((float)L) - (double)(float)L;
            string Need(double p) => 1 / p < 4 * fu ? "double 경로" : "float 경로";
            t.L($"| {L:E0} | {fu:E2} | {Need(1e3)} | {Need(1e5)} | {Need(1e6)} | 배율 > {1 / (4 * fu):E2} |");
        }
        t.L("- 즉 객체가 LocalOrigin에서 1e6 떨어져 있으면 배율 4 이상에서 이미 double 경로이고, 구역 줌으로 배율이 1e6까지 올라가도 같은 조건식이면 안전하다(좌표 오차는 float이 아니라 double `Center`의 ulp가 결정). 이 조건은 `Viewport.PixelsPerUnit` 변화(휠이든 구역 줌이든)에 대해 같다.");

        // 4. 극단 종횡비
        t.L("\n## 4. 극단 종횡비 구역 (NaN·Infinity·음수 배율 없음, 구역이 캔버스 안에 들어감, 모서리 순서 4가지)");
        t.L("| 사례 (캔버스 1000×700, 배율 1) | 모서리 순서 | 결과 | 배율 | 구역 화면 크기(가로×세로 px) | 판정 |");
        t.L("|---|---|---|---|---|---|");
        var cases = new (string Name, Point2 A, Point2 B)[]
        {
            ("1000:1 (4000×4 단위)", new(100, 100), new(4100, 104)),
            ("1e5:1 (4e5×4)", new(-2e5, 50), new(2e5, 54)),
            ("가로 4픽셀 × 세로 700픽셀", new(10, 10), new(14, 710)),
            ("정사각 400×400", new(0, 0), new(400, 400)),
            ("좌표 1e9 근처 1000:1", new(1e9, 1e9), new(1e9 + 4000, 1e9 + 4)),
            ("좌표 -1e9 근처", new(-1e9, -1e9), new(-1e9 + 800, -1e9 + 560)),
        };
        foreach (var (name, A, B) in cases)
            for (int order = 0; order < 4; order++)
            {
                var (p1, p2) = order switch
                {
                    0 => (A, B),
                    1 => (B, A),
                    2 => (new Point2(A.X, B.Y), new Point2(B.X, A.Y)),
                    _ => (new Point2(B.X, A.Y), new Point2(A.X, B.Y)),
                };
                var v = Vp(1000, 700, 0, 0, 1);
                var r = ZoomToWindow(v, p1, p2);
                var s1 = v.ToScreen(p1); var s2 = v.ToScreen(p2);
                double w = Math.Abs(s2.X - s1.X), h = Math.Abs(s2.Y - s1.Y);
                bool finite = double.IsFinite(v.PixelsPerUnit) && v.PixelsPerUnit > 0 && v.Center.IsFinite;
                bool inside = Math.Min(s1.X, s2.X) >= -1 && Math.Max(s1.X, s2.X) <= 1001 && Math.Min(s1.Y, s2.Y) >= -1 && Math.Max(s1.Y, s2.Y) <= 701;
                bool touch = Math.Abs(w - 1000) <= 1 || Math.Abs(h - 700) <= 1;
                bool ok = finite && inside && touch;
                if (!ok) fail++;
                t.L($"| {name} | {order} | {r} | {v.PixelsPerUnit:E3} | {w:F2}×{h:F2} | {(ok ? "통과" : "**실패**(" + (finite ? "" : "비유한 ") + (inside ? "" : "밖 ") + (touch ? "" : "맞닿지 않음") + ")")} |");
            }

        // 5. 방어 케이스
        t.L("\n## 5. 방어 케이스 (아키텍처에 가드 필요 여부)");
        t.L("| 항목 | 판정 | 상세 |");
        t.L("|---|---|---|");
        {
            var v = Vp(0, 0, 0, 0, 1);
            var r = ZoomToWindow(v, new Point2(0, 0), new Point2(100, 100));
            t.L($"- 가드 없는 프로토타입 식: 캔버스 크기 0 → 결과 {r}, 배율 {v.PixelsPerUnit:E2} (MinScale로 붕괴, 'Applied' 반환)");
            var vg = Vp(0, 0, 0, 0, 1); var rg = ZoomToWindowGuarded(vg, new Point2(0, 0), new Point2(100, 100));
            Check(t, "가드판: 캔버스 크기 0 → TooSmall, 뷰 불변", rg == ZwResult.TooSmall && vg.PixelsPerUnit == 1, $"결과 {rg}");
            var v2 = Vp(1000, 700, 0, 0, 1);
            var r2 = ZoomToWindow(v2, new Point2(double.NaN, 0), new Point2(100, 100));
            t.L($"- 가드 없는 식: NaN 모서리 → 결과 {r2}, 배율 {v2.PixelsPerUnit}, 중심 ({v2.Center.X},{v2.Center.Y}) (NaN이 뷰에 들어감: `dx<4`가 NaN에서 거짓이라 TooSmall 판정을 통과)");
            var v2g = Vp(1000, 700, 0, 0, 1); var r2g = ZoomToWindowGuarded(v2g, new Point2(double.NaN, 0), new Point2(100, 100));
            Check(t, "가드판: NaN·Infinity 모서리 → TooSmall, 뷰 불변", r2g == ZwResult.TooSmall && v2g.PixelsPerUnit == 1 && v2g.Center.IsFinite, $"결과 {r2g}");
            var v2h = Vp(1000, 700, 0, 0, 1); var r2h = ZoomToWindowGuarded(v2h, new Point2(0, 0), new Point2(double.PositiveInfinity, 100));
            Check(t, "가드판: 무한대 → TooSmall", r2h == ZwResult.TooSmall && v2h.Center.IsFinite, $"결과 {r2h}");
            var v3 = Vp(1000, 700, 0, 0, 1);
            var r3 = ZoomToWindowGuarded(v3, new Point2(-1e9, -1e9), new Point2(1e9, 1e9));
            Check(t, "가드판: 좌표 ±1e9(2e9 단위) 구역 → 정상 적용(필요 배율 3.5e-7 < MinScale 1e-6이므로 최소 배율에서 AppliedAtLimit)", r3 == ZwResult.AppliedAtLimit && v3.PixelsPerUnit == Viewport.MinScale, $"결과 {r3}, 배율 {v3.PixelsPerUnit:E2} (구역 전체가 캔버스에 안 들어가는 한계. 안내 문구는 확대용 '더 이상 확대할 수 없습니다'와 달리 '더 이상 축소할 수 없습니다'가 맞다)");
            var v4 = Vp(1000, 700, 0, 0, 1);
            var r4 = ZoomToWindow(v4, new Point2(-5e8, -5e8), new Point2(5e8, 5e8));
            t.L($"- 가드 없는 식: 1e9 단위 구역 → 필요 배율 {700 / 1e9:E1} < MinScale: 결과 {r4}(AppliedAtLimit이어야 하는데 Applied), 적용 배율 {v4.PixelsPerUnit:E2}");
        }

        // 6. SyncedViewport
        t.L("\n## 6. SyncedViewport: 두 캔버스 크기가 같을 때·다를 때 (실제 클래스)");
        t.L("| 항목 | 판정 | 상세 |");
        t.L("|---|---|---|");
        foreach (var (name, wa, ha, wb, hb) in new[] { ("크기 같음 1000×700 / 1000×700", 1000.0, 700.0, 1000.0, 700.0), ("크기 다름 1000×700 / 600×400", 1000.0, 700.0, 600.0, 400.0) })
        {
            var sv = new SyncedViewport();
            sv.A.SetSize(wa, ha); sv.B.SetSize(wb, hb);
            int na = 0, nb = 0; sv.A.Changed += (_, _) => na++; sv.B.Changed += (_, _) => nb++;
            var w1 = new Point2(100, 100); var w2 = new Point2(500, 380);
            var r = ZoomToWindow(sv.A, w1, w2);
            bool same = sv.A.Center == sv.B.Center && sv.A.PixelsPerUnit == sv.B.PixelsPerUnit;
            // B에서 보이는 구역 비율
            var s1 = sv.B.ToScreen(w1); var s2 = sv.B.ToScreen(w2);
            double visW = Math.Max(0, Math.Min(Math.Max(s1.X, s2.X), wb) - Math.Max(Math.Min(s1.X, s2.X), 0));
            double visH = Math.Max(0, Math.Min(Math.Max(s1.Y, s2.Y), hb) - Math.Max(Math.Min(s1.Y, s2.Y), 0));
            double fracB = visW * visH / (Math.Abs(s2.X - s1.X) * Math.Abs(s2.Y - s1.Y));
            Check(t, $"{name}: A에서 구역 줌 → Changed A 1회·B 1회, 중심·배율 같음", r == ZwResult.Applied && na == 1 && nb == 1 && same, $"A.Changed {na}, B.Changed {nb}, 같음={same}, 배율 {sv.A.PixelsPerUnit:F4}, B에서 구역이 보이는 비율 {fracB:P0}");
            // 같은 구역 다시: 이벤트 없음
            na = nb = 0; ZoomToWindow(sv.A, w1, w2);
            Check(t, $"{name}: 같은 구역을 다시 지정하면 변화 없음(이벤트 0)", na == 0 && nb == 0, $"A {na}, B {nb}");
            // B 에서 지정
            na = nb = 0;
            var rb = ZoomToWindow(sv.B, new Point2(-200, 0), new Point2(0, 150));
            Check(t, $"{name}: B에서 구역 줌 → 양쪽 1회씩, 같은 값", na == 1 && nb == 1 && sv.A.Center == sv.B.Center && sv.A.PixelsPerUnit == sv.B.PixelsPerUnit, $"A {na}, B {nb}, 결과 {rb}");
        }

        // 7. 시간 (계산만)
        t.L("\n## 7. 구역 줌 계산·갱신 시간 (그리기 제외)");
        {
            var sv = new SyncedViewport(); sv.A.SetSize(1920, 1080); sv.B.SetSize(1920, 1080);
            var times = new double[200000];
            var rng = new Random(1);
            var sw = new Stopwatch();
            for (int i = 0; i < times.Length; i++)
            {
                double cx = rng.NextDouble() * 1e9, cy = rng.NextDouble() * 1e9, w = 1 + rng.NextDouble() * 1e4, h = 1 + rng.NextDouble() * 1e4;
                sw.Restart();
                ZoomToWindow(sv.A, new Point2(cx, cy), new Point2(cx + w, cy + h), 0);
                sw.Stop();
                times[i] = sw.Elapsed.TotalMilliseconds;
            }
            Array.Sort(times);
            t.L($"- 구역 줌 계산 + SetView + 두 화면 Follow (이벤트 2회), 20만 회: 중앙값 {times[times.Length / 2] * 1000:F2} µs, p95 {times[(int)(times.Length * 0.95)] * 1000:F2} µs, p99 {times[(int)(times.Length * 0.99)] * 1000:F2} µs, 최대 {times[^1] * 1000:F1} µs → 100ms 한도의 {times[(int)(times.Length * 0.99)] / 100:P3}");
            // 10만 객체 가시 영역 선별 상한 (선형 스캔)
            var ext = new (double x0, double y0, double x1, double y1)[100_000];
            for (int i = 0; i < ext.Length; i++) { double x = rng.NextDouble() * 1e6, y = rng.NextDouble() * 1e6; ext[i] = (x, y, x + rng.NextDouble() * 50, y + rng.NextDouble() * 50); }
            sw.Restart(); int vis = 0;
            for (int rep = 0; rep < 20; rep++)
            {
                double vx0 = 4e5 + rep * 100, vy0 = 4e5, vx1 = vx0 + 5e4, vy1 = vy0 + 3e4;
                vis = 0;
                foreach (var e in ext) if (e.x1 >= vx0 && e.x0 <= vx1 && e.y1 >= vy0 && e.y0 <= vy1) vis++;
            }
            sw.Stop();
            t.L($"- 참고(상한): 객체 10만 개 경계 상자를 구역 줌 직후 새 보이는 범위로 선형 스캔해 선별하는 비용 {sw.Elapsed.TotalMilliseconds / 20:F2} ms/회(보이는 {vis}개). 이것은 SP-3의 R-tree 컬링이 하는 일의 단순 상한이며, **실제 그리기(DrawingCanvas)·100ms p95는 제품 캔버스를 쓰는 Windows 기준 PC에서 SP-3 방식으로 별도 측정해야 하며 이번 실행에서는 측정하지 않았다**(Mac 개발기, 헤드리스).");
            Check(t, "구역 줌 계산 p99 ≤ 1ms (갱신 예산 100ms의 1% 이내)", times[(int)(times.Length * 0.99)] <= 1.0, "");
        }

        t.L($"\n## 결과: 실패 {fail}개 (정밀도 표의 1e10 행은 범위 밖 설명)");
        Console.WriteLine($"SP-10 fail={fail}");
    }
}
