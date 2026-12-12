using Avalonia.Controls;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>글꼴 대체 현황(S-9). 정렬은 기본 대체 → 매핑됨 → TrueType(AC-45).</summary>
public partial class FontReportDialog : Window
{
    public FontReportDialog()
    {
        InitializeComponent();
    }

    public FontReportDialog(FontReportDialogModel model)
        : this()
    {
        Title = Strings.Format("s9.title", ("fileName", model.FileName));
        Rows.ItemsSource = model.Rows;
        Empty.IsVisible = model.Rows.Count == 0;
        Summary.Text = Strings.Format(
            "s9.summary",
            ("d", model.Rows.Count(r => r.Resolved.Source == FontSource.Default)),
            ("m", model.Rows.Count(r => r.Resolved.Source == FontSource.Mapped)),
            ("t", model.Rows.Count(r => r.Resolved.Source == FontSource.TrueType)));
    }

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
