using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>문자 추가 입력 창(S-13). 모달. 열릴 때 포커스는 내용 상자, Enter = 확인, Esc = 취소(팔레트가 열려 있으면 팔레트만 닫는다).</summary>
public partial class AddTextDialog : Window
{
    private readonly AddTextViewModel _model = null!;

    public AddTextDialog()
    {
        InitializeComponent();
    }

    public AddTextDialog(AddTextViewModel model)
        : this()
    {
        _model = model;
        DataContext = model;
        if (model.IsMultiline)
        {
            ContentBox.AcceptsReturn = true;
            ContentBox.TextWrapping = Avalonia.Media.TextWrapping.Wrap;
            ContentBox.MinHeight = 96;
            if (model.IsRawMode)
            {
                ContentBox.FontFamily = (Avalonia.Media.FontFamily)this.FindResource("FontMono")!;
            }
        }

        Opened += (_, _) =>
        {
            ContentBox.Focus();
            if (model.IsEditMode)
            {
                ContentBox.SelectAll();
            }
        };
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

    /// <summary>여러 줄 문자(MTEXT 수정)는 Enter가 줄바꿈이라 Ctrl+Enter로 확정한다.</summary>
    private void OnContentKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && _model.IsMultiline && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            e.Handled = true;
            OnOk(sender, e);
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

    private void OnOk(object? sender, RoutedEventArgs e)
    {
        if (_model.TryConfirm())
        {
            Close(true);
        }
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
