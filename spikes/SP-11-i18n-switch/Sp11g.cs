using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Desktop.Tests;

public class Sp11G
{
    private static long Mem()
    {
        var best = long.MaxValue;
        for (var i = 0; i < 5; i++)
        {
            Harness.Pump();
            Thread.Sleep(60);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            best = Math.Min(best, GC.GetTotalMemory(true));
        }

        return best;
    }

    [AvaloniaFact]
    public async Task Step6b_MemorySlope_S4()
    {
        var sb = new StringBuilder("# SP-11 단계 4c: S-4 메모리 증가 기울기 진단 (원 데이터)\n\n각 방식 200왕복, 40왕복마다 KB(5회 GC 측정 중 최소값). 앞 10왕복은 워밍업.\n\n| 방식 | 0 | 40 | 80 | 120 | 160 | 200 | 기울기(KB/왕복, 40→200) |\n|---|---|---|---|---|---|---|---|\n");
        var h = Harness.Create();
        var lines = Enumerable.Range(1, 20000).Select(i => Sample.Line((ulong)i + 1000, i % 200, i / 200, (i % 200) + 5, (i / 200) + 3)).ToList<Entity>();
        await h.Vm.OpenPathAsync(h.OpenFake("샘플-대형.dwg", Sample.Doc(Sample.Model(lines))));
        Harness.Pump();
        var en = Lab.FullEnglish();
        var empty = new ResourceDictionary { ["zz.dummy"] = "x" };
        var modes = new (string Name, Action<bool> Step)[]
        {
            ("A. 사전 교체+캐시 비움+VM 통지+레이아웃 (프레임 캡처 없음)", e => { Lab.Switch(h, en, e); Harness.Pump(); h.Window.UpdateLayout(); }),
            ("B. A + 프레임 캡처", e => { Lab.Switch(h, en, e); Harness.Pump(); h.Window.UpdateLayout(); h.Window.CaptureRenderedFrame()?.Dispose(); }),
            ("C. 대조: 문구와 무관한 빈 사전만 추가/제거", e => { var md = Application.Current!.Resources.MergedDictionaries; if (e) { md.Add(empty); } else { md.Remove(empty); } Harness.Pump(); h.Window.UpdateLayout(); }),
            ("D. 사전 교체만 (캐시·VM 통지 없음)", e => { var md = Application.Current!.Resources.MergedDictionaries; if (e) { md.Add(en); } else { md.Remove(en); } Harness.Pump(); h.Window.UpdateLayout(); }),
        };
        foreach (var (name, step) in modes.Reverse())
        {
            for (var i = 0; i < 10; i++)
            {
                step(true);
                step(false);
            }

            var pts = new List<long> { Mem() };
            for (var block = 0; block < 5; block++)
            {
                for (var i = 0; i < 40; i++)
                {
                    step(true);
                    step(false);
                }

                pts.Add(Mem());
            }

            var slope = (pts[5] - pts[1]) / 1024.0 / 160;
            sb.AppendLine($"| {name} | {string.Join(" | ", pts.Select(p => (p / 1024.0).ToString("N0")))} | {slope:F1} |");
        }

        Lab.Write("sp11-step6b-memory-slope.md", sb);
        h.Dispose();
    }
}
