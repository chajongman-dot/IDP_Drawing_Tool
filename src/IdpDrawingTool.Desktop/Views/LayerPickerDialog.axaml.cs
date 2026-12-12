using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>레이어 고르기(S-4 레이어 변경). 잠긴 레이어도 대상으로 고를 수 있다.</summary>
public partial class LayerPickerDialog : Window
{
    private readonly LayerPickerViewModel _model = null!;

    public LayerPickerDialog()
    {
        InitializeComponent();
    }

    public LayerPickerDialog(LayerPickerViewModel model)
        : this()
    {
        _model = model;
        DataContext = model;
        Title = Services.Strings.Get("tool.changeLayer");
    }

    private void OnOk(object? sender, RoutedEventArgs e) => Confirm();

    private void OnDoubleTapped(object? sender, TappedEventArgs e) => Confirm();

    private void Confirm()
    {
        if (_model.Selected is { } s)
        {
            _model.Result = s.Name;
            Close(s.Name);
        }
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(null);
}
