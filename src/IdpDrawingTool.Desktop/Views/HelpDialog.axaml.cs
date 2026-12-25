using Avalonia.Controls;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>도움말·단축키·정보(S-11). 탭 3개, 네트워크 링크 없음.</summary>
public partial class HelpDialog : Window
{
    private readonly Action? _openLogFolder;

    public HelpDialog()
    {
        InitializeComponent();
    }

    public HelpDialog(HelpViewModel model, Action? openLogFolder)
        : this()
    {
        _openLogFolder = openLogFolder;
        DataContext = model;
        Title = Strings.Get("help.title");
        Tabs.SelectedIndex = model.SelectedTab;
    }

    private void OnLogFolder(object? sender, RoutedEventArgs e) => _openLogFolder?.Invoke();

    private void OnManual(object? sender, RoutedEventArgs e) => (DataContext as HelpViewModel)?.OpenManual?.Invoke();

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
