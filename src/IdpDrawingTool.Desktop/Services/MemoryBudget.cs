namespace IdpDrawingTool.Desktop.Services;

/// <summary>
/// 보기 + 비교 동시 메모리 예산(architecture 9.1). <c>예상 = (캐시 해제 후 작업 집합) + k × (A 크기 + B 크기)</c>이고
/// 예상이 1.5GB 이하면 보기 도면을 유지하며 비교한다(경계값 같음은 유지). 작업 집합·k는 시험이 바꿔 끼운다.
/// </summary>
public interface IMemoryBudget
{
    long EstimateBytes(long sizeA, long sizeB);

    bool IsWithinBudget(long sizeA, long sizeB);
}

public sealed class MemoryBudget(Func<long>? workingSet = null, double multiplier = MemoryBudget.DefaultMultiplier, long limitBytes = MemoryBudget.DefaultLimitBytes) : IMemoryBudget
{
    /// <summary>비교 모드 파일 1바이트당 메모리 배수. 측정 전 임시값 25 [가정, SP-3에서 확정].</summary>
    public const double DefaultMultiplier = 25;

    public const long DefaultLimitBytes = 1_610_612_736; // 1.5GB

    private readonly Func<long> _workingSet = workingSet ?? (() => Environment.WorkingSet);

    public long EstimateBytes(long sizeA, long sizeB) => _workingSet() + (long)(multiplier * (sizeA + sizeB));

    public bool IsWithinBudget(long sizeA, long sizeB) => EstimateBytes(sizeA, sizeB) <= limitBytes;
}
