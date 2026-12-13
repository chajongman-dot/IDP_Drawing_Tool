using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

namespace IdpDrawingTool.Desktop.Tests;

public class Sp11D
{
    [AvaloniaFact]
    public void Step3b_ClosedComboBoxSelectionBox()
    {
        var sb = new StringBuilder("# SP-11 단계 3b: 닫힌 ComboBox 선택 상자 (원 데이터)\n\n");
        var win = new ProtoWindow { DataContext = new ProtoVm(10) };
        win.Show();
        Harness.Pump();
        var combo = win.FindControl<ComboBox>("Combo")!;
        string Closed() => string.Join(" | ", combo.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").Where(t => t.Length > 0)) + $"  [SelectionBoxItem={Lab.Text(combo.SelectionBoxItem)}, 항목0.Content={Lab.Text(((ComboBoxItem)combo.Items[0]!).Content)}]";
        var en = Lab.FullEnglish();
        sb.AppendLine($"- 한국어, 닫힘: {Closed()}");
        Application.Current!.Resources.MergedDictionaries.Add(en);
        Harness.Pump();
        win.UpdateLayout();
        sb.AppendLine($"- 영어 덧씌움 후, 닫힘(선택 항목 0): {Closed()}");
        combo.SelectedIndex = 1;
        Harness.Pump();
        combo.SelectedIndex = 0;
        Harness.Pump();
        sb.AppendLine($"- 다른 항목 선택 후 되돌림(선택 상자 재계산): {Closed()}");
        Application.Current!.Resources.MergedDictionaries.Remove(en);
        Harness.Pump();
        sb.AppendLine($"- 한국어 복귀(재선택 없이): {Closed()}");
        win.Close();
        Lab.Write("sp11-step3b-combobox-closed.md", sb);
    }
}
