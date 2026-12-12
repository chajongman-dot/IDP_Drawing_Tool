using Avalonia.Controls;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>열기 진행 대화상자(S-2). 창 닫기(✕)와 Esc는 취소다. 작업이 끝나면 호스트가 닫는다.</summary>
public partial class ProgressDialog : Window
{
    private readonly ProgressDialogModel _model = null!;

    public ProgressDialog()
    {
        InitializeComponent();
    }

    public ProgressDialog(ProgressDialogModel model)
        : this()
    {
        _model = model;
        DataContext = model;
        Title = Strings.Get("dialog.progress.title");
    }

    public bool ClosedByHost { get; set; }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (!ClosedByHost)
        {
            e.Cancel = true;
            _model.RequestCancel();
        }

        base.OnClosing(e);
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => _model.RequestCancel();
}
