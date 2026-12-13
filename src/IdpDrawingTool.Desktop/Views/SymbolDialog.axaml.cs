using Avalonia.Controls;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>심볼 선택·수정 창(S-14). 모달. 열릴 때 포커스는 추가 모드면 목록, 수정 모드면 배율(또는 각도) 상자. Enter = 확인, Esc = 취소.</summary>
public partial class SymbolDialog : Window
{
    private readonly SymbolViewModel _model = null!;

    public SymbolDialog()
    {
        InitializeComponent();
    }

    public SymbolDialog(SymbolViewModel model)
        : this()
    {
        _model = model;
        DataContext = model;
        Opened += (_, _) =>
        {
            if (!model.IsEditMode)
            {
                SymbolList.Focus();
            }
            else if (model.ScaleEnabled)
            {
                ScaleBox.Focus();
                ScaleBox.SelectAll();
            }
            else if (model.AngleEnabled)
            {
                AngleBox.Focus();
            }
        };
    }

    private void OnOk(object? sender, RoutedEventArgs e)
    {
        if (_model.TryConfirm())
        {
            Close(true);
        }
    }

    private async void OnDraw(object? sender, RoutedEventArgs e) => await _model.NewDrawnAsync();

    private async void OnRename(object? sender, RoutedEventArgs e) => await _model.RenameAsync();

    private async void OnDelete(object? sender, RoutedEventArgs e) => await _model.DeleteAsync();

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
