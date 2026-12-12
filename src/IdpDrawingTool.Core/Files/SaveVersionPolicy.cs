namespace IdpDrawingTool.Core.Files;

public sealed record SaveVersionDecision(DwgVersion InitialVersion, bool NeedsVersionChoice, bool ShowDowngradeNotice);

/// <summary>저장 버전 정책(architecture 5.3, AC-78·AC-107·AC-108). AC1015·AC1018은 열기 전용이다.</summary>
public static class SaveVersionPolicy
{
    /// <summary>기본 저장 버전 [가정: ZWCAD 2024 열림은 사람 확인 대기].</summary>
    public const DwgVersion DefaultSaveVersion = DwgVersion.AC1032;

    public static IReadOnlyList<DwgVersion> WritableVersions { get; } =
        [DwgVersion.AC1021, DwgVersion.AC1024, DwgVersion.AC1027, DwgVersion.AC1032];

    public static bool IsWritable(DwgVersion version) => WritableVersions.Contains(version);

    /// <summary>
    /// 원본이 쓰기 가능(AC1021 이상)이면 다른 이름으로 저장이어도 원본 형식 그대로 제안하고 선택 창은 없다.
    /// 원본이 AC1015·AC1018이면 기본 버전과 선택 창·안내가 필요하다(<paramref name="isSaveAs"/>와 무관).
    /// </summary>
    public static SaveVersionDecision Resolve(DwgVersion sourceVersion, bool isSaveAs)
    {
        _ = isSaveAs; // 대상 경로·.bak 처리에만 영향을 주고 버전 결정에는 영향이 없다.
        return IsWritable(sourceVersion)
            ? new SaveVersionDecision(sourceVersion, false, false)
            : new SaveVersionDecision(DefaultSaveVersion, true, true);
    }
}
