using Avalonia;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.Tools;

public enum ZoomWindowState { Idle, WaitFirstCorner, WaitSecondCorner }

/// <summary>상태 표시줄에 보일 일시 메시지(문구 키는 ui-guide 11.3b <c>zoom.*</c>).</summary>
public sealed record ZoomMessage(string Key, string Text, int Seconds);

/// <summary>
/// 구역 확대 도구의 상태 기계(F-39, architecture 5.7.1). 보기 기능이라 Core 명령·실행 취소 단계·변경 표시를 만들지 않는다.
/// 포인터 이벤트는 선택 도구보다 먼저 받아 소비한다(호출자가 <see cref="IsActive"/>이면 이 도구로 넘긴다).
/// 첫 모서리는 도면 좌표로 보관해 대기 중 휠 확대·이동을 해도 사각형이 도면에 붙어 있다.
/// </summary>
public sealed class ZoomWindowTool
{
    /// <summary>끌기와 클릭을 가르는 화면 거리(DIP). 구역 최소 크기와 같은 값(architecture 5.7.1, Q-30).</summary>
    public const double DragPixels = 4;

    private readonly Func<bool> _hasDocument;
    private readonly Func<bool> _editActive;
    private readonly Viewport? _default;
    private Viewport? _active;
    private Point2 _first;
    private bool _pressed;
    private Point? _cursor;

    /// <param name="hasDocument">도면(또는 비교 결과)이 열려 있는지.</param>
    /// <param name="editActive">편집 명령이 진행 중인지(진행 중이면 시작 불가).</param>
    /// <param name="defaultViewport">포인터 이벤트에 화면을 따로 주지 않을 때 쓰는 화면(S-4). 비교 화면은 null로 두고 이벤트마다 준다.</param>
    public ZoomWindowTool(Func<bool> hasDocument, Func<bool> editActive, Viewport? defaultViewport = null)
    {
        _hasDocument = hasDocument;
        _editActive = editActive;
        _default = defaultViewport;
    }

    public ZoomWindowState State { get; private set; }

    public bool IsActive => State != ZoomWindowState.Idle;

    /// <summary>지정을 시작한 화면(사각형은 이 화면에만 그린다). 시작 전·완료 뒤 null.</summary>
    public Viewport? ActiveViewport => _active;

    /// <summary>지정 중인 화면 좌표 사각형(둘째 모서리 대기 중에만).</summary>
    public Rect? Preview
    {
        get
        {
            if (State != ZoomWindowState.WaitSecondCorner || _active is not { } vp || _cursor is not { } c)
            {
                return null;
            }

            var (fx, fy) = vp.ToScreen(_first);
            return new Rect(new Point(Math.Min(fx, c.X), Math.Min(fy, c.Y)), new Point(Math.Max(fx, c.X), Math.Max(fy, c.Y)));
        }
    }

    /// <summary>상태 표시줄에 지속해서 보일 안내 문구 키(<c>zoom.first</c>/<c>zoom.second</c>), 없으면 null.</summary>
    public string? PromptKey => State switch
    {
        ZoomWindowState.WaitFirstCorner => "zoom.first",
        ZoomWindowState.WaitSecondCorner => "zoom.second",
        _ => null,
    };

    /// <summary>상태·사각형이 바뀜(다시 그리기, 막대 눌림, 상태 표시줄).</summary>
    public event EventHandler? Changed;

    /// <summary>끝남: 결과, 취소는 null. 성공·한계는 Idle로 돌아간 뒤, <see cref="ZoomWindowResult.TooSmall"/>은 상태를 유지하므로 알리지 않는다.</summary>
    public event EventHandler<ZoomWindowResult?>? Finished;

    /// <summary>일시 메시지(zoom.tooSmall·zoom.busy·zoom.cancelledByCommand·status.zoomLimitIn/Out).</summary>
    public event EventHandler<ZoomMessage>? Message;

    /// <summary>읽기 전용·저장 중·배치 탭과 무관하다(<c>IsEditAllowed</c> 비적용). 도면이 있고 편집 명령이 진행 중이 아닐 때만.</summary>
    public bool CanStart => _hasDocument() && !_editActive();

    /// <summary>시작한다. 편집 명령 진행 중이면 반응 없이 안내(zoom.busy 3초)만 보인다. 이미 지정 중이면 그대로 둔다.</summary>
    public bool Start()
    {
        if (!_hasDocument())
        {
            return false;
        }

        if (_editActive())
        {
            Notify("zoom.busy", 3);
            return false;
        }

        if (IsActive)
        {
            return true;
        }

        State = ZoomWindowState.WaitFirstCorner;
        Reset();
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>취소(Esc 포함). 뷰는 바꾸지 않는다. <paramref name="byCommand"/>면 "편집 명령 때문에 취소" 안내를 보인다.</summary>
    public void Cancel(bool byCommand = false)
    {
        if (!IsActive)
        {
            return;
        }

        State = ZoomWindowState.Idle;
        Reset();
        Changed?.Invoke(this, EventArgs.Empty);
        Finished?.Invoke(this, null);
        if (byCommand)
        {
            Notify("zoom.cancelledByCommand", 3);
        }
    }

    public bool Escape()
    {
        if (!IsActive)
        {
            return false;
        }

        Cancel();
        return true;
    }

    /// <summary>왼쪽 단추를 눌렀을 때. 도구가 이벤트를 소비하면 true(선택 도구로 넘기지 않는다).</summary>
    public bool PointerDown(Point screen, Viewport? on = null)
    {
        if (!IsActive)
        {
            return false;
        }

        var vp = on ?? _default;
        if (vp is null)
        {
            return true;
        }

        if (State == ZoomWindowState.WaitFirstCorner)
        {
            _active = vp;
            _first = vp.ToWorld(screen.X, screen.Y);
            _pressed = true;
            _cursor = screen;
            State = ZoomWindowState.WaitSecondCorner;
            Changed?.Invoke(this, EventArgs.Empty);
        }
        else if (!_pressed && ReferenceEquals(vp, _active))
        {
            Complete(screen); // 두 번 클릭의 둘째 클릭
        }

        return true;
    }

    public bool PointerMove(Point screen, Viewport? on = null)
    {
        if (!IsActive)
        {
            return false;
        }

        var vp = on ?? _default;
        if (State == ZoomWindowState.WaitSecondCorner && ReferenceEquals(vp, _active))
        {
            _cursor = screen;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        return true;
    }

    /// <summary>단추를 놓았을 때: 첫 모서리에서 4픽셀 이상 끌었으면 둘째 모서리로 확정, 아니면 두 번 클릭을 기다린다.</summary>
    public bool PointerUp(Point screen, Viewport? on = null)
    {
        if (!IsActive)
        {
            return false;
        }

        if (_pressed)
        {
            _pressed = false;
            if (State == ZoomWindowState.WaitSecondCorner && _active is { } vp)
            {
                var (fx, fy) = vp.ToScreen(_first);
                var dist = Math.Sqrt(((screen.X - fx) * (screen.X - fx)) + ((screen.Y - fy) * (screen.Y - fy)));
                if (dist >= DragPixels)
                {
                    Complete(screen);
                }
            }
        }

        return true;
    }

    private void Complete(Point screen)
    {
        var vp = _active!;
        var result = vp.ZoomToWindow(_first, vp.ToWorld(screen.X, screen.Y), DragPixels);
        if (result == ZoomWindowResult.TooSmall)
        {
            // 상태를 유지하고 첫 모서리부터 다시(AC-166).
            State = ZoomWindowState.WaitFirstCorner;
            _pressed = false;
            _cursor = null;
            Changed?.Invoke(this, EventArgs.Empty);
            Notify("zoom.tooSmall", 5);
            return;
        }

        State = ZoomWindowState.Idle;
        var limit = result == ZoomWindowResult.AppliedAtLimit
            ? (vp.PixelsPerUnit <= Viewport.MinScale ? "status.zoomLimitOut" : "status.zoomLimitIn")
            : null;
        Reset();
        _active = vp;
        Changed?.Invoke(this, EventArgs.Empty);
        Finished?.Invoke(this, result);
        _active = null;
        if (limit is not null)
        {
            Notify(limit, 5);
        }
    }

    private void Reset()
    {
        _pressed = false;
        _cursor = null;
        _active = null;
    }

    private void Notify(string key, int seconds) => Message?.Invoke(this, new ZoomMessage(key, Strings.Get(key), seconds));
}
