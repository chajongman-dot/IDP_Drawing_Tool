using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>색·선종류 창(S-12). 모달. 열릴 때 포커스는 ACI 번호 입력, Esc는 팔레트가 열려 있으면 팔레트만 닫는다.</summary>
public partial class StyleDialog : Window
{
    private readonly StyleDialogViewModel _model = null!;

    public StyleDialog()
    {
        InitializeComponent();
    }

    public StyleDialog(StyleDialogViewModel model)
        : this()
    {
        _model = model;
        DataContext = model;
        Title = Services.Strings.Get("dlg.style.title");
        Opened += (_, _) => AciBox.Focus();
        AciBox.LostFocus += (_, _) => _model.ValidateColor();
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _model.IsPaletteOpen)
        {
            _model.IsPaletteOpen = false;
            e.Handled = true;
        }
    }

    private void OnByLayer(object? sender, RoutedEventArgs e) => _model.SetByLayer();

    private void OnByBlock(object? sender, RoutedEventArgs e) => _model.SetByBlock();

    private void OnPaletteToggle(object? sender, RoutedEventArgs e) => _model.TogglePalette();

    private void OnPaletteClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: int aci })
        {
            _model.PickPalette(aci);
            AciBox.Focus();
        }
    }

    private void OnApply(object? sender, RoutedEventArgs e)
    {
        if (_model.TryApply())
        {
            Close(true);
        }
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
