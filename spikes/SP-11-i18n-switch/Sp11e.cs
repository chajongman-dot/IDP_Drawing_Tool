using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

public class Sp11E
{
    [AvaloniaFact]
    public async Task Step4_UpdatePoints_S6_Compare()
    {
        var sb = new StringBuilder("# SP-11 단계 2: 갱신 지점 표 (S-6 비교 결과, 차이 약 1,000건, 원 데이터)\n\n");
        var h = Harness.Create();
        await CompareLab.OpenCompare(h, 1600);
        var cmp = h.Vm.Compare!;
        sb.AppendLine($"- 차이 {cmp.Rows.Count:N0}건");
        cmp.SelectedRow = cmp.Rows[0];
        Harness.Pump();
        var w = h.Window;
        var list = Lab.ById<ListBox>(w, "S6.DiffList")!;
        string FirstRow()
        {
            var item = list.GetVisualDescendants().OfType<ListBoxItem>().FirstOrDefault(i => i.IsEffectivelyVisible);
            return item is null ? "(행 없음)" : string.Join(" ", item.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").Take(3));
        }

        string Tb(string contains) => Lab.Walk(w).OfType<TextBlock>().FirstOrDefault(t => (t.Text ?? "").Contains(contains, StringComparison.Ordinal))?.Text ?? "(없음)";
        var probes = new List<(string Name, string Kind, Func<string> Read)>
        {
            ("도구 모음 이전 차이 단추 Content btn.prevDiff", "DynamicResource", () => Lab.Text(Lab.ById<Button>(w, "S6.Toolbar.PrevDiff")!.Content)),
            ("S-6 종류 토글 Content (바인딩 DeletedText)", "VM => 속성식", () => Lab.Text(Lab.ById<ToggleButton>(w, "S6.Toggle.Deleted")!.Content)),
            ("탭 머리글 레이어 (바인딩 LayersTabText)", "VM => 속성식", () => Lab.Text(Lab.ById<TabItem>(w, "S6.Tab.Layers")!.Header)),
            ("차이 목록 첫 보이는 행(KindText·ObjectText 저장)", "VM 저장 문구(DiffRow 생성자)", FirstRow),
            ("세부 패널 제목 s6.detail.title (DataTemplate 안 DynamicResource)", "DynamicResource(DataTemplate)", () => Tb("선택한 차이")),
            ("창 제목", "VM 저장(UpdateTitle)", () => w.Title ?? ""),
            ("도구 모음 단추 btn.open", "DynamicResource", () => Lab.Text(Lab.ById<Button>(w, "S4.Toolbar.Open")!.Content)),
            ("메뉴 비교 Header", "DynamicResource", () => Lab.Text(Lab.ById<MenuItem>(w, "S4.Menu.Compare")?.Header ?? Lab.Walk(w).OfType<MenuItem>().First(m => Lab.Text(m.Header).Contains("비교", StringComparison.Ordinal)).Header)),
            ("필터 콤보 선택 상자(VM FilterChoice.Label)", "VM 저장 문구", () => Lab.Walk(w).OfType<ComboBox>().Where(c => c.ItemsSource is IEnumerable<FilterChoice>).Select(c => Lab.Text((c.SelectedItem as FilterChoice)?.Label)).FirstOrDefault() ?? "(없음)"),
            ("S6 버전 표시(바인딩 VersionsText)", "VM => 속성식", () => Tb("2018") is { } t && t != "(없음)" ? t : Tb("DWG")),
        };
        var s0 = probes.Select(p => p.Read()).ToList();
        var en = Lab.FullEnglish();
        Application.Current!.Resources.MergedDictionaries.Add(en);
        Harness.Pump();
        var s1 = probes.Select(p => p.Read()).ToList();
        Lab.ClearStringsCache();
        Harness.Pump();
        var s2 = probes.Select(p => p.Read()).ToList();
        Lab.Switch(h, en, true);
        Harness.Pump();
        h.Window.UpdateLayout();
        var s3 = probes.Select(p => p.Read()).ToList();
        sb.AppendLine("| 지점 | 방식 | ① 한국어 | ② 사전만 추가 | ③ +캐시 비움 | ④ +PropertyChanged(\"\") | 판정 |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        for (var i = 0; i < probes.Count; i++)
        {
            var upd = s3[i] != s0[i] && s3[i].Contains("EN:", StringComparison.Ordinal);
            sb.AppendLine($"| {probes[i].Name} | {probes[i].Kind} | {s0[i]} | {s1[i]} | {s2[i]} | {s3[i]} | {(upd ? "갱신됨" : "**안 바뀜**")} |");
        }

        // 가상화: 끝까지 스크롤한 새 행도 한국어 그대로인지
        list.ScrollIntoView(cmp.Rows[^1]);
        Harness.Pump();
        sb.AppendLine($"\n- 영어 상태에서 끝으로 스크롤해 새로 실체화된 마지막 행: {FirstRow()} (행 개체가 한국어 문구를 쥐고 있어 안 바뀜 → 행 문구는 종류 enum + LocalizationService.Version 변환기 필요)");
        Lab.Write("sp11-step4-updatepoints-s6.md", sb);
        h.Dispose();
    }

    [AvaloniaFact]
    public async Task Step5_Dialogs_ModalAndNonModal()
    {
        var sb = new StringBuilder("# SP-11 단계 2: 열린 대화상자 (원 데이터)\n\n");
        var h = Harness.Create();
        var en = Lab.FullEnglish();
        var app = Application.Current!;
        string Cap(Window d) => $"Title='{d.Title}' / 텍스트 {string.Join(" | ", d.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").Where(t => t.Length > 0 && !t.StartsWith(' ')).Take(4))} / 단추 {string.Join(" | ", d.GetVisualDescendants().OfType<Button>().Select(b => Lab.Text(b.Content)).Where(t => t.Length > 0).Take(3))}";

        // 1) 모달: 설정 S-8
        var settings = new SettingsDialog(new SettingsViewModel(h.Vm.Settings, ["Arial"], () => Task.CompletedTask), _ => Task.FromResult(string.Empty));
        var modal = settings.ShowDialog(h.Window);
        Harness.Pump();
        sb.AppendLine($"- 모달 S-8 열린 상태 한국어: {Cap(settings)}");
        Lab.Switch(h, en, true);
        Harness.Pump();
        settings.UpdateLayout();
        sb.AppendLine($"- 모달 S-8 열린 채 전환 후: {Cap(settings)}");
        sb.AppendLine($"  → 모달의 DynamicResource 문구도 전환 즉시 바뀐다(Avalonia 는 모달이어도 리소스 트리는 같다). 설계(5.10.4)는 \"이미 열린 모달은 안 바뀐다\"를 기대값으로 두었지만 **실제로는 바뀐다**: 문구가 섞일 일은 없고(오히려 일관), 단 VM 이 값으로 쥔 문구(ComboBox 글꼴 선택 `FontChoices.Label` 등)는 안 바뀐다.");
        var mainTitle = h.Window.Title;
        sb.AppendLine($"- 같은 순간 주 창 제목: {mainTitle}");
        Lab.Switch(h, en, false);
        settings.Close();
        await modal;

        // 2) 비모달(Show): 도움말
        var help = new HelpDialog(new HelpViewModel(0), null);
        help.Show();
        Harness.Pump();
        sb.AppendLine($"- 비모달(Show) 도움말 한국어: {Cap(help)}");
        Lab.Switch(h, en, true);
        Harness.Pump();
        sb.AppendLine($"- 비모달 도움말 열린 채 전환 후: {Cap(help)}");
        help.Close();
        Lab.Switch(h, en, false);

        // 3) 오류 대화상자(S-3): 모델이 문구를 문자열로 쥠
        var model = new MessageDialogModel(Strings.Get("error.CorruptFile.title"), MessageIcon.Error, [Strings.Get("error.CorruptFile")], [new DialogButton("ok", Strings.Get("btn.ok"), true, true)], "S3.Error.Test");
        var msg = new MessageDialog(model, null);
        msg.Show();
        Harness.Pump();
        sb.AppendLine($"- 오류 대화상자 한국어: {Cap(msg)}");
        Lab.Switch(h, en, true);
        Harness.Pump();
        sb.AppendLine($"- 오류 대화상자 열린 채 전환 후: {Cap(msg)}  → 제목·본문·단추 문구는 모델이 문자열로 쥐고 있어 안 바뀐다(닫고 다시 열면 새 언어). 설계가 허용하는 \"모달은 닫힌 뒤\" 경로와 일치.");
        msg.Close();
        Lab.Switch(h, en, false);

        // 새로 열면 새 언어
        Lab.Switch(h, en, true);
        var model2 = new MessageDialogModel(Strings.Get("error.CorruptFile.title"), MessageIcon.Error, [Strings.Get("error.CorruptFile")], [new DialogButton("ok", Strings.Get("btn.ok"), true, true)], "S3.Error.Test");
        var msg2 = new MessageDialog(model2, null);
        msg2.Show();
        Harness.Pump();
        sb.AppendLine($"- 영어 상태에서 새로 연 오류 대화상자: {Cap(msg2)}");
        msg2.Close();
        Lab.Switch(h, en, false);
        Lab.Write("sp11-step5-dialogs.md", sb);
        h.Dispose();
    }
}
