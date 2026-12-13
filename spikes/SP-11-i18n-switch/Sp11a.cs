using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.Tests;

public class Sp11A
{
    [AvaloniaFact]
    public void Step1_OverlayOrder()
    {
        var sb = new StringBuilder("# SP-11 단계 1: 덧씌움 사전 조회 순서 (원 데이터)\n\n");
        var h = Harness.Create();
        var app = Application.Current!;
        var md = app.Resources.MergedDictionaries;
        object? Get(string k) => app.TryGetResource(k, null, out var v) ? v : "(없음)";
        var fileMenu = Lab.ById<MenuItem>(h.Window, "S4.Menu.File")!;
        var a = new ResourceDictionary { ["menu.file"] = "A:File" };
        var b = new ResourceDictionary { ["menu.file"] = "B:File" };
        sb.AppendLine($"- 기본: menu.file = {Get("menu.file")} / MenuItem.Header = {fileMenu.Header}");
        md.Add(a);
        sb.AppendLine($"- A 추가: Application.TryGetResource = {Get("menu.file")} / Header = {fileMenu.Header}");
        md.Add(b);
        sb.AppendLine($"- A 뒤에 B 추가(나중 추가): {Get("menu.file")} / Header = {fileMenu.Header}  → 나중에 추가한 쪽이 이기는가: {Get("menu.file") as string == "B:File"}");
        md.Remove(b);
        sb.AppendLine($"- B 제거: {Get("menu.file")} / Header = {fileMenu.Header}");
        md.Remove(a);
        sb.AppendLine($"- A 제거(원복): {Get("menu.file")} / Header = {fileMenu.Header}");
        md.Insert(0, a);
        sb.AppendLine($"- A를 맨 앞(Tokens 앞, 한국어보다 먼저)에 삽입: {Get("menu.file")} / Header = {fileMenu.Header}  → 앞에 두면 한국어가 이김: {Get("menu.file") as string != "A:File"}");
        md.Remove(a);
        // 누락 키 폴백
        var c = new ResourceDictionary { ["menu.file"] = "C:File" };
        md.Add(c);
        var edit = Lab.ById<MenuItem>(h.Window, "S4.Menu.Edit")!;
        sb.AppendLine($"- 영어에 없는 키(menu.edit)는 한국어: Header = {edit.Header}");
        // 교체: 같은 인덱스에 다른 사전
        var changes = new List<string?>();
        var sub = fileMenu.GetObservable(HeaderedSelectingItemsControl_Header()).Subscribe(new Obs(v => changes.Add(v as string)));
        var d = new ResourceDictionary { ["menu.file"] = "D:File" };
        var idx = md.IndexOf(c);
        md[idx] = d;
        sb.AppendLine($"- 같은 자리 교체(md[i] = D): Header = {fileMenu.Header}, Header 변경 통지 {changes.Count}회 [{string.Join(",", changes)}]");
        changes.Clear();
        md.Remove(d);
        md.Add(c);
        sb.AppendLine($"- Remove+Add(D→C): Header = {fileMenu.Header}, 변경 통지 {changes.Count}회 [{string.Join(",", changes)}] (중간에 한국어가 한 번 보이면 2회)");
        sub.Dispose();
        md.Remove(c);
        // 대안: 한국어 사전 값 덮어쓰기(641키)
        var pairs = Lab.KoPairs();
        var orig = pairs.ToDictionary(p => p.Key, p => p.Value);
        var ko = Lab.Ko;
        var times = new List<double>();
        var hdrChanges = 0;
        var sub2 = fileMenu.GetObservable(HeaderedSelectingItemsControl_Header()).Subscribe(new Obs(_ => hdrChanges++));
        for (var i = 0; i < 10; i++)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            foreach (var (k, v) in pairs)
            {
                ko[k] = "EN:" + v;
            }

            Harness.Pump();
            times.Add(sw.Elapsed.TotalMilliseconds);
            foreach (var (k, v) in pairs)
            {
                ko[k] = orig[k];
            }

            Harness.Pump();
        }

        sub2.Dispose();
        sb.AppendLine($"- 대안(단일 사전 641키 덮어쓰기): 한 방향 평균 {times.Average():F1} ms, p95 {Lab.Stats(times).P95:F1} ms, 최대 {times.Max():F1} ms (S-1 화면, 10회). 이때 Header 통지 {hdrChanges}회/20방향.");
        sb.AppendLine($"- 덮어쓰기 후 Header = {fileMenu.Header}, 원복 확인: {Application.Current!.TryGetResource("menu.file", null, out var vv)} {vv}");
        Lab.Write("sp11-step1-overlay-order.md", sb);
        h.Dispose();
    }

    private static AvaloniaProperty<object?> HeaderedSelectingItemsControl_Header() => Avalonia.Controls.Primitives.HeaderedItemsControl.HeaderProperty;

    private sealed class Obs(Action<object?> on) : IObserver<object?>
    {
        public void OnCompleted() { }
        public void OnError(Exception error) { }
        public void OnNext(object? value) => on(value);
    }
}
