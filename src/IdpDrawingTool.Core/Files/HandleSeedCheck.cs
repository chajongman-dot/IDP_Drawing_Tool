using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Files;

/// <summary>열 때 HANDSEED 점검 판정(architecture 3.4, AC-110). 최대 핸들 계산은 어댑터가 한다.</summary>
public static class HandleSeedCheck
{
    /// <summary>HANDSEED ≤ 최대 핸들이면 <see cref="ReadOnlyReason.HandleSeedInvalid"/>, 아니면 null(편집 가능).</summary>
    public static ReadOnlyReason? Evaluate(Handle handleSeed, Handle maxHandle) =>
        handleSeed.Value <= maxHandle.Value ? ReadOnlyReason.HandleSeedInvalid : null;
}
