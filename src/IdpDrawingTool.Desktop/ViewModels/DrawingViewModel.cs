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

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>
/// 열린 도면 하나의 화면 상태(S-4): 표시 목록, 뷰포트, 레이어·속성·측정, 선택 입력 처리.
/// 도면 세션(<see cref="EditSession"/>)의 수명은 이 객체가 아니라 <see cref="MainWindowViewModel"/>이 맡는다.
/// 읽기 전용 판정은 <see cref="IsReadOnly"/> 한 곳이다(<c>EditSession.IsReadOnly</c>).
/// </summary>
public sealed partial class DrawingViewModel : ObservableObject
{
    private readonly SceneIndex _index;
    private readonly HitTester _hit;
    private readonly SnapService _snap;
    private readonly FontResolver _fonts;
    private readonly SkiaTextMetrics _metrics;
    private bool _needsInitialFit = true;

    public DrawingViewModel(DrawingDocument document, LoadReport report, AppSettings settings, Func<string, bool>? isFontInstalled = null)
    {
        Document = document;
        Report = report;
        _fonts = new FontResolver(settings, isFontInstalled);
        _metrics = new SkiaTextMetrics(document.Model, _fonts);
        _index = new SceneIndex(document.Model, _metrics);
        _hit = new HitTester(_index);
        _snap = new SnapService(_index);
        Visibility = new ViewVisibility();
        Viewport = new Viewport();
        Background = settings.Background;
        SnapModes = SnapModesExtensions.FromSettings(settings.Snap);
        Display = DisplayListBuilder.Build(Model, _fonts, _metrics);
        Properties = new PropertyPanelViewModel(Model);
        Measure = new MeasureViewModel(Model);
        Layers = new ObservableCollection<LayerItemViewModel>(
            Model.Layers.Values.OrderBy(l => l.Name, NaturalComparer.Instance).Select(l => new LayerItemViewModel(l, Visibility)));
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
        Session.Stack.Changed += (_, _) => RebuildDisplay();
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

    public event EventHandler? StaticInvalidated;

    public event EventHandler? OverlayInvalidated;

    /// <summary>상태 표시줄 일시 메시지 요청(문구 사전 키가 아니라 완성된 문구).</summary>
    public event EventHandler<string>? StatusRequested;

    public DrawingDocument Document { get; }

    public LoadReport Report { get; }

    public DrawingModel Model => Document.Model;

    public EditSession Session => Document.Edit;

    public ViewVisibility Visibility { get; }

    public Viewport Viewport { get; }

    public PropertyPanelViewModel Properties { get; }

    public MeasureViewModel Measure { get; }

    public ObservableCollection<LayerItemViewModel> Layers { get; }

    public FontResolver Fonts => _fonts;

    public SnapModes SnapModes { get; private set; }

    public bool IsSnapOn => SnapModes != SnapModes.None;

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

    /// <summary>세션 오염으로 저장할 수 없는 상태. Core 계약(R-7)이 아직 없어 항상 false [가정].</summary>
    public bool IsSaveBlocked => false;

    public string FileName => Path.GetFileName(Document.Source.FullPath);

    public bool NeedsInitialFit
    {
        get => _needsInitialFit;
        set => _needsInitialFit = value;
    }

    public string Prompt => Strings.Get(Measure.PromptKey);

    public string SelectionText => Strings.Format("status.selectionCount", ("n", Session.Selection.Count));

    public string DecimalsText => Strings.Format("status.decimals", ("n", Model.Header.Units.Decimals));

    public string VersionText => Strings.Get("version." + Document.Source.Version);

    public string BackgroundText => Strings.Get("status.background." + Background);

    public string ScaleText => Strings.Format("status.scale", ("value", Viewport.PixelsPerUnit.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)));

    public string CursorText => CursorWorld is { } p
        ? Strings.Format("status.cursor", ("x", Measure_Format(p.X)), ("y", Measure_Format(p.Y)))
        : Strings.Get("status.cursorNone");

    public string SnapText => SnapModes == SnapModes.None ? Strings.Get("status.snapOff") : Strings.Get("status.snapOn");

    /// <summary>캔버스 가운데 안내 문구 키. 표시할 객체가 없거나 모든 레이어를 껐을 때(ui-guide S-4 상태).</summary>
    public string? CanvasMessageKey
    {
        get
        {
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

    public VisibilityFilter DisplayFilter() => VisibilityFilter.ForDisplay(Model, Visibility);

    public void RebuildDisplay()
    {
        Display = DisplayListBuilder.Build(Model, _fonts, _metrics);
        OnPropertyChanged(nameof(CanvasMessage));
        StaticInvalidated?.Invoke(this, EventArgs.Empty);
    }

    public void ZoomExtents() => Viewport.ZoomExtents(Display.Extents);

    public void ShowAllLayers() => Visibility.ShowAll();

    public void SetSnapEnabled(bool enabled, AppSettings defaults)
    {
        // 도구 모음·F3 변경은 이 세션에만 적용하고 설정 파일은 바꾸지 않는다(architecture 5.8).
        SnapModes = enabled ? SnapModesExtensions.FromSettings(defaults.Snap with { Enabled = true }) : SnapModes.None;
        HoverSnap = null;
        OnPropertyChanged(nameof(SnapText));
        OnPropertyChanged(nameof(IsSnapOn));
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
        if (world is { } w && Measure.NeedsPoint && SnapModes != SnapModes.None)
        {
            snap = _snap.Find(w, Viewport.ToWorldLength(10), SnapModes, DisplayFilter());
        }

        if (snap != HoverSnap)
        {
            HoverSnap = snap;
        }

        OverlayInvalidated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>왼쪽 클릭. 측정 중이면 점·객체 지정, 아니면 선택(5 DIP, AC-23).</summary>
    public void Click(Point2 world, bool shift)
    {
        var tol = Viewport.ToWorldLength(5);
        if (Measure.NeedsPoint)
        {
            var snap = SnapModes != SnapModes.None ? _snap.Find(world, Viewport.ToWorldLength(10), SnapModes, DisplayFilter()) : null;
            Measure.AddPoint(snap?.Point ?? world);
            return;
        }

        if (Measure.IsActive)
        {
            var picked = _hit.Pick(world, tol, VisibilityFilter.ForSelection(Model, Visibility));
            Measure.PickEntity(picked is { } h ? Model.Find(h) : null);
            return;
        }

        var handle = _hit.Pick(world, tol, VisibilityFilter.ForSelection(Model, Visibility));
        if (handle is null)
        {
            if (_hit.Pick(world, tol, DisplayFilter()) is { } locked && Model.Find(locked) is { } e && Model.IsLayerLocked(e.Layer))
            {
                StatusRequested?.Invoke(this, Strings.Get("status.lockedPick"));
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

    /// <summary>끌기로 만든 사각형 선택: 왼→오른 = 창, 오른→왼 = 교차(AC-24, AC-25).</summary>
    public void SelectRectangle(Point2 from, Point2 to, bool shift)
    {
        var crossing = to.X < from.X;
        var handles = _hit.Window(new Extents2(from, to).Normalize(), crossing, VisibilityFilter.ForSelection(Model, Visibility));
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
        if (Display.Extents is not { } ext)
        {
            return;
        }

        Session.Selection.Set(Session.Selection.Handles.Concat(_hit.Window(ext.Inflate(1), true, VisibilityFilter.ForSelection(Model, Visibility))));
    }

    /// <summary>Esc: 측정 중이면 측정 취소, 아니면 선택 해제(AC-26).</summary>
    public void Escape()
    {
        if (Measure.IsActive || Measure.HasResults)
        {
            Measure.Cancel();
        }
        else
        {
            Session.Selection.Clear();
        }
    }

    public void RequestStatus(string message) => StatusRequested?.Invoke(this, message);

    public IReadOnlyList<FontReportRow> FontReport() => _fonts.Report(Model);
}

/// <summary>레이어 이름 자연 정렬(한글·영문·숫자, 숫자는 크기순).</summary>
public sealed class NaturalComparer : IComparer<string>
{
    public static NaturalComparer Instance { get; } = new();

    public int Compare(string? x, string? y) =>
        System.Globalization.CultureInfo.InvariantCulture.CompareInfo.Compare(
            x, y, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.NumericOrdering);
}
