using CommunityToolkit.Mvvm.Input;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Symbols;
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
        d.Library = _symbolLibrary;
        d.DrawModes = _symbolLibrary.DrawModes;
        d.StatusRequested += OnDrawingStatus;
        AttachZoom(d);
        d.Dirtied += OnDrawingDirtied;
        d.PropertyChanged += OnDrawingPropertyChanged;
        d.TextEditRequested += OnTextEditRequested;
        d.Edit.LayerPickRequested += OnLayerPickRequested;
        d.Edit.TextInputRequested += OnTextInputRequested;
        d.Edit.SymbolInputRequested += OnSymbolInputRequested;
        d.CurrentLayerOffRequested += OnCurrentLayerOff;
        d.Edit.Changed += OnBarStateChanged;
        d.Measure.Changed += OnBarStateChanged;
        d.Session.Selection.Changed += OnBarStateChanged;
        d.HandModeChanged += OnBarStateChanged;
    }

    private void DetachDrawing(DrawingViewModel d)
    {
        d.StatusRequested -= OnDrawingStatus;
        DetachZoom(d);
        d.Dirtied -= OnDrawingDirtied;
        d.PropertyChanged -= OnDrawingPropertyChanged;
        d.TextEditRequested -= OnTextEditRequested;
        d.Edit.LayerPickRequested -= OnLayerPickRequested;
        d.Edit.TextInputRequested -= OnTextInputRequested;
        d.Edit.SymbolInputRequested -= OnSymbolInputRequested;
        d.CurrentLayerOffRequested -= OnCurrentLayerOff;
        d.Edit.Changed -= OnBarStateChanged;
        d.Measure.Changed -= OnBarStateChanged;
        d.Session.Selection.Changed -= OnBarStateChanged;
        d.HandModeChanged -= OnBarStateChanged;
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
        AddNotice(new NoticeViewModel(NoticeKind.Warning, LocalizedText.Of("notice.currentLayerOff"), "S4.Notice.CurrentLayerOff"));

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

    /// <summary>문자 추가·수정 진입(막대 단추·메뉴·F2): 선택 없음 = 추가 모드, 문자 1개 = 수정 모드, 그 밖은 안내(AC-233·AC-237). 단축키 T는 이 명령이 아니라 항상 추가 모드(<see cref="StartEdit"/>).</summary>
    [RelayCommand]
    private void EditText()
    {
        if (Drawing is not { } d)
        {
            return;
        }

        if (d.IsEditAllowed && d.Session.Selection.Count == 0)
        {
            _ = d.Edit.Start(EditTool.Text);
            return;
        }

        d.Edit.EndRepeatTool();
        if (d.RequestTextEdit())
        {
            d.EndHand(); // 문자 수정 창을 여는 시작 동작: 손 도구를 끈다(AC-263 (d)).
        }
        else if (d.IsEditAllowed)
        {
            SetStatus(LocalizedText.Of("status.selectOneText"));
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

        d.LayerFilter.KeepOnly([layer], announce: false);
    }

    // ---- 문자 수정(S-10)·레이어 고르기 ------------------------------------------------

    private void OnTextEditRequested(object? sender, Handle handle) => _ = RunSafeAsync(() => EditTextAsync(handle));

    private void OnLayerPickRequested(object? sender, EventArgs e) => _ = RunSafeAsync(PickLayerForSelectionAsync);

    private void OnTextInputRequested(object? sender, EventArgs e) => _ = RunSafeAsync(RunAddTextInputAsync);

    /// <summary>문자 추가(F-31) 입력 창을 띄운다. [확인]이면 위치 지정 단계로, 취소·닫기면 명령을 취소한다(도면 불변, AC-224).</summary>
    public async Task RunAddTextInputAsync()
    {
        if (Drawing is not { } d || d.Edit.Stage != EditStage.TextDialog)
        {
            return;
        }

        var model = d.Edit.CreateTextDialogModel();
        var accepted = await _dialogs.ShowAddTextAsync(model);
        if (!ReferenceEquals(Drawing, d) || d.Edit.Stage != EditStage.TextDialog)
        {
            return; // 그 사이 다른 명령으로 바뀌었다.
        }

        if (accepted && model.Draft is { } draft)
        {
            _ = d.Edit.ConfirmTextDraft(draft);
        }
        else
        {
            d.Edit.Cancel();
        }
    }

    private void OnSymbolInputRequested(object? sender, EventArgs e) => _ = RunSafeAsync(RunSymbolInputAsync);

    /// <summary>
    /// 심볼 창(S-14, F-43)을 띄운다. 추가 모드 [확인]이면 연속 배치 단계로, 수정 모드 [확인]이면 바뀐 값을 한 단계로 적용하고,
    /// 취소·닫기면 명령을 취소한다(도면·선택·실행 취소 불변, AC-305).
    /// </summary>
    public async Task RunSymbolInputAsync()
    {
        if (Drawing is not { } d || d.Edit.Stage != EditStage.SymbolDialog)
        {
            return;
        }

        var model = d.Edit.CreateSymbolDialogModel();
        var accepted = await _dialogs.ShowSymbolAsync(model);
        if (!ReferenceEquals(Drawing, d) || d.Edit.Stage != EditStage.SymbolDialog)
        {
            return; // 그 사이 다른 명령으로 바뀌었다.
        }

        if (accepted && model.Accepted)
        {
            _ = d.Edit.ConfirmSymbol(model);
        }
        else
        {
            d.Edit.Cancel();
        }
    }

    // ---- 내 심볼 만들기(F-44, AC-309~AC-316) ----------------------------------------------

    /// <summary>편집 메뉴 "심볼 만들기…": 편집 가능하고 객체를 1개 이상 선택했을 때만 활성(AC-309). 막대 단추는 만들지 않는다(17개 유지).</summary>
    public bool IsCreateSymbolEnabled => IsEditEnabled && Drawing is { } d && d.Session.Selection.Count > 0;

    /// <summary>"새로 그려서 심볼 만들기…": 임시 작업 도면이라 읽기 전용 도면에서도 가능하다(AC-309).</summary>
    public bool IsDrawSymbolEnabled => Drawing is not null;

    public string? CreateSymbolTip => IsCreateSymbolEnabled ? null : CommonReason() ?? Strings.Get("tip.editbar.needSelection");

    [RelayCommand]
    private Task CreateSymbol() => RunSafeAsync(RunCreateSymbolAsync);

    [RelayCommand]
    private Task DrawSymbol() => RunSafeAsync(RunDrawSymbolAsync);

    /// <summary>
    /// 선택한 객체로 내 심볼 만들기. 이름·기준점·원본 교체 입력 창에서 [확인]하면 라이브러리에 저장하고(실패하면 창에서 안내, 입력 유지),
    /// 원본 교체가 켜져 있으면 도면을 한 단계로 바꾼다(저장은 되돌리지 않는다, AC-316).
    /// </summary>
    public async Task RunCreateSymbolAsync()
    {
        if (Drawing is not { } d)
        {
            return;
        }

        if (!d.IsEditAllowed)
        {
            d.NotifyEditBlocked();
            return;
        }

        var handles = d.Session.Selection.Handles.ToList();
        var (supported, excluded) = SymbolFromSelection.Count(d.Model, handles);
        if (supported == 0)
        {
            SetStatus(Strings.Get("err.symbolEmpty"));
            return;
        }

        if (supported > SymbolFromSelection.MaxShapes)
        {
            SetStatus(Strings.Get("err.SymbolTooLarge"));
            return;
        }

        var load = _symbolStore.Load();
        if (load.State == LibraryState.NewerVersion)
        {
            SetStatus(Strings.Get("err.symbolLib.newer"));
            return;
        }

        if (d.Edit.IsActive)
        {
            d.Edit.Cancel();
        }

        var names = load.Symbols.Select(s => s.UserName ?? string.Empty).ToList();
        SymbolDefinition? created = null;
        var model = new CreateSymbolViewModel(
            CreateSymbolMode.FromSelection, string.Empty, SymbolFromSelection.DefaultBase(d.Model, handles), excluded, names, SymbolLibraryContext.BuiltinNames(),
            (name, basePoint, _) =>
            {
                var built = SymbolFromSelection.Build(d.Model, handles, basePoint, name);
                if (built.Definition is not { } def)
                {
                    return built.Error == ErrorCode.SymbolTooLarge ? "err.SymbolTooLarge" : built.Error == ErrorCode.SymbolInvalidShape ? "err.symbolShape" : built.Error == ErrorCode.InvalidArgument ? "prompt.error.tooLarge" : "err.symbolEmpty";
                }

                var add = _symbolStore.Add(UserSymbolCodec.ToRecord(def, DateTime.UtcNow));
                if (!add.Ok)
                {
                    return SymbolLibraryContext.ErrorKey(add.Error);
                }

                created = def;
                return null;
            });
        var accepted = await _dialogs.ShowCreateSymbolAsync(model);
        if (!accepted || !model.Accepted || created is null)
        {
            return;
        }

        if (!model.ResultReplace || !ReferenceEquals(Drawing, d))
        {
            SetStatus(Strings.Format("status.symbolSaved", ("name", model.ResultName)));
            return;
        }

        var used = SymbolFromSelection.Build(d.Model, handles, model.ResultBase, model.ResultName).Used;
        var layer = SymbolFromSelection.ChooseLayer(d.Model, used, d.Session.CurrentLayer);
        var result = d.Session.Stack.Execute(new CreateSymbolReplaceCommand(d.Session, created, used, model.ResultBase, layer));
        if (result.IsSuccess)
        {
            d.Session.Selection.Clear();
            SetStatus(Strings.Format("status.symbolSavedReplaced", ("name", model.ResultName)));
            return;
        }

        // 라이브러리에는 이미 저장됐다(되돌리지 않음): 도면은 그대로라고 알린다.
        await _dialogs.ShowMessageAsync(new MessageDialogModel(
            Strings.Get("dlg.createSymbol.replaceFailed.title"), MessageIcon.Warning,
            [Strings.Get(result.Error == ErrorCode.LayerLocked ? "dlg.createSymbol.replaceFailed.locked" : "dlg.createSymbol.replaceFailed")],
            [new DialogButton("ok", Strings.Get("btn.ok"), true, true, "S14.Create.ReplaceFailed.Ok")], "S14.Create.ReplaceFailed"));
    }

    /// <summary>새로 그려서 심볼 만들기(메뉴): 빈 작업 도면 창. 열어 둔 도면은 바뀌지 않는다(AC-317).</summary>
    public async Task RunDrawSymbolAsync()
    {
        // 원·호 방식 기억은 작업 도면 창과 공유한다. 진행 중이던 원·호 명령은 취소해, 창에서 방식을 바꿔도 단계가 섞이지 않게 한다(D-1.15-1).
        if (Drawing is { Edit.IsDrawModeTool: true } d)
        {
            d.Edit.Cancel();
        }

        var work = new SymbolWorkViewModel(_symbolLibrary);
        await _dialogs.ShowSymbolWorkAsync(work);
        if (work.SavedId is not null)
        {
            SetStatus(Strings.Get("status.symbolCreated"));
        }
    }

    private async Task RunSafeAsync(Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (Exception ex)
        {
            _log.Error("Edit dialog failed {ExceptionType}", ex.GetType().Name);
            SetStatus(LocalizedText.Of("error.Unexpected"));
        }
    }

    /// <summary>문자 수정 모드(F-31): S-13을 선택한 문자의 현재 값으로 채워 연다. 바뀐 속성만 한 번의 실행 취소 단계로 적용한다(AC-235).</summary>
    public async Task EditTextAsync(Handle handle)
    {
        if (Drawing is not { } d || d.Model.Find(handle) is not ({ } e and (TextEntity or MTextEntity)))
        {
            return;
        }

        if (!d.IsEditAllowed)
        {
            d.NotifyEditBlocked();
            return;
        }

        if (d.Model.IsLayerLocked(e.Layer))
        {
            SetStatus(LocalizedText.Of("err.LayerLocked.text"));
            return;
        }

        var model = new AddTextViewModel(d.Model, d.Fonts, e, d.Edit.HangulAdvised);
        var accepted = await _dialogs.ShowAddTextAsync(model);
        if (!accepted || model.Change is not { } change || !ReferenceEquals(Drawing, d))
        {
            return;
        }

        if (!change.HasChanges)
        {
            SetStatus(LocalizedText.Of("status.textNoChange"));
            return;
        }

        if (!d.IsEditAllowed)
        {
            d.NotifyEditBlocked();
            return;
        }

        var result = d.Session.Stack.Execute(new EditTextCommand(
            handle, change.Content, change.Height, change.StyleName, change.ColorIndex,
            change.AngleDegrees is { } a ? TextInputRules.NormalizeAngleRad(a) : null));
        if (!result.IsSuccess)
        {
            SetStatus(LocalizedText.Of(result.Error switch
            {
                ErrorCode.NoChange => "status.textNoChange",
                ErrorCode.EmptyTarget => "err.LayerLocked.text",
                ErrorCode.TextEmpty => "err.TextEmpty",
                ErrorCode.TextTooLong => "err.TextTooLong",
                ErrorCode.InvalidHeight => "err.InvalidHeight",
                _ => "error.Unexpected",
            }));
            return;
        }

        d.Session.Selection.Set([handle]);
        SetStatus(LocalizedText.Of("status.textEdited"));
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

    // ---- 색·선종류(S-12) ------------------------------------------------------------

    /// <summary>
    /// 색·선종류를 치수에도 적용할 수 있는가(architecture 5.4.1 설정 상수, 기본 true). 사람 확인 H4-6 결과가 나쁘면 false로 바꾼다:
    /// 치수는 대상에서 빠지고 창이 <c>dlg.style.dimExcluded</c>를 보인다.
    /// </summary>
    public bool StyleSupportsDimension { get; set; } = true;

    /// <summary>색·선종류 창 열기(막대·메뉴·Ctrl+Shift+L 공통). 선택이 없거나 편집이 막혔으면 열지 않고 상태 표시줄 안내만.</summary>
    [RelayCommand]
    private async Task ShowStyleAsync()
    {
        if (Drawing is not { } d)
        {
            return;
        }

        if (!d.IsEditAllowed)
        {
            d.NotifyEditBlocked();
            return;
        }

        if (d.Session.Selection.Count == 0)
        {
            SetStatus(LocalizedText.Of("tip.editbar.needSelection"));
            return;
        }

        d.EndHand();
        d.ZoomTool.Cancel(byCommand: true);
        d.Measure.Cancel();
        d.Edit.Cancel();
        var handles = d.Session.Selection.Handles.ToList();
        var model = new StyleDialogViewModel(d.Model, handles, (color, linetype) => ExecuteStyle(d, handles, color, linetype), StyleSupportsDimension);
        try
        {
            if (!await _dialogs.ShowStyleAsync(model) || !model.Applied || model.Result is not { } result)
            {
                return;
            }

            AnnounceStyleChange(model, result);
        }
        catch (Exception ex)
        {
            _log.Error("Style dialog failed {ExceptionType}", ex.GetType().Name);
            SetStatus(LocalizedText.Of("error.Unexpected"));
        }
    }

    private StyleApplyResult ExecuteStyle(DrawingViewModel d, IReadOnlyCollection<Handle> handles, int? color, string? linetype)
    {
        if (!d.IsEditAllowed)
        {
            return new StyleApplyResult(Core.Files.ErrorCode.DocumentReadOnly, 0, 0, new Dictionary<string, int>());
        }

        var cmd = new ChangeColorLinetypeCommand(handles, color, linetype) { StyleSupportsDimension = StyleSupportsDimension };
        var result = d.Session.Stack.Execute(cmd);
        return new StyleApplyResult(result.Error, result.Handles.Count, cmd.SkippedLocked, cmd.SkippedUnsupported);
    }

    /// <summary>적용 직후 상태 표시줄: 색만 5초, 선종류를 바꿨으면 8초(AC-152 실선 안내). 제외된 객체가 있으면 이어 붙인다.</summary>
    private void AnnounceStyleChange(StyleDialogViewModel model, StyleApplyResult result)
    {
        var linetype = model.RequestedLinetype is not null;
        var key = linetype ? (model.RequestedColor is not null ? "status.styleChanged.both" : "status.styleChanged.linetype") : "status.styleChanged.color";
        // 문구 키 + 인자로 쥐어 표시 중 언어를 바꿔도 새 언어로 다시 그려진다(AC-180).
        List<LocalizedText> parts = [LocalizedText.Of(key, ("n", result.Changed))];
        if (result.SkippedLocked > 0)
        {
            parts.Add(LocalizedText.Of("status.skippedLocked", ("n", result.SkippedLocked)));
        }

        if (result.SkippedUnsupported.Count > 0)
        {
            parts.Add(LocalizedText.Of(
                "status.skippedUnsupported",
                ("n", result.SkippedUnsupported.Values.Sum()),
                ("kinds", string.Join(", ", result.SkippedUnsupported.Select(kv => kv.Key + " " + kv.Value)))));
        }

        SetStatus(LocalizedText.Concat(" ", [.. parts]), linetype ? 8 : 5);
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
            }, prefillFont, _localization);
        if (!await _dialogs.ShowSettingsAsync(model) || !model.Accepted)
        {
            return;
        }

        Settings = model.Build(Settings);
        Drafting.Load(Settings);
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
    private Task ShowHelpAsync() => ShowHelpTabAsync(0);

    [RelayCommand]
    private Task ShowShortcutsAsync() => ShowHelpTabAsync(1);

    [RelayCommand]
    private Task ShowAboutAsync() => ShowHelpTabAsync(2);

    /// <summary>사용 설명서를 기본 브라우저로 연다(F-59). 파일이 없거나 열 수 없으면 안내만 한다.</summary>
    [RelayCommand]
    private async Task ShowManualAsync()
    {
        var error = "error.manualMissing";
        if (File.Exists(_manual.File))
        {
            try
            {
                _manualOpener.Open(_manual.File);
                return;
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
            {
                _log.Warning(ex, "Manual open failed");
                error = "error.manualOpen";
            }
        }

        await _dialogs.ShowMessageAsync(new MessageDialogModel(
            Strings.Get("error.manual.title"), MessageIcon.Warning, [Strings.Get(error)],
            [new DialogButton("ok", Strings.Get("btn.ok"), true, true, "S11.ManualError.Ok")], "S11.ManualError"));
    }

    private Task ShowHelpTabAsync(int tab) => _dialogs.ShowHelpAsync(new HelpViewModel(tab) { OpenManual = () => ShowManualCommand.Execute(null) });
}
