using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Editing;

/// <summary>편집 결과. 실패(<see cref="Rejected"/>)면 모델·펜딩 핸들·스택은 바뀌지 않는다.</summary>
public sealed record EditResult(ErrorCode? Error, IReadOnlyCollection<Handle> Handles)
{
    public bool IsSuccess => Error is null;

    public static EditResult Ok(IReadOnlyCollection<Handle> handles) => new(null, handles);

    public static EditResult Rejected(ErrorCode code) => new(code, []);
}
