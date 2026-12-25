using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Core.Symbols;
using IdpDrawingTool.Desktop.Services;
using Serilog;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>주 창(S-1·S-4)의 화면 상태. 열린 도면 세션의 수명(열기·닫기·교체)을 관리한다.</summary>
public sealed partial class MainWindowViewModel : ViewModelBase
{
    private readonly IDrawingFileService _files;
    private readonly ISettingsStore _settingsStore;
    private readonly IRecentFilesStore _recent;
    private readonly IDialogService _dialogs;
    private readonly IFileDialogService _fileDialogs;
    private readonly IFolderOpener _folders;
    private readonly IManualOpener _manualOpener;
    private readonly ManualLocation _manual;
    private readonly TimeProvider _time;
    private readonly AppPaths _paths;
    private readonly ILogger _log;
    private readonly DrawingOpener _opener;
    private readonly IMemoryBudget _budget;
    private readonly LocalizationService _localization;
    private readonly ISymbolLibraryStore _symbolStore;
    private readonly SymbolLibraryContext _symbolLibrary;
    private LocalizedText _status = LocalizedText.Of("status.ready");
    private CancellationTokenSource? _statusCts;
    private bool _propertyPanelUserCollapsed;
    private bool _layerPanelUserCollapsed;

    public MainWindowViewModel(
        IDrawingFileService files,
        ISettingsStore settingsStore,
        IRecentFilesStore recent,
        IDialogService dialogs,
        IFileDialogService fileDialogs,
        IFolderOpener folders,
        IManualOpener manualOpener,
        ManualLocation manual,
        TimeProvider time,
        AppPaths paths,
        ILogger log,
        StartupInfo startup,
        IMemoryBudget budget,
        LocalizationService localization,
        ISymbolLibraryStore symbolStore,
        DrawModeMemory drawModes)
    {
        _symbolStore = symbolStore;
        _budget = budget;
        _localization = localization;
        _files = files;
        _settingsStore = settingsStore;
        _recent = recent;
        _dialogs = dialogs;
        _fileDialogs = fileDialogs;
        _folders = folders;
        _manualOpener = manualOpener;
        _manual = manual;
        _time = time;
        _paths = paths;
        _log = log;
        Settings = startup.Settings;
        Drafting = new DraftingSettings(Settings);
        Drafting.Changed += OnDraftingChanged;
        _symbolLibrary = new SymbolLibraryContext(symbolStore, dialogs, () => Settings) { DrawModes = drawModes, Drafting = Drafting };
        _localization.Settings = () => Settings;
        _localization.SettingsApplied = s => Settings = s;
        _localization.SaveFailed += OnLanguageSaveFailed;
        _propertyPanelUserCollapsed = Settings.Window.PropertyPanel.IsCollapsed;
        _layerPanelUserCollapsed = Settings.Window.LayerPanel.IsCollapsed;
        _opener = new DrawingOpener(files, dialogs, recent, time, log, (doc, report) => new DrawingViewModel(doc, report, Settings, drafting: Drafting));
        _recent.Changed += (_, _) => RefreshRecent();
        RefreshRecent();
        if (startup.SettingsReset)
        {
            AddNotice(new NoticeViewModel(NoticeKind.Warning, LocalizedText.Of("notice.settingsReset"), "S1.Notice.SettingsReset"));
        }

        UpdateTitle();
    }

    public AppSettings Settings { get; private set; }

    public DrawingOpener Opener => _opener;

    public ObservableCollection<NoticeViewModel> Notices { get; } = [];

    public ObservableCollection<RecentItemViewModel> RecentFiles { get; } = [];

    /// <summary>창이 닫히기를 요청할 때(끝내기 메뉴). View가 받아 창을 닫는다.</summary>
    public event EventHandler? ExitRequested;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDrawing), nameof(IsStartScreen), nameof(IsReadOnly), nameof(EditToolTip), nameof(IsEditEnabled), nameof(CanUndo), nameof(CanRedo), nameof(IsSaveBlocked), nameof(IsDrawingDirty), nameof(IsViewVisible))]
    private DrawingViewModel? _drawing;

    [ObservableProperty]
    private string _windowTitle = string.Empty;

    /// <summary>상태 표시줄 안내. 키+인자(<see cref="LocalizedText"/>)로 쥐고 읽을 때 현재 언어로 만든다.</summary>
    public string StatusMessage => _status.ToString();

    /// <summary>화면 언어(F-40). 상단 언어 컨트롤과 S-8 항목이 같은 값을 보고 바꾼다.</summary>
    public LocalizationService Localization => _localization;

    public bool IsKorean
    {
        get => _localization.Current == AppLanguage.Ko;
        set
        {
            if (value)
            {
                SelectLanguage(AppLanguage.Ko);
            }
        }
    }

    public bool IsEnglish
    {
        get => _localization.Current == AppLanguage.En;
        set
        {
            if (value)
            {
                SelectLanguage(AppLanguage.En);
            }
        }
    }

    /// <summary>언어 선택: 즉시 적용·저장한다. 같은 언어를 다시 고르면 아무 일도 없다(AC-198).</summary>
    public void SelectLanguage(AppLanguage language) => _localization.Set(language);

    protected override void OnLanguageChangedCore()
    {
        // 값으로 저장하는 창 제목은 식이 아니라 직접 다시 만든다(SP-11). 선택 표시는 PropertyChanged("")가 다시 읽게 한다.
        UpdateTitle();
        LanguageChangedForView?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>창이 코드로 만든 문구(최근 파일 메뉴 항목 등)를 다시 만들 때 받는다.</summary>
    public event EventHandler? LanguageChangedForView;

    private void OnLanguageSaveFailed(object? sender, EventArgs e) =>
        AddNotice(new NoticeViewModel(NoticeKind.Warning, LocalizedText.Of("error.settingsSaveFailed"), "S1.Notice.SettingsSaveFailed"));

    [ObservableProperty]
    private bool _isOpening;

    public bool HasDrawing => Drawing is not null;

    /// <summary>S-4 캔버스를 보이는가(비교 작업 공간이 열려 있으면 아니다).</summary>
    public bool IsViewVisible => Drawing is not null && Compare is null;

    public bool IsStartScreen => Drawing is null && Compare is null;

    public bool HasRecent => RecentFiles.Count > 0;

    public bool IsReadOnly => Drawing?.IsReadOnly ?? false;

    public bool IsPropertyPanelVisible => IsViewVisible && !_propertyPanelUserCollapsed && !PropertyPanelAutoCollapsed;

    public bool IsLayerPanelVisible => IsViewVisible && !_layerPanelUserCollapsed;

    /// <summary>창 폭 1280 미만이면 속성 패널을 자동으로 접는다(저장하지 않음, ui-guide 9절).</summary>
    public bool PropertyPanelAutoCollapsed { get; private set; }

    public Background Background => Settings.Background;

    public IReadOnlyList<WorkArea> NoScreens { get; } = [];

    // ---- 설정·창 배치 ---------------------------------------------------------------

    public AppSettings SanitizeForScreens(IReadOnlyList<WorkArea> screens)
    {
        Settings = AppSettingsValidator.Sanitize(Settings, screens);
        _propertyPanelUserCollapsed = Settings.Window.PropertyPanel.IsCollapsed;
        _layerPanelUserCollapsed = Settings.Window.LayerPanel.IsCollapsed;
        return Settings;
    }

    public void SetWindowWidth(double width)
    {
        var auto = width < 1280;
        if (auto != PropertyPanelAutoCollapsed)
        {
            PropertyPanelAutoCollapsed = auto;
            OnPropertyChanged(nameof(IsPropertyPanelVisible));
        }
    }

    /// <summary>앱 종료 때 창·패널 배치를 저장한다(실패해도 종료를 막지 않고 경고 로그만).</summary>
    public void SaveWindowLayout(WindowBounds? normalBounds, bool maximized, double layerWidth, double propertyWidth)
    {
        var w = Settings.Window;
        Settings = Settings with
        {
            Window = w with
            {
                Bounds = normalBounds ?? w.Bounds,
                IsMaximized = maximized,
                LayerPanel = new PanelState(layerWidth > 0 ? layerWidth : w.LayerPanel.Width, _layerPanelUserCollapsed),
                PropertyPanel = new PanelState(propertyWidth > 0 ? propertyWidth : w.PropertyPanel.Width, _propertyPanelUserCollapsed),
            },
        };
        TrySaveSettings(silent: true);
    }

    private bool TrySaveSettings(bool silent)
    {
        try
        {
            _settingsStore.Save(Settings);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Warning("Settings save failed {ErrorType}", ex.GetType().Name);
            if (!silent)
            {
                _ = _dialogs.ShowMessageAsync(new MessageDialogModel(
                    Strings.Get("error.settingsSaveFailed.title"), MessageIcon.Error, [Strings.Get("error.settingsSaveFailed")],
                    [new DialogButton("ok", Strings.Get("btn.ok"), true, true, "S3.Error.Ok")], "S3.Error.SettingsSaveFailed", ShowLogHint: true, ShowLogFolderButton: true));
            }

            return false;
        }
    }

    // ---- 열기 -----------------------------------------------------------------------

    [RelayCommand]
    private async Task OpenAsync()
    {
        if (await _fileDialogs.PickDrawingAsync() is { } path)
        {
            await OpenPathAsync(path);
        }
    }

    [RelayCommand]
    private Task OpenRecentAsync(RecentItemViewModel? item) => item is null ? Task.CompletedTask : OpenPathAsync(item.Path, fromRecent: true);

    public async Task OpenPathAsync(string path, bool fromRecent = false)
    {
        if (IsOpening || Drawing is { IsSaving: true })
        {
            return;
        }

        if (!await ConfirmDiscardAsync(Drawing))
        {
            return;
        }

        IsOpening = true;
        try
        {
            var outcome = await _opener.OpenAsync(path, fromRecent);
            switch (outcome.Status)
            {
                case OpenStatus.Opened:
                    ShowDrawing(outcome.Drawing!, outcome.Report!);
                    break;
                case OpenStatus.Cancelled:
                    SetStatus(LocalizedText.Of("status.Cancelled.open"));
                    break;
            }
        }
        finally
        {
            IsOpening = false;
        }
    }

    private void ShowDrawing(DrawingViewModel drawing, LoadReport report)
    {
        Notices.Clear();
        if (Drawing is { } old)
        {
            DetachDrawing(old);
        }

        AttachDrawing(drawing);
        Drawing = drawing;
        UpdateTitle();
        OnPropertyChanged(nameof(IsPropertyPanelVisible));
        OnPropertyChanged(nameof(IsLayerPanelVisible));
        SetStatus(LocalizedText.Of("status.ready"));
        AddOpenNotices(drawing, report);
    }

    private void OnDrawingStatus(object? sender, LocalizedText message) => SetStatus(message);

    private void AddOpenNotices(DrawingViewModel drawing, LoadReport report)
    {
        if (report.ReadOnlyReason is { } reason)
        {
            // 읽기 전용 알림 띠는 그 도면을 연 직후 한 번만 띄운다(AC-111).
            AddNotice(new NoticeViewModel(
                NoticeKind.Warning, ErrorPresenter.ReadOnlyNoticeText(reason), "S4.Notice.ReadOnly", LocalizedText.Of("btn.details"), () => _ = ShowReadOnlyReasonAsync()));
        }

        var skipped = report.SkippedEntities.Where(kv => kv.Value > 0).OrderByDescending(kv => kv.Value).ToList();
        if (skipped.Count > 0)
        {
            var total = skipped.Sum(kv => kv.Value);
            var kinds = string.Join(", ", skipped.Select(kv => kv.Key + " " + Strings.Count(kv.Value)));
            AddNotice(new NoticeViewModel(
                NoticeKind.Info, LocalizedText.Of("notice.skippedEntities", ("n", Strings.Count(total)), ("kinds", kinds)), "S4.Notice.Skipped",
                LocalizedText.Of("btn.details"), () => _ = ShowSkippedDetailsAsync(skipped)));
        }

        if (report.ExternalReferences.Count > 0)
        {
            LocalizedText names = string.Join(", ", report.ExternalReferences.Take(2));
            if (report.ExternalReferences.Count > 2)
            {
                names = LocalizedText.Of("notice.xref.more", ("names", names), ("k", report.ExternalReferences.Count - 2));
            }

            AddNotice(new NoticeViewModel(
                NoticeKind.Info, LocalizedText.Of("notice.xref", ("n", report.ExternalReferences.Count), ("names", names)), "S4.Notice.Xref"));
        }

        var fallback = drawing.FontReport().Count(r => r.Resolved.Source == Rendering.FontSource.Default);
        if (fallback > 0)
        {
            AddNotice(new NoticeViewModel(
                NoticeKind.Warning, LocalizedText.Of("notice.fontFallback", ("n", fallback)), "S4.Notice.FontFallback",
                LocalizedText.Of("btn.fontReport"), () => _ = ShowFontReportAsync()));
        }
    }

    // ---- 최근 파일 ------------------------------------------------------------------

    private void RefreshRecent()
    {
        RecentFiles.Clear();
        foreach (var e in _recent.Items)
        {
            RecentFiles.Add(new RecentItemViewModel(e.Path, e.OpenedAt));
        }

        OnPropertyChanged(nameof(HasRecent));
    }

    [RelayCommand]
    private void RemoveRecent(RecentItemViewModel? item)
    {
        if (item is not null)
        {
            _recent.Remove(item.Path);
        }
    }

    [RelayCommand]
    private async Task ClearRecentAsync()
    {
        var answer = await _dialogs.ShowMessageAsync(new MessageDialogModel(
            Strings.Get("confirm.clearRecent.title"), MessageIcon.Warning, [Strings.Get("confirm.clearRecent")],
            [
                new DialogButton("clear", Strings.Get("btn.clearRecentConfirm"), AutomationId: "S1.ClearRecent.Confirm"),
                new DialogButton("cancel", Strings.Get("btn.cancel"), true, true, "S1.ClearRecent.Cancel"),
            ],
            "S1.ClearRecent.Dialog"));
        if (answer == "clear")
        {
            _recent.Clear();
        }
    }

    // ---- 끌어다 놓기 ----------------------------------------------------------------

    /// <summary>끌어다 놓은 경로 처리(AC-2): DWG가 아니면 무시하고 알림, 여러 개면 첫 DWG만 열고 알림.</summary>
    public async Task HandleDropAsync(IReadOnlyList<string> paths)
    {
        var dwg = paths.Where(p => string.Equals(Path.GetExtension(p), ".dwg", StringComparison.OrdinalIgnoreCase)).ToList();
        if (dwg.Count == 0)
        {
            AddNotice(new NoticeViewModel(NoticeKind.Info, LocalizedText.Of("notice.nonDwgDrop"), "S1.Notice.NonDwg"));
            return;
        }

        await OpenPathAsync(dwg[0]);

        // 새 도면을 열면 이전 알림이 지워지므로, 안내는 열기가 끝난 뒤에 붙인다.
        if (paths.Count > 1)
        {
            AddNotice(new NoticeViewModel(NoticeKind.Info, LocalizedText.Of("notice.multiDrop"), "S1.Notice.MultiDrop"));
        }
    }

    // ---- 도면 닫기·보기 명령 ---------------------------------------------------------

    [RelayCommand]
    private async Task CloseDrawingAsync()
    {
        if (Compare is not null)
        {
            await CloseCompareAsync();
            return;
        }

        if (Drawing is null or { IsSaving: true })
        {
            return;
        }

        // 읽기 전용 도면은 IsDirty=false라 저장 확인이 없다(AC-113). 저장 불가 도면은 (f).
        if (!await ConfirmDiscardAsync(Drawing))
        {
            return;
        }

        DiscardDrawing();
    }

    /// <summary>확인 없이 도면을 닫고 시작 화면으로(확인은 호출자 몫).</summary>
    private void DiscardDrawing()
    {
        if (Drawing is { } d)
        {
            DetachDrawing(d);
        }

        Drawing = null;
        Notices.Clear();
        UpdateTitle();
        OnPropertyChanged(nameof(IsPropertyPanelVisible));
        OnPropertyChanged(nameof(IsLayerPanelVisible));
    }

    [RelayCommand]
    private void Exit() => ExitRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void ZoomExtents()
    {
        if (Compare is { } c)
        {
            c.ZoomExtents();
        }
        else
        {
            Drawing?.ZoomExtents();
        }
    }

    [RelayCommand]
    private void ZoomIn() => Zoom(1.2);

    [RelayCommand]
    private void ZoomOut() => Zoom(1 / 1.2);

    private void Zoom(double factor)
    {
        if (Compare is { } c)
        {
            _ = c.Synced.A.ZoomCenter(factor);
            return;
        }

        if (Drawing is { } d)
        {
            var o = d.Viewport.ZoomCenter(factor);
            if (o == Rendering.ZoomOutcome.LimitIn)
            {
                SetStatus(LocalizedText.Of("status.zoomLimitIn"));
            }
            else if (o == Rendering.ZoomOutcome.LimitOut)
            {
                SetStatus(LocalizedText.Of("status.zoomLimitOut"));
            }
        }
    }

    /// <summary>배경 검정/흰색 전환: 즉시 반영하고 설정에 바로 저장한다(AC-47).</summary>
    [RelayCommand]
    private void ToggleBackground()
    {
        var next = Settings.Background == Background.Black ? Background.White : Background.Black;
        Settings = Settings with { Background = next };
        if (Drawing is { } d)
        {
            d.Background = next;
        }

        Compare?.SetBackground(next);
        OnPropertyChanged(nameof(Background));
        TrySaveSettings(silent: false);
    }

    /// <summary>직교·스냅 설정(상태 표시줄·메뉴·F3·F8 공용).</summary>
    public DraftingSettings Drafting { get; }

    [RelayCommand]
    private void ToggleSnap()
    {
        if (Drawing is not null)
        {
            Drafting.SnapEnabled = !Drafting.SnapEnabled;
            SetStatus(LocalizedText.Of(Drafting.SnapEnabled ? "status.snapOn" : "status.snapOff"));
        }
    }

    [RelayCommand]
    private void ToggleOrtho()
    {
        if (Drawing is not null)
        {
            Drafting.Ortho = !Drafting.Ortho;
            SetStatus(LocalizedText.Of(Drafting.Ortho ? "status.orthoOn" : "status.orthoOff"));
        }
    }

    /// <summary>바뀌면 즉시 저장한다(architecture 5.18.4). 저장 실패는 로그만.</summary>
    private void OnDraftingChanged(object? sender, EventArgs e)
    {
        Settings = Drafting.ApplyTo(Settings);
        Drawing?.OnDraftingChanged();
        TrySaveSettings(silent: true);
    }

    [RelayCommand]
    private void StartMeasure(string? mode)
    {
        if (Drawing is { } d && Enum.TryParse<MeasureMode>(mode, out var m))
        {
            d.EndHand();
            d.Edit.EndRepeatTool();
            d.Measure.Start(m);
        }
    }

    [RelayCommand]
    private void ToggleLayerPanel()
    {
        _layerPanelUserCollapsed = !_layerPanelUserCollapsed;
        OnPropertyChanged(nameof(IsLayerPanelVisible));
    }

    [RelayCommand]
    private void TogglePropertyPanel()
    {
        _propertyPanelUserCollapsed = !_propertyPanelUserCollapsed;
        OnPropertyChanged(nameof(IsPropertyPanelVisible));
    }

    [RelayCommand]
    private void CopyMeasure() => MeasureCopyRequested?.Invoke(this, string.Join(Environment.NewLine, Drawing?.Measure.Results.Select(r => r.Name + " " + r.Value) ?? []));

    public event EventHandler<string>? MeasureCopyRequested;

    [RelayCommand]
    private void SelectAll() => Drawing?.SelectAll();

    [RelayCommand]
    private void Escape()
    {
        if (Compare is { } c)
        {
            _ = c.Escape();
            return;
        }

        Drawing?.Escape();
    }

    [RelayCommand]
    private void ShowAllLayers() => Drawing?.ShowAllLayers();

    [RelayCommand]
    private void OpenLogFolder() => _folders.Open(_paths.LogDirectory);

    // ---- 대화상자 -------------------------------------------------------------------

    [RelayCommand]
    private async Task ShowReadOnlyReasonAsync()
    {
        if (Drawing?.Session.ReadOnlyReason is { } reason)
        {
            await _dialogs.ShowMessageAsync(ErrorPresenter.ReadOnlyReason(reason));
        }
    }

    [RelayCommand]
    private async Task ShowFontReportAsync()
    {
        if (Drawing is { } d)
        {
            await _dialogs.ShowFontReportAsync(new FontReportDialogModel(d.FileName, d.FontReport()));
        }
    }

    private async Task ShowSkippedDetailsAsync(IReadOnlyList<KeyValuePair<string, int>> skipped) =>
        await _dialogs.ShowMessageAsync(new MessageDialogModel(
            Strings.Get("dialog.notice.details.title"), MessageIcon.Info,
            [.. skipped.Select(kv => Strings.Format("dialog.notice.skipped.row", ("kind", kv.Key), ("n", Strings.Count(kv.Value))))],
            [new DialogButton("ok", Strings.Get("btn.ok"), true, true, "S3.Details.Ok")], "S3.Details"));

    // ---- 알림·상태 ------------------------------------------------------------------

    public void AddNotice(NoticeViewModel notice)
    {
        notice.OnClose = n => Notices.Remove(n);
        Notices.Add(notice);
    }

    /// <summary>상태 표시줄 일시 메시지: 5초 뒤 기본 상태로(ui-guide S-3 d).</summary>
    public void SetStatus(string message, int seconds = 5) => SetStatus(LocalizedText.Literal(message), seconds);

    public void SetStatus(LocalizedText message, int seconds = 5)
    {
        SetStatusValue(message);
        _statusCts?.Cancel();
        _statusCts = new CancellationTokenSource();
        var token = _statusCts.Token;
        _ = Task.Delay(TimeSpan.FromSeconds(seconds), _time, token).ContinueWith(
            t =>
            {
                if (!t.IsCanceled)
                {
                    Avalonia.Threading.Dispatcher.UIThread.Post(() => SetStatusValue(StatusAfterTransient()));
                }
            },
            TaskScheduler.Default);
    }

    private void SetStatusValue(LocalizedText message)
    {
        _status = message;
        OnPropertyChanged(nameof(StatusMessage));
    }

    private void UpdateTitle()
    {
        var app = Strings.Get("app.name");
        WindowTitle = Drawing is null
            ? app
            : (Drawing.IsDirty ? "*" : string.Empty) + Drawing.FileName
              + (Drawing.IsReadOnly ? " " + Strings.Get("title.readOnlySuffix") : string.Empty)
              + (Drawing.IsSaveBlocked ? " " + Strings.Get("title.saveBlockedSuffix") : string.Empty) + " — " + app;
    }

    partial void OnDrawingChanged(DrawingViewModel? value)
    {
        UpdateTitle();
        NotifyEditBar();
    }
}

/// <summary>시작할 때 읽은 설정과 손상 여부(알림 띠 notice.settingsReset).</summary>
public sealed record StartupInfo(AppSettings Settings, bool SettingsReset);
