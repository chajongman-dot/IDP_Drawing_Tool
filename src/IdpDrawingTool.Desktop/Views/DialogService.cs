using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>실제 대화상자 구현. 모달이고 주 창 가운데에 뜬다. 진행 대화상자는 작업이 백그라운드라 주 창 입력을 막지 않는다.</summary>
public sealed class DialogService(Func<Window?> owner, IFolderOpener folders, AppPaths paths) : IDialogService
{
    // 모달 위에 모달을 띄울 때(심볼 창 → 이름 바꾸기·작업 도면 창 → 문자 입력) 가장 위의 창을 소유 창으로 쓴다.
    private readonly Stack<Window> _open = new();

    private Window? Owner => _open.Count > 0 ? _open.Peek() : owner();

    public async Task<string> ShowMessageAsync(MessageDialogModel model)
    {
        var dialog = new MessageDialog(model, () => folders.Open(paths.LogDirectory));
        var result = await Show(dialog);
        return result ?? dialog.CancelId;
    }

    public IDisposable ShowProgress(ProgressDialogModel model)
    {
        var dialog = new ProgressDialog(model);
        _ = ShowWindow(dialog);
        return new Handle(dialog);
    }

    public async Task ShowFontReportAsync(FontReportDialogModel model) => await Show(new FontReportDialog(model));

    public async Task<bool> ShowCompareSetupAsync(CompareSetupViewModel model)
    {
        var dialog = new CompareSetupDialog(model);
        await ShowModal(dialog);
        return model.Accepted;
    }

    public async Task<SaveVersionAction> ShowSaveVersionAsync(SaveVersionViewModel model)
    {
        var dialog = new SaveVersionDialog(model);
        await ShowModal(dialog);
        return model.Action;
    }

    public async Task<bool> ShowSettingsAsync(SettingsViewModel model)
    {
        await ShowModal(new SettingsDialog(model, ShowMessageAsync));
        return model.Accepted;
    }

    public async Task<string?> PickLayerAsync(LayerPickerViewModel model)
    {
        await ShowModal(new LayerPickerDialog(model));
        return model.Result;
    }

    public async Task<bool> ShowStyleAsync(StyleDialogViewModel model)
    {
        await ShowModal(new StyleDialog(model));
        return model.Applied;
    }

    public async Task<bool> ShowAddTextAsync(AddTextViewModel model)
    {
        await ShowModal(new AddTextDialog(model));
        return model.Accepted;
    }

    public async Task<bool> ShowSymbolAsync(SymbolViewModel model)
    {
        await ShowModal(new SymbolDialog(model));
        return model.Accepted;
    }

    public async Task<bool> ShowCreateSymbolAsync(CreateSymbolViewModel model)
    {
        await ShowModal(new CreateSymbolDialog(model));
        return model.Accepted;
    }

    public Task ShowSymbolWorkAsync(SymbolWorkViewModel model) => ShowModal(new SymbolWorkWindow(model));

    public Task ShowHelpAsync(HelpViewModel model) => ShowModal(new HelpDialog(model, () => folders.Open(paths.LogDirectory)));

    private async Task ShowModal(Window dialog)
    {
        if (Owner is { } w)
        {
            _open.Push(dialog);
            try
            {
                await dialog.ShowDialog(w);
            }
            finally
            {
                PopOf(dialog);
            }
        }
        else
        {
            var tcs = new TaskCompletionSource();
            dialog.Closed += (_, _) => tcs.TrySetResult();
            dialog.Show();
            await tcs.Task;
        }
    }

    private void PopOf(Window dialog)
    {
        if (_open.Count == 0)
        {
            return;
        }

        if (ReferenceEquals(_open.Peek(), dialog))
        {
            _open.Pop();
            return;
        }

        // 맨 위가 아닌 창이 먼저 닫혔다면 스택 중간에서 뺀다(닫힌 창이 소유자로 남지 않게).
        var rest = _open.Where(w => !ReferenceEquals(w, dialog)).Reverse().ToArray();
        _open.Clear();
        foreach (var w in rest)
        {
            _open.Push(w);
        }
    }

    private async Task<string?> Show(MessageDialog dialog)
    {
        if (Owner is not { } w)
        {
            return await ShowWithoutOwner(dialog);
        }

        _open.Push(dialog);
        try
        {
            return await dialog.ShowDialog<string?>(w);
        }
        finally
        {
            PopOf(dialog);
        }
    }

    private async Task Show(Window dialog)
    {
        if (Owner is { } w)
        {
            _open.Push(dialog);
            try
            {
                await dialog.ShowDialog(w);
            }
            finally
            {
                PopOf(dialog);
            }
        }
        else
        {
            dialog.Show();
        }
    }

    private static Task<string?> ShowWithoutOwner(MessageDialog dialog)
    {
        var tcs = new TaskCompletionSource<string?>();
        dialog.Closed += (_, _) => tcs.TrySetResult(null);
        dialog.Show();
        return tcs.Task;
    }

    private Task ShowWindow(Window dialog)
    {
        // 진행 대화상자는 닫힐 때까지 기다리지 않는다(주 창 이동·크기 조절에 응답해야 함).
        if (Owner is { } w)
        {
            dialog.Show(w);
        }
        else
        {
            dialog.Show();
        }

        return Task.CompletedTask;
    }

    private sealed class Handle(ProgressDialog dialog) : IDisposable
    {
        public void Dispose()
        {
            dialog.ClosedByHost = true;
            Dispatcher.UIThread.Post(dialog.Close);
        }
    }
}
