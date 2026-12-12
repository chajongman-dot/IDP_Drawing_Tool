namespace IdpDrawingTool.Core.Files;

/// <summary>저장 순서 (0)단계 공통 검사(architecture 5.3). 어댑터의 SaveAsync가 맨 앞에서 부른다.</summary>
public static class SavePreconditions
{
    /// <summary>실패면 <see cref="SaveResult.Failure"/>, 통과면 null. 파일은 만지지 않는다.</summary>
    public static SaveResult.Failure? Check(DrawingDocument doc, SaveRequest request)
    {
        ArgumentNullException.ThrowIfNull(doc);
        ArgumentNullException.ThrowIfNull(request);
        if (doc.Edit.IsReadOnly)
        {
            return new SaveResult.Failure(ErrorCode.DocumentReadOnly);
        }

        if (!SaveVersionPolicy.IsWritable(request.Version))
        {
            return new SaveResult.Failure(ErrorCode.UnsupportedSaveVersion);
        }

        return null;
    }
}
