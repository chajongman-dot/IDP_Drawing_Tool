using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Core.Snapping;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>
/// 직교·객체 스냅 설정의 공유 상태(architecture 5.18.4). 주 창이 하나 만들어 모든 도면 화면(심볼 작업 창 포함)이 같이 읽는다.
/// 바뀌면 <see cref="Changed"/>를 내고 주 창이 즉시 설정 파일에 저장한다(AC-459).
/// </summary>
public sealed class DraftingSettings : ViewModelBase
{
    private bool _ortho;
    private SnapDefaults _snap;

    public DraftingSettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _ortho = settings.Ortho;
        _snap = settings.Snap;
    }

    public event EventHandler? Changed;

    public bool Ortho { get => _ortho; set => Set(value, _snap); }

    public SnapDefaults Snap => _snap;

    public bool SnapEnabled { get => _snap.Enabled; set => Set(_ortho, _snap with { Enabled = value }); }

    public bool Endpoint { get => _snap.Endpoint; set => Set(_ortho, _snap with { Endpoint = value }); }

    public bool Midpoint { get => _snap.Midpoint; set => Set(_ortho, _snap with { Midpoint = value }); }

    public bool Center { get => _snap.Center; set => Set(_ortho, _snap with { Center = value }); }

    public bool Intersection { get => _snap.Intersection; set => Set(_ortho, _snap with { Intersection = value }); }

    public bool Quadrant { get => _snap.Quadrant; set => Set(_ortho, _snap with { Quadrant = value }); }

    public bool Perpendicular { get => _snap.Perpendicular; set => Set(_ortho, _snap with { Perpendicular = value }); }

    public bool Tangent { get => _snap.Tangent; set => Set(_ortho, _snap with { Tangent = value }); }

    /// <summary>지금 유효한 스냅 종류(전체가 꺼져 있으면 없음).</summary>
    public SnapModes Modes => SnapModesExtensions.FromSettings(_snap);

    public string OrthoText => Strings.Get(_ortho ? "status.orthoOn" : "status.orthoOff");

    public string SnapText => Strings.Get(_snap.Enabled ? "status.snapOn" : "status.snapOff");

    /// <summary>스냅 글자의 툴팁: 켜 둔 종류(전체가 꺼져 있어도 조합은 보인다).</summary>
    public string SnapTip
    {
        get
        {
            var on = SnapModesExtensions.FromSettings(_snap with { Enabled = true });
            var names = Enum.GetValues<SnapKind>().Where(k => on.HasFlag(Enum.Parse<SnapModes>(k.ToString())))
                .Select(k => Strings.Get("status.snapKind." + k)).ToList();
            return Strings.Format("status.snapTip", ("kinds", names.Count > 0 ? string.Join(", ", names) : Strings.Get("status.snapNone")));
        }
    }

    public void Load(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Set(settings.Ortho, settings.Snap);
    }

    public AppSettings ApplyTo(AppSettings settings) => settings with { Ortho = _ortho, Snap = _snap };

    private void Set(bool ortho, SnapDefaults snap)
    {
        if (ortho == _ortho && snap == _snap)
        {
            return;
        }

        _ortho = ortho;
        _snap = snap;
        OnPropertyChanged(string.Empty);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
