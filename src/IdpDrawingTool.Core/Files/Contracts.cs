using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Files;

public enum ProgressStage { Probe, Read, Convert, PrepareDisplay, Compare }

public sealed record ProgressInfo(ProgressStage Stage, double? Fraction);

/// <summary>읽기 전용으로 열린 사유(architecture 3.4).</summary>
public enum ReadOnlyReason
{
    /// <summary>HANDSEED ≤ 파일 안 최대 핸들.</summary>
    HandleSeedInvalid,

    /// <summary>점검 자체가 예외로 끝남 [가정: 점검 못 한 파일은 읽기 전용이 안전].</summary>
    HandleCheckFailed,
}

public sealed record ProbeResult(DwgVersion? Version, long SizeBytes, bool IsReadable, ErrorCode? Error);

public sealed record OpenOptions
{
    public bool RetainForSave { get; init; } = true;

    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(120);

    public bool SizeWarningAccepted { get; init; }
}

public sealed record LoadReport(
    DwgVersion Version,
    IReadOnlyDictionary<string, int> SkippedEntities,
    IReadOnlyList<string> ExternalReferences,
    int UnreadInfoCount,
    IReadOnlyList<string> FontsUsed,
    ReadOnlyReason? ReadOnlyReason);

public abstract record OpenResult
{
    private OpenResult()
    {
    }

    public sealed record Success(DrawingDocument Document, LoadReport Report) : OpenResult;

    public sealed record Failure(ErrorCode Code, string? FileName) : OpenResult;
}

public sealed record SaveRequest(string TargetPath, DwgVersion Version, bool IsSaveAs, bool LossWarningAccepted);

public abstract record SaveResult
{
    private SaveResult()
    {
    }

    public sealed record Success(string SavedPath, DwgVersion SavedVersion, bool BackupCreated, int RemappedHandleCount) : SaveResult;

    public sealed record Failure(ErrorCode Code) : SaveResult;

    /// <summary>AC-81: 읽지 못한 정보가 있어 UI가 3지선다 후 다시 호출해야 함.</summary>
    public sealed record NeedsConfirmation(int UnreadInfoCount) : SaveResult;
}

/// <summary>어댑터(Dwg)가 소유하는 불투명 세션. Core·Desktop은 저장 때 돌려줄 뿐 내용을 모른다(3.2).</summary>
public interface IFormatSession
{
}

public sealed record SourceInfo(string FullPath, DwgVersion Version, DateTime LastWriteUtc);

/// <summary>열린 도면. <see cref="Edit"/>의 읽기 전용 여부는 열 때 HANDSEED 점검 결과다.</summary>
public sealed class DrawingDocument
{
    public DrawingDocument(DrawingModel model, SourceInfo source, EditSession edit, IFormatSession? formatSession = null)
    {
        Model = model;
        Source = source;
        Edit = edit;
        FormatSession = formatSession;
    }

    public DrawingModel Model { get; }

    /// <summary>저장 성공 시 저장한 버전으로 갱신된다(AC-108).</summary>
    public SourceInfo Source { get; set; }

    public IFormatSession? FormatSession { get; }

    public EditSession Edit { get; }
}

public interface IDrawingFileService
{
    IReadOnlyList<DwgVersion> WritableVersions { get; }

    DwgVersion DefaultSaveVersion { get; }

    Task<ProbeResult> ProbeAsync(string path, CancellationToken ct);

    Task<OpenResult> OpenAsync(string path, OpenOptions options, IProgress<ProgressInfo> progress, CancellationToken ct);

    Task<SaveResult> SaveAsync(DrawingDocument doc, SaveRequest request, CancellationToken ct);
}
