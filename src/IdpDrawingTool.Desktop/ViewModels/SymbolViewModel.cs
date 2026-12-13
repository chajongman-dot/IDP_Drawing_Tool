using System.Globalization;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Symbols;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>심볼 창이 확정한 배치 설정(추가 모드). 각도는 입력한 도(°) 그대로이고 명령에는 <see cref="TextInputRules.NormalizeAngleRad"/>로 바꿔 넘긴다.</summary>
public sealed record SymbolDraft(SymbolDefinition Definition, double Scale, double AngleDegrees, string Layer);

/// <summary>수정 모드가 확정한 변경: null인 항목은 바꾸지 않는다. 각도는 도(°) 그대로.</summary>
public sealed record SymbolEditChange(double? Scale, double? AngleDegrees, string? Layer)
{
    public bool HasChanges => Scale is not null || AngleDegrees is not null || Layer is not null;
}

/// <summary>같은 앱 실행 중 직전 설정(심볼·배율·각도·레이어, 저장 안 함, AC-287).</summary>
public sealed record SymbolMemory(string SymbolId, string ScaleText, string AngleText, string Layer);

/// <summary>
/// 심볼 선택·수정 창(S-14, F-43, AC-287·AC-301~AC-303). 추가 모드: 목록·미리보기·배율·각도(수평·수직·숫자)·레이어를 받아 <see cref="SymbolDraft"/>를 만든다.
/// 수정 모드: 선택한 INSERT의 현재 값으로 채워 열고 <see cref="Change"/>에 바뀐 항목만 담는다(심볼 종류 변경 없음). 검증은 Core <see cref="SymbolInputRules"/>·<see cref="TextInputRules"/> 한 벌.
/// </summary>
public sealed partial class SymbolViewModel : ViewModelBase
{
    private const double Tolerance = 1e-9;

    private readonly DrawingModel _model;
    private readonly InsertEntity? _target;
    private readonly string _origScaleText = string.Empty;
    private readonly string _origAngleText = string.Empty;
    private readonly string _origLayer = string.Empty;
    private readonly SymbolDefinition? _targetDefinition;
    private readonly SymbolLibraryContext? _library;
    private LibraryLoadResult _load = LibraryLoadResult.Empty;

    /// <summary>
    /// 추가 모드. <paramref name="last"/>가 있으면 직전 설정으로 시작한다(없는 심볼·레이어는 기본값으로).
    /// <paramref name="library"/>가 있으면 열 때마다 최신 라이브러리를 읽어 내 심볼을 목록에 더한다(AC-318·AC-320).
    /// </summary>
    public SymbolViewModel(DrawingModel model, string currentLayer, SymbolMemory? last, SymbolLibraryContext? library = null)
    {
        _model = model;
        _library = library;
        Layers = BuildLayers(model);
        _load = library?.Store.Load() ?? LibraryLoadResult.Empty;
        _items = SymbolCatalog.Build(_load.Symbols);
        _selectedItem = _items.FirstOrDefault(i => string.Equals(i.Id, last?.SymbolId, StringComparison.Ordinal)) ?? _items.FirstOrDefault();
        _scaleText = last?.ScaleText ?? "1";
        _angleText = last?.AngleText ?? "0";
        var layer = last?.Layer ?? currentLayer;
        _selectedLayer = Layers.FirstOrDefault(l => string.Equals(l, layer, StringComparison.OrdinalIgnoreCase))
            ?? Layers.FirstOrDefault(l => string.Equals(l, currentLayer, StringComparison.OrdinalIgnoreCase));
        UpdatePreview();
        Refresh();
    }

    /// <summary>수정 모드: <paramref name="target"/>의 현재 배율·각도·레이어로 채운다.</summary>
    public SymbolViewModel(DrawingModel model, InsertEntity target)
    {
        _model = model;
        _target = target;
        Layers = BuildLayers(model);
        _items = [];
        _origScaleText = target.Scale.X.ToString("0.######", CultureInfo.InvariantCulture);
        _origAngleText = (RotationMath.NormalizeAngle(target.Rotation) * 180 / Math.PI).ToString("0.####", CultureInfo.InvariantCulture);
        _origLayer = Layers.FirstOrDefault(l => string.Equals(l, target.Layer, StringComparison.OrdinalIgnoreCase)) ?? target.Layer;
        _scaleText = _origScaleText;
        _angleText = _origAngleText;
        _selectedLayer = _origLayer;
        _targetDefinition = BuiltinSymbols.FindByBlockName(target.BlockName);
        UpdatePreview();
        Refresh();
    }

    public bool IsEditMode => _target is not null;

    public bool ShowList => !IsEditMode;

    public string Title => Strings.Get(IsEditMode ? "dlg.symbol.editTitle" : "dlg.symbol.title");

    public string ConfirmLabel => Strings.Get(IsEditMode ? "dlg.symbol.ok.edit" : "btn.ok");

    /// <summary>수정 모드의 블록 이름(도면 그대로, 번역하지 않음, AC-302).</summary>
    public string BlockLine => _target is null ? string.Empty : Strings.Format("dlg.symbol.block", ("name", _target.BlockName));

    public IReadOnlyList<string> Layers { get; }

    /// <summary>[확인]으로 닫혔는가.</summary>
    public bool Accepted { get; private set; }

    public SymbolDraft? Draft { get; private set; }

    public SymbolEditChange? Change { get; private set; }

    /// <summary>확정한 설정을 다음에 기본값으로 쓰기 위한 기억(추가 모드, <see cref="TryConfirm"/> 뒤).</summary>
    public SymbolMemory? Memory { get; private set; }

    // ---- 목록·미리보기 -----------------------------------------------------------------

    [ObservableProperty]
    private IReadOnlyList<SymbolListItem> _items;

    [ObservableProperty]
    private SymbolListItem? _selectedItem;

    partial void OnSelectedItemChanged(SymbolListItem? value)
    {
        UpdatePreview();
        Refresh();
        OnPropertyChanged(nameof(CanManageSelected));
    }

    // ---- 내 심볼 관리(F-44, AC-318~AC-320) --------------------------------------------------

    /// <summary>만들기·이름 바꾸기·삭제 단추를 보일 수 있는가(추가 모드이고 라이브러리가 있을 때).</summary>
    public bool ShowManagement => !IsEditMode && _library is not null;

    /// <summary>선택한 항목이 내 심볼이라 이름 바꾸기·삭제가 가능한가(내장은 비활성).</summary>
    public bool CanManageSelected => ShowManagement && SelectedItem?.Definition.Source == SymbolSource.User;

    /// <summary>"내 심볼을 불러오지 못했습니다" 류 안내(읽기 실패·손상·버전·일부 버림).</summary>
    public string? LibraryNotice => !ShowManagement || !_load.HasProblem
        ? null
        : Strings.Get(_load.State == LibraryState.NewerVersion ? "notice.symbolLib.newer" : "notice.symbolLib.loadFailed");

    /// <summary>내 심볼이 없을 때 목록 아래 안내(AC-318). 읽기 실패 때는 위 안내를 쓴다.</summary>
    public string? NoUserNote => ShowManagement && !_load.HasProblem && !Items.Any(i => i.Definition.Source == SymbolSource.User)
        ? Strings.Get("dlg.symbol.noUser")
        : null;

    /// <summary>이름 바꾸기·삭제 결과 한 줄(읽어 주는 영역).</summary>
    [ObservableProperty]
    private string? _manageMessage;

    /// <summary>최신 라이브러리를 다시 읽어 목록을 갱신한다. <paramref name="selectId"/>가 있으면 그 항목을 고른다.</summary>
    public void ReloadLibrary(string? selectId = null)
    {
        if (_library is null)
        {
            return;
        }

        var keep = selectId ?? SelectedItem?.Id;
        _load = _library.Store.Load();
        Items = SymbolCatalog.Build(_load.Symbols);
        SelectedItem = Items.FirstOrDefault(i => i.Id == keep) ?? Items.FirstOrDefault();
        OnPropertyChanged(nameof(LibraryNotice));
        OnPropertyChanged(nameof(NoUserNote));
        OnPropertyChanged(nameof(CanManageSelected));
    }

    /// <summary>"이름 바꾸기": 라이브러리의 이름만 바꾼다. 도면의 블록 정의·INSERT는 그대로(AC-319).</summary>
    public async Task RenameAsync()
    {
        if (!CanManageSelected || SelectedItem is not { } item || _library is null)
        {
            return;
        }

        var others = _library.Store.Load().Symbols.Where(d => d.Id != item.Id).Select(d => d.UserName ?? string.Empty).ToList();
        var model = new CreateSymbolViewModel(
            CreateSymbolMode.Rename, item.Display, new Point2(0, 0), 0, others, SymbolLibraryContext.BuiltinNames(),
            (name, _, _) =>
            {
                var r = _library.Store.Rename(item.Id, name);
                return r.Ok ? null : SymbolLibraryContext.ErrorKey(r.Error);
            });
        if (await _library.Dialogs.ShowCreateSymbolAsync(model) && model.Accepted)
        {
            ReloadLibrary(item.Id);
            ManageMessage = Strings.Format("status.symbolRenamed", ("name", model.ResultName));
        }
    }

    /// <summary>"삭제": 확인 뒤 라이브러리에서만 지운다. 이미 도면에 넣은 심볼은 그대로(AC-319).</summary>
    public async Task DeleteAsync()
    {
        if (!CanManageSelected || SelectedItem is not { } item || _library is null)
        {
            return;
        }

        var answer = await _library.Dialogs.ShowMessageAsync(new MessageDialogModel(
            Strings.Get("dlg.deleteSymbol.title"), MessageIcon.Warning, [Strings.Format("dlg.deleteSymbol.confirm", ("name", item.Display))],
            [
                new DialogButton("delete", Strings.Get("dlg.deleteSymbol.ok"), AutomationId: "S14.Delete.Confirm"),
                new DialogButton("cancel", Strings.Get("btn.cancel"), true, true, "S14.Delete.Cancel"),
            ],
            "S14.Delete.Dialog"));
        if (answer != "delete")
        {
            return;
        }

        var result = _library.Store.Delete(item.Id);
        if (!result.Ok && result.Error != LibraryError.NotFound)
        {
            ManageMessage = Strings.Get(SymbolLibraryContext.ErrorKey(result.Error));
            return;
        }

        ReloadLibrary();
        ManageMessage = Strings.Format("status.symbolDeleted", ("name", item.Display));
    }

    /// <summary>"새로 그려서 만들기…": 빈 작업 도면 창을 띄운다. 저장하고 닫히면 목록을 갱신해 새 심볼을 고른다(AC-317).</summary>
    public async Task NewDrawnAsync()
    {
        if (!ShowManagement || _library is null)
        {
            return;
        }

        var work = new SymbolWorkViewModel(_library);
        await _library.Dialogs.ShowSymbolWorkAsync(work);
        if (work.SavedId is { } id)
        {
            ReloadLibrary(id);
            ManageMessage = Strings.Get("status.symbolCreated");
        }
    }

    [ObservableProperty]
    private Geometry? _previewGeometry;

    public bool HasPreview => PreviewGeometry is not null;

    /// <summary>미리보기의 대체 텍스트(AC-307): 심볼 이름.</summary>
    public string PreviewName => (IsEditMode ? (_targetDefinition is null ? null : new SymbolListItem(_targetDefinition).Display) : SelectedItem?.Display) ?? string.Empty;

    private SymbolDefinition? CurrentDefinition => IsEditMode ? _targetDefinition : SelectedItem?.Definition;

    private void UpdatePreview()
    {
        PreviewGeometry = CurrentDefinition is { } def ? SymbolPreviewGeometry.Build(def, PreviewAngleRad()) : null;
        OnPropertyChanged(nameof(HasPreview));
        OnPropertyChanged(nameof(PreviewName));
    }

    private double PreviewAngleRad() =>
        TextInputRules.ParseAngleDegrees(AngleText).Degrees is { } d ? TextInputRules.NormalizeAngleRad(d) : 0;

    // ---- 배율 ----------------------------------------------------------------------

    [ObservableProperty]
    private string _scaleText;

    partial void OnScaleTextChanged(string value) => Refresh();

    /// <summary>수정 모드에서 배율을 바꿀 수 있는가: 속성이 없고 X=Y인 INSERT만(AC-302).</summary>
    public bool ScaleEnabled => _target is null || (_target.Attributes.Count == 0 && IsUniform);

    public bool AngleEnabled => _target is null || _target.Attributes.Count == 0;

    private bool IsUniform => _target is null || Math.Abs(_target.Scale.X - _target.Scale.Y) <= Tolerance;

    public bool NonUniformNote => _target is not null && !IsUniform;

    public bool AttributesNote => _target is not null && _target.Attributes.Count > 0;

    // ---- 각도 ----------------------------------------------------------------------

    [ObservableProperty]
    private string _angleText;

    partial void OnAngleTextChanged(string value)
    {
        OnPropertyChanged(nameof(IsHorizontal));
        OnPropertyChanged(nameof(IsVertical));
        UpdatePreview();
        Refresh();
    }

    private bool IsAngle(double degrees) =>
        TextInputRules.ParseAngleDegrees(AngleText).Degrees is { } d && Math.Abs(TextInputRules.NormalizeAngleRad(d) - (degrees * Math.PI / 180)) < Tolerance;

    /// <summary>수평 = 0도. 숫자 칸과 같은 값을 보여 준다.</summary>
    public bool IsHorizontal
    {
        get => IsAngle(0);
        set
        {
            if (value)
            {
                AngleText = "0";
            }
        }
    }

    /// <summary>수직 = 90도.</summary>
    public bool IsVertical
    {
        get => IsAngle(90);
        set
        {
            if (value)
            {
                AngleText = "90";
            }
        }
    }

    // ---- 레이어 --------------------------------------------------------------------

    [ObservableProperty]
    private string? _selectedLayer;

    partial void OnSelectedLayerChanged(string? value) => Refresh();

    private Layer? SelectedLayerInfo => SelectedLayer is { } n && _model.Layers.TryGetValue(n, out var l) ? l : null;

    /// <summary>선택한 레이어가 꺼짐·동결이라 넣은 심볼이 보이지 않을 때의 알림(AC-294).</summary>
    public bool LayerHiddenNote => SelectedLayerInfo is { } l && !l.IsLocked && (!l.IsOn || l.IsFrozen);

    // ---- 오류(문구 키로 쥔다: 언어를 바꾸면 새 언어로) -----------------------------------------

    private string? _scaleKey;
    private string? _angleKey;
    private string? _layerKey;

    public string? ScaleError => _scaleKey is null ? null : Strings.Get(_scaleKey);

    public string? AngleError => _angleKey is null ? null : Strings.Get(_angleKey);

    public string? LayerError => _layerKey is null ? null : Strings.Get(_layerKey);

    public bool HasError => _scaleKey is not null || _angleKey is not null || _layerKey is not null;

    private void Refresh()
    {
        _scaleKey = !ScaleEnabled || (IsEditMode && string.Equals(ScaleText, _origScaleText, StringComparison.Ordinal))
            ? null
            : SymbolInputRules.ParseScale(ScaleText) is null ? "err.InvalidScale" : null;
        _angleKey = !AngleEnabled || (IsEditMode && string.Equals(AngleText, _origAngleText, StringComparison.Ordinal))
            ? null
            : TextInputRules.ParseAngleDegrees(AngleText).Error switch
            {
                Core.Editing.AngleError.NotNumber => "err.InvalidArgument.angle",
                Core.Editing.AngleError.TooLarge => "prompt.error.tooLarge",
                _ => null,
            };
        _layerKey = SelectedLayerInfo is null
            ? "err.SymbolLayerMissing"
            : SelectedLayerInfo.IsLocked && !(IsEditMode && string.Equals(SelectedLayer, _origLayer, StringComparison.OrdinalIgnoreCase))
                ? IsEditMode ? "err.InsertLayerLocked" : "err.SymbolLayerLocked"
                : null;
        OnPropertyChanged(nameof(ScaleError));
        OnPropertyChanged(nameof(AngleError));
        OnPropertyChanged(nameof(LayerError));
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(LayerHiddenNote));
    }

    /// <summary>[확인]: 검증을 통과하면 <see cref="Draft"/>(추가) 또는 <see cref="Change"/>(수정)를 만들고 true. 실패하면 입력을 유지한다.</summary>
    public bool TryConfirm()
    {
        Refresh();
        if (HasError)
        {
            return false;
        }

        return IsEditMode ? TryConfirmEdit() : TryConfirmAdd();
    }

    private bool TryConfirmAdd()
    {
        if (SelectedItem is not { } item || SelectedLayer is not { } layer
            || SymbolInputRules.ParseScale(ScaleText) is not { } scale
            || TextInputRules.ParseAngleDegrees(AngleText).Degrees is not { } angle)
        {
            return false;
        }

        Draft = new SymbolDraft(item.Definition, scale, angle, layer);
        Memory = new SymbolMemory(item.Id, ScaleText.Trim(), AngleText.Trim(), layer);
        Accepted = true;
        return true;
    }

    private bool TryConfirmEdit()
    {
        var target = _target!;
        double? scale = null;
        if (ScaleEnabled && !string.Equals(ScaleText, _origScaleText, StringComparison.Ordinal)
            && SymbolInputRules.ParseScale(ScaleText) is { } sv && Math.Abs(sv - target.Scale.X) > Tolerance)
        {
            scale = sv;
        }

        double? angle = null;
        if (AngleEnabled && !string.Equals(AngleText, _origAngleText, StringComparison.Ordinal)
            && TextInputRules.ParseAngleDegrees(AngleText).Degrees is { } av)
        {
            var diff = Math.Abs(TextInputRules.NormalizeAngleRad(av) - RotationMath.NormalizeAngle(target.Rotation));
            if (diff > 1e-6 && Math.Abs(diff - (2 * Math.PI)) > 1e-6)
            {
                angle = av;
            }
        }

        string? layer = null;
        if (SelectedLayer is { } l && !string.Equals(l, _origLayer, StringComparison.OrdinalIgnoreCase))
        {
            layer = l;
        }

        Change = new SymbolEditChange(scale, angle, layer);
        Accepted = true;
        return true;
    }

    private static List<string> BuildLayers(DrawingModel model) =>
        [.. model.Layers.Values.Select(l => l.Name).OrderBy(n => n, StringComparer.OrdinalIgnoreCase)];

    protected override void OnLanguageChangedCore()
    {
        OnPropertyChanged(nameof(LibraryNotice));
        OnPropertyChanged(nameof(NoUserNote));
        var id = SelectedItem?.Id;
        Items = [.. Items.Select(i => new SymbolListItem(i.Definition))];
        SelectedItem = Items.FirstOrDefault(i => i.Id == id);
        UpdatePreview();
    }
}

/// <summary>심볼 정의를 창 미리보기용 Avalonia 도형으로 바꾼다. 화면 좌표(Y 아래로)에 맞게 Y를 뒤집는다. 문자는 그리지 않는다.</summary>
internal static class SymbolPreviewGeometry
{
    public static Geometry Build(SymbolDefinition def, double rotationRad)
    {
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            foreach (var e in SymbolGeometry.Instantiate(def, new Point2(0, 0), 1, rotationRad))
            {
                switch (e)
                {
                    case LineEntity l:
                        Line(ctx, l.Start, l.End);
                        break;
                    case CircleEntity c:
                        ctx.BeginFigure(P(c.Center.X + c.Radius, c.Center.Y), false);
                        ctx.ArcTo(P(c.Center.X - c.Radius, c.Center.Y), new Avalonia.Size(c.Radius, c.Radius), 0, false, SweepDirection.CounterClockwise);
                        ctx.ArcTo(P(c.Center.X + c.Radius, c.Center.Y), new Avalonia.Size(c.Radius, c.Radius), 0, false, SweepDirection.CounterClockwise);
                        ctx.EndFigure(false);
                        break;
                    case ArcEntity a:
                        var sweep = a.EndAngle - a.StartAngle;
                        if (sweep <= 0)
                        {
                            sweep += 2 * Math.PI;
                        }

                        ctx.BeginFigure(P(a.Center.X + (a.Radius * Math.Cos(a.StartAngle)), a.Center.Y + (a.Radius * Math.Sin(a.StartAngle))), false);
                        ctx.ArcTo(
                            P(a.Center.X + (a.Radius * Math.Cos(a.EndAngle)), a.Center.Y + (a.Radius * Math.Sin(a.EndAngle))),
                            new Avalonia.Size(a.Radius, a.Radius), 0, sweep > Math.PI, SweepDirection.CounterClockwise);
                        ctx.EndFigure(false);
                        break;
                    case PolylineEntity p when p.Vertices.Count > 1:
                        ctx.BeginFigure(P(p.Vertices[0].Point.X, p.Vertices[0].Point.Y), false);
                        for (var i = 1; i < p.Vertices.Count; i++)
                        {
                            ctx.LineTo(P(p.Vertices[i].Point.X, p.Vertices[i].Point.Y));
                        }

                        ctx.EndFigure(p.IsClosed);
                        break;
                }
            }
        }

        return g;
    }

    private static void Line(StreamGeometryContext ctx, Point2 a, Point2 b)
    {
        ctx.BeginFigure(P(a.X, a.Y), false);
        ctx.LineTo(P(b.X, b.Y));
        ctx.EndFigure(false);
    }

    private static Avalonia.Point P(double x, double y) => new(x, -y);
}
