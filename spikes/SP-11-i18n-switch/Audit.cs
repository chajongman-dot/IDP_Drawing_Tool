using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace IdpDrawingTool.Desktop.Tests;

internal sealed record Finding(string Kind, string Key, string Detail);

internal sealed class AuditResult
{
    public List<Finding> Findings { get; } = [];

    public Dictionary<string, double> Metrics { get; } = [];

    public int Count(string kind) => Findings.Count(f => f.Kind == kind);
}

/// <summary>컨트롤 경계 상자로 잘림·겹침·스크롤·창 밖을 판정한다(SP-12 2번).</summary>
internal static class Audit
{
    public static double Natural(string text, Typeface tf, double size, double maxWidth = double.PositiveInfinity)
    {
        var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, size, Brushes.Black);
        if (!double.IsInfinity(maxWidth))
        {
            ft.MaxTextWidth = maxWidth;
        }

        return ft.Width;
    }

    public static double NaturalHeight(string text, Typeface tf, double size, double maxWidth)
    {
        var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, size, Brushes.Black) { MaxTextWidth = maxWidth };
        return ft.Height;
    }

    private static string Display(TextBlock tb)
    {
        var t = tb.Text ?? string.Empty;
        if (tb is AccessText)
        {
            var i = t.IndexOf('_', StringComparison.Ordinal);
            if (i >= 0)
            {
                t = t.Remove(i, 1);
            }
        }

        return t;
    }

    private static string NearestId(Visual v)
    {
        for (Visual? c = v; c is not null; c = c.GetVisualParent())
        {
            if (c is Control ctl && Lab.Id(ctl) is { Length: > 0 } id)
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

    public static AuditResult Run(Window win, string screen, bool isMain)
    {
        var r = new AuditResult();
        var rootRect = new Rect(0, 0, win.ClientSize.Width, win.ClientSize.Height);
        var texts = new List<(TextBlock Tb, Rect Rect, double Nat, string Text, string Id)>();
        var order = win.GetVisualDescendants().ToList();
        string Key(Visual v, string kind) => $"{kind}:{NearestId(v)}/{v.GetType().Name}@{order.IndexOf(v)}";

        foreach (var tb in win.GetVisualDescendants().OfType<TextBlock>())
        {
            var text = Display(tb);
            if (!tb.IsEffectivelyVisible || text.Length == 0 || tb.Bounds.Width <= 0)
            {
                continue;
            }

            var tf = new Typeface(tb.FontFamily, tb.FontStyle, tb.FontWeight, tb.FontStretch);
            var rect = InRoot(tb, win);
            var scpRects = tb.GetVisualAncestors().OfType<ScrollContentPresenter>().Select(a => InRoot(a, win)).ToList();
            var visibleBox = rect;
            foreach (var sr in scpRects)
            {
                visibleBox = visibleBox.Intersect(sr);
            }

            var hiddenByScroll = scpRects.Count > 0 && (visibleBox.Width <= 0.5 || visibleBox.Height <= 0.5);
            var wraps = tb.TextWrapping != TextWrapping.NoWrap;
            var nat = Natural(text, tf, tb.FontSize);
            if (hiddenByScroll)
            {
                continue;
            }

            texts.Add((tb, visibleBox, nat, text, NearestId(tb)));
            if (!wraps && nat > tb.Bounds.Width + 0.75)
            {
                r.Findings.Add(new Finding(tb.TextTrimming != TextTrimming.None ? "TRIM" : "CLIP", Key(tb, "t"), $"'{Trunc(text)}' 필요 {nat:F0}px > 할당 {tb.Bounds.Width:F0}px"));
            }
            else if (wraps)
            {
                var h = NaturalHeight(text, tf, tb.FontSize, tb.Bounds.Width);
                if (tb.MaxLines > 0 || tb.Bounds.Height + 1 < h)
                {
                    var lines = (int)Math.Round(h / Math.Max(1, tb.FontSize * 1.2));
                    if (tb.Bounds.Height + 1 < h)
                    {
                        r.Findings.Add(new Finding("WRAPCLIP", Key(tb, "w"), $"'{Trunc(text)}' 필요 높이 {h:F0}px > 할당 {tb.Bounds.Height:F0}px"));
                    }
                }
            }

            // 조상 클립(ScrollViewer 뷰포트·ClipToBounds)과 창 경계
            var vis = rect;
            var shown = new Rect(rect.X, rect.Y, Math.Min(nat, rect.Width), rect.Height);
            foreach (var a in tb.GetVisualAncestors())
            {
                if (a is ScrollContentPresenter || (a is Control c && c.ClipToBounds))
                {
                    var ar = InRoot(a, win);
                    var vertical = a is not ScrollContentPresenter && shown.Bottom > ar.Bottom + 0.75;
                    if (shown.Right > ar.Right + 0.75 || vertical)
                    {
                        r.Findings.Add(new Finding("CUT", Key(tb, "c"), $"'{Trunc(text)}' 가 {a.GetType().Name} 경계 밖으로 나감 (우 {shown.Right - ar.Right:F0}, 하 {shown.Bottom - ar.Bottom:F0})"));
                        break;
                    }
                }
            }

            if ((shown.Right > rootRect.Right + 0.75 || (scpRects.Count == 0 && shown.Bottom > rootRect.Bottom + 0.75)))
            {
                r.Findings.Add(new Finding("OFFSCREEN", Key(tb, "o"), $"'{Trunc(text)}' 창 밖 (우 {shown.Right - rootRect.Right:F0}, 하 {shown.Bottom - rootRect.Bottom:F0})"));
            }
        }

        // 겹침: 글자가 실제로 차지하는 사각형끼리
        for (var i = 0; i < texts.Count; i++)
        {
            for (var j = i + 1; j < texts.Count; j++)
            {
                var a = texts[i];
                var b = texts[j];
                if (a.Tb.GetVisualAncestors().Contains(b.Tb) || b.Tb.GetVisualAncestors().Contains(a.Tb))
                {
                    continue;
                }

                var ra = new Rect(a.Rect.X, a.Rect.Y, Math.Min(a.Nat, a.Rect.Width), a.Rect.Height);
                var rb = new Rect(b.Rect.X, b.Rect.Y, Math.Min(b.Nat, b.Rect.Width), b.Rect.Height);
                var inter = ra.Intersect(rb);
                if (inter.Width > 1.5 && inter.Height > 4)
                {
                    r.Findings.Add(new Finding("OVERLAP", Key(a.Tb, "v") + "~" + Key(b.Tb, "v"), $"'{Trunc(a.Text)}' ↔ '{Trunc(b.Text)}' 겹침 {inter.Width:F0}×{inter.Height:F0}px"));
                }
            }
        }

        foreach (var sv in win.GetVisualDescendants().OfType<ScrollViewer>())
        {
            if (!sv.IsEffectivelyVisible || sv.GetVisualAncestors().OfType<ListBox>().Any())
            {
                continue;
            }

            if (sv.HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled && sv.Extent.Width > sv.Viewport.Width + 0.75)
            {
                r.Findings.Add(new Finding("HSCROLL", Key(sv, "h"), $"가로 스크롤 필요 (Extent {sv.Extent.Width:F0} > {sv.Viewport.Width:F0})"));
            }

            if (sv.VerticalScrollBarVisibility != ScrollBarVisibility.Disabled && sv.Extent.Height > sv.Viewport.Height + 0.75 && !sv.GetVisualAncestors().OfType<ItemsControl>().Any())
            {
                r.Findings.Add(new Finding("VSCROLL", Key(sv, "s"), $"세로 스크롤 필요 (Extent {sv.Extent.Height:F0} > {sv.Viewport.Height:F0})"));
            }
        }

        if (!isMain)
        {
            r.Metrics["dialogW"] = win.Bounds.Width;
            r.Metrics["dialogH"] = win.Bounds.Height;
            if (win.Bounds.Width > 1024 || win.Bounds.Height > 680)
            {
                r.Findings.Add(new Finding("TOOBIG", screen, $"대화상자 {win.Bounds.Width:F0}×{win.Bounds.Height:F0} > 1024×680"));
            }
        }

        return r;
    }

    public static string ButtonText(Button b) => b.GetVisualDescendants().OfType<TextBlock>().Select(Display).FirstOrDefault(t => t.Length > 0) ?? Lab.Id(b);

    private static string Trunc(string s) => s.Length <= 38 ? s : s[..36] + "…";

    /// <summary>메뉴 줄·도구 모음·상태 표시줄 폭 여유(px). 언어 컨트롤 132 + 오른쪽 여백 8 + 메뉴와 간격 8 을 미리 뺀다.</summary>
    public static void RowMetrics(Window w, AuditResult r)
    {
        const double LangReserve = 132 + 8 + 8;
        if (Lab.Walk(w).OfType<Menu>().FirstOrDefault() is { } menu)
        {
            var items = menu.Items.OfType<MenuItem>().ToList();
            var need = items.Sum(m => m.Bounds.Width);
            r.Metrics["menuNeed"] = need;
            r.Metrics["menuAvail"] = w.ClientSize.Width - LangReserve;
            r.Metrics["menuSpare"] = w.ClientSize.Width - LangReserve - need;
        }

        var open = Lab.ById<Button>(w, "S4.Toolbar.Open");
        if (open is not null)
        {
            var sp = open.GetVisualAncestors().OfType<StackPanel>().Last(s => s.GetVisualParent() is Border);
            var need = 0.0;
            var spacing = 4.0;
            var count = 0;
            foreach (var group in sp.Children)
            {
                if (!group.IsVisible)
                {
                    continue;
                }

                if (group is StackPanel g)
                {
                    foreach (var c in g.Children.Where(x => x.IsVisible))
                    {
                        need += c.DesiredSize.Width;
                        count++;
                    }
                }
                else
                {
                    need += group.DesiredSize.Width;
                    count++;
                }
            }

            need += spacing * Math.Max(0, count - 1) + 8;
            var border = (Border)sp.GetVisualParent()!;
            r.Metrics["toolbarNeed"] = need;
            r.Metrics["toolbarAvail"] = border.Bounds.Width;
            r.Metrics["toolbarSpare"] = border.Bounds.Width - need;
            // 단추 글자 폭 합계(영어 +30% 계산용)
            var textSum = sp.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.GetVisualAncestors().OfType<Button>().Any()).Sum(t => Natural(Display(t), new Typeface(t.FontFamily, t.FontStyle, t.FontWeight, t.FontStretch), t.FontSize));
            r.Metrics["toolbarTextSum"] = textSum;
        }

        if (Lab.ById<TextBlock>(w, "S4.Status.Message") is { } msg && msg.GetVisualAncestors().OfType<Border>().FirstOrDefault() is { } bar)
        {
            var dock = msg.GetVisualParent() as DockPanel;
            var left = dock?.Children.OfType<StackPanel>().Where(s => s.IsEffectivelyVisible).Sum(s => s.DesiredSize.Width) ?? 0;
            var tf = new Typeface(msg.FontFamily, msg.FontStyle, msg.FontWeight, msg.FontStretch);
            var natural = string.IsNullOrEmpty(msg.Text) ? 0 : Natural(msg.Text, tf, msg.FontSize);
            r.Metrics["statusLeft"] = left;
            r.Metrics["statusMsg"] = natural;
            r.Metrics["statusSpare"] = bar.Bounds.Width - 16 - left - natural - 12;
        }
    }
}
