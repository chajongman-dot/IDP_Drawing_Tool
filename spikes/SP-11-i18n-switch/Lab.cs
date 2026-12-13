using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>SP-11·SP-12 공용 도우미: 영어 덧씌움 사전 만들기·교체, Strings 캐시 비우기(StringTable 교체 대용), PropertyChanged("")</summary>
internal static class Lab
{
    public static ResourceDictionary Ko =>
        (ResourceDictionary)Application.Current!.Resources.MergedDictionaries.First(d => d is ResourceDictionary r && r.ContainsKey("app.name"));

    public static List<(string Key, string Value)> KoPairs() =>
        Ko.Where(kv => kv.Key is string && kv.Value is string).Select(kv => ((string)kv.Key, (string)kv.Value!)).OrderBy(p => p.Item1, StringComparer.Ordinal).ToList();

    public static ResourceDictionary Overlay(Func<string, string, string?> map)
    {
        var d = new ResourceDictionary();
        foreach (var (k, v) in KoPairs())
        {
            if (map(k, v) is { } nv)
            {
                d[k] = nv;
            }
        }

        return d;
    }

    public static readonly string[] PartialPrefixes = ["app.", "menu.", "btn.", "tool.", "tip.", "panel.", "status.", "empty.", "s6.detail", "editbar.", "dlg.settings."];

    public static ResourceDictionary PartialEnglish() =>
        Overlay((k, v) => PartialPrefixes.Any(p => k.StartsWith(p, StringComparison.Ordinal)) ? "EN:" + v : null);

    public static ResourceDictionary FullEnglish() => Overlay((_, v) => "EN:" + v);

    public static void ClearStringsCache()
    {
        var f = typeof(Strings).GetField("Cache", BindingFlags.Static | BindingFlags.NonPublic)!;
        ((IDictionary)f.GetValue(null)!).Clear();
    }

    private static readonly MethodInfo Raise = typeof(ObservableObject).GetMethod("OnPropertyChanged", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, [typeof(PropertyChangedEventArgs)])!;

    public static void RaiseAll(object? vm)
    {
        if (vm is ObservableObject o)
        {
            Raise.Invoke(o, [new PropertyChangedEventArgs(string.Empty)]);
        }
    }

    /// <summary>architecture 5.10.2 전환 순서(UI 스레드)의 시제품: 사전 추가/제거 → 캐시 비움 → VM 전체 통지.</summary>
    public static void Switch(Harness h, ResourceDictionary overlay, bool english)
    {
        var md = Application.Current!.Resources.MergedDictionaries;
        if (english && !md.Contains(overlay))
        {
            md.Add(overlay);
        }
        else if (!english && md.Contains(overlay))
        {
            md.Remove(overlay);
        }

        ClearStringsCache();
        RaiseAll(h.Vm);
        RaiseAll(h.Vm.Drawing);
        RaiseAll(h.Vm.Compare);
        // WindowTitle 은 => 속성식이 아니라 UpdateTitle() 이 값을 저장하는 속성이다(architecture 5.10.2 3번 가정과 다름) → 명시 호출 필요.
        typeof(IdpDrawingTool.Desktop.ViewModels.MainWindowViewModel).GetMethod("UpdateTitle", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(h.Vm, null);
    }

    public static IEnumerable<Visual> Walk(Visual root) => root.GetVisualDescendants();

    public static string Id(Control c) => Avalonia.Automation.AutomationProperties.GetAutomationId(c) ?? string.Empty;

    public static T? ById<T>(Visual root, string id)
        where T : Control =>
        Walk(root).OfType<T>().FirstOrDefault(c => Id(c) == id);

    public static string Text(object? o) => o switch
    {
        null => "(null)",
        string s => s,
        TextBlock t => t.Text ?? string.Empty,
        _ => o.ToString() ?? string.Empty,
    };

    public static string ReportDir()
    {
        var d = AppContext.BaseDirectory;
        while (d is not null && !Directory.Exists(Path.Combine(d, "docs")))
        {
            d = Path.GetDirectoryName(d);
        }

        var dir = Path.Combine(d!, "spikes", "reports");
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static string Root() => Path.GetDirectoryName(ReportDir().TrimEnd(Path.DirectorySeparatorChar))!.Replace(Path.Combine("spikes"), string.Empty).TrimEnd(Path.DirectorySeparatorChar);

    public static void Write(string name, StringBuilder sb)
    {
        File.WriteAllText(Path.Combine(ReportDir(), name), sb.ToString());
        Console.WriteLine(sb.ToString());
    }

    public static (double P50, double P95, double Max) Stats(IReadOnlyList<double> xs)
    {
        var s = xs.OrderBy(x => x).ToList();
        double P(double q) => s[Math.Min(s.Count - 1, (int)Math.Ceiling(q * s.Count) - 1)];
        return (P(0.5), P(0.95), s[^1]);
    }
}
