using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

internal static class CompareLab
{
    /// <summary>선 n개 도면 A와, 4개 중 1개 삭제·1개 변경(이동)·n/8 추가한 B로 비교를 연다(차이 약 n/2 + n/8 건).</summary>
    public static async Task OpenCompare(Harness h, int n)
    {
        var linesA = Enumerable.Range(1, n).Select(i => Sample.Line((ulong)i + 1000, i, 0, i, 10)).ToList<Entity>();
        var linesB = new List<Entity>();
        for (var i = 1; i <= n; i++)
        {
            if (i % 4 == 0)
            {
                continue;
            }

            linesB.Add(i % 4 == 1 ? Sample.Line((ulong)i + 1000, i, 0, i, 12) : Sample.Line((ulong)i + 1000, i, 0, i, 10));
        }

        for (var i = 0; i < n / 8; i++)
        {
            linesB.Add(Sample.Line((ulong)(n + i + 5000), i, 50, i + 3, 55));
        }

        var a = h.OpenFake("샘플-A.dwg", Sample.Doc(Sample.Model(linesA)));
        var b = h.OpenFake("샘플-B.dwg", Sample.Doc(Sample.Model(linesB)));
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare, 60000);
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        await Harness.PumpUntil(() => h.Vm.Compare is not null, 120000);
        Harness.Pump();
    }
}

public class Sp11B
{
    private sealed record Probe(string Name, Func<string> Read, string Kind);

    [AvaloniaFact]
    public async Task Step2_UpdatePoints_S4()
    {
        var sb = new StringBuilder("# SP-11 단계 2·3: 갱신 지점 표 (S-4, 원 데이터)\n\n");
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("샘플-브래킷.dwg", Sample.Doc(Sample.TwelveKinds())));
        Harness.Pump();
        h.Vm.SetStatus(Strings.Get("status.ready"));
        h.Vm.AddNotice(new NoticeViewModel(NoticeKind.Info, Strings.Get("notice.nonDwgDrop"), "S1.Notice.NonDwg"));
        Harness.Pump();
        var w = h.Window;
        var fileMenu = Lab.ById<MenuItem>(w, "S4.Menu.File")!;
        fileMenu.Open();
        Harness.Pump();
        var popup = fileMenu.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
        sb.AppendLine($"- 파일 메뉴 열림: {fileMenu.IsSubMenuOpen}, Popup={(popup is null ? "없음" : "있음, IsOpen=" + popup.IsOpen)}, Child={popup?.Child?.GetType().Name}");
        IEnumerable<string> PopupTexts() => popup?.Child is { } c ? c.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? string.Empty).Where(t => t.Length > 0).Take(4) : [];

        // 컨텍스트 메뉴(레이어 목록)
        var layerList = Lab.ById<ListBox>(w, "S4.Layers.List")!;
        var cm = layerList.ContextMenu!;
        // 툴팁
        var layerTitle = Lab.Walk(w).OfType<TextBlock>().First(t => t.Text == Strings.Get("panel.layers"));
        ToolTip.SetIsOpen(layerTitle, true);
        Harness.Pump();
        var ttProp = typeof(ToolTip).GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Select(f => f.Name).ToList();
        sb.AppendLine($"- 툴팁 열림(IsOpen): {ToolTip.GetIsOpen(layerTitle)} / ToolTip 정적 필드: {string.Join(",", ttProp)}");
        string ToolTipContent()
        {
            var f = typeof(ToolTip).GetField("ToolTipProperty", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (f?.GetValue(null) is AvaloniaProperty p && layerTitle.GetValue(p) is ToolTip t)
            {
                return "ToolTip.Content=" + Lab.Text(t.Content);
            }

            return "(ToolTip 개체 접근 실패) Tip=" + Lab.Text(ToolTip.GetTip(layerTitle));
        }

        var editBarSelect = Lab.ById<Button>(w, "S4.EditBar.Select")!;
        var probes = new List<Probe>
        {
            new("메뉴 Header (닫힘) S4.Menu.Edit", () => Lab.Text(Lab.ById<MenuItem>(w, "S4.Menu.Edit")!.Header), "DynamicResource"),
            new("메뉴 Header (열린 메뉴) S4.Menu.File.Open", () => Lab.Text(Lab.ById<MenuItem>(w, "S4.Menu.File.Open")!.Header), "DynamicResource"),
            new("열린 메뉴 팝업의 실제 그려진 글자(첫 4개)", () => string.Join(" | ", PopupTexts()), "DynamicResource(팝업 시각 트리)"),
            new("툴팁(열려 있는 동안) layerVisibilityNotSaved", ToolTipContent, "ToolTip.Tip=DynamicResource"),
            new("ToolTip.Tip 값(레이어 제목)", () => Lab.Text(ToolTip.GetTip(layerTitle)), "DynamicResource"),
            new("컨텍스트 메뉴 항목 Header (닫혀 있을 때: 트리에 붙기 전)", () => Lab.Text(cm.Items.OfType<MenuItem>().First().Header), "DynamicResource(트리 밖)"),
            new("창 제목 Title (바인딩 WindowTitle)", () => w.Title ?? string.Empty, "VM => 속성식"),
            new("도구 모음 단추 Content btn.open", () => Lab.Text(Lab.ById<Button>(w, "S4.Toolbar.Open")!.Content), "DynamicResource"),
            new("패널 제목 panel.layers", () => layerTitle.Text ?? string.Empty, "DynamicResource"),
            new("상태 표시줄 Status.Message (VM에 저장한 문구)", () => Lab.ById<TextBlock>(w, "S4.Status.Message")!.Text ?? string.Empty, "VM 저장 문구(SetStatus(Strings.Get))"),
            new("알림 띠 텍스트(VM에 저장한 문구)", () => Lab.Text(Lab.Walk(w).OfType<TextBlock>().FirstOrDefault(t => t.Text is { } s && s.Contains("DWG", StringComparison.Ordinal) && Lab.Walk(w).OfType<Control>().Any(c => Lab.Id(c) == "S1.Notice.NonDwg"))?.Text), "VM 저장 문구(NoticeViewModel)"),
            new("상태 표시줄 배율 TextBlock (바인딩 ScaleText)", () => Lab.Walk(w).OfType<TextBlock>().FirstOrDefault(t => (t.Text ?? "").Contains("배율", StringComparison.Ordinal))?.Text ?? "(없음)", "VM => 속성식(바인딩)"),
            new("상태 표시줄 선택 개수 TextBlock (바인딩 SelectionText)", () => Lab.Walk(w).OfType<TextBlock>().FirstOrDefault(t => (t.Text ?? "").Contains("선택 0", StringComparison.Ordinal))?.Text ?? "(없음)", "VM => 속성식(바인딩)"),
            new("코드 비하인드/VM이 부르는 Strings.Get(\"menu.file\")", () => Strings.Get("menu.file"), "Strings 영구 캐시"),
            new("편집 막대 AutomationProperties.Name(속성값)", () => AutomationProperties.GetName(editBarSelect) ?? "(null)", "AutomationName(DynamicResource)"),
            new("편집 막대 UIA 피어 GetName()", () => ControlAutomationPeer.CreatePeerForElement(editBarSelect).GetName() ?? "(null)", "AutomationName(피어)"),
            new("메뉴 Edit UIA 피어 GetName()", () => ControlAutomationPeer.CreatePeerForElement(Lab.ById<MenuItem>(w, "S4.Menu.Edit")!).GetName() ?? "(null)", "AutomationName(피어, Header에서 파생)"),
            new("편집 막대 툴팁(Binding BarSelectTip, VM 문자열)", () => Lab.Text(ToolTip.GetTip(editBarSelect)), "VM 문자열(Strings.Get)"),
        };
        string Ids() => string.Join(",", Lab.Walk(w).OfType<Control>().Select(Lab.Id).Where(s => s.Length > 0).OrderBy(s => s, StringComparer.Ordinal));
        var idsBefore = Ids();
        var snap0 = probes.Select(p => p.Read()).ToList();

        var en = Lab.PartialEnglish();
        sb.AppendLine($"- 영어 덧씌움 사전(시험용 부분 번역): {en.Count}키 (접두사 {string.Join(" ", Lab.PartialPrefixes)})\n");
        Application.Current!.Resources.MergedDictionaries.Add(en);
        Harness.Pump();
        var snap1 = probes.Select(p => p.Read()).ToList();
        Lab.ClearStringsCache();
        Harness.Pump();
        var snap2 = probes.Select(p => p.Read()).ToList();
        Lab.RaiseAll(h.Vm);
        Lab.RaiseAll(h.Vm.Drawing);
        Harness.Pump();
        var snap3 = probes.Select(p => p.Read()).ToList();

        sb.AppendLine("| 지점 | 방식 | ① 한국어 | ② 사전만 추가 | ③ +Strings 캐시 비움 | ④ +PropertyChanged(\"\") | 최종 판정 |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        var notUpdated = new List<string>();
        for (var i = 0; i < probes.Count; i++)
        {
            var upd = snap3[i] != snap0[i] && snap3[i].Contains("EN:", StringComparison.Ordinal);
            var verdict = upd ? "갱신됨" : (snap3[i] == snap0[i] ? "**안 바뀜**" : "바뀜(영어 아님?)");
            if (!upd)
            {
                notUpdated.Add(probes[i].Name);
            }

            string C(string s) => s.Replace("|", "/").Replace("\n", " ");
            sb.AppendLine($"| {probes[i].Name} | {probes[i].Kind} | {C(snap0[i])} | {C(snap1[i])} | {C(snap2[i])} | {C(snap3[i])} | {verdict} |");
        }

        sb.AppendLine($"\n- AutomationId 집합 전후 동일: {idsBefore == Ids()} (개수 {idsBefore.Split(',').Length})");
        sb.AppendLine($"- 안 바뀐 지점: {string.Join("; ", notUpdated)}");

        // 컨텍스트 메뉴 열린 채 전환
        fileMenu.Close();
        Harness.Pump();
        Application.Current!.Resources.MergedDictionaries.Remove(en);
        Lab.ClearStringsCache();
        Lab.RaiseAll(h.Vm);
        Harness.Pump();
        cm.Open(layerList);
        Harness.Pump();
        var cmItem = cm.Items.OfType<MenuItem>().First();
        var before = Lab.Text(cmItem.Header);
        Application.Current!.Resources.MergedDictionaries.Add(en);
        Lab.ClearStringsCache();
        Harness.Pump();
        var cmPopupTexts = cm.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? string.Empty).Where(t => t.Length > 0).Take(3);
        sb.AppendLine($"- 컨텍스트 메뉴 열린 채 전환: IsOpen={cm.IsOpen}, 항목 Header {before} → {Lab.Text(cmItem.Header)}, 그려진 글자 {string.Join(" | ", cmPopupTexts)}");
        cm.Close();
        Application.Current!.Resources.MergedDictionaries.Remove(en);
        Lab.ClearStringsCache();
        Lab.Write("sp11-step2-updatepoints-s4.md", sb);
        h.Dispose();
    }
}
