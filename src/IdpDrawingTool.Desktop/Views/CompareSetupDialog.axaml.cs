using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>비교 설정(S-5). 경로 선택 즉시 확인한다(모델이 처리). 끌어다 놓기로도 A·B를 채울 수 있다.</summary>
public partial class CompareSetupDialog : Window
{
    private readonly CompareSetupViewModel _model = null!;

    public CompareSetupDialog()
    {
        InitializeComponent();
    }

    public CompareSetupDialog(CompareSetupViewModel model)
        : this()
    {
        _model = model;
        DataContext = model;
        Title = Strings.Get("s5.title");
        DragDrop.SetAllowDrop(RowA, true);
        DragDrop.SetAllowDrop(RowB, true);
        RowA.AddHandler(DragDrop.DropEvent, (_, e) => OnDrop(e, a: true));
        RowB.AddHandler(DragDrop.DropEvent, (_, e) => OnDrop(e, a: false));
        model.StateA.PropertyChanged += (_, _) => UpdateClasses();
        model.StateB.PropertyChanged += (_, _) => UpdateClasses();
        model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(CompareSetupViewModel.StateA) or nameof(CompareSetupViewModel.StateB))
            {
                UpdateClasses();
            }
        };
        UpdateClasses();
    }

    private void UpdateClasses()
    {
        Apply(StatusA, _model.StateA);
        Apply(StatusB, _model.StateB);
    }

    private static void Apply(TextBlock block, ProbeState state)
    {
        foreach (var c in new[] { "state-ok", "state-warning", "state-error", "state-probing" })
        {
            block.Classes.Set(c, false);
        }

        block.Classes.Set(state.Kind switch
        {
            ProbeKind.Ok => "state-ok",
            ProbeKind.Warning => "state-warning",
            ProbeKind.Error => "state-error",
            _ => "state-probing",
        }, true);
    }

    private static void OnDropCore(CompareSetupViewModel model, DragEventArgs e, bool a)
    {
        var path = e.DataTransfer.TryGetFiles()?.Select(f => f.TryGetLocalPath()).OfType<string>().FirstOrDefault();
        if (path is null)
        {
            return;
        }

        e.Handled = true;
        if (a)
        {
            model.FileA = path;
        }
        else
        {
            model.FileB = path;
        }
    }

    private void OnDrop(DragEventArgs e, bool a) => OnDropCore(_model, e, a);

    private void OnLayerToggled(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { Tag: string name } box)
        {
            var names = CompareSetupViewModel.ParseLayers(_model.ExcludedText, out _);
            _ = box.IsChecked == true ? (names.Contains(name, StringComparer.OrdinalIgnoreCase) ? false : AddName(names, name)) : names.RemoveAll(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) > 0;
            _model.ExcludedText = string.Join(", ", names);
        }
    }

    private static bool AddName(List<string> names, string name)
    {
        names.Add(name);
        return true;
    }

    private void OnCompare(object? sender, RoutedEventArgs e)
    {
        if (_model.CanCompare)
        {
            _model.Accepted = true;
            Close(true);
        }
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
