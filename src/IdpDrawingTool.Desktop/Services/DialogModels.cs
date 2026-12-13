using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Services;

public enum MessageIcon { None, Error, Warning, Info }

public sealed record DialogButton(string Id, string Text, bool IsDefault = false, bool IsCancel = false, string? AutomationId = null);

/// <summary>메시지·확인·오류 대화상자(S-3). 내부 예외 메시지·스택·전체 경로는 담지 않는다(AC-36).</summary>
public sealed record MessageDialogModel(
    string Title,
    MessageIcon Icon,
    IReadOnlyList<string> Lines,
    IReadOnlyList<DialogButton> Buttons,
    string AutomationId,
    string? FileLine = null,
    bool ShowLogHint = false,
    bool ShowLogFolderButton = false,
    string? EmphasisLine = null)
{
    public string? LogHint => ShowLogHint ? Strings.Get("common.logHint") : null;

    public string LogFolderText => Strings.Get("btn.openLogFolder");
}

public sealed record FontReportDialogModel(string FileName, IReadOnlyList<FontReportRow> Rows);

public sealed record StageRow(string Mark, string Name, bool IsCurrent);

public enum ProgressMode { Open, Compare }

/// <summary>열기·비교 진행 대화상자(S-2) 상태: 단계 ✓●○, 막대(결정/비결정), 경과 시간, 취소 중.</summary>
public sealed partial class ProgressDialogModel : ObservableObject
{
    private static readonly ProgressStage[] Order = [ProgressStage.Probe, ProgressStage.Read, ProgressStage.Convert, ProgressStage.PrepareDisplay];

    private static readonly (string Side, ProgressStage Stage)[] CompareOrder =
    [
        ("A", ProgressStage.Probe), ("A", ProgressStage.Read), ("A", ProgressStage.Convert),
        ("B", ProgressStage.Probe), ("B", ProgressStage.Read), ("B", ProgressStage.Convert),
        ("", ProgressStage.Compare),
    ];

    private int _compareStep;

    public ProgressDialogModel(string fileName, Action cancel, ProgressMode mode = ProgressMode.Open)
    {
        FileName = fileName;
        CancelAction = cancel;
        Mode = mode;
        Rebuild();
    }

    public ProgressMode Mode { get; }

    public string Title => Strings.Get(Mode == ProgressMode.Compare ? "dialog.compareProgress.title" : "dialog.progress.title");

    /// <summary>비교 진행: 7단계(A 판별·읽기·변환, B 판별·읽기·변환, 차이 판정) 중 현재 단계와 그 비율.</summary>
    public void SetCompareStep(int step, double? fraction)
    {
        _compareStep = Math.Clamp(step, 0, CompareOrder.Length - 1);
        Fraction = fraction;
        Rebuild();
    }

    public string OverallText => Mode == ProgressMode.Compare ? (_compareStep + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + "/" + CompareOrder.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty;

    public string FileName { get; }

    public Action CancelAction { get; }

    public ObservableCollection<StageRow> Stages { get; } = [];

    [ObservableProperty]
    private ProgressStage _stage = ProgressStage.Probe;

    [ObservableProperty]
    private double? _fraction;

    [ObservableProperty]
    private string _elapsedText = string.Empty;

    [ObservableProperty]
    private bool _isCanceling;

    public bool IsIndeterminate => Fraction is null;

    public string StageText => Fraction is { } f
        ? (f * 100).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "%"
        : (Mode == ProgressMode.Compare ? CompareOrder[_compareStep].Stage : Stage) == ProgressStage.Read ? Strings.Get("label.progress.reading") : string.Empty;

    public double BarValue => (Fraction ?? 0) * 100;

    public string CancelText => Strings.Get(IsCanceling ? "label.progress.canceling" : "btn.cancel");

    public void Update(ProgressInfo info)
    {
        Stage = info.Stage is ProgressStage.Compare ? ProgressStage.PrepareDisplay : info.Stage;
        Fraction = info.Fraction;
        Rebuild();
    }

    public void RequestCancel()
    {
        if (IsCanceling)
        {
            return;
        }

        IsCanceling = true;
        CancelAction();
    }

    partial void OnFractionChanged(double? value)
    {
        OnPropertyChanged(nameof(IsIndeterminate));
        OnPropertyChanged(nameof(StageText));
        OnPropertyChanged(nameof(BarValue));
    }

    partial void OnIsCancelingChanged(bool value) => OnPropertyChanged(nameof(CancelText));

    private void Rebuild()
    {
        Stages.Clear();
        if (Mode == ProgressMode.Compare)
        {
            for (var i = 0; i < CompareOrder.Length; i++)
            {
                var (side, stage) = CompareOrder[i];
                var mark = i < _compareStep ? "✓" : i == _compareStep ? "●" : "○";
                var key = stage switch
                {
                    ProgressStage.Probe => "label.progress.probe",
                    ProgressStage.Read => "label.progress.read",
                    ProgressStage.Convert => "label.progress.convert",
                    _ => "label.progress.diff",
                };
                var name = side.Length == 0 ? Strings.Get(key) : Strings.Get(side == "A" ? "label.progress.sideA" : "label.progress.sideB") + " " + Strings.Get(key);
                Stages.Add(new StageRow(mark, name, i == _compareStep));
            }

            OnPropertyChanged(nameof(StageText));
            OnPropertyChanged(nameof(OverallText));
            return;
        }

        var current = Array.IndexOf(Order, Stage);
        for (var i = 0; i < Order.Length; i++)
        {
            var mark = i < current ? "✓" : i == current ? "●" : "○";
            var key = Order[i] switch
            {
                ProgressStage.Probe => "label.progress.probe",
                ProgressStage.Read => "label.progress.read",
                ProgressStage.Convert => "label.progress.convert",
                _ => "label.progress.prepare",
            };
            Stages.Add(new StageRow(mark, (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ". " + Strings.Get(key), i == current));
        }

        OnPropertyChanged(nameof(StageText));
    }
}

public interface IDialogService
{
    /// <summary>대화상자를 띄우고 누른 버튼 id를 돌려준다(창을 닫으면 취소 버튼 id, 없으면 빈 문자열).</summary>
    Task<string> ShowMessageAsync(MessageDialogModel model);

    /// <summary>진행 대화상자를 띄운다. 돌려준 객체를 Dispose하면 닫힌다.</summary>
    IDisposable ShowProgress(ProgressDialogModel model);

    Task ShowFontReportAsync(FontReportDialogModel model);

    /// <summary>비교 설정(S-5). <c>[비교]</c>를 눌렀으면 true.</summary>
    Task<bool> ShowCompareSetupAsync(CompareSetupViewModel model);

    /// <summary>저장 형식 선택(S-7 b). 취소면 <see cref="SaveVersionViewModel.Action"/>이 Cancel이다.</summary>
    Task<SaveVersionAction> ShowSaveVersionAsync(SaveVersionViewModel model);

    /// <summary>설정(S-8). <c>[확인]</c>이면 true(검증 통과 상태).</summary>
    Task<bool> ShowSettingsAsync(SettingsViewModel model);

    /// <summary>레이어 고르기. 취소면 null.</summary>
    Task<string?> PickLayerAsync(LayerPickerViewModel model);

    /// <summary>색·선종류(S-12). [적용]으로 명령이 성공했으면 true(<see cref="StyleDialogViewModel.Applied"/>).</summary>
    Task<bool> ShowStyleAsync(StyleDialogViewModel model);

    /// <summary>문자 추가·수정 입력 창(S-13, F-31). [확인]으로 설정이 확정되면 true(추가는 <see cref="AddTextViewModel.Draft"/>, 수정은 <see cref="AddTextViewModel.Change"/>).</summary>
    Task<bool> ShowAddTextAsync(AddTextViewModel model);

    /// <summary>심볼 선택·수정 창(S-14, F-43). [확인]으로 설정이 확정되면 true(추가는 <see cref="SymbolViewModel.Draft"/>, 수정은 <see cref="SymbolViewModel.Change"/>).</summary>
    Task<bool> ShowSymbolAsync(SymbolViewModel model);

    /// <summary>내 심볼 만들기·이름 바꾸기·심볼로 저장 입력 창(F-44). [확인]으로 저장까지 끝났으면 true.</summary>
    Task<bool> ShowCreateSymbolAsync(CreateSymbolViewModel model);

    /// <summary>새로 그려서 만들기 작업 도면 창(F-44, AC-317). 닫힐 때까지 기다린다. 저장했으면 <see cref="SymbolWorkViewModel.SavedId"/>가 있다.</summary>
    Task ShowSymbolWorkAsync(SymbolWorkViewModel model);

    /// <summary>도움말·단축키·정보(S-11).</summary>
    Task ShowHelpAsync(HelpViewModel model);
}
