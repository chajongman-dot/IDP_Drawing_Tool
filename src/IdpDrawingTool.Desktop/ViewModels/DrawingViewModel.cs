using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Core.Snapping;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.Tools;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>
/// 열린 도면 하나의 화면 상태(S-4): 표시 목록, 뷰포트, 레이어·속성·측정, 선택 입력 처리.
/// 도면 세션(<see cref="EditSession"/>)의 수명은 이 객체가 아니라 <see cref="MainWindowViewModel"/>이 맡는다.
/// 읽기 전용 판정은 <see cref="IsReadOnly"/> 한 곳이다(<c>EditSession.IsReadOnly</c>).
/// </summary>
public sealed partial class DrawingViewModel : ViewModelBase
{
    private (SceneIndex Index, HitTester Hit, SnapService Snap)? _scene;
    private readonly FontResolver _fonts;
    private readonly SkiaTextMetrics _metrics;
    private bool _needsInitialFit = true;

    public DrawingViewModel(DrawingDocument document, LoadReport report, AppSettings settings, Func<string, bool>? isFontInstalled = null, DraftingSettings? drafting = null)
    {
        Drafting = drafting ?? new DraftingSettings(settings);
        Document = document;
        Report = report;
        _fonts = new FontResolver(settings, isFontInstalled);
        _metrics = new SkiaTextMetrics(document.Model, _fonts);
        Visibility = new ViewVisibility();
        Viewport = new Viewport();
        Background = settings.Background;
        Display = DisplayListBuilder.Build(Model, _fonts, _metrics);
        Properties = new PropertyPanelViewModel(Model);
        Measure = new MeasureViewModel(Model);
        Edit = new EditController(this);
        ZoomTool = new ZoomWindowTool(() => true, () => Edit.IsActive && !Edit.IsRepeatTool, Viewport);
        ZoomTool.Message += (_, m) => ZoomMessageRequested?.Invoke(this, m);
        ZoomTool.Changed += (_, _) =>
        {
            OnPropertyChanged(nameof(IsZoomWindowActive));
            OnPropertyChanged(nameof(Prompt));
            OverlayInvalidated?.Invoke(this, EventArgs.Empty);
        };
        Layers = new ObservableCollection<LayerItemViewModel>(
            Model.Layers.Values.OrderBy(l => l.Name, NaturalComparer.Instance).Select(l => new LayerItemViewModel(l, Visibility)));
        LayerFilter = new LayerFilterViewModel(Layers, Visibility, RequestStatus);
        UpdateCurrentLayer();

        Session.Selection.Changed += (_, _) =>
        {
            Properties.Refresh(Session.Selection.Handles);
            OnPropertyChanged(nameof(SelectionText));
            OverlayInvalidated?.Invoke(this, EventArgs.Empty);
        };
        Visibility.Changed += (_, _) =>
        {
            foreach (var l in Layers)
            {
                l.RefreshShown();
            }

            OnPropertyChanged(nameof(CanvasMessageKey));
            OnPropertyChanged(nameof(CanvasMessage));
            OnPropertyChanged(nameof(AllLayersHidden));
            StaticInvalidated?.Invoke(this, EventArgs.Empty);
        };
        Session.Stack.Changed += (_, _) =>
        {
            RebuildDisplay();
            PruneSelection();
            Properties.Refresh(Session.Selection.Handles);
            OnPropertyChanged(nameof(IsDirty));
            OnPropertyChanged(nameof(CanUndo));
            OnPropertyChanged(nameof(CanRedo));
            Dirtied?.Invoke(this, EventArgs.Empty);
        };
        Edit.Changed += (_, _) =>
        {
            OnPropertyChanged(nameof(Prompt));
            OnPropertyChanged(nameof(CanUndo)); // 진행 중 점 되돌리기 가능 여부(AC-397)
            OnPropertyChanged(nameof(CanRedo));
            OverlayInvalidated?.Invoke(this, EventArgs.Empty);
        };
        Measure.Changed += (_, _) =>
        {
            OnPropertyChanged(nameof(Prompt));
            OverlayInvalidated?.Invoke(this, EventArgs.Empty);
        };
        Viewport.Changed += (_, _) =>
        {
            OnPropertyChanged(nameof(ScaleText));
            StaticInvalidated?.Invoke(this, EventArgs.Empty);
            OverlayInvalidated?.Invoke(this, EventArgs.Empty);
        };
    }

    /// <summary>편집·저장으로 변경 표시(*)가 바뀔 수 있을 때.</summary>
    public event EventHandler? Dirtied;

    public event EventHandler? StaticInvalidated;

    public event EventHandler? OverlayInvalidated;

    /// <summary>상태 표시줄 일시 메시지 요청(문구 사전 키가 아니라 완성된 문구).</summary>
    public event EventHandler<LocalizedText>? StatusRequested;

    public DrawingDocument Document { get; }

    public LoadReport Report { get; }

    /// <summary>내 심볼 라이브러리 접점(F-44). 심볼 창이 목록·이름 바꾸기·삭제에 쓴다. 없으면 내장 심볼만.</summary>
    public SymbolLibraryContext? Library { get; set; }

    /// <summary>심볼 삽입 도구를 쓸 수 있는가. 새로 그려서 만들기 작업 도면은 false(심볼 안 심볼 방지, architecture 5.14.6).</summary>
    public bool AllowSymbols { get; init; } = true;

    /// <summary>원·호 지정 방식 기억(F-50·F-51). 주 창·작업 도면이 공유한다.</summary>
    public DrawModeMemory DrawModes { get; set; } = DrawModeMemory.Shared;

    public DrawingModel Model => Document.Model;

    public EditSession Session => Document.Edit;

    public ViewVisibility Visibility { get; }

    public Viewport Viewport { get; }

    public PropertyPanelViewModel Properties { get; }

    public MeasureViewModel Measure { get; }

    public EditController Edit { get; }

    /// <summary>구역 확대 도구(보기 기능이라 편집 명령·실행 취소와 무관, architecture 5.7.1).</summary>
    public ZoomWindowTool ZoomTool { get; }

    public bool IsZoomWindowActive => ZoomTool.IsActive;

    /// <summary>구역 확대 일시 메시지(길이 초 포함). 호스트가 상태 표시줄에 보인다.</summary>
    public event EventHandler<ZoomMessage>? ZoomMessageRequested;

    /// <summary>
    /// 구역 확대 시작(막대 단추·메뉴·Z 키 공통 진입점). 읽기 전용·저장 중에도 시작한다(<see cref="IsEditAllowed"/> 비적용).
    /// 편집 명령 진행 중이면 반응 없이 안내만, 측정 중이면 측정을 취소하고 시작한다.
    /// </summary>
    public bool StartZoomWindow()
    {
        if (IsDragMoving)
        {
            return false; // 끌기 중에는 Esc만 받는다.
        }

        EndHand();
        Edit.EndRepeatTool(); // 그리기 도구 중 구역 확대 = 도구 바꾸기(AC-429). 그 밖의 편집 명령 중에는 시작하지 않는다(AC-169).
        if (ZoomTool.CanStart)
        {
            Measure.Cancel();
        }

        return ZoomTool.Start();
    }

    public ObservableCollection<LayerItemViewModel> Layers { get; }

    /// <summary>레이어 패널의 이름 검색·일괄 켜기/끄기·고른 레이어만 남기기(F-47). 도면을 열 때마다 새로 만들어져 초기화된다(AC-382).</summary>
    public LayerFilterViewModel LayerFilter { get; }

    public FontResolver Fonts => _fonts;

    /// <summary>직교·스냅 설정(주 창과 공유).</summary>
    public DraftingSettings Drafting { get; }

    public SnapModes SnapModes => Drafting.Modes;

    public bool IsSnapOn => Drafting.SnapEnabled;

    [ObservableProperty]
    private DisplayList _display = DisplayList.Empty;

    [ObservableProperty]
    private Background _background;

    [ObservableProperty]
    private Point2? _cursorWorld;

    [ObservableProperty]
    private SnapResult? _hoverSnap;

    /// <summary>읽기 전용 판정의 유일한 출처(AC-110~AC-112). UI는 따로 판단하지 않는다.</summary>
    public bool IsReadOnly => Session.IsReadOnly;

    /// <summary>세션 오염(<c>ErrorCode.SessionCorrupted</c>)으로 저장할 수 없는 상태. 읽기 전용과 같은 비활성 규칙을 쓴다(ui-guide S-7 e).</summary>
    [ObservableProperty]
    private bool _isSaveBlocked;

    /// <summary>편집 입력(도구·단축키·두 번 클릭)을 받아들이는가: 읽기 전용도 저장 불가도 아님.</summary>
    public bool IsEditAllowed => !IsReadOnly && !IsSaveBlocked && !IsSaving;

    /// <summary>
    /// 파일을 쓰는 동안 true. 도면 모델·Undo·선택은 이 동안 바꾸지 않는다(편집·Undo·Redo·선택 변경 입력 무시, architecture 5.3).
    /// 저장 결과 반영(핸들 대응·변경 표시)은 UI 스레드에서 이 값이 false 가 되기 전에 끝난다.
    /// </summary>
    [ObservableProperty]
    private bool _isSaving;

    public bool IsDirty => Session.IsDirty;

    public bool CanUndo => IsEditAllowed && (Edit.HasPendingPoints || Session.Stack.CanUndo);

    public bool CanRedo => IsEditAllowed && !Edit.HasPendingPoints && Session.Stack.CanRedo;

    /// <summary>"(다른 이름으로) 저장 형식 창에서 이 세션에 이미 .bak을 만든 경로"(안내 줄 숨김용).</summary>
    public HashSet<string> BackedUpPaths { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>손실 경고에서 "그래도 저장"을 고른 읽지 못한 정보 건수(같은 세션에서 건수가 늘지 않으면 다시 묻지 않는다).</summary>
    public int LossAcceptedCount { get; set; } = -1;

    /// <summary>세션 오염 안내를 이미 한 번 보였는가(반복 모달 방지).</summary>
    public bool SessionCorruptedShown { get; set; }

    /// <summary>캐시(표시 목록·공간 인덱스)를 해제했다가 다시 만드는 중(캔버스 "표시 준비 중…").</summary>
    [ObservableProperty]
    private bool _isPreparing;

    private (SceneIndex Index, HitTester Hit, SnapService Snap) Scene
    {
        get
        {
            if (_scene is not { } s)
            {
                var index = new SceneIndex(Document.Model, _metrics);
                _scene = s = (index, new HitTester(index), new SnapService(index));
            }

            return s;
        }
    }

    private HitTester Hits => Scene.Hit;

    private SnapService Snapper => Scene.Snap;

    public bool CachesReleased => _scene is null && Display.ItemCount == 0 && Model.ModelSpace.Count > 0;

    partial void OnIsSavingChanged(bool value)
    {
        OnPropertyChanged(nameof(IsEditAllowed));
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
    }

    partial void OnIsSaveBlockedChanged(bool value)
    {
        OnPropertyChanged(nameof(IsEditAllowed));
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
    }

    /// <summary>편집 입력이 막힌 상태에서 시도했을 때 상태 표시줄 메시지(읽기 전용 / 저장 불가).</summary>
    public void NotifyEditBlocked() =>
        RequestStatus(LocalizedText.Of(IsReadOnly ? "status.readOnlyBlocked" : IsSaving ? "status.saving" : "status.corruptedSaveBlocked"));

    public string FormatPoint(Point2 p) => Measure_Format(p.X) + ", " + Measure_Format(p.Y);

    /// <summary>도면 소수 자릿수로 쓴 숫자(각도·반지름 안내).</summary>
    public string FormatNumber(double v) => Measure_Format(v);

    public string FileName => Path.GetFileName(Document.Source.FullPath);

    public bool NeedsInitialFit
    {
        get => _needsInitialFit;
        set => _needsInitialFit = value;
    }

    public string Prompt => DragPrompt ?? (_isHandMode ? Strings.Get("prompt.hand") : Edit.IsActive ? Edit.PromptText : Strings.Get(ZoomTool.PromptKey ?? Measure.PromptKey));

    public string SelectionText => Strings.Format("status.selectionCount", ("n", Session.Selection.Count));

    public string DecimalsText => Strings.Format("status.decimals", ("n", Model.Header.Units.Decimals));

    public string VersionText => Strings.Get("version." + Document.Source.Version);

    public string BackgroundText => Strings.Get("status.background." + Background);

    public string ScaleText => Strings.Format("status.scale", ("value", Viewport.PixelsPerUnit.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)));

    public string CursorText => CursorWorld is { } p
        ? Strings.Format("status.cursor", ("x", Measure_Format(p.X)), ("y", Measure_Format(p.Y)))
        : Strings.Get("status.cursorNone");

    public string SnapText => Drafting.SnapText;

    /// <summary>캔버스 가운데 안내 문구 키. 표시할 객체가 없거나 모든 레이어를 껐을 때(ui-guide S-4 상태).</summary>
    public string? CanvasMessageKey
    {
        get
        {
            if (IsPreparing)
            {
                return "canvas.preparing";
            }

            if (Display.ItemCount == 0)
            {
                return "canvas.empty";
            }

            var filter = VisibilityFilter.ForDisplay(Model, Visibility);
            return Display.Items.Any(i => filter.IsLayerVisible(i.Layer)) ? null : "canvas.allLayersHidden";
        }
    }

    public bool AllLayersHidden => CanvasMessageKey == "canvas.allLayersHidden";

    public string? CanvasMessage => CanvasMessageKey is { } k ? Strings.Get(k) : null;

    private string Measure_Format(double v) => Core.Geometry.Measure.Format(v, Model.Header.Units);

    partial void OnCursorWorldChanged(Point2? value) => OnPropertyChanged(nameof(CursorText));

    partial void OnBackgroundChanged(Background value)
    {
        OnPropertyChanged(nameof(BackgroundText));
        StaticInvalidated?.Invoke(this, EventArgs.Empty);
        OverlayInvalidated?.Invoke(this, EventArgs.Empty);
    }

    partial void OnDisplayChanged(DisplayList value) => OnPropertyChanged(nameof(CanvasMessageKey));

    partial void OnIsPreparingChanged(bool value)
    {
        OnPropertyChanged(nameof(CanvasMessageKey));
        OnPropertyChanged(nameof(CanvasMessage));
    }

    public VisibilityFilter DisplayFilter() => VisibilityFilter.ForDisplay(Model, Visibility);

    public void RebuildDisplay()
    {
        Display = DisplayListBuilder.Build(Model, _fonts, _metrics);
        OnPropertyChanged(nameof(CanvasMessage));
        StaticInvalidated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>객체 하나의 표시 목록(문자 추가 미리보기). 모델에 넣지 않는다.</summary>
    /// <summary>대칭의 문자 상자 계산에 쓰는 글자 폭 계산기.</summary>
    public ITextMetrics TextMetrics => _metrics;

    public DisplayList BuildPreviewDisplay(Entity entity) => DisplayListBuilder.BuildSingle(Model, _fonts, _metrics, entity);

    public void ZoomExtents() => Viewport.ZoomExtents(Display.Extents);

    public void ShowAllLayers() => Visibility.ShowAll();

    public void SetSnapEnabled(bool enabled)
    {
        Drafting.SnapEnabled = enabled;
        OnDraftingChanged();
    }

    /// <summary>직교·스냅 설정이 바뀌었다: 명령·찍은 점·입력 글자는 두고 후보와 미리보기만 다시 만든다(AC-435·443).</summary>
    public void OnDraftingChanged()
    {
        HoverSnap = null;
        OnPropertyChanged(nameof(SnapText));
        OnPropertyChanged(nameof(IsSnapOn));
        RefreshCursor();
        OverlayInvalidated?.Invoke(this, EventArgs.Empty);
    }

    public void SetCurrentLayerMarker() => UpdateCurrentLayer();

    private void UpdateCurrentLayer()
    {
        foreach (var l in Layers)
        {
            l.IsCurrent = string.Equals(l.Name, Session.CurrentLayer, StringComparison.OrdinalIgnoreCase);
        }
    }

    // ---- 입력 처리 (캔버스가 부른다) -------------------------------------------------

    /// <summary>커서 이동. 점을 기다리는 측정 중이면 스냅 후보를 갱신한다(AC-87).</summary>
    public void UpdateCursor(Point2? world)
    {
        CursorWorld = world;
        SnapResult? snap = null;
        PointerTarget = null;
        if (world is { } w)
        {
            LastPointerWorld = w;
            PointerTarget = Resolve(w, EffectiveOrtho, out snap);
        }

        Edit.Cursor = PointerTarget;

        if (snap != HoverSnap)
        {
            HoverSnap = snap;
        }

        OverlayInvalidated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>왼쪽 클릭. 측정 중이면 점·객체 지정, 아니면 선택(5 DIP, AC-23).</summary>
    public void Click(Point2 world, bool shift)
    {
        if (IsSaving)
        {
            return; // 저장 중에는 선택도 바꾸지 않는다.
        }

        var tol = Viewport.ToWorldLength(5);
        if (Edit.NeedsPoint)
        {
            Edit.SubmitPoint(Resolve(world, EffectiveOrtho, out _));
            return;
        }

        if (Measure.NeedsPoint)
        {
            Measure.AddPoint(Resolve(world, EffectiveOrtho, out _));
            return;
        }

        if (Measure.IsActive)
        {
            var picked = Hits.Pick(world, tol, VisibilityFilter.ForSelection(Model, Visibility));
            Measure.PickEntity(picked is { } h ? Model.Find(h) : null);
            return;
        }

        var handle = Hits.Pick(world, tol, VisibilityFilter.ForSelection(Model, Visibility));
        if (handle is null)
        {
            if (Hits.Pick(world, tol, DisplayFilter()) is { } locked && Model.Find(locked) is { } e && Model.IsLayerLocked(e.Layer))
            {
                StatusRequested?.Invoke(this, LocalizedText.Of("status.lockedPick"));
            }

            return;
        }

        if (shift)
        {
            Session.Selection.Remove(handle.Value);
        }
        else
        {
            Session.Selection.Add(handle.Value);
        }
    }

    /// <summary>
    /// 다듬기 도구의 클릭 대상(5 DIP). 잠긴 레이어 객체는 고르지 않고, 거기에 잠긴 객체만 있으면 <paramref name="locked"/>가 참이다.
    /// </summary>
    internal Handle? PickObject(Point2 world, out bool locked)
    {
        locked = false;
        var tol = Viewport.ToWorldLength(5);
        var handle = Hits.Pick(world, tol, VisibilityFilter.ForSelection(Model, Visibility));
        if (handle is null && Hits.Pick(world, tol, DisplayFilter()) is { } other && Model.Find(other) is { } e)
        {
            locked = Model.IsLayerLocked(e.Layer);
        }

        return handle;
    }

    /// <summary>자르기·연장의 경계: 보이는 선·원·호·폴리선(잠긴 레이어 포함, AC-473).</summary>
    internal IReadOnlyList<Curve2> Boundaries(Extents2 area, Handle exclude) => Hits.Boundaries(area, DisplayFilter(), exclude);

    internal Extents2? DrawingBounds => Hits.DrawingBounds;

    /// <summary>끌기로 만든 사각형 선택: 왼→오른 = 창, 오른→왼 = 교차(AC-24, AC-25).</summary>
    public void SelectRectangle(Point2 from, Point2 to, bool shift)
    {
        if (IsSaving)
        {
            return;
        }

        var crossing = to.X < from.X;
        var handles = Hits.Window(new Extents2(from, to).Normalize(), crossing, VisibilityFilter.ForSelection(Model, Visibility));
        foreach (var h in handles)
        {
            if (shift)
            {
                Session.Selection.Remove(h);
            }
            else
            {
                Session.Selection.Add(h);
            }
        }
    }

    public void SelectAll()
    {
        if (IsSaving)
        {
            return;
        }

        if (Display.Extents is not { } ext)
        {
            return;
        }

        Session.Selection.Set(Session.Selection.Handles.Concat(Hits.Window(ext.Inflate(1), true, VisibilityFilter.ForSelection(Model, Visibility))));
    }

    /// <summary>Esc: 측정 중이면 측정 취소, 아니면 선택 해제(AC-26).</summary>
    public void Escape()
    {
        if (IsDragMoving)
        {
            CancelDragMove(); // 끌기 이동 중 Esc는 끌기만 취소한다(선택 유지, AC-248).
            return;
        }

        if (_isHandMode)
        {
            EndHand(); // 손 도구 중 Esc는 손 도구만 끈다(선택 유지, AC-263 (a)).
            return;
        }

        if (ZoomTool.IsActive)
        {
            ZoomTool.Cancel(); // 구역 확대 중 Esc는 구역 확대만 취소한다(선택 유지, AC-165). 저장 중에도 보기 기능이라 취소된다.
            return;
        }

        if (IsSaving)
        {
            return;
        }

        if (Edit.IsActive)
        {
            Edit.Cancel();
        }
        else if (Measure.IsActive || Measure.HasResults)
        {
            Measure.Cancel();
        }
        else
        {
            Session.Selection.Clear();
        }
    }

    public void RequestStatus(LocalizedText message) => StatusRequested?.Invoke(this, message);

    public IReadOnlyList<FontReportRow> FontReport() => _fonts.Report(Model);

    // ---- 편집 (읽기 전용·저장 불가면 막고 상태 표시줄 메시지만) --------------------------

    /// <summary>선택 삭제(AC-89). 확인 대화상자 없음(실행 취소 가능).</summary>
    public bool DeleteSelection()
    {
        if (IsDragMoving)
        {
            return false; // 끌기 중에는 Esc만 받는다.
        }

        if (!IsEditAllowed)
        {
            NotifyEditBlocked();
            return false;
        }

        var (targets, _) = EditController.SplitTargets(Model, Session.Selection.Handles);
        if (targets.Count == 0)
        {
            return false; // 시작되지 못한 명령은 손 도구를 끄지 않는다.
        }

        EndHand(); // 다른 편집 명령 시작: 손 도구를 끄고 평소 규칙대로 진행(AC-265).

        var result = Session.Stack.Execute(new DeleteCommand(targets));
        if (!result.IsSuccess)
        {
            return false;
        }

        Session.Selection.Clear();
        RequestStatus(LocalizedText.Of("status.deleted", ("n", targets.Count)));
        return true;
    }

    public bool Undo()
    {
        if (IsDragMoving)
        {
            return false; // 끌기 중에는 Esc만 받는다.
        }

        if (!IsEditAllowed)
        {
            NotifyEditBlocked();
            return false;
        }

        if (Edit.HasPendingPoints)
        {
            return Edit.UndoPoint(); // 진행 중 점만 되돌린다. 기존 실행 취소 기록은 그대로다(AC-397).
        }

        LeaveForHistory();
        return Session.Stack.Undo().IsSuccess;
    }

    public bool Redo()
    {
        if (Edit.HasPendingPoints)
        {
            return false; // 점을 찍는 동안에는 도면을 바꾸지 않는다.
        }

        if (IsDragMoving)
        {
            return false; // 끌기 중에는 Esc만 받는다.
        }

        if (!IsEditAllowed)
        {
            NotifyEditBlocked();
            return false;
        }

        LeaveForHistory();
        return Session.Stack.Redo().IsSuccess;
    }

    /// <summary>
    /// 실행 취소·다시 실행 전 명령 상태 정리. 그리기 도구는 진행 중 점만 버리고 첫 점 단계로 켜 둔다(AC-430).
    /// 심볼 연속 배치는 배치 상태를 유지하고(AC-291 [가정]), 그 밖의 명령은 끝낸다.
    /// </summary>
    private void LeaveForHistory()
    {
        if (Edit.IsRepeatTool || Edit.IsModifyTool)
        {
            Edit.Rearm();
        }
        else if (!Edit.IsSymbolPlacing)
        {
            Edit.Cancel();
        }
    }

    /// <summary>현재 레이어 지정(Undo 대상 아님, AC-93). 꺼진 레이어면 알림 띠 요청.</summary>
    public bool SetCurrentLayer(string name)
    {
        if (!IsEditAllowed)
        {
            NotifyEditBlocked();
            return false;
        }

        var result = Session.SetCurrentLayer(name);
        if (!result.IsSuccess)
        {
            return false;
        }

        UpdateCurrentLayer();
        OnPropertyChanged(nameof(CurrentLayerName));
        OnPropertyChanged(nameof(CurrentLayerItem));
        if (Model.Layers.TryGetValue(name, out var layer) && !layer.IsOn)
        {
            CurrentLayerOffRequested?.Invoke(this, EventArgs.Empty);
        }

        return true;
    }

    public string CurrentLayerName => Session.CurrentLayer;

    /// <summary>현재 레이어 콤보 상자의 선택 항목(양방향 바인딩). 쓰면 <see cref="SetCurrentLayer"/>.</summary>
    public LayerItemViewModel? CurrentLayerItem
    {
        get => Layers.FirstOrDefault(l => string.Equals(l.Name, Session.CurrentLayer, StringComparison.OrdinalIgnoreCase));
        set
        {
            if (value is not null && !string.Equals(value.Name, Session.CurrentLayer, StringComparison.OrdinalIgnoreCase))
            {
                SetCurrentLayer(value.Name);
                OnPropertyChanged();
            }
        }
    }

    public event EventHandler? CurrentLayerOffRequested;

    /// <summary>선택 객체를 다른 레이어로(F-32, AC-99).</summary>
    public bool MoveSelectionToLayer(string layer)
    {
        if (!IsEditAllowed)
        {
            NotifyEditBlocked();
            return false;
        }

        var (targets, _) = EditController.SplitTargets(Model, Session.Selection.Handles);
        if (targets.Count == 0)
        {
            return false; // 시작되지 못한 명령은 손 도구를 끄지 않는다.
        }

        EndHand(); // 다른 편집 명령 시작: 손 도구를 끄고 평소 규칙대로 진행(AC-265).

        var result = Session.Stack.Execute(new ChangeLayerCommand(targets, layer));
        if (!result.IsSuccess)
        {
            return false;
        }

        RequestStatus(LocalizedText.Of("status.layerChanged", ("n", result.Handles.Count), ("layer", Model.Layers.TryGetValue(layer, out var l) ? l.Name : layer)));
        return true;
    }

    /// <summary>TEXT/MTEXT 두 번 클릭(AC-97): 편집 가능하면 수정 요청 이벤트, 아니면 상태 표시줄 메시지. INSERT 두 번 클릭은 심볼 수정(AC-301).</summary>
    public void DoubleClick(Point2 world)
    {
        if (IsSaving)
        {
            return;
        }

        var handle = Hits.Pick(world, Viewport.ToWorldLength(5), VisibilityFilter.ForSelection(Model, Visibility));
        if (handle is { } ih && Model.Find(ih) is InsertEntity)
        {
            // 블록 참조 두 번 클릭 = 심볼 수정 창(F-43, AC-301). 선택을 그 하나로 바꾸고 막대·메뉴와 같은 시작 경로를 쓴다.
            if (!IsEditAllowed)
            {
                NotifyEditBlocked();
                return;
            }

            Session.Selection.Set([ih]);
            _ = Edit.Start(EditTool.Symbol);
            return;
        }

        if (handle is { } h && Model.Find(h) is TextEntity or MTextEntity)
        {
            if (!IsEditAllowed)
            {
                NotifyEditBlocked();
                return;
            }

            Session.Selection.Set([h]);
            TextEditRequested?.Invoke(this, h);
        }
    }

    /// <summary>선택 한 개가 문자일 때만 수정 요청(F2).</summary>
    public bool RequestTextEdit()
    {
        if (IsDragMoving)
        {
            return false; // 끌기 중에는 Esc만 받는다.
        }

        if (!IsEditAllowed)
        {
            NotifyEditBlocked();
            return false;
        }

        if (Session.Selection.Count == 1 && Model.Find(Session.Selection.Handles.First()) is TextEntity or MTextEntity)
        {
            TextEditRequested?.Invoke(this, Session.Selection.Handles.First());
            return true;
        }

        return false;
    }

    public event EventHandler<Handle>? TextEditRequested;

    private void PruneSelection()
    {
        if (IsSaving)
        {
            return;
        }

        var gone = Session.Selection.Handles.Where(h => Model.Find(h) is null).ToList();
        if (gone.Count > 0)
        {
            Session.Selection.Set(Session.Selection.Handles.Except(gone));
        }
    }

    // ---- 저장·비교 뒤 갱신 ----------------------------------------------------------

    /// <summary>저장 성공 뒤: 핸들이 바뀌었을 수 있어 표시 목록과 속성 패널을 선택을 유지한 채 다시 읽는다(ApplyHandleRemap).</summary>
    public void RefreshAfterSave()
    {
        RebuildDisplay();
        Properties.Refresh(Session.Selection.Handles);
        OnPropertyChanged(nameof(VersionText));
        OnPropertyChanged(nameof(FileName));
        OnPropertyChanged(nameof(IsDirty));
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        Dirtied?.Invoke(this, EventArgs.Empty);
        OverlayInvalidated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>비교 작업 공간이 열려 있는 동안 다시 만들 수 있는 캐시(표시 목록·공간 인덱스)를 해제한다. 모델·Undo·선택·뷰포트는 유지(architecture 9.1).</summary>
    public void ReleaseCaches()
    {
        _scene = null;
        Display = DisplayList.Empty;
        StaticInvalidated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>비교를 닫은 뒤 표시 목록을 백그라운드로 다시 만든다. 그동안 "표시 준비 중…".</summary>
    public async Task RebuildCachesAsync()
    {
        IsPreparing = true;
        try
        {
            var list = await Task.Run(() => DisplayListBuilder.Build(Model, _fonts, _metrics));
            Display = list;
            OnPropertyChanged(nameof(CanvasMessage));
            StaticInvalidated?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            IsPreparing = false;
        }
    }
}

/// <summary>레이어 이름 자연 정렬(한글·영문·숫자, 숫자는 크기순).</summary>
public sealed class NaturalComparer : IComparer<string>
{
    public static NaturalComparer Instance { get; } = new();

    public int Compare(string? x, string? y) =>
        System.Globalization.CultureInfo.InvariantCulture.CompareInfo.Compare(
            x, y, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.NumericOrdering);
}
