using CommunityToolkit.Mvvm.Input;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.Tools;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>
/// 구역 확대(F-39, ui-guide S-4·S-6 구역 확대): 시작 명령·상태 표시줄 연결. 보기 기능이라 편집 가능 여부(<c>IsEditEnabled</c>)와 무관하다.
/// 막대 단추(S4.EditBar.ZoomWindow)는 단위 ⑤가 <see cref="StartZoomWindowCommand"/>에 바인딩하고 눌림은 <see cref="IsZoomWindowActive"/>를 읽는다.
/// </summary>
public sealed partial class MainWindowViewModel
{
    private string? _zoomPromptShown;

    /// <summary>구역 지정 중(첫·둘째 모서리 대기). 막대·도구 모음 단추 눌림 표시.</summary>
    public bool IsZoomWindowActive => Compare?.ZoomTool.IsActive ?? Drawing?.ZoomTool.IsActive ?? false;

    /// <summary>구역 확대 단추 활성: 도면(또는 비교)이 있고 편집 명령이 진행 중이 아닐 때. 읽기 전용·저장 중과 무관(AC-168).</summary>
    public bool IsZoomWindowEnabled => Compare is not null || (Drawing is { } d && (!d.Edit.IsActive || d.Edit.IsRepeatTool));

    /// <summary>구역 확대 단추 툴팁: 비활성이면 이유 한 줄 + 이름(단축키).</summary>
    public string ZoomWindowTip
    {
        get
        {
            var name = Strings.Format("tip.editbar.format", ("name", Strings.Get("tool.zoomWindow")), ("key", "Z"));
            return IsZoomWindowEnabled ? name : Strings.Get("tip.editbar.zoomBusy") + "\n" + name;
        }
    }

    /// <summary>시작 명령(막대·메뉴·Z 공통). 비교 화면이 열려 있으면 비교 쪽 도구를 시작한다.</summary>
    [RelayCommand]
    private void StartZoomWindow()
    {
        if (Compare is { } c)
        {
            c.StartZoomWindow();
        }
        else
        {
            Drawing?.StartZoomWindow();
        }
    }

    // ---- 손 도구(F-42): 막대 단추·보기 메뉴·H 키 공통. 도면(S-4)과 비교 화면(S-6) 어느 쪽이 열려 있든 같은 명령. ----

    /// <summary>손 도구가 켜져 있는가(막대 눌림·메뉴 체크).</summary>
    public bool IsHandActive => Compare?.IsHandMode ?? Drawing?.IsHandMode ?? false;

    /// <summary>손 도구 단추·메뉴 활성: 도면 또는 비교 화면이 있을 때. 읽기 전용·저장 중과 무관(AC-259).</summary>
    public bool IsHandEnabled => Compare is not null || Drawing is not null;

    [RelayCommand]
    private void ToggleHand()
    {
        if (Compare is { } c)
        {
            c.ToggleHand();
        }
        else
        {
            Drawing?.ToggleHand();
        }
    }

    private void OnCompareHandChanged(object? sender, EventArgs e)
    {
        NotifyEditBar();
        if (Compare?.IsHandMode == true)
        {
            ShowPersistentStatus(LocalizedText.Of("prompt.hand"));
        }
        else if (StatusMessage == Strings.Get("prompt.hand"))
        {
            ShowPersistentStatus(LocalizedText.Of("status.ready"));
        }
    }

    private void AttachZoom(DrawingViewModel d)
    {
        d.ZoomMessageRequested += OnZoomMessage;
        d.ZoomTool.Changed += OnZoomToolChanged;
    }

    private void DetachZoom(DrawingViewModel d)
    {
        d.ZoomMessageRequested -= OnZoomMessage;
        d.ZoomTool.Changed -= OnZoomToolChanged;
    }

    partial void OnCompareChanged(CompareWorkspaceViewModel? oldValue, CompareWorkspaceViewModel? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.ZoomTool.Changed -= OnZoomToolChanged;
            oldValue.ZoomTool.Cancel();
            oldValue.EndHand(); // 비교를 닫을 때 손 도구 안내가 남지 않게(핸들러가 아직 연결돼 있어 안내를 거둔다).
            oldValue.HandModeChanged -= OnCompareHandChanged;
        }

        if (newValue is not null)
        {
            newValue.ZoomTool.Changed += OnZoomToolChanged;
            newValue.HandModeChanged += OnCompareHandChanged;
            Drawing?.EndHand(); // 비교 화면으로 들어가면 도면의 손 도구는 꺼진다(AC-263).
            Drawing?.Edit.EndRepeatTool(); // 그리기 도구도 꺼진다(AC-431).
        }

        NotifyZoomState();
    }

    private void OnZoomMessage(object? sender, ZoomMessage m) => SetStatus(LocalizedText.Of(m.Key), m.Seconds);

    private void OnZoomToolChanged(object? sender, EventArgs e)
    {
        NotifyZoomState();
        var key = (sender as ZoomWindowTool)?.PromptKey;
        if (key is not null)
        {
            // 지정 중 안내는 단계가 바뀔 때까지 사라지지 않는다(지속 표시).
            ShowPersistentStatus(LocalizedText.Of(key));
            _zoomPromptShown = key;
        }
        else if (_zoomPromptShown is not null)
        {
            // 끝났거나 취소됨: 안내가 아직 떠 있으면 기본 상태로(뒤이어 오는 일시 메시지가 있으면 그것이 덮는다).
            if (StatusMessage == Strings.Get(_zoomPromptShown))
            {
                ShowPersistentStatus(LocalizedText.Of("status.ready"));
            }

            _zoomPromptShown = null;
        }
    }

    private void NotifyZoomState()
    {
        OnPropertyChanged(nameof(IsBarSelectActive));
        OnPropertyChanged(nameof(IsHandActive));
        OnPropertyChanged(nameof(IsHandEnabled));
        OnPropertyChanged(nameof(BarHandTip));
        OnPropertyChanged(nameof(IsZoomWindowActive));
        OnPropertyChanged(nameof(IsZoomWindowEnabled));
        OnPropertyChanged(nameof(ZoomWindowTip));
    }

    /// <summary>시간이 지나도 사라지지 않는 상태 표시줄 문구(진행 중 안내).</summary>
    private void ShowPersistentStatus(LocalizedText message)
    {
        _statusCts?.Cancel();
        SetStatusValue(message);
    }

    /// <summary>일시 메시지가 끝난 뒤 보일 문구: 구역 지정 중이면 그 안내, 아니면 기본 상태.</summary>
    private LocalizedText StatusAfterTransient() =>
        (Compare?.ZoomTool ?? Drawing?.ZoomTool) is { PromptKey: { } key } ? LocalizedText.Of(key) : LocalizedText.Of("status.ready");
}
