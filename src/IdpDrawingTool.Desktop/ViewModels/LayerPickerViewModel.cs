using CommunityToolkit.Mvvm.ComponentModel;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>레이어 고르기 팝업(S-4 레이어 변경): 검색 상자 + 목록(색 견본·이름). 잠긴 레이어도 대상으로 고를 수 있다.</summary>
public sealed partial class LayerPickerViewModel : ObservableObject
{
    private readonly IReadOnlyList<LayerItemViewModel> _all;

    public LayerPickerViewModel(IEnumerable<LayerItemViewModel> layers)
    {
        _all = [.. layers];
        _filtered = _all;
    }

    [ObservableProperty]
    private string _search = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<LayerItemViewModel> _filtered;

    [ObservableProperty]
    private LayerItemViewModel? _selected;

    public string? Result { get; set; }

    partial void OnSearchChanged(string value) =>
        Filtered = string.IsNullOrWhiteSpace(value) ? _all : [.. _all.Where(l => l.Name.Contains(value.Trim(), StringComparison.CurrentCultureIgnoreCase))];
}
