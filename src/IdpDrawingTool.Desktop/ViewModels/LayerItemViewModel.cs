using Avalonia.Media;
using Avalonia.Media.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>레이어 패널 한 행. 화면 표시 체크는 <see cref="ViewVisibility"/>만 바꾸고 도면 모델·파일은 바꾸지 않는다(AC-21, AC-22).</summary>
public sealed partial class LayerItemViewModel : ObservableObject
{
    private readonly ViewVisibility _view;

    public LayerItemViewModel(Layer layer, ViewVisibility view)
    {
        Layer = layer;
        _view = view;
        var color = ColorResolver.Resolve(layer.Color, null, null);
        if (color.FollowsForeground)
        {
            // ACI 7은 배경에 따라 바뀐다는 표시로 반은 흰색·반은 검정(ui-guide 8절 CadColorSwatch).
            SwatchLeft = new ImmutableSolidColorBrush(Colors.White);
            SwatchRight = new ImmutableSolidColorBrush(Colors.Black);
        }
        else
        {
            SwatchLeft = SwatchRight = new ImmutableSolidColorBrush(Color.FromRgb(color.R, color.G, color.B));
        }
    }

    public Layer Layer { get; }

    public string Name => Layer.Name;

    public IBrush SwatchLeft { get; }

    public IBrush SwatchRight { get; }

    public bool IsOff => !Layer.IsOn;

    public bool IsFrozen => Layer.IsFrozen;

    public bool IsLocked => Layer.IsLocked;

    /// <summary>도면에서 꺼진·동결된 레이어는 화면에서 켤 수 없다(ui-guide S-4, AC-11).</summary>
    public bool CanToggle => Layer.IsOn && !Layer.IsFrozen;

    public bool IsShown
    {
        get => CanToggle && !_view.IsLayerHidden(Name);
        set
        {
            if (CanToggle && value != IsShown)
            {
                _view.SetLayerHidden(Name, !value);
                OnPropertyChanged();
            }
        }
    }

    [ObservableProperty]
    private bool _isCurrent;

    public string StateText =>
        string.Concat(
            IsOff ? Strings.Get("label.layerState.off") : string.Empty,
            IsFrozen ? Strings.Get("label.layerState.frozen") : string.Empty,
            IsLocked ? Strings.Get("label.layerState.locked") : string.Empty);

    public string? Tooltip =>
        IsFrozen ? Strings.Get("tip.layerFrozen") : IsOff ? Strings.Get("tip.layerOff") : IsLocked ? Strings.Get("tip.layerLocked") : null;

    public string AutomationId => "S4.Layers.Item." + Name;

    public bool IsNameMuted => IsLocked;

    public void RefreshShown() => OnPropertyChanged(nameof(IsShown));
}
