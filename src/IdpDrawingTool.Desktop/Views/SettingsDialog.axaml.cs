using Avalonia.Controls;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>설정(S-8). [확인]에서만 검증하고 결과를 돌려준다. 최근 파일 지우기는 확인 대화상자 뒤 즉시 처리.</summary>
public partial class SettingsDialog : Window
{
    private readonly SettingsViewModel _model = null!;
    private readonly Func<MessageDialogModel, Task<string>>? _confirm;

    public SettingsDialog()
    {
        InitializeComponent();
    }

    public SettingsDialog(SettingsViewModel model, Func<MessageDialogModel, Task<string>> confirm)
        : this()
    {
        _model = model;
        _confirm = confirm;
        DataContext = model;
        Title = Strings.Get("s8.title");
        if (model.Localization is { } loc)
        {
            // 열린 채 언어가 바뀌는 대화상자는 S-8뿐이다. 제목은 값으로 쥐므로 다시 설정한다(지점 표 4).
            void OnLanguageChanged(object? s, EventArgs e) => Title = Strings.Get("s8.title");
            loc.LanguageChanged += OnLanguageChanged;
            Closed += (_, _) => loc.LanguageChanged -= OnLanguageChanged;
        }

        model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsViewModel.SelectedCategory))
            {
                ShowCategory();
            }
        };
        ShowCategory();
    }

    private void ShowCategory()
    {
        var i = _model.SelectedCategory;
        PanelFonts.IsVisible = i <= 0;
        PanelDisplay.IsVisible = i == 1;
        PanelCompare.IsVisible = i == 2;
        PanelEdit.IsVisible = i == 3;
        PanelRecent.IsVisible = i == 4;
    }

    private void OnRemoveMapping(object? sender, RoutedEventArgs e) =>
        _model.RemoveMappingCommand.Execute((sender as Control)?.DataContext as FontMappingRow);

    private async void OnClearRecent(object? sender, RoutedEventArgs e)
    {
        if (_confirm is null)
        {
            return;
        }

        var answer = await _confirm(new MessageDialogModel(
            Strings.Get("confirm.clearRecent.title"), MessageIcon.Warning, [Strings.Get("confirm.clearRecent")],
            [
                new DialogButton("clear", Strings.Get("btn.clearRecentConfirm"), AutomationId: "S1.ClearRecent.Confirm"),
                new DialogButton("cancel", Strings.Get("btn.cancel"), true, true, "S1.ClearRecent.Cancel"),
            ],
            "S1.ClearRecent.Dialog"));
        if (answer == "clear")
        {
            await _model.ClearRecentAction();
            RecentCleared.IsVisible = true;
        }
    }

    private void OnOk(object? sender, RoutedEventArgs e)
    {
        if (!_model.Validate())
        {
            // 오류가 있는 범주로 이동한다.
            _model.SelectedCategory = _model.ToleranceError is not null ? 2 : 0;
            return;
        }

        _model.Accepted = true;
        Close(true);
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
