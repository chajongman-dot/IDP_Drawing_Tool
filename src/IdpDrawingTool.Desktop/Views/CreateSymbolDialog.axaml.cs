using Avalonia.Controls;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>내 심볼 만들기·이름 바꾸기·심볼로 저장 입력 창. 모달. 포커스는 이름 상자, Enter = 확인, Esc = 취소.</summary>
public partial class CreateSymbolDialog : Window
{
    private readonly CreateSymbolViewModel _model = null!;

    public CreateSymbolDialog()
    {
        InitializeComponent();
    }

    public CreateSymbolDialog(CreateSymbolViewModel model)
        : this()
    {
        _model = model;
        DataContext = model;
        Opened += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    private void OnOk(object? sender, RoutedEventArgs e)
    {
        if (_model.TryConfirm())
        {
            Close(true);
        }
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
