using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CommunityToolkit.Mvvm.Input;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>새로 그려서 만들기 작업 도면 창(F-44, AC-317). 모달. 닫기·창 닫기는 그린 내용이 있으면 확인한 뒤에만 닫는다.</summary>
public partial class SymbolWorkWindow : Window
{
    private readonly SymbolWorkViewModel _model = null!;
    private bool _allowClose;
    private bool _closing;

    public SymbolWorkWindow()
    {
        InitializeComponent();
    }

    public SymbolWorkWindow(SymbolWorkViewModel model)
        : this()
    {
        _model = model;
        DataContext = model;
        PointInputKeys.Attach(PointInput, () => _model.Drawing);
        DrawModePanel.Picked += (_, _) => WorkCanvas.Focus();
        model.CloseRequested += (_, _) =>
        {
            _allowClose = true;
            Close();
        };
        Opened += (_, _) => WorkCanvas.Focus();
        Closed += (_, _) => _model.Detach();
        ShiftKeys.Attach(this, () => _model.Drawing);
        KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.F8), Command = new RelayCommand(() => _model.Drawing.Drafting.Ortho = !_model.Drawing.Drafting.Ortho) });
        KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.F3), Command = new RelayCommand(() => _model.Drawing.Drafting.SnapEnabled = !_model.Drawing.Drafting.SnapEnabled) });
    }

    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (_allowClose || _model is null)
        {
            return;
        }

        e.Cancel = true;
        if (_closing)
        {
            return;
        }

        _closing = true;
        try
        {
            if (await _model.ConfirmCloseAsync())
            {
                _allowClose = true;
                Close();
            }
        }
        finally
        {
            _closing = false;
        }
    }

    private void OnClose(object? sender, RoutedEventArgs e) => Close();

    private void OnPointInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (sender is not TextBox box)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            _ = _model.SubmitInput(box.Text);
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            _model.Drawing.Escape();
            WorkCanvas.Focus();
        }
    }
}
