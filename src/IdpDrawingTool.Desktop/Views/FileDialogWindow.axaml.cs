using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>앱 자체 열기·저장 창(S-15). 모달. Windows 기본 선택창(StorageProvider)을 쓰지 않는다.</summary>
public partial class FileDialogWindow : Window
{
    private readonly FileDialogViewModel _model = null!;

    public FileDialogWindow()
    {
        InitializeComponent();
    }

    public FileDialogWindow(FileDialogViewModel model)
        : this()
    {
        _model = model;
        DataContext = model;
        Title = model.Title;
        model.CloseRequested += (_, _) => Close();
        model.PropertyChanged += (_, e) =>
        {
            if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == nameof(FileDialogViewModel.Title))
            {
                Title = model.Title; // 언어 전환 때 창 제목도 바꾼다(AC-339)
            }
        };
        Opened += (_, _) => Dispatcher.UIThread.Post(FocusStart, DispatcherPriority.Input);
    }

    private void FocusStart()
    {
        // 경로 입력칸이 아니라 목록(열기) 또는 파일 이름 칸(저장)에 포커스(AC-337)
        if (_model.IsSave)
        {
            NameBox.Focus();
            NameBox.SelectAll();
        }
        else
        {
            EntryList.Focus();
        }
    }

    private async void OnUp(object? sender, RoutedEventArgs e) => await _model.UpAsync();

    private async void OnPathKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await _model.GoPathAsync();
        }
    }

    private async void OnDriveSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (DriveList.SelectedItem is string drive)
        {
            DriveList.SelectedItem = null;
            await _model.NavigateAsync(drive);
        }
    }

    private async void OnEntryDoubleTapped(object? sender, TappedEventArgs e) => await _model.ActivateAsync(_model.Selected);

    private async void OnEntryKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await _model.ActivateAsync(_model.Selected);
        }
        else if (e.Key == Key.Back)
        {
            e.Handled = true;
            await _model.UpAsync();
        }
    }

    private void OnNameKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            _model.Confirm();
        }
    }

    private void OnConfirm(object? sender, RoutedEventArgs e) => _model.Confirm();

    private void OnCancel(object? sender, RoutedEventArgs e)
    {
        _model.Cancel();
        Close();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (!_model.Accepted)
        {
            _model.Cancel();
        }

        base.OnClosing(e);
    }
}
