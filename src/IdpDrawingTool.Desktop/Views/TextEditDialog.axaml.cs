using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>문자 내용 수정(S-10). TEXT는 Enter=확인, 여러 줄/원문 MTEXT는 Ctrl+Enter=확인. IME 조합 중 Enter는 확인으로 보지 않는다(Avalonia가 조합 키를 따로 처리).</summary>
public partial class TextEditDialog : Window
{
    private readonly TextEditViewModel _model = null!;

    public TextEditDialog()
    {
        InitializeComponent();
    }

    public TextEditDialog(TextEditViewModel model)
        : this()
    {
        _model = model;
        DataContext = model;
        Title = model.Title;
        Width = model.IsMText ? 560 : 480;
        if (model.IsRawMode)
        {
            Input.FontFamily = (Avalonia.Media.FontFamily)this.FindResource("FontMono")!;
        }

        Opened += (_, _) =>
        {
            Input.Focus();
            Input.SelectAll();
        };
    }

    private void OnInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        if (!_model.IsMText || ctrl)
        {
            e.Handled = true;
            Confirm();
        }
    }

    private void OnOk(object? sender, RoutedEventArgs e) => Confirm();

    private void Confirm()
    {
        if (_model.Validate())
        {
            _model.Accepted = true;
            Close(true);
        }
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
