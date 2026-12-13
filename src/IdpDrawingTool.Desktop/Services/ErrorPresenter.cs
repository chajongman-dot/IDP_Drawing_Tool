using System.Text;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Settings;

namespace IdpDrawingTool.Desktop.Services;

/// <summary><see cref="ErrorCode"/> → 문구 사전 문구(S-3). 예외 메시지·스택·전체 경로는 쓰지 않는다(AC-36).</summary>
public static class ErrorPresenter
{
    public static MessageDialogModel Error(ErrorCode code, string? fileName, string? versionLabel = null, bool fromRecent = false)
    {
        var (titleKey, body) = code switch
        {
            ErrorCode.UnsupportedVersion when !string.IsNullOrEmpty(versionLabel) =>
                ("error.UnsupportedVersion.title", Strings.Format("error.UnsupportedVersion", ("fileName", fileName), ("version", versionLabel))),
            ErrorCode.UnsupportedVersion =>
                ("error.UnsupportedVersion.title", Strings.Format("error.UnsupportedVersion.unknown", ("fileName", fileName))),
            ErrorCode.CorruptFile => ("error.CorruptFile.title", Strings.Get("error.CorruptFile")),
            ErrorCode.FileLocked => ("error.FileLocked.title", Strings.Get("error.FileLocked.open")),
            ErrorCode.FileNotFound => ("error.FileNotFound.title", Strings.Get(fromRecent ? "error.FileNotFound.recent" : "error.FileNotFound")),
            ErrorCode.OpenTimeout => ("error.OpenTimeout.title", Strings.Get("error.OpenTimeout")),
            ErrorCode.OutOfMemoryGuard => ("error.OutOfMemoryGuard.title", Strings.Get("error.OutOfMemoryGuard")),
            ErrorCode.DocumentReadOnly => ("error.DocumentReadOnly.title", Strings.Get("error.DocumentReadOnly")),
            _ => ("error.Unexpected.title", Strings.Get("error.Unexpected")),
        };
        return new MessageDialogModel(
            Strings.Get(titleKey),
            MessageIcon.Error,
            [body],
            [new DialogButton("ok", Strings.Get("btn.ok"), IsDefault: true, IsCancel: true, AutomationId: "S3.Error.Ok")],
            "S3.Error." + code,
            FileLine: string.IsNullOrEmpty(fileName) ? null : Strings.Format("label.file", ("fileName", fileName)),
            ShowLogHint: true,
            ShowLogFolderButton: true);
    }

    /// <summary>200MB 초과 확인(S-3 b). 기본 버튼(Enter)은 안전한 쪽인 취소다(AC-34).</summary>
    public static MessageDialogModel LargeFile(long sizeBytes) => new(
        Strings.Get("warn.FileTooLarge.title"),
        MessageIcon.Warning,
        [Strings.Format("warn.FileTooLarge", ("n", Strings.Count(sizeBytes / (1024 * 1024))))],
        [
            new DialogButton("continue", Strings.Get("btn.continueOpen"), AutomationId: "S3.LargeFile.Continue"),
            new DialogButton("cancel", Strings.Get("btn.cancel"), IsDefault: true, IsCancel: true, AutomationId: "S3.LargeFile.Cancel"),
        ],
        "S3.LargeFile");

    public static MessageDialogModel ReadOnlyReason(ReadOnlyReason? reason) => new(
        Strings.Get("dialog.readOnly.title"),
        MessageIcon.Warning,
        [Strings.Get("dialog.readOnly.body"), Strings.Get("dialog.readOnly.hint")],
        [new DialogButton("ok", Strings.Get("btn.ok"), IsDefault: true, IsCancel: true, AutomationId: "S3.ReadOnlyReason.Ok")],
        "S3.ReadOnlyReason",
        EmphasisLine: ReadOnlyNotice(reason));

    public static string ReadOnlyNotice(ReadOnlyReason? reason) => ReadOnlyNoticeText(reason).ToString();

    /// <summary>알림 띠가 쥐는 값(언어를 바꾸면 새 언어로 다시 그려진다).</summary>
    public static LocalizedText ReadOnlyNoticeText(ReadOnlyReason? reason) => LocalizedText.Of(reason switch
    {
        Core.Files.ReadOnlyReason.HandleSeedInvalid => "notice.readOnly.HandleSeedInvalid",
        Core.Files.ReadOnlyReason.HandleCheckFailed => "notice.readOnly.HandleCheckFailed",
        _ => "notice.readOnly.generic",
    });

    /// <summary>구형 헤더(AC1014 이하)의 판 이름. 읽을 수 없거나 모르는 값이면 null(문구 error.UnsupportedVersion.unknown).</summary>
    public static string? LegacyVersionLabel(string path)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var buf = new byte[6];
            if (fs.Read(buf, 0, 6) < 6)
            {
                return null;
            }

            return Encoding.ASCII.GetString(buf) switch
            {
                "AC1014" => "R14",
                "AC1012" => "R13",
                "AC1009" => "R12",
                "AC1006" => "R10",
                _ => null,
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>저장·내보내기 실패 대화상자(S-7, S-3). 예외·경로는 쓰지 않는다.</summary>
    public static MessageDialogModel SaveError(ErrorCode code, string? fileName, bool export = false)
    {
        var (titleKey, bodyKey) = code switch
        {
            ErrorCode.SaveTargetReadOnly when export => ("error.SaveTargetReadOnly.export.title", "error.SaveTargetReadOnly.export"),
            ErrorCode.SaveTargetReadOnly => ("error.SaveTargetReadOnly.title", "error.SaveTargetReadOnly"),
            ErrorCode.FileLocked => ("error.FileLocked.title", "error.FileLocked.save"),
            ErrorCode.UnsupportedSaveVersion => ("error.UnsupportedSaveVersion.title", "error.UnsupportedSaveVersion"),
            ErrorCode.DocumentReadOnly => ("error.DocumentReadOnly.title", "error.DocumentReadOnly"),
            ErrorCode.SaveFailed when export => ("error.SaveFailed.export.title", "error.SaveFailed.export"),
            ErrorCode.SaveFailed => ("error.SaveFailed.title", "error.SaveFailed"),
            _ => ("error.Unexpected.title", "error.Unexpected"),
        };
        var buttons = code == ErrorCode.SaveTargetReadOnly && !export
            ? new[]
            {
                new DialogButton("saveAs", Strings.Get("btn.saveAs"), IsDefault: true, AutomationId: "S7.ReadOnly.SaveAs"),
                new DialogButton("cancel", Strings.Get("btn.cancel"), IsCancel: true, AutomationId: "S7.ReadOnly.Cancel"),
            }
            : [new DialogButton("ok", Strings.Get("btn.ok"), IsDefault: true, IsCancel: true, AutomationId: "S3.Error.Ok")];
        return new MessageDialogModel(
            Strings.Get(titleKey), MessageIcon.Error, [Strings.Get(bodyKey)], buttons, "S3.Error." + code,
            FileLine: string.IsNullOrEmpty(fileName) ? null : Strings.Format("label.file", ("fileName", fileName)),
            ShowLogHint: true, ShowLogFolderButton: true);
    }

    /// <summary>저장 확인(S-7 a): 기본 버튼 저장, Esc 취소.</summary>
    public static MessageDialogModel ConfirmUnsaved(string fileName) => new(
        Strings.Get("confirm.unsaved.title"), MessageIcon.Warning, [Strings.Format("confirm.unsaved", ("fileName", fileName))],
        [
            new DialogButton("save", Strings.Get("btn.save"), IsDefault: true, AutomationId: "S7.Unsaved.Save"),
            new DialogButton("discard", Strings.Get("btn.dontSave"), AutomationId: "S7.Unsaved.DontSave"),
            new DialogButton("cancel", Strings.Get("btn.cancel"), IsCancel: true, AutomationId: "S7.Unsaved.Cancel"),
        ],
        "S7.Unsaved");

    /// <summary>저장 불가 도면 닫기·열기·비교 시작(S-7 f): 기본 버튼 취소.</summary>
    public static MessageDialogModel ConfirmDiscardCorrupted(string fileName) => new(
        Strings.Get("confirm.unsaved.title"), MessageIcon.Warning, [Strings.Format("confirm.discardCorrupted", ("fileName", fileName))],
        [
            new DialogButton("discard", Strings.Get("btn.discardContinue"), AutomationId: "S7.DiscardCorrupted.Discard"),
            new DialogButton("cancel", Strings.Get("btn.cancel"), IsDefault: true, IsCancel: true, AutomationId: "S7.DiscardCorrupted.Cancel"),
        ],
        "S7.DiscardCorrupted");

    /// <summary>정보 손실 경고(S-7 c): 3지선다, 기본 버튼 다른 이름으로 저장.</summary>
    public static MessageDialogModel LossWarning(int count, string? kinds) => new(
        Strings.Get("confirm.lossOnSave.title"), MessageIcon.Warning,
        [Strings.Format("confirm.lossOnSave", ("n", count))],
        [
            new DialogButton("saveAs", Strings.Get("btn.saveAs"), IsDefault: true, AutomationId: "S7.LossWarning.SaveAs"),
            new DialogButton("saveAnyway", Strings.Get("btn.saveAnyway"), AutomationId: "S7.LossWarning.SaveAnyway"),
            new DialogButton("cancel", Strings.Get("btn.cancel"), IsCancel: true, AutomationId: "S7.LossWarning.Cancel"),
        ],
        "S7.LossWarning",
        FileLine: string.IsNullOrEmpty(kinds) ? null : Strings.Format("confirm.lossOnSave.kinds", ("kinds", kinds)));

    /// <summary>세션 오염(S-7 e): 기본 버튼 계속 보기.</summary>
    public static MessageDialogModel SessionCorrupted() => new(
        Strings.Get("confirm.sessionCorrupted.title"), MessageIcon.Error, [Strings.Get("error.SessionCorrupted")],
        [
            new DialogButton("reopen", Strings.Get("btn.closeAndReopen"), AutomationId: "S7.SessionCorrupted.CloseAndReopen"),
            new DialogButton("keep", Strings.Get("btn.keepViewing"), IsDefault: true, IsCancel: true, AutomationId: "S7.SessionCorrupted.KeepViewing"),
        ],
        "S7.SessionCorrupted", ShowLogHint: true, ShowLogFolderButton: true);

    /// <summary>비교 시작 때 보기 도면을 닫아야 할 때의 확인(architecture 9.1). 미저장이면 저장 후 비교 선택 포함.</summary>
    public static MessageDialogModel CloseViewForCompare(string fileName, bool unsaved) => unsaved
        ? new MessageDialogModel(
            Strings.Get("confirm.unsaved.title"), MessageIcon.Warning, [Strings.Format("confirm.closeViewForCompareUnsaved", ("fileName", fileName))],
            [
                new DialogButton("saveThenCompare", Strings.Get("btn.saveThenCompare"), IsDefault: true, AutomationId: "S5.CloseViewUnsaved.SaveThenCompare"),
                new DialogButton("compareWithoutSave", Strings.Get("btn.compareWithoutSave"), AutomationId: "S5.CloseViewUnsaved.CompareWithoutSave"),
                new DialogButton("cancel", Strings.Get("btn.cancel"), IsCancel: true, AutomationId: "S5.CloseViewUnsaved.Cancel"),
            ],
            "S5.CloseViewUnsaved")
        : new MessageDialogModel(
            Strings.Get("confirm.unsaved.title"), MessageIcon.Warning, [Strings.Format("confirm.closeViewForCompare", ("fileName", fileName))],
            [
                new DialogButton("start", Strings.Get("btn.startCompare"), IsDefault: true, AutomationId: "S5.CloseView.StartCompare"),
                new DialogButton("cancel", Strings.Get("btn.cancel"), IsCancel: true, AutomationId: "S5.CloseView.Cancel"),
            ],
            "S5.CloseView");
}
