using Avalonia;
using IdpDrawingTool.Core.Settings;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Rendering;

/// <summary>
/// 캔버스 색·굵기 토큰(<c>Themes/CanvasTokens.axaml</c>, ui-guide 10.2). 배경 전환 때 한 번 읽어 캐시하고 프레임마다 조회하지 않는다.
/// 키 규칙 <c>Cad&lt;이름&gt;On&lt;Black|White&gt;</c>.
/// </summary>
public sealed class CanvasPalette
{
    private static readonly Dictionary<Background, CanvasPalette> Cache = [];

    private CanvasPalette(Background bg)
    {
        Background = bg;
        var suffix = bg == Background.Black ? "OnBlack" : "OnWhite";
        CanvasBg = C("CadCanvasBg" + suffix);
        Cursor = C("CadCursor" + suffix);
        Selection = C("CadSelection" + suffix);
        Snap = C("CadSnap" + suffix);
        Preview = C("CadPreview" + suffix);
        WindowStroke = C("CadWindowStroke" + suffix);
        WindowFill = C("CadWindowFill" + suffix);
        CrossingStroke = C("CadCrossingStroke" + suffix);
        CrossingFill = C("CadCrossingFill" + suffix);
        LabelBg = C("CadLabelBg" + suffix);
        LabelText = C("CadLabelText" + suffix);
        DiffDeleted = C("CadDiffDeleted" + suffix);
        DiffAdded = C("CadDiffAdded" + suffix);
        DiffChanged = C("CadDiffChanged" + suffix);
        DiffUnchanged = C("CadDiffUnchanged" + suffix);
        Focus = C("CadFocus" + suffix);
        SyncCursor = C("CadSyncCursor" + suffix);
        SelectionDash = D("CadSelectionDash");
        SelectionGap = D("CadSelectionGap");
        PreviewDash = D("CadPreviewDash");
        PreviewGhostDash = D("CadPreviewGhostDash");
        PreviewGhostGap = D("CadPreviewGhostGap");
        HighlightWidth = (float)D("CadHighlightWidth");
        SnapMarkerSize = (float)D("CadSnapMarkerSize");
        SnapStroke = (float)D("CadSnapStroke");
        CursorRadius = (float)D("CadCursorRadius");
        CursorBox = (float)D("CadCursorBox");
        PickTolerance = D("CadPickTolerance");
        SnapTolerance = D("CadSnapTolerance");
        ZoomStep = D("CadZoomStep");
        ZoomStrokeWidth = (float)D("CadZoomStrokeWidth");
        ZoomDash = (float)D("CadZoomDash");
        ZoomGap = (float)D("CadZoomGap");
        ZoomHandleSize = (float)D("CadZoomHandleSize");
    }

    public Background Background { get; }

    public SKColor CanvasBg { get; }

    public SKColor Cursor { get; }

    public SKColor Selection { get; }

    public SKColor Snap { get; }

    public SKColor Preview { get; }

    public SKColor WindowStroke { get; }

    public SKColor WindowFill { get; }

    public SKColor CrossingStroke { get; }

    public SKColor CrossingFill { get; }

    public SKColor LabelBg { get; }

    public SKColor LabelText { get; }

    public SKColor DiffDeleted { get; }

    public SKColor DiffAdded { get; }

    public SKColor DiffChanged { get; }

    public SKColor DiffUnchanged { get; }

    public SKColor Focus { get; }

    public SKColor SyncCursor { get; }

    /// <summary>차이 종류별 캔버스 색(ui-guide 10.2).</summary>
    public SKColor DiffColor(Core.Compare.DiffKind kind) => kind switch
    {
        Core.Compare.DiffKind.Deleted => DiffDeleted,
        Core.Compare.DiffKind.Added => DiffAdded,
        Core.Compare.DiffKind.Changed => DiffChanged,
        _ => DiffUnchanged,
    };

    public float SelectionDash { get; }

    public float SelectionGap { get; }

    public float PreviewDash { get; }

    public float PreviewGhostDash { get; }

    public float PreviewGhostGap { get; }

    public float HighlightWidth { get; }

    public float SnapMarkerSize { get; }

    public float SnapStroke { get; }

    public float CursorRadius { get; }

    public float CursorBox { get; }

    public double PickTolerance { get; }

    public double SnapTolerance { get; }

    public double ZoomStep { get; }

    /// <summary>구역 확대 사각형 값(ui-guide S-4 구역 확대): 선 2, 점선 8/4, 모서리 표식 6×6. 색은 <see cref="WindowStroke"/>를 재사용한다.</summary>
    public float ZoomStrokeWidth { get; }

    public float ZoomDash { get; }

    public float ZoomGap { get; }

    public float ZoomHandleSize { get; }

    public static CanvasPalette For(Background bg)
    {
        lock (Cache)
        {
            if (!Cache.TryGetValue(bg, out var p))
            {
                Cache[bg] = p = new CanvasPalette(bg);
            }

            return p;
        }
    }

    private static SKColor C(string key)
    {
        if (Application.Current is { } app && app.TryGetResource(key, null, out var v) && v is Avalonia.Media.Color c)
        {
            return new SKColor(c.R, c.G, c.B, c.A);
        }

        throw new InvalidOperationException("missing canvas token " + key);
    }

    private static float D(string key)
    {
        if (Application.Current is { } app && app.TryGetResource(key, null, out var v) && v is double d)
        {
            return (float)d;
        }

        throw new InvalidOperationException("missing canvas token " + key);
    }
}
