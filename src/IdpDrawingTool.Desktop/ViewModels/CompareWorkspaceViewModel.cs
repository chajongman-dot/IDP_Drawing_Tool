using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;
using CompareOptions = IdpDrawingTool.Core.Compare.CompareOptions;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>비교 화면 한쪽 캔버스(A 또는 B)의 표시 상태: 표시 목록, 차이 상태, 숨긴 종류, 강조, 동기화 커서.</summary>
public sealed partial class CompareSideViewModel : ObservableObject
{
    private HitTester? _hit;
    private bool _isHandMode;

    public CompareSideViewModel(bool isB, DrawingDocument document, string path, DisplayList display, Viewport viewport, IReadOnlyDictionary<Handle, DiffKind> status, Background background)
    {
        IsB = isB;
        Document = document;
        Path = path;
        Display = display;
        Viewport = viewport;
        Status = status;
        _background = background;
    }

    public bool IsB { get; }

    /// <summary>비교 작업 공간의 구역 확대 도구(양쪽 화면이 공유). 이 화면에서 지정 중일 때만 사각형을 그린다.</summary>
    public Tools.ZoomWindowTool? ZoomTool { get; internal set; }

    /// <summary>손 도구가 켜져 있는가(작업 공간이 양쪽에 같은 값을 넣는다, F-42). 켜져 있으면 캔버스는 클릭 선택 대신 화면 이동만 한다.</summary>
    public bool IsHandMode
    {
        get => _isHandMode;
        internal set
        {
            if (_isHandMode != value)
            {
                _isHandMode = value;
                HandChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public event EventHandler? HandChanged;

    /// <summary>이 화면이 속한 작업 공간(손 도구 상태·Esc 처리용).</summary>
    public CompareWorkspaceViewModel? Owner { get; internal set; }

    public DrawingDocument Document { get; }

    public DrawingModel Model => Document.Model;

    public string Path { get; }

    public string FileName => System.IO.Path.GetFileName(Path);

    public DisplayList Display { get; }

    public Viewport Viewport { get; }

    public IReadOnlyDictionary<Handle, DiffKind> Status { get; }

    public HashSet<DiffKind> HiddenKinds { get; } = [];

    [ObservableProperty]
    private Background _background;

    /// <summary>선택한 차이의 이 쪽 객체(cad-focus 강조).</summary>
    [ObservableProperty]
    private Handle? _focusHandle;

    [ObservableProperty]
    private Extents2? _focusBounds;

    /// <summary>반대 화면의 커서 도면 좌표(점선 십자 + 빈 원으로 그린다).</summary>
    [ObservableProperty]
    private Point2? _syncCursor;

    /// <summary>"표시 준비 중…"을 보일지(표시 목록을 다시 만드는 동안).</summary>
    [ObservableProperty]
    private bool _isPreparing;

    public event EventHandler? StaticInvalidated;

    public event EventHandler? OverlayInvalidated;

    /// <summary>캔버스 클릭(도면 좌표, 허용 거리 5DIP를 도면 단위로 환산한 값).</summary>
    public event EventHandler<(Point2 World, double Tolerance)>? Clicked;

    public event EventHandler<Point2?>? CursorMoved;

    public event EventHandler? ZoomExtentsRequested;

    public event EventHandler? SizeChanged;

    public void RaiseSizeChanged() => SizeChanged?.Invoke(this, EventArgs.Empty);

    public DiffKind KindOf(Handle h) => Status.TryGetValue(h, out var k) ? k : DiffKind.Unchanged;

    public bool IsItemShown(DisplayItem item) => !HiddenKinds.Contains(KindOf(item.Handle));

    public int PassOf(DisplayItem item) => KindOf(item.Handle) switch
    {
        DiffKind.Unchanged => 0,
        DiffKind.Changed => 1,
        _ => 2,
    };

    public Handle? Pick(Point2 world, double tolerance)
    {
        _hit ??= new HitTester(Model, new SkiaTextMetrics(Model, new FontResolver(new AppSettings())));
        return _hit.Pick(world, tolerance, VisibilityFilter.ForDisplay(Model));
    }

    public void InvalidateStatic() => StaticInvalidated?.Invoke(this, EventArgs.Empty);

    public void InvalidateOverlay() => OverlayInvalidated?.Invoke(this, EventArgs.Empty);

    public void RaiseClicked(Point2 world, double tolerance) => Clicked?.Invoke(this, (world, tolerance));

    public void RaiseCursor(Point2? world) => CursorMoved?.Invoke(this, world);

    public void RaiseZoomExtents() => ZoomExtentsRequested?.Invoke(this, EventArgs.Empty);

    partial void OnBackgroundChanged(Background value)
    {
        InvalidateStatic();
        InvalidateOverlay();
    }

    partial void OnFocusHandleChanged(Handle? value) => InvalidateOverlay();

    partial void OnSyncCursorChanged(Point2? value) => InvalidateOverlay();
}

/// <summary>
/// 차이 목록 한 행(S-6). 기호(− + ~)+문자로 종류를 보이고, 글자색은 흰 배경용 차이 색(10.2).
/// 문구는 값으로 쥐지 않고 종류 enum에서 부를 때 현재 언어로 만든다. 가상화 목록 행은 XAML이 <see cref="LanguageVersion"/>과 함께
/// 변환기(<c>DiffRowText</c>)로 읽으므로 언어를 바꾸면 보이는 행만 새 언어로 다시 그려진다(행 구독 없음, architecture 5.10.2).
/// </summary>
public sealed class DiffRow
{
    public DiffRow(EntityDiff diff)
    {
        Diff = diff;
        KindBrush = CompareWorkspaceViewModel.ChromeBrush(diff.Kind);
    }

    public EntityDiff Diff { get; }

    public int No => Diff.No;

    public string KindText => Strings.Get("diff.kind." + Diff.Kind);

    public string ObjectText => LocalizedDiffTextFormatter.Instance.EntityName(Diff.Type);

    public string Layer => Diff.Layer;

    public string Summary => LocalizedDiffTextFormatter.Instance.Summarize(Diff.Changes, full: false);

    public bool HasSummary => Diff.Changes.Count > 0;

    public IBrush KindBrush { get; }

    public string AutomationName => No.ToString(CultureInfo.InvariantCulture);
}

public sealed record DetailRow(string Name, string A, string B);

public sealed class LayerDiffRow(LayerDiff diff)
{
    public LayerDiff Diff { get; } = diff;

    public string KindText => Strings.Get("diff.kind." + Diff.Kind);

    public string Name => Diff.Name;

    public string Summary => LocalizedDiffTextFormatter.Instance.Summarize(Diff.Changes, full: true);

    public IBrush KindBrush { get; } = CompareWorkspaceViewModel.ChromeBrush(diff.Kind);
}

/// <summary>필터 콤보 항목. 문구는 <see cref="LocalizedText"/>(키+인자)로 쥐어 닫힌 선택 상자도 언어를 따라 바뀐다(지점 표 3).</summary>
public sealed class FilterChoice(LocalizedText label, object? value) : ViewModelBase
{
    public FilterChoice(string label, object? value)
        : this(LocalizedText.Literal(label), value)
    {
    }

    public string Label => label.ToString();

    public object? Value { get; } = value;
}

/// <summary>
/// 비교 결과 작업 공간(S-6). 두 캔버스는 <see cref="SyncedViewport"/> 하나를 공유한다. 편집·선택 도구·스냅은 없고
/// 차이 객체 클릭·목록 선택·F8/Shift+F8로 차이를 검토한다. 차이 목록 정렬은 Core 결과 그대로다.
/// </summary>
public sealed partial class CompareWorkspaceViewModel : ViewModelBase
{
    private readonly Dictionary<Handle, DiffRow> _byHandleA = [];
    private readonly Dictionary<Handle, DiffRow> _byHandleB = [];
    private readonly List<DiffRow> _all;
    private bool _updating;

    public CompareWorkspaceViewModel(
        CompareResult result, CompareOptions options, string pathA, string pathB, DrawingDocument a, DrawingDocument b,
        DisplayList displayA, DisplayList displayB, Background background, TimeSpan elapsed)
    {
        Result = result;
        Options = options;
        Elapsed = elapsed;
        Synced = new SyncedViewport();
        SideA = new CompareSideViewModel(false, a, pathA, displayA, Synced.A, result.StatusA, background);
        SideB = new CompareSideViewModel(true, b, pathB, displayB, Synced.B, result.StatusB, background);
        ZoomTool = new Tools.ZoomWindowTool(() => true, () => false);
        SideA.ZoomTool = SideB.ZoomTool = ZoomTool;
        SideA.Owner = SideB.Owner = this;
        ZoomTool.Changed += (_, _) =>
        {
            SideA.InvalidateOverlay();
            SideB.InvalidateOverlay();
            OnPropertyChanged(nameof(IsZoomWindowActive));
        };
        ZoomTool.Message += (_, m) => StatusRequested?.Invoke(this, LocalizedText.Of(m.Key));
        ZoomTool.Finished += (_, r) => OnZoomFinished(r);
        _all = [.. result.Diffs.Select(d => new DiffRow(d))];
        foreach (var r in _all)
        {
            if (r.Diff.HandleA is { } ha)
            {
                _byHandleA[ha] = r;
            }

            if (r.Diff.HandleB is { } hb)
            {
                _byHandleB[hb] = r;
            }
        }

        LayerRows = [.. result.LayerDiffs.Select(l => new LayerDiffRow(l))];
        KindFilters = [new FilterChoice(LocalizedText.Of("s6.filter.all"), null), .. new[] { DiffKind.Deleted, DiffKind.Added, DiffKind.Changed }.Select(k => new FilterChoice(LocalizedText.Of("diff.kind." + k), k))];
        LayerFilters = [new FilterChoice(LocalizedText.Of("s6.filter.all"), null), .. result.Diffs.Select(d => d.Layer).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).Select(n => new FilterChoice(n, n))];
        _selectedKindFilter = KindFilters[0];
        _selectedLayerFilter = LayerFilters[0];
        _background = background;
        SideA.CursorMoved += (_, w) => OnCursor(false, w);
        SideB.CursorMoved += (_, w) => OnCursor(true, w);
        SideA.Clicked += (_, e) => PickAt(SideA, e.World, e.Tolerance);
        SideB.Clicked += (_, e) => PickAt(SideB, e.World, e.Tolerance);
        SideA.SizeChanged += (_, _) => OnSideSized();
        SideB.SizeChanged += (_, _) => OnSideSized();
        SideA.ZoomExtentsRequested += (_, _) => ZoomExtents();
        SideB.ZoomExtentsRequested += (_, _) => ZoomExtents();
        Synced.A.Changed += (_, _) => RaiseStaticBoth();
        Synced.B.Changed += (_, _) => RaiseStaticBoth();
        Synced.CursorChanged += (_, _) => OnPropertyChanged(nameof(CursorText));
        ApplyFilters();
        UpdateLegend();
    }

    public CompareResult Result { get; }

    public CompareOptions Options { get; }

    public TimeSpan Elapsed { get; }

    public SyncedViewport Synced { get; }

    /// <summary>구역 확대 도구(S-6, AC-170). A·B 어느 화면에서든 시작·지정하고, 지정한 쪽 <see cref="Viewport"/>에서 계산하면 <see cref="SyncedViewport"/>가 다른 쪽에 복사한다.</summary>
    public Tools.ZoomWindowTool ZoomTool { get; }

    public bool IsZoomWindowActive => ZoomTool.IsActive;

    /// <summary>구역 확대 시작(도구 모음·메뉴·Z). 읽기 전용 개념이 없고 편집 명령도 없어 항상 시작된다.</summary>
    public bool StartZoomWindow()
    {
        EndHand();
        return ZoomTool.Start();
    }

    // ---- 손 도구(F-42, AC-271~AC-273): 켜진 동안 두 패널 어느 쪽을 끌어도 SyncedViewport가 다른 쪽을 따라가고 도면 영역 클릭 선택은 하지 않는다. ----

    public bool IsHandMode { get; private set; }

    public event EventHandler? HandModeChanged;

    public void ToggleHand()
    {
        if (IsHandMode)
        {
            EndHand();
            return;
        }

        ZoomTool.Cancel(byCommand: true);
        SetHand(true);
    }

    public void EndHand() => SetHand(false);

    /// <summary>Esc: 손 도구가 켜져 있으면 그것만 끄고, 아니면 구역 확대 취소(기존 규칙).</summary>
    public bool Escape()
    {
        if (IsHandMode)
        {
            EndHand();
            return true;
        }

        return ZoomTool.Escape();
    }

    private void SetHand(bool on)
    {
        if (IsHandMode == on)
        {
            return;
        }

        IsHandMode = on;
        SideA.IsHandMode = SideB.IsHandMode = on;
        OnPropertyChanged(nameof(IsHandMode));
        HandModeChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>구역 확대가 끝났을 때 두 화면 크기가 1픽셀 넘게 다르면 작은 쪽에는 일부만 보인다는 안내(정상 동작, 오류 아님).</summary>
    private void OnZoomFinished(ZoomWindowResult? result)
    {
        if (result is null)
        {
            return;
        }

        var a = Synced.A;
        var b = Synced.B;
        if (Math.Abs(a.Width - b.Width) > 1 || Math.Abs(a.Height - b.Height) > 1)
        {
            StatusRequested?.Invoke(this, LocalizedText.Of("zoom.syncPartial"));
        }
    }

    public CompareSideViewModel SideA { get; }

    public CompareSideViewModel SideB { get; }

    public ObservableCollection<DiffRow> Rows { get; } = [];

    public IReadOnlyList<LayerDiffRow> LayerRows { get; }

    public ObservableCollection<DetailRow> Details { get; } = [];

    public IReadOnlyList<FilterChoice> KindFilters { get; }

    public IReadOnlyList<FilterChoice> LayerFilters { get; }

    /// <summary>비교를 닫을 때 보기 도면으로 돌아갈지(예산 안이라 유지한 경우).</summary>
    public bool ReturnsToView { get; set; }

    public string Title => Strings.Format("s6.title", ("a", SideA.FileName), ("b", SideB.FileName));

    public string HeaderA => SideA.FileName;

    public string HeaderB => SideB.FileName;

    public string BadgeA => Strings.Get("label.baseA");

    public string BadgeB => Strings.Get("label.targetB");

    public string LegendAText => Strings.Get("label.legend.deleted") + " · " + Strings.Get("label.legend.changedBefore") + " · " + Strings.Get("label.legend.unchanged");

    public string LegendBText => Strings.Get("label.legend.added") + " · " + Strings.Get("label.legend.changedAfter") + " · " + Strings.Get("label.legend.unchanged");

    public string DeletedText => Strings.Format("s6.toggle.Deleted", ("n", Strings.Count(Result.Counts.Deleted)));

    public string AddedText => Strings.Format("s6.toggle.Added", ("n", Strings.Count(Result.Counts.Added)));

    public string ChangedText => Strings.Format("s6.toggle.Changed", ("n", Strings.Count(Result.Counts.Changed)));

    public string UnchangedText => Strings.Format("s6.toggle.Unchanged", ("n", Strings.Count(Result.Counts.Unchanged)));

    public string LayerDiffText => Strings.Format("s6.layerDiffCount", ("n", Result.LayerDiffs.Count));

    public string OptionsText => Strings.Format(
        "s6.options",
        ("tol", Options.Tolerance.ToString("0.##########", CultureInfo.InvariantCulture)),
        ("n", Options.ExcludedLayers.Count),
        ("geo", Strings.Get(Options.GeometryOnly ? "s6.on" : "s6.off")));

    public string PaperSpaceNotice => Strings.Get("label.paperSpaceIgnored");

    public string EntitiesTabText => Strings.Format("s6.tab.entities", ("n", Result.Diffs.Count));

    public string LayersTabText => Strings.Format("s6.tab.layers", ("n", Result.LayerDiffs.Count));

    public bool HasNoLayerRows => LayerRows.Count == 0;

    public bool HasNoDiffs => Result.Diffs.Count == 0 && Result.LayerDiffs.Count == 0;

    public bool HasNoEntityDiffs => Result.Diffs.Count == 0;

    public string EntityEmptyText => Result.LayerDiffs.Count > 0 && Result.Diffs.Count == 0
        ? Strings.Format("empty.noEntityDiffButLayer", ("n", Result.LayerDiffs.Count))
        : Strings.Get("empty.noDiffList");

    public string NoDiffText => Strings.Get("empty.noDiff");

    public string NoLayerDiffText => Strings.Get("empty.noLayerDiff");

    public string FilterEmptyText => Strings.Get("empty.filter");

    public bool ShowFilterEmpty => Result.Diffs.Count > 0 && Rows.Count == 0;

    public string ElapsedText => Strings.Format("s6.elapsed", ("sec", Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)));

    public string VersionsText => Strings.Format("s6.versions", ("a", Strings.Get("version." + SideA.Document.Source.Version)), ("b", Strings.Get("version." + SideB.Document.Source.Version)));

    public string BackgroundText => Strings.Get("status.background." + Background);

    public string PositionText => SelectedRow is { } r
        ? Strings.Format("s6.position", ("n", Strings.Count(Rows.Count)), ("i", Strings.Count(Rows.IndexOf(r) + 1)))
        : Strings.Format("s6.positionNone", ("n", Strings.Count(Rows.Count)));

    public string CursorText => (Synced.Cursor is { } p
        ? Strings.Format("status.cursor", ("x", Measure.Format(p.X, SideA.Model.Header.Units)), ("y", Measure.Format(p.Y, SideA.Model.Header.Units)))
        : Strings.Get("status.cursorNone")) + " " + Strings.Get("s6.cursorCommon");

    public string FilterSummaryText => Strings.Format("s6.filter.summary", ("n", Strings.Count(_all.Count)), ("k", Strings.Count(Rows.Count)));

    public bool IsFilterActive => Rows.Count != _all.Count;

    [ObservableProperty]
    private Background _background;

    [ObservableProperty]
    private IBrush _legendDeleted = Brushes.Transparent;

    [ObservableProperty]
    private IBrush _legendAdded = Brushes.Transparent;

    [ObservableProperty]
    private IBrush _legendChanged = Brushes.Transparent;

    [ObservableProperty]
    private IBrush _legendUnchanged = Brushes.Transparent;

    [ObservableProperty]
    private IBrush _legendBorder = Brushes.Transparent;

    [ObservableProperty]
    private bool _showDeleted = true;

    [ObservableProperty]
    private bool _showAdded = true;

    [ObservableProperty]
    private bool _showChanged = true;

    [ObservableProperty]
    private bool _showUnchanged = true;

    [ObservableProperty]
    private FilterChoice _selectedKindFilter;

    [ObservableProperty]
    private FilterChoice _selectedLayerFilter;

    [ObservableProperty]
    private DiffRow? _selectedRow;

    [ObservableProperty]
    private int _selectedTab;

    [ObservableProperty]
    private string _detailHandleA = string.Empty;

    [ObservableProperty]
    private string _detailHandleB = string.Empty;

    [ObservableProperty]
    private string _detailLocation = string.Empty;

    /// <summary>"처음 차이로 돌아왔습니다." 같은 상태 표시줄 메시지 요청.</summary>
    public event EventHandler<LocalizedText>? StatusRequested;

    /// <summary>흰 배경(UI 크롬) 위에서 읽히는 차이 색 붓(10.2: 글자·견본은 흰 배경 값).</summary>
    public static IBrush ChromeBrush(DiffKind kind) => ToBrush(CanvasPalette.For(Background.White).DiffColor(kind));

    private static ImmutableSolidColorBrush ToBrush(SkiaSharp.SKColor c) => new(Color.FromArgb(c.Alpha, c.Red, c.Green, c.Blue));

    /// <summary>표시 목록 두 벌을 백그라운드로 만들어 작업 공간을 연다. 비교 시작 시 호출한다.</summary>
    public static async Task<CompareWorkspaceViewModel> CreateAsync(
        CompareResult result, CompareOptions options, string pathA, string pathB, DrawingDocument a, DrawingDocument b,
        AppSettings settings, TimeSpan elapsed, CancellationToken ct = default)
    {
        var fonts = new FontResolver(settings);
        var (da, db) = await Task.Run(
            () =>
            {
                ct.ThrowIfCancellationRequested();
                var listA = DisplayListBuilder.Build(a.Model, fonts, new SkiaTextMetrics(a.Model, fonts), ct);
                var listB = DisplayListBuilder.Build(b.Model, fonts, new SkiaTextMetrics(b.Model, fonts), ct);
                return (listA, listB);
            },
            ct);
        return new CompareWorkspaceViewModel(result, options, pathA, pathB, a, b, da, db, settings.Background, elapsed);
    }

    // ---- 표시 켜기·끄기 (AC-65) -----------------------------------------------------

    partial void OnShowDeletedChanged(bool value) => OnToggled(DiffKind.Deleted, value);

    partial void OnShowAddedChanged(bool value) => OnToggled(DiffKind.Added, value);

    partial void OnShowChangedChanged(bool value) => OnToggled(DiffKind.Changed, value);

    partial void OnShowUnchangedChanged(bool value) => OnToggled(DiffKind.Unchanged, value);

    private void OnToggled(DiffKind kind, bool shown)
    {
        foreach (var side in new[] { SideA, SideB })
        {
            _ = shown ? side.HiddenKinds.Remove(kind) : side.HiddenKinds.Add(kind);
            side.InvalidateStatic();
        }

        ApplyFilters();
    }

    [RelayCommand]
    private void ToggleKind(string? kind)
    {
        switch (kind)
        {
            case nameof(DiffKind.Deleted):
                ShowDeleted = !ShowDeleted;
                break;
            case nameof(DiffKind.Added):
                ShowAdded = !ShowAdded;
                break;
            case nameof(DiffKind.Changed):
                ShowChanged = !ShowChanged;
                break;
            case nameof(DiffKind.Unchanged):
                ShowUnchanged = !ShowUnchanged;
                break;
        }
    }

    // ---- 필터·목록 (AC-71) ----------------------------------------------------------

    partial void OnSelectedKindFilterChanged(FilterChoice value) => ApplyFilters();

    partial void OnSelectedLayerFilterChanged(FilterChoice value) => ApplyFilters();

    [RelayCommand]
    private void ClearFilter()
    {
        SelectedKindFilter = KindFilters[0];
        SelectedLayerFilter = LayerFilters[0];
    }

    private bool IsShownKind(DiffKind k) => k switch
    {
        DiffKind.Deleted => ShowDeleted,
        DiffKind.Added => ShowAdded,
        DiffKind.Changed => ShowChanged,
        _ => true,
    };

    private void ApplyFilters()
    {
        if (_updating)
        {
            return;
        }

        _updating = true;
        var keep = SelectedRow;
        Rows.Clear();
        foreach (var r in _all)
        {
            if (!IsShownKind(r.Diff.Kind))
            {
                continue;
            }

            if (SelectedKindFilter.Value is DiffKind fk && r.Diff.Kind != fk)
            {
                continue;
            }

            if (SelectedLayerFilter.Value is string fl && !string.Equals(r.Diff.Layer, fl, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Rows.Add(r);
        }

        _updating = false;
        SelectedRow = keep is not null && Rows.Contains(keep) ? keep : null;
        OnPropertyChanged(nameof(FilterSummaryText));
        OnPropertyChanged(nameof(IsFilterActive));
        OnPropertyChanged(nameof(ShowFilterEmpty));
        OnPropertyChanged(nameof(PositionText));
    }

    // ---- 선택·이동 (AC-66, AC-70, AC-72) --------------------------------------------

    partial void OnSelectedRowChanged(DiffRow? value)
    {
        Details.Clear();
        SideA.FocusHandle = value?.Diff.HandleA;
        SideB.FocusHandle = value?.Diff.HandleB;
        SideA.FocusBounds = value?.Diff.BoundsA;
        SideB.FocusBounds = value?.Diff.BoundsB;
        DetailHandleA = value?.Diff.HandleA?.ToString() ?? string.Empty;
        DetailHandleB = value?.Diff.HandleB?.ToString() ?? string.Empty;
        DetailLocation = value is { } r ? Strings.Format("status.cursor", ("x", Measure.Format(r.Diff.Location.X, SideA.Model.Header.Units)), ("y", Measure.Format(r.Diff.Location.Y, SideA.Model.Header.Units))) : string.Empty;
        if (value is not null)
        {
            FillDetails(value);
            var bounds = Union(value.Diff.BoundsA, value.Diff.BoundsB);
            if (bounds is { } b)
            {
                Synced.FocusOn(b);
            }
        }

        OnPropertyChanged(nameof(PositionText));
    }

    private void FillDetails(DiffRow row)
    {
        foreach (var c in row.Diff.Changes)
        {
            Details.Add(new DetailRow(
                Strings.Get("diff.prop." + c.Key),
                c.Before ?? string.Empty,
                c.After ?? (c.Delta is { } d ? Strings.Get("measure.dx") + " " + d.X.ToString("F3", CultureInfo.InvariantCulture) + ", " + Strings.Get("measure.dy") + " " + d.Y.ToString("F3", CultureInfo.InvariantCulture) : string.Empty)));
        }
    }

    /// <summary>언어가 바뀌면 값으로 쥔 "선택한 차이" 속성 이름을 새 언어로 다시 만든다(선택·스크롤·도면 위치는 건드리지 않는다).</summary>
    protected override void OnLanguageChangedCore()
    {
        if (SelectedRow is { } row)
        {
            Details.Clear();
            FillDetails(row);
        }
    }

    private static Extents2? Union(Extents2? a, Extents2? b) => (a, b) switch
    {
        ({ } x, { } y) => x.Union(y),
        ({ } x, null) => x,
        (null, { } y) => y,
        _ => null,
    };

    [RelayCommand]
    private void NextDiff() => Step(1);

    [RelayCommand]
    private void PrevDiff() => Step(-1);

    private void Step(int dir)
    {
        if (Rows.Count == 0)
        {
            return;
        }

        var i = SelectedRow is null ? (dir > 0 ? -1 : Rows.Count) : Rows.IndexOf(SelectedRow);
        var next = i + dir;
        string? message = null;
        if (next >= Rows.Count)
        {
            next = 0;
            message = "status.wrapFirst";
        }
        else if (next < 0)
        {
            next = Rows.Count - 1;
            message = "status.wrapLast";
        }

        SelectedRow = Rows[next];
        if (message is not null)
        {
            StatusRequested?.Invoke(this, LocalizedText.Of(message));
        }
    }

    /// <summary>캔버스에서 차이 객체를 클릭했을 때: 목록 행 선택(양쪽 강조·이동). 동일 객체는 아무것도 하지 않는다(AC-66).</summary>
    public void PickAt(CompareSideViewModel side, Point2 world, double tolerance)
    {
        if (side.Pick(world, tolerance) is not { } h || side.KindOf(h) == DiffKind.Unchanged || side.HiddenKinds.Contains(side.KindOf(h)))
        {
            return;
        }

        var map = side.IsB ? _byHandleB : _byHandleA;
        if (map.TryGetValue(h, out var row) && Rows.Contains(row))
        {
            SelectedRow = row;
        }
    }

    public void SelectTab(int tab) => SelectedTab = tab;

    // ---- 보기·동기화 (AC-67, AC-106) ------------------------------------------------

    public void SetSize(double widthA, double heightA, double widthB, double heightB)
    {
        SideA.Viewport.SetSize(widthA, heightA);
        SideB.Viewport.SetSize(widthB, heightB);
        if (!_fitted && widthA > 0 && heightA > 0)
        {
            _fitted = true;
            ZoomExtents();
        }
    }

    private bool _fitted;

    private void OnSideSized()
    {
        if (!_fitted && SideA.Viewport.Width > 0 && SideA.Viewport.Height > 0 && SideB.Viewport.Width > 0)
        {
            _fitted = true;
            ZoomExtents();
        }
    }

    public void ZoomExtents()
    {
        var ext = Union(SideA.Display.Extents, SideB.Display.Extents);
        Synced.ZoomExtents(ext);
    }

    private void OnCursor(bool onB, Point2? world)
    {
        Synced.SetCursor(world, onB);
        SideA.SyncCursor = world is { } wa && onB ? wa : null;
        SideB.SyncCursor = world is { } wb && !onB ? wb : null;
    }

    private void RaiseStaticBoth()
    {
        SideA.InvalidateStatic();
        SideB.InvalidateStatic();
        SideA.InvalidateOverlay();
        SideB.InvalidateOverlay();
    }

    // ---- 배경·범례 ------------------------------------------------------------------

    public void SetBackground(Background bg)
    {
        Background = bg;
        SideA.Background = bg;
        SideB.Background = bg;
        UpdateLegend();
        OnPropertyChanged(nameof(BackgroundText));
    }

    private void UpdateLegend()
    {
        var pal = CanvasPalette.For(Background);
        LegendDeleted = ToBrush(pal.DiffDeleted);
        LegendAdded = ToBrush(pal.DiffAdded);
        LegendChanged = ToBrush(pal.DiffChanged);
        LegendUnchanged = ToBrush(pal.DiffUnchanged);
        LegendBorder = ToBrush(pal.CanvasBg);
    }
}
