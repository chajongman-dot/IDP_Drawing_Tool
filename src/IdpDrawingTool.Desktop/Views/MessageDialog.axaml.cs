using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>메시지·확인·오류 대화상자(S-3). 버튼 id를 결과로 돌려준다.</summary>
public partial class MessageDialog : Window
{
    private readonly MessageDialogModel _model = null!;
    private readonly Action? _openLogFolder;

    public MessageDialog()
    {
        InitializeComponent();
    }

    public MessageDialog(MessageDialogModel model, Action? openLogFolder)
        : this()
    {
        _model = model;
        _openLogFolder = openLogFolder;
        DataContext = model;
        Title = model.Title;
        AutomationProperties.SetAutomationId(this, model.AutomationId);
        IconText.Classes.Add(model.Icon.ToString().ToLowerInvariant());
    }

    /// <summary>창 닫기(✕)·Esc는 취소 버튼으로 본다.</summary>
    public string CancelId => _model.Buttons.FirstOrDefault(b => b.IsCancel)?.Id ?? string.Empty;

    private void OnButton(object? sender, RoutedEventArgs e) => Close((sender as Button)?.Tag as string ?? string.Empty);

    private void OnLogFolder(object? sender, RoutedEventArgs e) => _openLogFolder?.Invoke();
}
