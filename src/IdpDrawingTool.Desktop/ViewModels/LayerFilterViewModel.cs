using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdpDrawingTool.Core.Selection;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>
/// 레이어 패널 필터(F-47, AC-367~AC-389): 이름 검색, 보이는 레이어 모두 켜기·끄기, 고른 레이어만 남기기.
/// 모두 화면 표시용이다: <see cref="ViewVisibility"/>만 바꾸고 도면 모델·저장 파일·실행 취소 목록은 건드리지 않는다(AC-381).
/// 도면을 열 때마다 새로 만들어지므로 검색어·선택·숨김이 초기화된다(AC-382). 저장하지 않는다(AC-389).
/// </summary>
public sealed partial class LayerFilterViewModel : ViewModelBase
{
    private readonly ObservableCollection<LayerItemViewModel> _all;
    private readonly ViewVisibility _view;
    private readonly Action<LocalizedText> _status;
    private bool _suspendPicked;

    // 1,000개 레이어에서도 Contains가 O(1)이 되도록 집합을 두고, 선택 수는 증분으로 갱신한다(리뷰 R1).
    private readonly HashSet<LayerItemViewModel> _visibleSet;
    private readonly HashSet<LayerItemViewModel> _picked = [];
    private int _outsidePicked;

    public LayerFilterViewModel(ObservableCollection<LayerItemViewModel> all, ViewVisibility view, Action<LocalizedText> status)
    {
        _all = all;
        _view = view;
        _status = status;
        VisibleLayers = new ObservableCollection<LayerItemViewModel>(all);
        _visibleSet = [.. all];
        foreach (var l in all)
        {
            l.PropertyChanged += OnItemChanged;
        }
    }

    /// <summary>검색 결과로 목록에 보이는 레이어(전체 목록과 같은 순서).</summary>
    public ObservableCollection<LayerItemViewModel> VisibleLayers { get; }

    [ObservableProperty]
    private string _searchText = string.Empty;

    /// <summary>앞뒤 공백을 뺀 검색어가 있는가(AC-369).</summary>
    public bool IsSearching => SearchText.Trim().Length > 0;

    public int TotalCount => _all.Count;

    public int MatchCount => VisibleLayers.Count;

    public bool HasMatch => VisibleLayers.Count > 0;

    public bool HasNoMatch => IsSearching && VisibleLayers.Count == 0;

    public int PickedCount => _picked.Count;

    /// <summary>목록에서 가려진 고른 레이어 수(AC-378).</summary>
    public int OutsidePickedCount => _outsidePicked;

    public bool HasOutsidePicked => IsSearching && OutsidePickedCount > 0;

    public bool CanShowAll => HasMatch;

    public bool CanHideAll => HasMatch;

    public bool CanKeepPicked => HasMatch && PickedCount > 0;

    public string CountText => Strings.Format("layerFilter.count", ("n", MatchCount), ("m", TotalCount));

    public string OutsidePickedText => Strings.Format("layerFilter.outsidePicked", ("n", OutsidePickedCount));

    partial void OnSearchTextChanged(string value) => Refilter();

    // ---- 검색 -----------------------------------------------------------------------

    private static bool Matches(LayerItemViewModel item, string needle) =>
        needle.Length == 0 || item.Name.Contains(needle, StringComparison.OrdinalIgnoreCase);

    private void Refilter()
    {
        var needle = SearchText.Trim();
        var picked = _picked; // 목록에서 빠지며 선택 상자가 해제하는 것을 되돌리려 기억한다(AC-378). 집합이 진실의 원본이다.
        var next = _all.Where(l => Matches(l, needle)).ToList();
        var nextSet = new HashSet<LayerItemViewModel>(next);
        _suspendPicked = true;
        try
        {
            // 바뀐 만큼만 고쳐 1,000개 목록에서도 불필요한 다시 그리기를 줄인다.
            for (var i = VisibleLayers.Count - 1; i >= 0; i--)
            {
                if (!nextSet.Contains(VisibleLayers[i]))
                {
                    VisibleLayers.RemoveAt(i);
                }
            }

            for (var i = 0; i < next.Count; i++)
            {
                if (i >= VisibleLayers.Count || !ReferenceEquals(VisibleLayers[i], next[i]))
                {
                    VisibleLayers.Insert(i, next[i]);
                }
            }

            foreach (var l in _all)
            {
                l.IsPicked = picked.Contains(l);
            }
        }
        finally
        {
            _suspendPicked = false;
        }

        _visibleSet.Clear();
        _visibleSet.UnionWith(nextSet);
        _outsidePicked = _picked.Count(l => !_visibleSet.Contains(l));
        NotifyList();
    }

    private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_suspendPicked && e.PropertyName == nameof(LayerItemViewModel.IsPicked) && sender is LayerItemViewModel item)
        {
            if (item.IsPicked ? _picked.Add(item) : _picked.Remove(item))
            {
                _outsidePicked += (_visibleSet.Contains(item) ? 0 : 1) * (item.IsPicked ? 1 : -1);
            }

            NotifyList();
        }
    }

    private void NotifyList()
    {
        OnPropertyChanged(nameof(IsSearching));
        OnPropertyChanged(nameof(MatchCount));
        OnPropertyChanged(nameof(HasMatch));
        OnPropertyChanged(nameof(HasNoMatch));
        OnPropertyChanged(nameof(PickedCount));
        OnPropertyChanged(nameof(OutsidePickedCount));
        OnPropertyChanged(nameof(HasOutsidePicked));
        OnPropertyChanged(nameof(OutsidePickedText));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(CanShowAll));
        OnPropertyChanged(nameof(CanHideAll));
        OnPropertyChanged(nameof(CanKeepPicked));
        ShowAllVisibleCommand.NotifyCanExecuteChanged();
        HideAllVisibleCommand.NotifyCanExecuteChanged();
        KeepPickedCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void ClearSearch() => SearchText = string.Empty;

    // ---- 일괄 변경 ------------------------------------------------------------------

    /// <summary>목록에 보이는 레이어의 화면 표시를 켠다. 원래 꺼짐·동결인 레이어는 켜지지 않는다(AC-373).</summary>
    [RelayCommand(CanExecute = nameof(CanShowAll))]
    private void ShowAllVisible()
    {
        var toggleable = VisibleLayers.Where(l => l.CanToggle).ToList();
        _view.SetLayersHidden([], toggleable.Select(l => l.Name));
        Announce("layerFilter.status.on", toggleable.Count, VisibleLayers.Count - toggleable.Count);
    }

    /// <summary>목록에 보이는 레이어의 화면 표시를 끈다(AC-374).</summary>
    [RelayCommand(CanExecute = nameof(CanHideAll))]
    private void HideAllVisible()
    {
        var toggleable = VisibleLayers.Where(l => l.CanToggle).ToList();
        _view.SetLayersHidden(toggleable.Select(l => l.Name));
        Announce("layerFilter.status.off", toggleable.Count, VisibleLayers.Count - toggleable.Count);
    }

    /// <summary>고른 레이어(목록에서 가려진 것 포함)만 남기고 나머지를 숨긴다(AC-377~AC-379).</summary>
    [RelayCommand(CanExecute = nameof(CanKeepPicked))]
    private void KeepPicked()
    {
        var picked = _all.Where(l => _picked.Contains(l)).ToList();
        if (!picked.Any(l => l.CanToggle))
        {
            _status(LocalizedText.Of("layerFilter.status.noneAvailable")); // 도면 표시는 바꾸지 않는다(AC-379).
            return;
        }

        KeepOnly(picked, announce: true);
    }

    /// <summary>주어진 레이어만 화면에 남기고 나머지 레이어를 숨긴다. 우클릭 "이 레이어만 표시"(AC-380)도 쓴다. 다시 그리기는 한 번이다.</summary>
    public void KeepOnly(IReadOnlyCollection<LayerItemViewModel> keep, bool announce)
    {
        var keepSet = new HashSet<LayerItemViewModel>(keep);
        var shown = _all.Where(l => l.CanToggle && keepSet.Contains(l)).ToList();
        var hidden = _all.Where(l => l.CanToggle && !keepSet.Contains(l)).ToList();
        _view.SetLayersHidden(hidden.Select(l => l.Name), shown.Select(l => l.Name));
        if (announce)
        {
            Announce("layerFilter.status.kept", shown.Count, keep.Count - shown.Count);
        }
    }

    private void Announce(string key, int count, int unavailable)
    {
        var head = LocalizedText.Of(key, ("n", count));
        _status(unavailable > 0
            ? LocalizedText.Concat(" ", head, LocalizedText.Of("layerFilter.status.skipped", ("n", unavailable)))
            : head);
    }
}
