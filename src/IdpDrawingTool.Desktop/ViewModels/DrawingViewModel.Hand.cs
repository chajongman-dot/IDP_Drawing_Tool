namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>
/// 손 도구(F-42, AC-257~AC-282): 켜 두는 보기 토글. 켜진 동안 캔버스의 왼쪽 끌기는 화면 이동만 하고 선택·창 선택·끌어서 이동·편집은 하지 않는다.
/// 도면 데이터·실행 취소·변경 표시와 무관하며 저장하지 않는다(도면을 닫거나 교체하면 새 인스턴스라 꺼짐).
/// </summary>
public sealed partial class DrawingViewModel
{
    private bool _isHandMode;

    /// <summary>손 도구가 켜져 있는가.</summary>
    public bool IsHandMode => _isHandMode;

    /// <summary>켜짐 상태가 바뀌었다(막대·메뉴·커서·안내 갱신용).</summary>
    public event EventHandler? HandModeChanged;

    /// <summary>
    /// 켜고 끈다(막대·메뉴·H 공통). 켤 때 진행 중인 편집·측정·구역 지정은 취소한다(AC-276).
    /// 읽기 전용·저장 중에도 동작한다(보기 기능, AC-259). 끌어서 이동 중에는 Esc만 받는다.
    /// </summary>
    public bool ToggleHand()
    {
        if (IsDragMoving)
        {
            return false;
        }

        if (_isHandMode)
        {
            EndHand();
            return true;
        }

        if (Edit.IsActive)
        {
            Edit.Cancel();
        }

        Measure.Cancel();
        ZoomTool.Cancel(byCommand: true);
        _isHandMode = true;
        RaiseHandChanged();
        return true;
    }

    /// <summary>손 도구를 끈다(Esc·선택 단추·다른 명령 시작). 이미 꺼져 있으면 아무 일도 없다.</summary>
    public void EndHand()
    {
        if (!_isHandMode)
        {
            return;
        }

        _isHandMode = false;
        RaiseHandChanged();
    }

    private void RaiseHandChanged()
    {
        OnPropertyChanged(nameof(IsHandMode));
        OnPropertyChanged(nameof(Prompt));
        OverlayInvalidated?.Invoke(this, EventArgs.Empty);
        HandModeChanged?.Invoke(this, EventArgs.Empty);
    }
}
