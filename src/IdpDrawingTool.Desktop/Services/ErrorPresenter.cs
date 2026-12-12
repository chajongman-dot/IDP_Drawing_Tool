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

    public static string ReadOnlyNotice(ReadOnlyReason? reason) => Strings.Get(reason switch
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
}
