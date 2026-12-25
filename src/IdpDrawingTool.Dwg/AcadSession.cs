using ACadSharp;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Dwg;

/// <summary>
/// 어댑터가 소유하는 열린 도면 세션. 읽은 <see cref="CadDocument"/>를 그대로 보관한다(architecture 3.3).
/// Core·Desktop은 이 형식을 모른다.
/// </summary>
internal sealed class AcadSession : IFormatSession
{
    public AcadSession(CadDocument document, int unreadInfoCount, bool isReadOnly)
    {
        Document = document;
        UnreadInfoCount = unreadInfoCount;
        IsReadOnly = isReadOnly;
    }

    public CadDocument Document { get; }

    /// <summary>저장하면 사라질 수 있는 정보 수(열 때 정해짐, AC-81).</summary>
    public int UnreadInfoCount { get; }

    public bool IsReadOnly { get; }

    /// <summary><c>Add</c> 예외로 문서가 오염됨. 이후 저장은 모두 거부한다(3.3).</summary>
    public bool IsCorrupted { get; private set; }

    /// <summary>이번 세션에서 .bak 을 이미 만든 경로(AC-80, 처음 한 번만).</summary>
    public HashSet<string> BackedUpPaths { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// <c>Add</c>는 끝났지만 <c>EditSession.ApplyHandleRemap</c>이 아직 안 된 임시 ID → 실제 핸들.
    /// 반영이 중간에 실패해도 다시 <c>Add</c>하지 않기 위한 표(3.3).
    /// </summary>
    public Dictionary<Handle, Handle> StashedRemap { get; } = [];

    /// <summary>
    /// 객체 핸들 → 처음 손대기 전 상태(해치 무늬·스플라인 접선·치수 *D 블록). 회전을 읽은 직후 상태에서 다시 계산해
    /// 같은 결과를 내기 위해 세션 동안 유지한다(<see cref="Writing.WriteContext"/>).
    /// 항목을 개별로 지우지 않는다: 저장 성공 뒤에도 Undo 스택이 남아(AC-86) 되돌린 상태를 다시 저장할 때 필요하다.
    /// 세션 객체와 함께 해제되므로 도면을 닫거나 다시 읽으면(새 세션) 비워진다(architecture 16절, 리뷰 r1 R3).
    /// 복사본은 원본의 항목을 물려받는다(<c>EntityWriter.Created.InheritedOriginal</c>, 리뷰 r1 B1).
    /// </summary>
    public Dictionary<ulong, object> Originals { get; } = [];

    /// <summary>
    /// 저장 반영에서 문서에서 지운 객체(원래 핸들 → 객체). 실행 취소·다시 실행으로 되살릴 때의 복제 원본이자,
    /// 그 객체를 원본으로 삼는 새 객체의 상속 원본이다(architecture 5.19.2). 선·원·호·폴리선만 둔다.
    /// </summary>
    public Dictionary<ulong, ACadSharp.Entities.Entity> Removed { get; } = [];

    public void MarkCorrupted() => IsCorrupted = true;
}
