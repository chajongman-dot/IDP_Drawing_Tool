using Avalonia.Controls;
using Avalonia.Interactivity;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>저장 형식 선택 창(S-7 b). 덮어쓰기 변형은 [저장] [다른 이름으로 저장…] [취소], 다른 이름 변형은 [저장] [취소].</summary>
public partial class SaveVersionDialog : Window
{
    private readonly SaveVersionViewModel _model = null!;

    public SaveVersionDialog()
    {
        InitializeComponent();
    }

    public SaveVersionDialog(SaveVersionViewModel model)
        : this()
    {
        _model = model;
        DataContext = model;
        Title = Services.Strings.Get("save.dialog.title");
        SaveAsButton.IsVisible = model.IsOverwriteVariant;
    }

    private void OnChecked(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: DwgVersion v })
        {
            _model.Selected = v;
        }
    }

    private void OnOverwrite(object? sender, RoutedEventArgs e)
    {
        _model.Action = SaveVersionAction.Overwrite;
        Close(SaveVersionAction.Overwrite);
    }

    private void OnSaveAs(object? sender, RoutedEventArgs e)
    {
        _model.Action = SaveVersionAction.SaveAs;
        Close(SaveVersionAction.SaveAs);
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(SaveVersionAction.Cancel);
}
