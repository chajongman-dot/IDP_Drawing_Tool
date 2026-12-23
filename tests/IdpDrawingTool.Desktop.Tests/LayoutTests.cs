using System.Diagnostics;
using System.Globalization;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;
using Xunit.Abstractions;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>
/// 화면 언어 선택(F-40) 구현 단위 ③ 시험: 1024x680 레이아웃(L-H22), 고정 폭 정적 검사, 상태 표시줄 말줄임, 전환 시간·왕복(L-H03·L-H04),
/// 기호 아이콘화(L-H25), 스크린샷(L-H24), 도면 안 데이터 불변(L-H16), 오류 화면 S-3(L-H26), S-6 스크롤 유지.
/// 언어를 바꾸므로 한 컬렉션으로 직렬화하고 끝에서 한국어로 복원한다.
/// </summary>
[Collection("Language")]
public class LayoutTests(ITestOutputHelper output)
{
    private const double MaxW = 1024;
    private const double MaxH = 680;

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IdpDrawingTool.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }

    private static void Restore() => StringTable.Install(AppLanguage.Ko);

    // ---- 화면 만들기 ------------------------------------------------------------------

    private static DrawingModel TwoLines(double endX) => new(
        new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
        [new Layer("0", CadColor.FromAci(7), "Continuous", true, false, false, Sample.H(0x10))],
        [Sample.Line(1, 0, 0, 10, 0), Sample.Line(2, 0, 5, endX, 5)], null, null, null);

    private static async Task<Harness> CompareReadyAsync(string language, DrawingModel? a = null, DrawingModel? b = null)
    {
        var h = Harness.Create(language: language);
        var fa = h.OpenFake("a.dwg", Sample.Doc(a ?? TwoLines(12)));
        var fb = h.OpenFake("b.dwg", Sample.Doc(b ?? TwoLines(15)));
        h.Dialogs.OnCompareSetup = async s =>
        {
            s.FileA = fa;
            s.FileB = fb;
            await Harness.PumpUntil(() => s.CanCompare);
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        Harness.Pump(6);
        Assert.NotNull(h.Vm.Compare);
        return h;
    }

    private static async Task<Harness> OpenedAsync(string language)
    {
        var h = Harness.Create(language: language);
        await h.Vm.OpenPathAsync(h.OpenFake("sample.dwg", Sample.Doc(Sample.TwelveKinds())));
        Harness.Pump();
        return h;
    }

    private static void Size(Window w, double width = MaxW, double height = MaxH)
    {
        w.Width = width;
        w.Height = height;
        Harness.Pump();
    }

    /// <summary>한 언어로 시험 화면(주 창 3종·대화상자)을 하나씩 만들어 <paramref name="visit"/>에 넘기고 닫는다.</summary>
    private static async Task ForEachScreenAsync(string language, Func<string, Window, Task> visit)
    {
        using (var h = Harness.Create(language: language))
        {
            Size(h.Window);
            await visit("S-1", h.Window);
        }

        using (var h = await OpenedAsync(language))
        {
            Size(h.Window);
            await visit("S-4", h.Window);
        }

        using (var h = await CompareReadyAsync(language))
        {
            Size(h.Window);
            h.Vm.Compare!.SelectedRow = h.Vm.Compare.Rows[0];
            Harness.Pump();
            await visit("S-6", h.Window);
        }

        using (var h = Harness.Create(language: language))
        {
            for (var tab = 0; tab < 3; tab++)
            {
                var d = new HelpDialog(new HelpViewModel(tab), null);
                d.Show();
                Harness.Pump(4);
                await visit("S-11-" + tab, d);
                d.Close();
            }

            for (var cat = 0; cat < 4; cat++)
            {
                var model = new SettingsViewModel(h.Vm.Settings, ["Arial"], () => Task.CompletedTask, null, h.Localization) { SelectedCategory = cat };
                var d = new SettingsDialog(model, _ => Task.FromResult("cancel"));
                d.Show();
                Harness.Pump(4);
                await visit("S-8-" + cat, d);
                d.Close();
            }

            var msg = new MessageDialog(ErrorPresenter.Error(ErrorCode.CorruptFile, "x.dwg"), null);
            msg.Show();
            Harness.Pump(4);
            await visit("S-3", msg);
            msg.Close();
        }

        using (var h = Harness.Create(language: language))
        {
            var fa = h.OpenFake("a.dwg", Sample.Doc(TwoLines(12)));
            var fb = h.OpenFake("b.dwg", Sample.Doc(TwoLines(15)));
            CompareSetupDialog? dialog = null;
            h.Dialogs.OnCompareSetup = async s =>
            {
                s.FileA = fa;
                s.FileB = fb;
                await Harness.PumpUntil(() => s.CanCompare);
                dialog = new CompareSetupDialog(s);
                dialog.Show();
                Harness.Pump(4);
                await visit("S-5", dialog);
                dialog.Close();
                return false;
            };
            await h.Vm.RunCompareAsync(false);
            Assert.NotNull(dialog);
        }
    }

    // ---- 레이아웃 감사(스파이크 SP-12 Audit 방식 이식, 제품 코드 참조 없음) ------------------

    private static string NearestId(Visual v)
    {
        for (Visual? c = v; c is not null; c = c.GetVisualParent())
        {
            if (c is Control ctl && AutomationProperties.GetAutomationId(ctl) is { Length: > 0 } id)
            {
                return id;
            }
        }

        return "(Window)";
    }

    private static Rect InRoot(Visual v, Visual root)
    {
        var p = v.TranslatePoint(new Point(0, 0), root) ?? new Point(double.NaN, double.NaN);
        return new Rect(p, v.Bounds.Size);
    }

    private static double Natural(string text, TextBlock tb)
    {
        var tf = new Typeface(tb.FontFamily, tb.FontStyle, tb.FontWeight, tb.FontStretch);
        return new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, tb.FontSize, Brushes.Black).Width;
    }

    /// <summary>위반 키(언어와 무관한 위치 식별자) → 설명. 말줄임(TRIM)은 설계상 허용이라 위반이 아니다.</summary>
    private static Dictionary<string, string> Audit(Window win, bool isMain)
    {
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        var rootRect = new Rect(0, 0, win.ClientSize.Width, win.ClientSize.Height);
        var order = win.GetVisualDescendants().ToList();
        string Key(Visual v, string kind) => $"{kind}:{NearestId(v)}/{v.GetType().Name}@{order.IndexOf(v)}";
        var rects = new List<(TextBlock Tb, Rect Rect, double Nat, string Text)>();

        foreach (var tb in order.OfType<TextBlock>())
        {
            var text = tb.Text ?? string.Empty;
            if (tb is Avalonia.Controls.Primitives.AccessText)
            {
                text = text.Replace("_", string.Empty, StringComparison.Ordinal);
            }

            if (!tb.IsEffectivelyVisible || text.Length == 0 || tb.Bounds.Width <= 0)
            {
                continue;
            }

            var rect = InRoot(tb, win);
            var scrollRects = tb.GetVisualAncestors().OfType<ScrollContentPresenter>().Select(a => InRoot(a, win)).ToList();
            var visible = scrollRects.Aggregate(rect, (acc, sr) => acc.Intersect(sr));
            if (scrollRects.Count > 0 && (visible.Width <= 0.5 || visible.Height <= 0.5))
            {
                continue; // 스크롤로 가려진 글자는 판정하지 않는다
            }

            var wraps = tb.TextWrapping != TextWrapping.NoWrap;
            var nat = Natural(text, tb);
            rects.Add((tb, visible, nat, text));
            if (!wraps && nat > tb.Bounds.Width + 0.75 && tb.TextTrimming == TextTrimming.None)
            {
                found[Key(tb, "CLIP")] = $"'{Trunc(text)}' 필요 {nat:F0}px > 할당 {tb.Bounds.Width:F0}px";
            }

            var shown = new Rect(rect.X, rect.Y, Math.Min(nat, rect.Width), rect.Height);
            foreach (var a in tb.GetVisualAncestors())
            {
                if (a is ScrollContentPresenter || (a is Control c && c.ClipToBounds))
                {
                    var ar = InRoot(a, win);
                    if (shown.Right > ar.Right + 0.75 && tb.TextTrimming == TextTrimming.None)
                    {
                        found[Key(tb, "CUT")] = $"'{Trunc(text)}' 가 {a.GetType().Name} 경계 밖 (우 {shown.Right - ar.Right:F0})";
                        break;
                    }
                }
            }

            if (shown.Right > rootRect.Right + 0.75 && tb.TextTrimming == TextTrimming.None)
            {
                found[Key(tb, "OFFSCREEN")] = $"'{Trunc(text)}' 창 밖 (우 {shown.Right - rootRect.Right:F0})";
            }
        }

        for (var i = 0; i < rects.Count; i++)
        {
            for (var j = i + 1; j < rects.Count; j++)
            {
                var (a, b) = (rects[i], rects[j]);
                if (a.Tb.GetVisualAncestors().Contains(b.Tb) || b.Tb.GetVisualAncestors().Contains(a.Tb))
                {
                    continue;
                }

                var ra = new Rect(a.Rect.X, a.Rect.Y, Math.Min(a.Nat, a.Rect.Width), a.Rect.Height);
                var rb = new Rect(b.Rect.X, b.Rect.Y, Math.Min(b.Nat, b.Rect.Width), b.Rect.Height);
                var inter = ra.Intersect(rb);
                if (inter.Width > 1.5 && inter.Height > 4)
                {
                    found[Key(a.Tb, "OVERLAP") + "~" + Key(b.Tb, "o")] = $"'{Trunc(a.Text)}' <-> '{Trunc(b.Text)}' 겹침 {inter.Width:F0}x{inter.Height:F0}px";
                }
            }
        }

        foreach (var sv in order.OfType<ScrollViewer>())
        {
            if (!sv.IsEffectivelyVisible || sv.GetVisualAncestors().OfType<ListBox>().Any())
            {
                continue;
            }

            if (sv.HorizontalScrollBarVisibility != Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled && sv.Extent.Width > sv.Viewport.Width + 0.75)
            {
                found[Key(sv, "HSCROLL")] = $"가로 스크롤 (Extent {sv.Extent.Width:F0} > {sv.Viewport.Width:F0})";
            }

            if (sv.VerticalScrollBarVisibility != Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
                && sv.Extent.Height > sv.Viewport.Height + 0.75 && !sv.GetVisualAncestors().OfType<ItemsControl>().Any())
            {
                found[Key(sv, "VSCROLL")] = $"세로 스크롤 (Extent {sv.Extent.Height:F0} > {sv.Viewport.Height:F0})";
            }
        }

        if (!isMain && (win.Bounds.Width > MaxW || win.Bounds.Height > MaxH))
        {
            found["TOOBIG:" + win.GetType().Name] = $"대화상자 {win.Bounds.Width:F0}x{win.Bounds.Height:F0} > {MaxW}x{MaxH}";
        }

        return found;

        static string Trunc(string s) => s.Length <= 28 ? s : s[..28] + "…";
    }

    [AvaloniaFact]
    [Trait("S", "S-6")]
    [Trait("AC", "AC-177")]
    [Trait("AC", "AC-192")]
    [Trait("Plan", "L-H22")]
    [Trait("Category", "I18n")]
    public async Task S6_AC192_Layout1024x680_EnglishAddsNoNewClipOverlapOrScroll_VersusKoreanBaseline()
    {
        try
        {
            var ko = new Dictionary<string, Dictionary<string, string>>();
            var en = new Dictionary<string, Dictionary<string, string>>();
            await ForEachScreenAsync("ko", (name, w) =>
            {
                ko[name] = Audit(w, name.StartsWith("S-1", StringComparison.Ordinal) && name.Length == 3 || name is "S-4" or "S-6");
                return Task.CompletedTask;
            });
            await ForEachScreenAsync("en", (name, w) =>
            {
                en[name] = Audit(w, name is "S-1" or "S-4" or "S-6");
                return Task.CompletedTask;
            });

            Assert.Equal(ko.Keys.OrderBy(k => k), en.Keys.OrderBy(k => k));
            Assert.True(en.Count >= 12, "screens: " + en.Count);
            var added = new List<string>();
            foreach (var (screen, found) in en)
            {
                foreach (var (key, detail) in found)
                {
                    if (!ko[screen].ContainsKey(key))
                    {
                        added.Add($"{screen} {key} {detail}");
                    }
                }
            }

            foreach (var (screen, found) in ko)
            {
                foreach (var (key, detail) in found)
                {
                    output.WriteLine($"기준선(한국어) {screen} {key} {detail}");
                }
            }

            foreach (var line in added)
            {
                output.WriteLine("영어에서 새로 생긴 위반 " + line);
            }

            Assert.Empty(added); // 영어에서 새로 생긴 위반 0
        }
        finally
        {
            Restore();
        }
    }

    [AvaloniaFact]
    [Trait("S", "S-6")]
    [Trait("AC", "AC-192")]
    [Trait("Plan", "L-H22")]
    [Trait("Category", "I18n")]
    public async Task S6_AC192_Toolbar_FitsAvailableWidth_InBothLanguages_LanguageControlAlwaysVisible()
    {
        try
        {
            foreach (var language in new[] { "ko", "en" })
            {
                foreach (var screen in new[] { "S-4", "S-6" })
                {
                    using var h = screen == "S-4" ? await OpenedAsync(language) : await CompareReadyAsync(language);
                    Size(h.Window);
                    var bar = h.Find<Border>("S4.Toolbar");
                    var content = (StackPanel)bar.Child!;
                    var buttons = content.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.Bounds.Width > 0).ToList();
                    Assert.NotEmpty(buttons);
                    var right = buttons.Max(b => b.TranslatePoint(new Point(b.Bounds.Width, 0), h.Window)!.Value.X);
                    var label = $"{language} {screen} 도구 모음 오른쪽 끝 {right:F0} / 창 {h.Window.Bounds.Width:F0}";
                    output.WriteLine(label);
                    Assert.True(right <= h.Window.Bounds.Width - 8, label); // 가용 폭 안
                    Assert.True(content.DesiredSize.Width <= bar.Bounds.Width, label + " (자연 폭 합계)");
                    Assert.All(buttons, b => Assert.True(b.Bounds.Width >= b.MinWidth));

                    var box = h.Find<Border>("Main.Language");
                    Assert.True(box.IsEffectivelyVisible);
                    var origin = box.TranslatePoint(new Point(0, 0), h.Window)!.Value;
                    Assert.True(origin.X >= 0 && origin.X + box.Bounds.Width <= h.Window.Bounds.Width, label + " 언어 컨트롤");
                    var menu = h.Window.GetVisualDescendants().OfType<Menu>().First();
                    Assert.True(menu.Bounds.Right <= origin.X, label + " 메뉴와 겹침 없음");
                }
            }
        }
        finally
        {
            Restore();
        }
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-192")]
    [Trait("Category", "I18n")]
    public async Task S4_AC192_Toolbar_And_LanguageControl_AreSizedToContent_NoClippedText()
    {
        // 2026-12-23: 개인 Windows PC에서 상단 단추 글자가 위아래·좌우로 잘렸다(고정 높이 40·고정 132x24 때문).
        // 도구 줄 높이는 내용(단추 높이 + 안쪽 여백)보다 작을 수 없고, 언어 컨트롤은 두 칸 내용보다 좁거나 낮을 수 없다.
        try
        {
            foreach (var language in new[] { "ko", "en" })
            {
                using var h = await OpenedAsync(language);
                Size(h.Window);
                var bar = h.Find<Border>("S4.Toolbar");
                var content = (StackPanel)bar.Child!;
                var buttons = content.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.Bounds.Width > 0).ToList();
                Assert.NotEmpty(buttons);
                var tallest = buttons.Max(b => b.DesiredSize.Height);
                var label = $"{language} 도구 줄 {bar.Bounds.Height:F1} / 가장 큰 단추 {tallest:F1} + 여백 {content.Margin.Top + content.Margin.Bottom:F1}";
                output.WriteLine(label);
                Assert.True(double.IsNaN(bar.Height), label + " (고정 높이 금지)");
                Assert.True(bar.Bounds.Height >= tallest + content.Margin.Top + content.Margin.Bottom - 0.5, label);

                var box = h.Find<Border>("Main.Language");
                Assert.True(double.IsNaN(box.Width) && double.IsNaN(box.Height), language + " 언어 컨트롤 고정 크기 금지");
                var grid = (Grid)box.Child!;
                var segs = grid.Children.OfType<RadioButton>().ToList();
                Assert.Equal(2, segs.Count);
                Assert.All(segs, r =>
                {
                    Assert.True(r.Bounds.Height >= r.DesiredSize.Height - 0.5, $"{language} {r.Content} 높이 잘림");
                    Assert.True(r.Bounds.Width >= r.DesiredSize.Width - 0.5, $"{language} {r.Content} 폭 잘림");
                });
                Assert.True(box.Bounds.Height >= 28 - 0.5, language + " 언어 컨트롤 최소 높이 28");
            }
        }
        finally
        {
            Restore();
        }
    }

    // ---- 고정 폭 정적 검사 + 상태 표시줄 -------------------------------------------------

    private static readonly HashSet<string> TextControls =
        ["Button", "ToggleButton", "TextBlock", "SelectableTextBlock", "Label", "MenuItem", "TabItem", "CheckBox", "RadioButton", "ComboBox", "ListBoxItem", "AccessText"];

    [Fact]
    [Trait("S", "S-6")]
    [Trait("AC", "AC-192")]
    [Trait("Plan", "L-H22")]
    [Trait("Category", "I18n")]
    public void S0_AC192_NoFixedWidthOnTextControls_AndGuide13FixedWidthsAreReplaced()
    {
        var viewsDir = Path.Combine(RepoRoot(), "src", "IdpDrawingTool.Desktop", "Views");
        var violations = new List<string>();
        foreach (var file in Directory.GetFiles(viewsDir, "*.axaml"))
        {
            var doc = XDocument.Load(file);
            foreach (var e in doc.Descendants())
            {
                var name = e.Name.LocalName;
                if (TextControls.Contains(name) && e.Attribute("Width") is { } w && !(name is "Button" or "ToggleButton" && e.HasElements && e.Elements().All(c => c.Name.LocalName != "TextBlock")))
                {
                    var id = e.Attributes().FirstOrDefault(a => a.Name.LocalName == "AutomationProperties.AutomationId")?.Value;
                    // 예외: 도면의 레이어 이름 같은 데이터가 들어가는 현재 레이어 콤보(번역되지 않는 글자, 목록 안 가로 배치 고정)
                    if (id == "S4.Toolbar.CurrentLayer")
                    {
                        continue;
                    }

                    violations.Add($"{Path.GetFileName(file)} <{name} Width=\"{w.Value}\"> {id}");
                }

                if (name == "Grid" && e.Attribute("ColumnDefinitions")?.Value is "36,56,80,*" or "90,*,160,90" or "56,*")
                {
                    violations.Add($"{Path.GetFileName(file)} 옛 고정 열 {e.Attribute("ColumnDefinitions")!.Value}");
                }
            }
        }

        Assert.Empty(violations);

        // ui-guide 9.2 13번: 열 정의는 MinWidth+Auto/별표
        var main = XDocument.Load(Path.Combine(viewsDir, "MainWindow.axaml"));
        var diffColumns = main.Descendants().Where(e => e.Name.LocalName == "ColumnDefinition" && e.Attribute("SharedSizeGroup")?.Value is "DiffKind" or "DiffObject").ToList();
        Assert.Equal(2, diffColumns.Count);
        Assert.Equal("96", diffColumns.Single(c => c.Attribute("SharedSizeGroup")!.Value == "DiffKind").Attribute("MinWidth")!.Value);
        Assert.Equal("110", diffColumns.Single(c => c.Attribute("SharedSizeGroup")!.Value == "DiffObject").Attribute("MinWidth")!.Value);

        var help = XDocument.Load(Path.Combine(viewsDir, "HelpDialog.axaml"));
        var keys = help.Descendants().Single(e => e.Name.LocalName == "ColumnDefinition" && e.Attribute("SharedSizeGroup")?.Value == "ShKeys");
        Assert.Equal("Auto", keys.Attribute("Width")!.Value);
        Assert.Equal("160", keys.Attribute("MinWidth")!.Value);
        Assert.Contains(help.Descendants(), e => e.Name.LocalName == "TextBlock" && e.Attribute("Text")?.Value == "{Binding Keys}" && e.Attribute("TextWrapping")?.Value == "Wrap");

        var settings = XDocument.Load(Path.Combine(viewsDir, "SettingsDialog.axaml"));
        var combo = settings.Descendants().Single(e => e.Name.LocalName == "ComboBox" && e.Attributes().Any(a => a.Value == "S8.DefaultFont"));
        Assert.Null(combo.Attribute("Width"));
        Assert.NotNull(combo.Attribute("MinWidth"));
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-192")]
    [Trait("Plan", "L-H22")]
    [Trait("Category", "I18n")]
    public async Task S4_AC192_StatusMessageAndDropHint_TrimOrWrap_WithFullTextTooltip()
    {
        try
        {
            using var h = Harness.Create(language: "en");
            Size(h.Window);
            var drop = h.Find<Border>("S1.DropZone").GetVisualDescendants().OfType<TextBlock>().First();
            Assert.Equal(TextWrapping.Wrap, drop.TextWrapping);
            Assert.Equal(Strings.Get("s1.dropHere"), ToolTip.GetTip(drop));

            var msg = h.Find<TextBlock>("S4.Status.Message");
            Assert.Equal(TextTrimming.CharacterEllipsis, msg.TextTrimming);
            var longText = string.Concat(Enumerable.Repeat("This is a very long status message. ", 12));
            h.Vm.SetStatus(longText, 60);
            Harness.Pump();
            Assert.Equal(longText, ToolTip.GetTip(msg)); // 전체 문구 툴팁
            Assert.True(msg.Bounds.Right <= h.Window.Bounds.Width);
            await Task.CompletedTask;
        }
        finally
        {
            Restore();
        }
    }

    // ---- L-H03·L-H04 전환 범위·시간·10회 왕복 ----------------------------------------------

    private static bool HasHangul(string? s) => s is not null && s.Any(c => c is >= '가' and <= '힣');

    private static List<string> VisibleTexts(Window w) =>
        w.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && !string.IsNullOrEmpty(t.Text)).Select(t => t.Text!).ToList();

    [AvaloniaFact]
    [Trait("S", "S-6")]
    [Trait("AC", "AC-178")]
    [Trait("AC", "AC-190")]
    [Trait("Plan", "L-H03")]
    [Trait("Category", "I18n")]
    public async Task S6_AC178_SwitchToEnglish_NoKoreanLeft_AndSwitchTimeUnderOneSecond()
    {
        try
        {
            using var h = await CompareReadyAsync("ko");
            Size(h.Window);
            var times = new List<double>();
            for (var i = 0; i < 5; i++)
            {
                var sw = Stopwatch.StartNew();
                h.Localization.Set(i % 2 == 0 ? AppLanguage.En : AppLanguage.Ko);
                Harness.Pump();
                times.Add(sw.Elapsed.TotalMilliseconds);
            }

            output.WriteLine("S-6 전환 시간(ms): " + string.Join(", ", times.Select(t => t.ToString("F0", CultureInfo.InvariantCulture))));
            Assert.All(times, t => Assert.True(t <= 1000, "전환 " + t + "ms")); // Mac Headless 기준 [가정], Windows는 L-M01

            h.Localization.Set(AppLanguage.En);
            Harness.Pump();
            var leftover = VisibleTexts(h.Window).Where(HasHangul).Where(t => t is not "한국어").ToList();
            output.WriteLine("한국어 잔존: " + string.Join(" | ", leftover));
            Assert.Empty(leftover); // 파일 이름(a.dwg·b.dwg)·레이어 이름은 영문 데이터라 한글이 남으면 번역 누락
            Assert.Contains(Strings.Get("menu.file"), h.Window.GetVisualDescendants().OfType<MenuItem>().Select(m => m.Header as string));
        }
        finally
        {
            Restore();
        }

        await Task.CompletedTask;
    }

    [AvaloniaFact]
    [Trait("S", "S-6")]
    [Trait("AC", "AC-178")]
    [Trait("AC", "AC-186")]
    [Trait("Plan", "L-H04")]
    [Trait("Category", "I18n")]
    public async Task S6_AC186_TenRoundTrips_NoErrors_SameInstancesAndLineHeights()
    {
        try
        {
            using var h = await CompareReadyAsync("ko");
            Size(h.Window);
            var window = h.Window;
            var vm = h.Vm;
            var menuLine = h.Window.GetVisualDescendants().OfType<MenuItem>().First(m => m.Header is string);
            var status = h.Find<TextBlock>("S4.Status.Message");
            var heights = (menuLine.Bounds.Height, status.Bounds.Height);
            h.Localization.Set(AppLanguage.En);
            Harness.Pump();
            var firstEn = VisibleTexts(h.Window);
            var first = GC.GetTotalMemory(true);
            h.Localization.Set(AppLanguage.Ko);
            Harness.Pump();
            var firstKo = VisibleTexts(h.Window);

            for (var i = 0; i < 10; i++)
            {
                h.Localization.Set(AppLanguage.En);
                Harness.Pump();
                Assert.Equal(firstEn, VisibleTexts(h.Window)); // 마지막 화면이 첫 전환과 같은 문구
                Assert.Equal(heights, (menuLine.Bounds.Height, status.Bounds.Height)); // 줄 높이 일정
                h.Localization.Set(AppLanguage.Ko);
                Harness.Pump();
                Assert.Equal(firstKo, VisibleTexts(h.Window));
                Assert.Equal(heights, (menuLine.Bounds.Height, status.Bounds.Height));
            }

            Assert.Same(window, h.Window);
            Assert.Same(vm, h.Vm);
            output.WriteLine($"메모리(참고, 판정 안 함): 첫 왕복 후 {first / 1024} KB, 10왕복 후 {GC.GetTotalMemory(true) / 1024} KB");
        }
        finally
        {
            Restore();
        }

        await Task.CompletedTask;
    }

    // ---- L-H24 스크린샷 ----------------------------------------------------------------

    [AvaloniaFact]
    [Trait("S", "S-6")]
    [Trait("AC", "AC-191")]
    [Trait("AC", "AC-192")]
    [Trait("Plan", "L-H24")]
    [Trait("Category", "I18n")]
    public async Task S6_AC191_Screenshots_BothLanguages_1024x680_AreGenerated()
    {
        var dir = Environment.GetEnvironmentVariable("IDP_CAPTURE_DIR") is { Length: > 0 } d ? d : Path.Combine(RepoRoot(), "artifacts", "i18n-screenshots");
        Directory.CreateDirectory(dir);
        var created = new List<string>();
        try
        {
            foreach (var language in new[] { "ko", "en" })
            {
                await ForEachScreenAsync(language, async (name, w) =>
                {
                    for (var i = 0; i < 4; i++)
                    {
                        Harness.Pump();
                        w.CaptureRenderedFrame()?.Dispose();
                        await Task.Delay(10);
                    }

                    using var frame = w.CaptureRenderedFrame();
                    Assert.NotNull(frame);
                    var path = Path.Combine(dir, $"{name}-{language}.png");
                    frame.Save(path);
                    created.Add(path);
                });
            }
        }
        finally
        {
            Restore();
        }

        output.WriteLine($"스크린샷 {created.Count}개 → {dir}");
        Assert.True(created.Count >= 24, "files " + created.Count);
        Assert.All(created, p => Assert.True(new FileInfo(p).Length > 1000, p));
    }

    // ---- L-H25 기호 아이콘화 ---------------------------------------------------------

    [Fact]
    [Trait("AC", "AC-191")]
    [Trait("Plan", "L-H25")]
    [Trait("Category", "I18n")]
    public void S0_AC191_StatusSymbolsAreVectorIcons_NotGlyphLiterals_AndFontUiOrder()
    {
        var src = Path.Combine(RepoRoot(), "src", "IdpDrawingTool.Desktop");
        var icons = File.ReadAllText(Path.Combine(src, "Themes", "EditBarIcons.axaml"));
        foreach (var key in new[] { "IconWarning", "IconError", "IconCheck", "IconInfo", "IconLock", "IconFrozen" })
        {
            Assert.Contains($"x:Key=\"{key}\"", icons, StringComparison.Ordinal);
        }

        // XAML·코드에 상태 기호 글자 리터럴이 없다(문구 사전 안 접두 기호는 번역 확인 대기라 제외)
        string[] glyphs = ["⚠", "⛔", "ⓘ", "❄", "🔒"];
        var offenders = new List<string>();
        foreach (var file in Directory.GetFiles(src, "*.*", SearchOption.AllDirectories)
                     .Where(f => (f.EndsWith(".axaml", StringComparison.Ordinal) || f.EndsWith(".cs", StringComparison.Ordinal))
                                 && !f.Contains("/obj/", StringComparison.Ordinal) && !f.Contains("/bin/", StringComparison.Ordinal)
                                 && !Path.GetFileName(f).StartsWith("Strings", StringComparison.Ordinal)))
        {
            var text = File.ReadAllText(file);
            offenders.AddRange(glyphs.Where(g => text.Contains(g, StringComparison.Ordinal)).Select(g => Path.GetFileName(file) + " " + g));
        }

        Assert.Empty(offenders);

        var tokens = File.ReadAllText(Path.Combine(src, "Themes", "Tokens.axaml"));
        var order = new[] { "Segoe UI", "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans KR" };
        var at = order.Select(f => tokens.IndexOf(f, StringComparison.Ordinal)).ToList();
        Assert.All(at, i => Assert.True(i >= 0));
        Assert.Equal(at.OrderBy(i => i), at);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-191")]
    [Trait("Plan", "L-H25")]
    [Trait("Category", "I18n")]
    public async Task S4_AC191_LockedAndFrozenLayers_ShowVectorIcons_ReadOnlyBadgeUsesLockIcon()
    {
        try
        {
            foreach (var language in new[] { "ko", "en" })
            {
                using var h = await OpenedAsync(language);
                Size(h.Window);
                var panel = h.Window.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Where(p => p.Classes.Contains("sicon") && p.IsEffectivelyVisible).ToList();
                Assert.Contains(panel, p => p.Classes.Contains("lock"));
                Assert.Contains(panel, p => p.Classes.Contains("frozen"));
                Assert.All(panel, p => Assert.NotNull(p.Data));
                Assert.All(h.Window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible), t =>
                {
                    Assert.DoesNotContain("❄", t.Text ?? string.Empty, StringComparison.Ordinal);
                    Assert.DoesNotContain("🔒", t.Text ?? string.Empty, StringComparison.Ordinal);
                });
            }
        }
        finally
        {
            Restore();
        }
    }

    // ---- L-H16 도면 안 데이터 불변 ------------------------------------------------------

    private static DrawingModel DataModel(bool hangul)
    {
        var layerA = hangul ? "도면층-가" : "LAYER-A";
        var block = new BlockDefinition(hangul ? "블록-가" : "BLOCK-A", new Point2(0, 0), false, false, null, new EntityCollection(
            [new LineEntity(Sample.H(0x901), layerA, CadColor.ByLayer, "ByLayer", new Point2(0, 0), new Point2(5, 0))]), Sample.H(0x900));
        var entities = new Entity[]
        {
            Sample.Line(1, 0, 0, 10, 0, layerA),
            new TextEntity(Sample.H(2), layerA, CadColor.ByLayer, "ByLayer", hangul ? "고정 구멍 4-%%c10" : "Fixed hole 4-%%c10", new Point2(0, 5), 4, 0, 1, 0, hangul ? "한글스타일" : "STYLE-A", 0, 0, null),
            new InsertEntity(Sample.H(3), layerA, CadColor.ByLayer, "ByLayer", block.Name, new Point2(20, 0), new Vector2(1, 1), 0, []),
        };
        return new DrawingModel(
            new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
            [new Layer("0", CadColor.FromAci(7), "Continuous", true, false, false, Sample.H(0x10)),
             new Layer(layerA, CadColor.FromAci(1), hangul ? "연속선" : "CONT-A", true, false, false, Sample.H(0x11))],
            entities, [block], null, [new TextStyle(hangul ? "한글스타일" : "STYLE-A", "txt.shx", null, hangul ? "맑은 고딕" : "Arial", 1, 0)]);
    }

    private static string Fingerprint(DrawingModel m) => string.Join(
        "|",
        m.Layers.Values.OrderBy(l => l.Name, StringComparer.Ordinal).Select(l => $"L:{l.Name}:{l.Linetype}")
            .Concat(m.Blocks.Values.OrderBy(b => b.Name, StringComparer.Ordinal).Select(b => "B:" + b.Name))
            .Concat(m.TextStyles.Values.OrderBy(s => s.Name, StringComparer.Ordinal).Select(s => $"S:{s.Name}:{s.TrueTypeFamily}"))
            .Concat(m.ModelSpace.OfType<TextEntity>().Select(t => $"T:{t.Text}:{t.Style}"))
            .Concat(m.ModelSpace.Select(e => "E:" + e.Layer)));

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-183")]
    [Trait("Plan", "L-H16")]
    [Trait("Category", "I18n")]
    public async Task S4_AC183_DrawingData_IsUnchanged_BySwitching_OnScreenAndInSavedFile(bool hangul)
    {
        try
        {
            using var h = Harness.Create(language: "ko");
            var doc = Sample.Doc(DataModel(hangul));
            var before = Fingerprint(doc.Model);
            await h.Vm.OpenPathAsync(h.OpenFake("도면-샘플.dwg", doc));
            Harness.Pump();
            var d = h.Vm.Drawing!;
            var layerName = hangul ? "도면층-가" : "LAYER-A";
            string[] LayerTexts() => h.Window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text ?? string.Empty)
                .Where(t => t.Contains("LAYER-A", StringComparison.Ordinal) || t.Contains("도면층", StringComparison.Ordinal)).ToArray();
            var shownKo = LayerTexts();
            Assert.Contains(layerName, shownKo);
            var titleKo = d.FileName;

            h.Localization.Set(AppLanguage.En);
            Harness.Pump();
            Assert.Equal(shownKo, LayerTexts()); // 화면의 도면 데이터(레이어 이름)
            Assert.Equal(titleKo, d.FileName); // 파일 이름 표시 불변
            Assert.Equal(before, Fingerprint(d.Model));

            // 영어 상태에서 저장해도 저장되는 도면의 이름·문자·스타일은 같다(선 하나만 지우고 저장)
            string? savedFingerprint = null;
            h.Files.OnSave = (saving, request) =>
            {
                savedFingerprint = Fingerprint(saving.Model);
                return new SaveResult.Success(request.TargetPath, request.Version, false, 0);
            };
            d.Session.Selection.Set([Sample.H(1)]);
            Assert.True(d.DeleteSelection());
            await h.Vm.SaveCommand.ExecuteAsync(null);
            Harness.Pump();
            Assert.Single(h.Files.SaveCalls);
            Assert.Equal(Fingerprint(d.Model), savedFingerprint);
            Assert.Contains(hangul ? "연속선" : "CONT-A", savedFingerprint, StringComparison.Ordinal);
            Assert.Contains(hangul ? "블록-가" : "BLOCK-A", savedFingerprint, StringComparison.Ordinal);
            Assert.Contains(hangul ? "한글스타일" : "STYLE-A", savedFingerprint, StringComparison.Ordinal);
            Assert.Contains(hangul ? "고정 구멍 4-%%c10" : "Fixed hole 4-%%c10", savedFingerprint, StringComparison.Ordinal);
            Assert.Contains(layerName, savedFingerprint, StringComparison.Ordinal);

            h.Localization.Set(AppLanguage.Ko);
            Harness.Pump();
            Assert.Equal(shownKo, LayerTexts());
        }
        finally
        {
            Restore();
        }
    }

    // ---- L-H26 오류 화면 S-3 ------------------------------------------------------------

    [AvaloniaFact]
    [Trait("S", "S-3")]
    [Trait("AC", "AC-195")]
    [Trait("AC", "AC-183")]
    [Trait("Plan", "L-H26")]
    [Trait("Category", "I18n")]
    public void S3_AC195_ErrorScreen_UserTextFollowsLanguage_TechnicalPartsAndLogAreUnchanged()
    {
        try
        {
            using var h = Harness.Create(language: "ko");
            var koModel = ErrorPresenter.Error(ErrorCode.CorruptFile, "도면.dwg");
            h.Localization.Set(AppLanguage.En);
            var enModel = ErrorPresenter.Error(ErrorCode.CorruptFile, "도면.dwg");

            Assert.NotEqual(koModel.Title, enModel.Title);
            Assert.NotEqual(koModel.Lines[0], enModel.Lines[0]);
            Assert.False(HasHangul(enModel.Title + enModel.Lines[0] + enModel.Buttons[0].Text + enModel.LogHint));
            // 기술 부분은 두 언어에서 같다: 오류 코드·자동화 ID·단추 ID·파일 이름(경로)
            Assert.Equal(koModel.AutomationId, enModel.AutomationId);
            Assert.Equal("S3.Error.CorruptFile", enModel.AutomationId);
            Assert.Equal(koModel.Buttons.Select(b => (b.Id, b.AutomationId)), enModel.Buttons.Select(b => (b.Id, b.AutomationId)));
            Assert.Contains("도면.dwg", enModel.FileLine, StringComparison.Ordinal);
            Assert.Equal(koModel.Icon, enModel.Icon);

            var dialog = new MessageDialog(enModel, null);
            dialog.Show();
            Harness.Pump(4);
            Assert.Equal(enModel.Title, dialog.Title);
            Assert.Contains(dialog.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>(), p => p.Classes.Contains("sicon") && p.Classes.Contains("error") && p.Data is not null);
            dialog.Close();

            // 로그: 언어 코드 한 필드 외에 문구·도면 내용이 없다(전환 후)
            h.Localization.Set(AppLanguage.Ko);
            h.Localization.Set(AppLanguage.En);
            Serilog.Log.CloseAndFlush();
            var logFiles = Directory.Exists(h.Paths.LogDirectory) ? Directory.GetFiles(h.Paths.LogDirectory, "*.json") : [];
            foreach (var f in logFiles)
            {
                using var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var text = new StreamReader(fs).ReadToEnd();
                Assert.DoesNotContain("도면.dwg", text, StringComparison.Ordinal);
                Assert.DoesNotContain(Strings.Get("error.CorruptFile"), text, StringComparison.Ordinal);
                Assert.DoesNotContain(enModel.Title, text, StringComparison.Ordinal);
            }
        }
        finally
        {
            Restore();
        }
    }

    // ---- S-6 언어 전환 후 스크롤 위치 유지 -------------------------------------------------

    [AvaloniaFact]
    [Trait("S", "S-6")]
    [Trait("AC", "AC-186")]
    [Trait("AC", "AC-184")]
    [Trait("Plan", "L-H11")]
    [Trait("Category", "I18n")]
    public async Task S6_AC186_DiffListScrollPositionAndSelection_AreKept_AfterSwitching()
    {
        try
        {
            var many = Enumerable.Range(1, 300).Select(i => Sample.Line((ulong)i, i, 0, i, 5, "0")).ToList();
            var a = new DrawingModel(
                new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
                [new Layer("0", CadColor.FromAci(7), "Continuous", true, false, false, Sample.H(0x10))], [], null, null, null);
            var b = new DrawingModel(a.Header, [new Layer("0", CadColor.FromAci(7), "Continuous", true, false, false, Sample.H(0x10))], many, null, null, null);
            using var h = await CompareReadyAsync("ko", a, b);
            Size(h.Window);
            var ws = h.Vm.Compare!;
            Assert.True(ws.Rows.Count >= 200, "rows " + ws.Rows.Count);
            var list = h.Find<ListBox>("S6.DiffList");
            var scroll = list.GetVisualDescendants().OfType<ScrollViewer>().First();
            scroll.Offset = new Vector(0, 1500);
            Harness.Pump(4);
            var offset = scroll.Offset;
            Assert.True(offset.Y > 500, "offset " + offset.Y);
            ws.SelectedRow = ws.Rows[150];
            Harness.Pump();
            var selected = ws.SelectedRow;
            offset = scroll.Offset;

            h.Localization.Set(AppLanguage.En);
            Harness.Pump(6);
            Assert.Equal(offset.Y, scroll.Offset.Y, 1);
            Assert.Same(selected, ws.SelectedRow);
            h.Localization.Set(AppLanguage.Ko);
            Harness.Pump(6);
            Assert.Equal(offset.Y, scroll.Offset.Y, 1);
            Assert.Same(selected, ws.SelectedRow);
        }
        finally
        {
            Restore();
        }
    }
}
