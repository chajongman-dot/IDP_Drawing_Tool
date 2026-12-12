using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Desktop.Rendering;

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

    public string IconGlyph => Icon switch
    {
        MessageIcon.Error => Strings.Get("icon.error"),
        MessageIcon.Warning => Strings.Get("icon.warning"),
        MessageIcon.Info => Strings.Get("icon.info"),
        _ => string.Empty,
    };

    public string LogFolderText => Strings.Get("btn.openLogFolder");
}

public sealed record FontReportDialogModel(string FileName, IReadOnlyList<FontReportRow> Rows);

public sealed record StageRow(string Mark, string Name, bool IsCurrent);

/// <summary>열기 진행 대화상자(S-2) 상태: 단계 ✓●○, 막대(결정/비결정), 경과 시간, 취소 중.</summary>
public sealed partial class ProgressDialogModel : ObservableObject
{
    private static readonly ProgressStage[] Order = [ProgressStage.Probe, ProgressStage.Read, ProgressStage.Convert, ProgressStage.PrepareDisplay];

    public ProgressDialogModel(string fileName, Action cancel)
    {
        FileName = fileName;
        CancelAction = cancel;
        Rebuild();
    }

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
        : Stage == ProgressStage.Read ? Strings.Get("label.progress.reading") : string.Empty;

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
}
