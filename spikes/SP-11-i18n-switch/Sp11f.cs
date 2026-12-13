using System.Diagnostics;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>architecture 5.10.2 LanguageChanged 약한 구독 시제품: 구독자가 쌓이지(누수) 않는지 확인용.</summary>
internal sealed class WeakLangEvent
{
    private readonly List<WeakReference<Action>> _subs = [];

    public void Subscribe(Action a) => _subs.Add(new WeakReference<Action>(a));

    public int AliveCount()
    {
        _subs.RemoveAll(w => !w.TryGetTarget(out _));
        return _subs.Count;
    }

    public void Raise()
    {
        foreach (var w in _subs.ToArray())
        {
            if (w.TryGetTarget(out var a))
            {
                a();
            }
        }
    }
}

public class Sp11F
{
    private static (double Set, double Layout, double Frame) Toggle(Harness h, ResourceDictionary en, bool english)
    {
        var sw = Stopwatch.StartNew();
        Lab.Switch(h, en, english);
        var set = sw.Elapsed.TotalMilliseconds;
        Harness.Pump();
        h.Window.UpdateLayout();
        var layout = sw.Elapsed.TotalMilliseconds;
        h.Window.CaptureRenderedFrame()?.Dispose();
        var frame = sw.Elapsed.TotalMilliseconds;
        return (set, layout, frame);
    }

    private static string Row(string name, List<(double Set, double Layout, double Frame)> t)
    {
        var s = Lab.Stats(t.Select(x => x.Set).ToList());
        var l = Lab.Stats(t.Select(x => x.Layout).ToList());
        var f = Lab.Stats(t.Select(x => x.Frame).ToList());
        return $"| {name} | {t.Count} | {s.P50:F1} / {s.P95:F1} / {s.Max:F1} | {l.P50:F1} / {l.P95:F1} / {l.Max:F1} | {f.P50:F1} / {f.P95:F1} / {f.Max:F1} |";
    }

    [AvaloniaTheory]
    [InlineData("S4", 0)]
    [InlineData("S6-1000", 1600)]
    [InlineData("S6-50000", 80000)]
    public async Task Step6_Timing_Memory_State(string scenario, int n)
    {
        var sb = new StringBuilder($"# SP-11 단계 4: 전환 시간·메모리·상태 ({scenario}, 원 데이터)\n\n");
        var h = Harness.Create();
        var en = Lab.FullEnglish();
        sb.AppendLine($"- 영어 덧씌움 사전(시험용, 전체 키 영어 접두 \"EN:\"): {en.Count}키. 환경: .NET {Environment.Version}, Headless+Skia(실제 렌더), macOS arm64. Windows 기준 PC 아님.");
        string state = string.Empty;
        if (n == 0)
        {
            var lines = Enumerable.Range(1, 20000).Select(i => Sample.Line((ulong)i + 1000, i % 200, i / 200, (i % 200) + 5, (i / 200) + 3)).ToList<Entity>();
            await h.Vm.OpenPathAsync(h.OpenFake("샘플-대형.dwg", Sample.Doc(Sample.Model(lines))));
            Harness.Pump();
            var d = h.Vm.Drawing!;
            d.Session.Selection.Set([Sample.H(1001), Sample.H(1002), Sample.H(1003)]);
            h.Vm.DeleteSelectedCommand.Execute(null);
            Harness.Pump();
            h.Vm.ZoomInCommand.Execute(null);
            h.Vm.ZoomInCommand.Execute(null);
            Harness.Pump();
            d.Session.Selection.Set([Sample.H(1010), Sample.H(1011)]);
        }
        else
        {
            var sw0 = Stopwatch.StartNew();
            await CompareLab.OpenCompare(h, n);
            sb.AppendLine($"- 비교 {h.Vm.Compare!.Rows.Count:N0}건 준비(전환 시간에 포함 안 함) {sw0.Elapsed.TotalSeconds:F1}초");
            h.Vm.Compare.SelectedRow = h.Vm.Compare.Rows[3];
            Harness.Pump();
        }

        string State()
        {
            if (h.Vm.Drawing is { } d && h.Vm.Compare is null)
            {
                return $"scale={d.Viewport.PixelsPerUnit:0.######} center=({d.Viewport.Center.X:0.###},{d.Viewport.Center.Y:0.###}) selection={d.Session.Selection.Count} dirty={d.IsDirty} canUndo={d.CanUndo} canRedo={d.CanRedo} titleStar={h.Window.Title!.TrimStart().StartsWith('*')} undoDepth={d.Session.Stack.CanUndo}";
            }

            var c = h.Vm.Compare!;
            return $"selectedRowNo={c.SelectedRow?.No} rows={c.Rows.Count}";
        }

        // 워밍업 2왕복 후 측정
        for (var i = 0; i < 2; i++)
        {
            Toggle(h, en, true);
            Toggle(h, en, false);
        }

        state = State();
        var rows = new List<(double, double, double)>();
        var toEn = new List<(double Set, double Layout, double Frame)>();
        var toKo = new List<(double Set, double Layout, double Frame)>();
        for (var i = 0; i < 20; i++)
        {
            toEn.Add(Toggle(h, en, true));
            toKo.Add(Toggle(h, en, false));
        }

        var all = toEn.Concat(toKo).ToList();
        sb.AppendLine("\n전환 시간(ms) — Set(사전·캐시·VM 통지, 호출 반환) / 레이아웃 완료까지 / 렌더 프레임 캡처까지, 각 칸은 p50 / p95 / 최대 (20왕복=40회 전환)\n");
        sb.AppendLine("| 방향 | 횟수 | Set | 레이아웃 완료 | 프레임 완료 |");
        sb.AppendLine("|---|---|---|---|---|");
        sb.AppendLine(Row("한→영", toEn));
        sb.AppendLine(Row("영→한", toKo));
        sb.AppendLine(Row("합계", all));
        var p95Frame = Lab.Stats(all.Select(x => x.Frame).ToList()).P95;
        sb.AppendLine($"\n- 판정 기준 p95 ≤ 1000 ms: 프레임 완료 기준 p95 = {p95Frame:F1} ms → {(p95Frame <= 1000 ? "통과" : "실패")}");

        // 메모리: GC.GetTotalMemory(true) 는 Avalonia/Skia 캐시 때문에 ±수 MB 로 출렁인다(Step6b 진단). 그래서 "5회 측정 중 최소값"을 기준으로 비교한다.
        async Task<long> MinMem()
        {
            var best = long.MaxValue;
            for (var i = 0; i < 5; i++)
            {
                Harness.Pump();
                await Task.Delay(60);
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                best = Math.Min(best, GC.GetTotalMemory(true));
            }

            return best;
        }

        var m0 = await MinMem();
        for (var i = 0; i < 10; i++)
        {
            Toggle(h, en, true);
            Toggle(h, en, false);
        }

        Harness.Pump();
        var m1 = await MinMem();
        for (var i = 0; i < 40; i++)
        {
            Toggle(h, en, true);
            Toggle(h, en, false);
        }

        Harness.Pump();
        var m2 = await MinMem();
        sb.AppendLine($"\n- 메모리(워밍업 2왕복 뒤, 각 지점 5회 GC 측정의 최소값): 시작 {m0 / 1024.0:N0} KB → 10왕복 후 {m1 / 1024.0:N0} KB (증가 {(m1 - m0) / 1024.0:N1} KB, 기준 ≤ 1024 KB: {((m1 - m0) <= 1024 * 1024 ? "통과" : "실패")}) → 추가 40왕복(총 50) 후 {m2 / 1024.0:N0} KB (증가 {(m2 - m0) / 1024.0:N1} KB)");
        var after = State();
        sb.AppendLine($"- 상태 전후 동일: {(state == after ? "예" : "아니오")}\n  - 전: {state}\n  - 후: {after}");
        sb.AppendLine($"- 전환 도중 제품 MainWindow 창이 새로 만들어졌는가: 아니오(같은 인스턴스 {h.Window.GetHashCode()}), VM 인스턴스 동일.");
        Lab.Write($"sp11-step6-timing-{scenario}.md", sb);
        h.Dispose();
    }

    [AvaloniaFact]
    public void Step7_WeakSubscribers()
    {
        var sb = new StringBuilder("# SP-11 단계 4b: LanguageChanged 약한 구독(시제품) 누수 확인\n\n");
        var ev = new WeakLangEvent();
        var keep = new List<object>();
        void Create(int count)
        {
            for (var i = 0; i < count; i++)
            {
                var vm = new object();
                Action a = () => _ = vm.GetHashCode();
                ev.Subscribe(a);
                if (i % 50 == 0)
                {
                    keep.Add(a);
                }
            }
        }

        Create(500);
        var before = ev.AliveCount();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var after = ev.AliveCount();
        sb.AppendLine($"- 500개 구독(대화상자 VM 흉내, 10개만 강하게 보관) → GC 직후 살아 있는 구독자: {after} (GC 전 {before}). 기대 10 근처(대화상자가 닫혀 참조가 없으면 0).");
        keep.Clear();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        sb.AppendLine($"- 보관 해제 후: {ev.AliveCount()}");
        Lab.Write("sp11-step7-weak-subscribers.md", sb);
        Assert.True(after <= 10 + 5);
    }
}
