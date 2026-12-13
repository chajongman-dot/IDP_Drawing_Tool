using CommunityToolkit.Mvvm.Input;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>편집 도구 모음·단축키 명령, 문자 수정(S-10)·레이어 고르기, 설정(S-8)·도움말(S-11).</summary>
public sealed partial class MainWindowViewModel
{
    /// <summary>편집 입력을 받는 상태의 유일한 출처: <c>EditSession.IsReadOnly</c>(AC-110)와 저장 불가(S-7 e)를 모두 반영한다.</summary>
    public bool IsEditEnabled => Drawing?.IsEditAllowed ?? false;

    public bool CanUndo => Drawing?.CanUndo ?? false;

    public bool CanRedo => Drawing?.CanRedo ?? false;

    public bool IsSaveBlocked => Drawing?.IsSaveBlocked ?? false;

    public string? EditToolTip => IsReadOnly ? Strings.Get("tip.readOnly") : IsSaveBlocked ? Strings.Get("tip.saveBlocked") : null;

    private void NotifyEditState()
    {
        OnPropertyChanged(nameof(IsEditEnabled));
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        OnPropertyChanged(nameof(IsSaveBlocked));
        OnPropertyChanged(nameof(EditToolTip));
        OnPropertyChanged(nameof(IsReadOnly));
        OnPropertyChanged(nameof(IsDrawingDirty));
        NotifyEditBar();
    }

    public bool IsDrawingDirty => Drawing?.IsDirty ?? false;

    private void AttachDrawing(DrawingViewModel d)
    {
        d.StatusRequested += OnDrawingStatus;
        AttachZoom(d);
        d.Dirtied += OnDrawingDirtied;
        d.PropertyChanged += OnDrawingPropertyChanged;
        d.TextEditRequested += OnTextEditRequested;
        d.Edit.LayerPickRequested += OnLayerPickRequested;
        d.CurrentLayerOffRequested += OnCurrentLayerOff;
        d.Edit.Changed += OnBarStateChanged;
        d.Measure.Changed += OnBarStateChanged;
        d.Session.Selection.Changed += OnBarStateChanged;
    }

    private void DetachDrawing(DrawingViewModel d)
    {
        d.StatusRequested -= OnDrawingStatus;
        DetachZoom(d);
        d.Dirtied -= OnDrawingDirtied;
        d.PropertyChanged -= OnDrawingPropertyChanged;
        d.TextEditRequested -= OnTextEditRequested;
        d.Edit.LayerPickRequested -= OnLayerPickRequested;
        d.CurrentLayerOffRequested -= OnCurrentLayerOff;
        d.Edit.Changed -= OnBarStateChanged;
        d.Measure.Changed -= OnBarStateChanged;
        d.Session.Selection.Changed -= OnBarStateChanged;
    }

    private void OnDrawingDirtied(object? sender, EventArgs e)
    {
        UpdateTitle();
        NotifyEditState();
    }

    private void OnDrawingPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DrawingViewModel.IsSaveBlocked) or nameof(DrawingViewModel.IsEditAllowed))
        {
            UpdateTitle();
            NotifyEditState();
        }
    }

    private void OnCurrentLayerOff(object? sender, EventArgs e) =>
        AddNotice(new NoticeViewModel(NoticeKind.Warning, Strings.Get("notice.currentLayerOff"), "S4.Notice.CurrentLayerOff"));

    // ---- 도구 모음 명령 -------------------------------------------------------------

    [RelayCommand]
    private void Undo() => Drawing?.Undo();

    [RelayCommand]
    private void Redo() => Drawing?.Redo();

    [RelayCommand]
    private void DeleteSelected() => Drawing?.DeleteSelection();

    /// <summary>이동·복사·선·레이어 변경 시작(한 글자 단축키 M·C·L도 이 명령). 읽기 전용이면 상태 표시줄 메시지만.</summary>
    [RelayCommand]
    private void StartEdit(string? tool)
    {
        if (Drawing is not { } d || !Enum.TryParse<EditTool>(tool, out var t))
        {
            return;
        }

        _ = d.Edit.Start(t);
    }

    [RelayCommand]
    private void EditText()
    {
        if (Drawing is { } d && !d.RequestTextEdit() && d.IsEditAllowed)
        {
            SetStatus(Strings.Get("status.selectOneText"));
        }
    }

    [RelayCommand]
    private void ConfirmEdit() => Drawing?.Edit.Enter();

    /// <summary>점 입력 상자 확정(Enter).</summary>
    public bool SubmitInput(string? text) => Drawing?.Edit.SubmitText(text) ?? false;

    // ---- 레이어 패널 우클릭 메뉴 ------------------------------------------------------

    [RelayCommand]
    private void SetCurrentLayerFromList(LayerItemViewModel? layer)
    {
        if (layer is not null)
        {
            _ = Drawing?.SetCurrentLayer(layer.Name);
        }
    }

    [RelayCommand]
    private void MoveSelectionToLayerFromList(LayerItemViewModel? layer)
    {
        if (layer is not null)
        {
            _ = Drawing?.MoveSelectionToLayer(layer.Name);
        }
    }

    [RelayCommand]
    private void ShowOnlyLayer(LayerItemViewModel? layer)
    {
        if (layer is null || Drawing is not { } d)
        {
            return;
        }

        foreach (var l in d.Layers)
        {
            l.IsShown = string.Equals(l.Name, layer.Name, StringComparison.OrdinalIgnoreCase);
        }
    }

    // ---- 문자 수정(S-10)·레이어 고르기 ------------------------------------------------

    private void OnTextEditRequested(object? sender, Handle handle) => _ = RunSafeAsync(() => EditTextAsync(handle));

    private void OnLayerPickRequested(object? sender, EventArgs e) => _ = RunSafeAsync(PickLayerForSelectionAsync);

    private async Task RunSafeAsync(Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (Exception ex)
        {
            _log.Error("Edit dialog failed {ExceptionType}", ex.GetType().Name);
            SetStatus(Strings.Get("error.Unexpected"));
        }
    }

    public async Task EditTextAsync(Handle handle)
    {
        if (Drawing is not { } d || d.Model.Find(handle) is not ({ } e and (TextEntity or MTextEntity)))
        {
            return;
        }

        var model = new TextEditViewModel(e);
        if (!await _dialogs.ShowTextEditAsync(model) || !model.IsChanged)
        {
            return;
        }

        if (!d.IsEditAllowed)
        {
            d.NotifyEditBlocked();
            return;
        }

        var result = d.Session.Stack.Execute(new EditTextCommand(handle, model.Result));
        if (!result.IsSuccess)
        {
            SetStatus(Strings.Get("error.Unexpected"));
        }
    }

    public async Task PickLayerForSelectionAsync()
    {
        if (Drawing is not { } d)
        {
            return;
        }

        var layer = await _dialogs.PickLayerAsync(new LayerPickerViewModel(d.Layers));
        if (layer is not null)
        {
            _ = d.MoveSelectionToLayer(layer);
        }
    }

    // ---- 설정(S-8) ------------------------------------------------------------------

    [RelayCommand]
    private Task ShowSettingsAsync() => Drawing is { IsSaving: true } ? Task.CompletedTask : OpenSettingsAsync(null);

    /// <summary><paramref name="prefillFont"/>: S-9에서 넘어온 원래 글꼴 이름(새 행을 채운 채 연다).</summary>
    public async Task OpenSettingsAsync(string? prefillFont)
    {
        var model = new SettingsViewModel(
            Settings, Rendering.SystemFonts.InstalledFamilies(), () =>
            {
                _recent.Clear();
                return Task.CompletedTask;
            }, prefillFont);
        if (!await _dialogs.ShowSettingsAsync(model) || !model.Accepted)
        {
            return;
        }

        Settings = model.Build(Settings);
        if (Drawing is { } d)
        {
            d.Background = Settings.Background;
        }

        Compare?.SetBackground(Settings.Background);
        OnPropertyChanged(nameof(Background));
        _ = TrySaveSettings(silent: false);
    }

    // ---- 도움말(S-11) ---------------------------------------------------------------

    [RelayCommand]
    private Task ShowHelpAsync() => _dialogs.ShowHelpAsync(new HelpViewModel(0));

    [RelayCommand]
    private Task ShowShortcutsAsync() => _dialogs.ShowHelpAsync(new HelpViewModel(1));

    [RelayCommand]
    private Task ShowAboutAsync() => _dialogs.ShowHelpAsync(new HelpViewModel(2));
}
