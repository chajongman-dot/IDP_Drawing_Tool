using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

public class Sp11C
{
    private static List<(string Dr, string Mb, string Stored, string No)> Realized(ListBox lb) =>
        lb.GetVisualDescendants().OfType<ListBoxItem>().Where(i => i.IsEffectivelyVisible).Select(i =>
        {
            string T(string n) => i.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Name == n)?.Text ?? "?";
            return (T("DR"), T("MB"), T("Stored"), T("No"));
        }).ToList();

    [AvaloniaTheory]
    [InlineData(1000)]
    [InlineData(50000)]
    public async Task Step3_ProtoVirtualRows_And_ComboBox(int n)
    {
        var sb = new StringBuilder($"# SP-11 단계 3: 가상화 행·ComboBox 시제품 (행 {n:N0}개, 원 데이터)\n\n");
        var win = new ProtoWindow { DataContext = new ProtoVm(n) };
        win.Show();
        Harness.Pump();
        var lb = win.FindControl<ListBox>("Rows")!;
        var app = Application.Current!;
        Lab.ClearStringsCache();
        lb.SelectedIndex = 5;
        var en = Lab.FullEnglish();
        string Fmt(IEnumerable<(string Dr, string Mb, string Stored, string No)> r) =>
            string.Join(" || ", r.Take(2).Select(x => $"{x.No}: DR={x.Dr} / MB={x.Mb} / 저장={x.Stored}"));
        var realizedCount = Realized(lb).Count;
        sb.AppendLine($"- 실제로 만들어진(실체화된) 행 컨테이너: {realizedCount}개 / 전체 {n:N0}");
        sb.AppendLine($"- 전환 전(한국어) 보이는 행: {Fmt(Realized(lb))}");

        var sw = System.Diagnostics.Stopwatch.StartNew();
        app.Resources.MergedDictionaries.Add(en);
        Lab.ClearStringsCache();
        LangVersion.Instance.Bump();
        var tSet = sw.Elapsed.TotalMilliseconds;
        Harness.Pump();
        win.UpdateLayout();
        var tLayout = sw.Elapsed.TotalMilliseconds;
        sb.AppendLine($"- 전환 시간(이 창만): 사전+Version 갱신 {tSet:F1} ms, 레이아웃 완료까지 {tLayout:F1} ms");
        sb.AppendLine($"- 전환 직후 보이는 행: {Fmt(Realized(lb))}");
        sb.AppendLine($"- 선택 유지(SelectedIndex 5): {lb.SelectedIndex}");

        lb.ScrollIntoView(n - 1);
        Harness.Pump();
        win.UpdateLayout();
        sb.AppendLine($"- 맨 끝으로 스크롤(새로 실체화): {Fmt(Realized(lb).TakeLast(2))}");
        lb.ScrollIntoView(0);
        Harness.Pump();
        win.UpdateLayout();
        sb.AppendLine($"- 처음으로 되돌린 뒤: {Fmt(Realized(lb))}");

        // ComboBox 열린 목록
        var combo = win.FindControl<ComboBox>("Combo")!;
        var comboVm = win.FindControl<ComboBox>("ComboVm")!;
        combo.IsDropDownOpen = true;
        Harness.Pump();
        string Items(ComboBox c) => string.Join(" | ", c.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? string.Empty).Where(t => t.Length > 0).Distinct());
        var popupTexts = combo.GetVisualDescendants().OfType<Popup>().FirstOrDefault()?.Child?.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.ContentPresenter>().Select(c => Lab.Text(c.Content)).ToList() ?? [];
        sb.AppendLine($"- ComboBox 열린 목록(정적 ComboBoxItem + DynamicResource) 전환 전 Content: {string.Join(" | ", popupTexts)}");
        app.Resources.MergedDictionaries.Remove(en);
        Lab.ClearStringsCache();
        LangVersion.Instance.Bump();
        Harness.Pump();
        popupTexts = combo.GetVisualDescendants().OfType<Popup>().FirstOrDefault()?.Child?.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.ContentPresenter>().Select(c => Lab.Text(c.Content)).ToList() ?? [];
        sb.AppendLine($"- ComboBox 열린 채 영어→한국어 복귀: {string.Join(" | ", popupTexts)} (열려 있음={combo.IsDropDownOpen})");
        combo.IsDropDownOpen = false;
        app.Resources.MergedDictionaries.Add(en);
        Lab.ClearStringsCache();
        LangVersion.Instance.Bump();
        Harness.Pump();
        sb.AppendLine($"- ComboBox 선택 상자 글자(닫힘, 선택된 항목 표시): {Lab.Text(combo.SelectionBoxItem)}");
        comboVm.IsDropDownOpen = true;
        Harness.Pump();
        var vmPopup = comboVm.GetVisualDescendants().OfType<Popup>().FirstOrDefault()?.Child?.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").Where(t => t.Length > 0).ToList() ?? [];
        sb.AppendLine($"- ComboBox(VM이 문구를 쥔 FilterChoice 방식) 열린 목록 영어 전환 후: {string.Join(" | ", vmPopup)}  → VM에 담은 문구는 안 바뀜");
        comboVm.IsDropDownOpen = false;

        // 대안 (3): ItemsSource 재설정으로 행 재생성
        var vm = (ProtoVm)win.DataContext!;
        lb.SelectedIndex = 7;
        var sel = lb.SelectedItem;
        sw.Restart();
        lb.ItemsSource = null;
        lb.ItemsSource = vm.Rows;
        Harness.Pump();
        win.UpdateLayout();
        sb.AppendLine($"- 대안 (3) ItemsSource 재설정: {sw.Elapsed.TotalMilliseconds:F1} ms, 보이는 행 저장 문구: {Fmt(Realized(lb))}, 선택 유지={lb.SelectedItem == sel} (선택 인덱스 {lb.SelectedIndex})");
        sw.Restart();
        var keep = lb.SelectedItem;
        lb.ItemsSource = null;
        lb.ItemsSource = vm.Rows;
        lb.SelectedItem = keep;
        Harness.Pump();
        win.UpdateLayout();
        sb.AppendLine($"- 대안 (3) + 선택 복원: 선택 유지={lb.SelectedItem == keep}");
        win.Close();
        Lab.Write($"sp11-step3-proto-rows-{n}.md", sb);
        app.Resources.MergedDictionaries.Remove(en);
        Lab.ClearStringsCache();
        await Task.CompletedTask;
    }
}
