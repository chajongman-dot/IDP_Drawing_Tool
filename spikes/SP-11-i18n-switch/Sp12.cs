using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

public class Sp12
{
    private sealed record Screen(string Name, bool Main, Func<Harness, Task<List<Window>>> Build);

    private static string ShotDir()
    {
        var root = Directory.GetParent(Lab.ReportDir())!.Parent!.FullName;
        var d = Path.Combine(root, "docs", "spikes", "sp12-screenshots");
        Directory.CreateDirectory(d);
        return d;
    }

    private static List<Screen> Screens() =>
    [
        new("S1-start", true, h =>
        {
            h.Vm.AddNotice(new NoticeViewModel(NoticeKind.Warning, Strings.Get("notice.settingsReset"), "S1.Notice.SettingsReset"));
            return Task.FromResult(new List<Window> { h.Window });
        }),
        new("S4-view", true, async h =>
        {
            await h.Vm.OpenPathAsync(h.OpenFake("샘플-브래킷.dwg", Sample.Doc(Sample.TwelveKinds())));
            h.Vm.Drawing!.Session.Selection.Set([Sample.H(2)]);
            h.Vm.AddNotice(new NoticeViewModel(NoticeKind.Warning, Strings.Get("notice.readOnly.HandleSeedInvalid"), "S4.Notice.ReadOnly"));
            h.Vm.SetStatus(Strings.Format("status.styleChanged.both", ("n", 3)), 600);
            return [h.Window];
        }),
        new("S4-rotate-prompt", true, async h =>
        {
            await h.Vm.OpenPathAsync(h.OpenFake("샘플-브래킷.dwg", Sample.Doc(Sample.TwelveKinds())));
            h.Vm.Drawing!.Session.Selection.Set([Sample.H(2), Sample.H(3)]);
            h.Vm.StartEditCommand.Execute("Rotate");
            return [h.Window];
        }),
        new("S6-compare", true, async h =>
        {
            await CompareLab.OpenCompare(h, 40);
            h.Vm.Compare!.SelectedRow = h.Vm.Compare.Rows[0];
            h.Vm.AddNotice(new NoticeViewModel(NoticeKind.Info, Strings.Format("notice.skippedEntities", ("n", 3), ("kinds", "…")), "S6.Notice.Skipped"));
            return [h.Window];
        }),
        new("S5-compare-setup", false, h =>
        {
            var vm = new CompareSetupViewModel(h.Files, h.FileDialog, null, null, new CompareDefaults(), ["A", "B"], true, ["0"]);
            return Task.FromResult(new List<Window> { new CompareSetupDialog(vm) });
        }),
        new("S8-settings", false, h => Task.FromResult(Enumerable.Range(0, 4).Select(i =>
        {
            var vm = new SettingsViewModel(h.Vm.Settings, ["Arial", "Malgun Gothic"], () => Task.CompletedTask) { SelectedCategory = i };
            return (Window)new SettingsDialog(vm, _ => Task.FromResult(string.Empty));
        }).ToList())),
        new("S3-error-long", false, h =>
        {
            var m = new MessageDialogModel(Strings.Get("error.SessionCorrupted.title"), MessageIcon.Error, [Strings.Get("error.SessionCorrupted")],
                [new DialogButton("close", Strings.Get("btn.closeDrawing"), true, false, "S3.Close"), new DialogButton("ok", Strings.Get("btn.ok"), false, true, "S3.Ok")], "S3.Error.Test", FileLine: "샘플-브래킷.dwg", ShowLogHint: true, ShowLogFolderButton: true);
            var m2 = new MessageDialogModel(Strings.Get("warn.FileTooLarge.title"), MessageIcon.Warning, [Strings.Format("warn.FileTooLarge", ("n", 250))],
                [new DialogButton("go", Strings.Get("btn.continueOpen"), true, false, "S3.Go"), new DialogButton("no", Strings.Get("btn.cancel"), false, true, "S3.No")], "S3.Warn.Test");
            return Task.FromResult(new List<Window> { new MessageDialog(m, null), new MessageDialog(m2, null) });
        }),
        new("S11-help", false, h => Task.FromResult(Enumerable.Range(0, 3).Select(i => (Window)new HelpDialog(new HelpViewModel(i), null)).ToList())),
        new("S7-save-version", false, h => Task.FromResult(new List<Window>
        {
            new SaveVersionDialog(new SaveVersionViewModel(DwgVersion.AC1015, "샘플-구형.dwg", true, true, SaveVersionPolicy.WritableVersions, DwgVersion.AC1032)),
            new SaveVersionDialog(new SaveVersionViewModel(DwgVersion.AC1018, "샘플-구형.dwg", false, false, SaveVersionPolicy.WritableVersions, DwgVersion.AC1032)),
        })),
        new("S12-style", false, async h =>
        {
            await h.Vm.OpenPathAsync(h.OpenFake("샘플-브래킷.dwg", Sample.Doc(Sample.TwelveKinds())));
            var d = h.Vm.Drawing!;
            var vm = new StyleDialogViewModel(d.Model, [Sample.H(1), Sample.H(5), Sample.H(11)], (_, _) => throw new InvalidOperationException());
            return [new StyleDialog(vm)];
        }),
        new("S10-text-edit", false, async h =>
        {
            await h.Vm.OpenPathAsync(h.OpenFake("샘플-브래킷.dwg", Sample.Doc(Sample.TwelveKinds())));
            return [new TextEditDialog(new TextEditViewModel(h.Vm.Drawing!.Model.Find(Sample.H(7))!)), new TextEditDialog(new TextEditViewModel(h.Vm.Drawing.Model.Find(Sample.H(8))!))];
        }),
        new("S9-font-report", false, h => Task.FromResult(new List<Window>
        {
            new FontReportDialog(new FontReportDialogModel("샘플-브래킷.dwg",
            [
                new FontReportRow("Standard", "txt.shx", new ResolvedFont("Malgun Gothic", FontSource.Default)),
                new FontReportRow("Notes", "romans.shx", new ResolvedFont("Arial", FontSource.Mapped)),
                new FontReportRow("Title", "Arial", new ResolvedFont("Arial", FontSource.TrueType)),
            ])),
        })),
    ];

    private static readonly (string Name, Func<ResourceDictionary?> Make)[] Variants =
    [
        ("ko", () => null),
        ("p15", () => Lab.Overlay((k, v) => Pseudo.HangulCount(v) > 0 ? Pseudo.Make(k, v, 1.5) : null)),
        ("p20", () => Lab.Overlay((k, v) => Pseudo.HangulCount(v) > 0 ? Pseudo.Make(k, v, 2.0) : null)),
        ("p25", () => Lab.Overlay((k, v) => Pseudo.HangulCount(v) > 0 ? Pseudo.Make(k, v, 2.5) : null)),
        ("p30", () => Lab.Overlay((k, v) => Pseudo.HangulCount(v) > 0 ? Pseudo.Make(k, v, 3.0) : null)),
        ("real", () => Lab.Overlay((k, _) => RealEn.Map.TryGetValue(k, out var e) ? e : null)),
        ("short", () => Lab.Overlay((k, _) => RealEn.Short.TryGetValue(k, out var e) ? e : RealEn.Map.TryGetValue(k, out var e2) ? e2 : null)),
    ];

    [AvaloniaFact]
    public async Task Step_Layout_AllScreens()
    {
        var sb = new StringBuilder("# SP-12 원 데이터: 화면 × 변형 판정\n\n");
        var shots = ShotDir();
        var all = new Dictionary<(string Screen, string Variant), List<Finding>>();
        var metrics = new Dictionary<(string Screen, string Variant), Dictionary<string, double>>();
        var toolbars = new Dictionary<(string Screen, string Variant), string>();
        var koPairs = Lab.KoPairs();
        var hangulN = koPairs.Sum(p => Pseudo.HangulCount(p.Value));
        var missingReal = RealEn.Map.Keys.Where(k => koPairs.All(p => p.Key != k)).ToList();
        sb.AppendLine($"- 사전 641키 중 한글 포함 {koPairs.Count(p => Pseudo.HangulCount(p.Value) > 0)}키, 한글 글자 합계 n={hangulN:N0}. 실제 영어 후보 {RealEn.Map.Count}키(사전에 없는 키 {missingReal.Count}: {string.Join(",", missingReal)})");
        foreach (var (vname, make) in Variants)
        {
            var overlay = make();
            if (overlay is not null)
            {
                var chars = overlay.Where(kv => kv.Value is string).Sum(kv => ((string)kv.Value!).Length);
                sb.AppendLine($"- 변형 {vname}: 덧씌움 {overlay.Count}키, 영문 글자 수 합계 {chars:N0}");
                Application.Current!.Resources.MergedDictionaries.Add(overlay);
            }

            Lab.ClearStringsCache();
            foreach (var scr in Screens())
            {
                var h = Harness.Create();
                try
                {
                    h.Window.Width = 1024;
                    h.Window.Height = 680;
                    Harness.Pump(5);
                    var wins = await scr.Build(h);
                    var findings = new List<Finding>();
                    var idx = 0;
                    foreach (var w in wins)
                    {
                        if (!scr.Main)
                        {
                            w.Show();
                        }

                        Harness.Pump(5);
                        w.UpdateLayout();
                        Harness.Pump(2);
                        var r = Audit.Run(w, scr.Name + (wins.Count > 1 ? "#" + idx : string.Empty), scr.Main);
                        if (scr.Main)
                        {
                            Audit.RowMetrics(w, r);
                            metrics[(scr.Name, vname)] = r.Metrics;
                            if (Lab.ById<Button>(w, "S4.Toolbar.Open") is { } ob)
                            {
                                var spn = ob.GetVisualAncestors().OfType<StackPanel>().Last(x => x.GetVisualParent() is Border);
                                var items = spn.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.GetVisualAncestors().OfType<StackPanel>().Contains(spn)).Select(b => $"{Audit.ButtonText(b)}={b.Bounds.Width:F0}").ToList();
                                toolbars[(scr.Name, vname)] = string.Join(" / ", items);
                            }
                        }
                        else
                        {
                            r.Metrics["dialogW"] = w.Bounds.Width;
                        }

                        findings.AddRange(r.Findings.Select(f => f with { Key = (wins.Count > 1 ? $"[{idx}]" : string.Empty) + f.Key }));
                        if (vname is "ko" or "p20" or "p25" or "real" or "short")
                        {
                            w.CaptureRenderedFrame()?.Dispose();
                            Harness.Pump(2);
                            using var frame = w.CaptureRenderedFrame();
                            frame?.Save(Path.Combine(shots, $"{scr.Name}{(wins.Count > 1 ? "-" + idx : string.Empty)}-{vname}.png"));
                        }

                        if (!scr.Main)
                        {
                            sb.AppendLine($"  - {vname} {scr.Name}{(wins.Count > 1 ? "#" + idx : string.Empty)}: 창 {w.Bounds.Width:F0}×{w.Bounds.Height:F0}");
                            w.Close();
                        }

                        idx++;
                    }

                    all[(scr.Name, vname)] = findings;
                }
                finally
                {
                    h.Dispose();
                }
            }

            if (overlay is not null)
            {
                Application.Current!.Resources.MergedDictionaries.Remove(overlay);
            }

            Lab.ClearStringsCache();
        }

        // 결과표
        sb.AppendLine("\n## 판정 건수 (잘림 CLIP/TRIM/WRAPCLIP/CUT, 겹침 OVERLAP, 스크롤 HSCROLL/VSCROLL, 창 밖 OFFSCREEN/TOOBIG)\n");
        sb.AppendLine("| 화면 | 변형 | CLIP | TRIM(말줄임) | WRAPCLIP | CUT | OVERLAP | HSCROLL | VSCROLL | OFFSCREEN | TOOBIG |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var scr in Screens())
        {
            foreach (var (vname, _) in Variants)
            {
                var f = all[(scr.Name, vname)];
                int C(string k) => f.Count(x => x.Kind == k);
                sb.AppendLine($"| {scr.Name} | {vname} | {C("CLIP")} | {C("TRIM")} | {C("WRAPCLIP")} | {C("CUT")} | {C("OVERLAP")} | {C("HSCROLL")} | {C("VSCROLL")} | {C("OFFSCREEN")} | {C("TOOBIG")} |");
            }
        }

        sb.AppendLine("\n## 한국어 기준선 대비 새로 생긴 지점 (키 = 가장 가까운 AutomationId/컨트롤종류#순번)\n");
        foreach (var vname in new[] { "p15", "p20", "p25", "p30", "real", "short" })
        {
            sb.AppendLine($"### {vname}\n");
            foreach (var scr in Screens())
            {
                var baseKeys = all[(scr.Name, "ko")].Select(x => x.Kind + "|" + x.Key).ToHashSet();
                var news = all[(scr.Name, vname)].Where(x => !baseKeys.Contains(x.Kind + "|" + x.Key)).ToList();
                if (news.Count == 0)
                {
                    continue;
                }

                sb.AppendLine($"- **{scr.Name}** ({news.Count}건)");
                foreach (var n in news.Take(25))
                {
                    sb.AppendLine($"  - {n.Kind} `{n.Key}`: {n.Detail}");
                }

                if (news.Count > 25)
                {
                    sb.AppendLine($"  - … 외 {news.Count - 25}건");
                }
            }
        }

        sb.AppendLine("\n## 한국어 기준선에 이미 있는 지점(영어와 무관)\n");
        foreach (var scr in Screens())
        {
            foreach (var f in all[(scr.Name, "ko")].Take(15))
            {
                sb.AppendLine($"- {scr.Name} {f.Kind} `{f.Key}`: {f.Detail}");
            }
        }

        sb.AppendLine("\n## 폭 여유 (px). 언어 컨트롤 132 + 오른쪽 여백 8 + 간격 8 = 148 을 메뉴 줄에서 미리 뺀 값\n");
        sb.AppendLine("| 화면 | 변형 | 메뉴 필요 | 메뉴 가용(1024−148) | 메뉴 여유 | 도구모음 필요 | 도구모음 가용 | 도구모음 여유 | 도구모음 단추 글자합 | 상태줄 왼쪽 | 상태 메시지 폭 | 상태줄 여유 |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var scr in Screens().Where(s => s.Main))
        {
            foreach (var (vname, _) in Variants)
            {
                var m = metrics[(scr.Name, vname)];
                string G(string k) => m.TryGetValue(k, out var v) ? v.ToString("F0") : "-";
                sb.AppendLine($"| {scr.Name} | {vname} | {G("menuNeed")} | {G("menuAvail")} | {G("menuSpare")} | {G("toolbarNeed")} | {G("toolbarAvail")} | {G("toolbarSpare")} | {G("toolbarTextSum")} | {G("statusLeft")} | {G("statusMsg")} | {G("statusSpare")} |");
            }
        }

        sb.AppendLine("\n## 도구 모음 단추별 폭 (px, `글자=폭`)\n");
        foreach (var scr in Screens().Where(x => x.Main))
        {
            foreach (var vname in new[] { "ko", "real", "short" })
            {
                if (toolbars.TryGetValue((scr.Name, vname), out var tb))
                {
                    sb.AppendLine($"- {scr.Name} {vname}: {tb}");
                }
            }
        }

        Lab.Write("sp12-layout.md", sb);
    }
}
