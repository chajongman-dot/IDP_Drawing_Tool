using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;

namespace IdpDrawingTool.Core.Compare;

/// <summary>차이 종류. <see cref="Unchanged"/>는 화면 색 표시용 상태 맵(<see cref="CompareResult.StatusA"/>)에만 나온다.</summary>
public enum DiffKind { Unchanged, Deleted, Added, Changed }

public enum PropertyKey
{
    Geometry, Radius, Layer, Color, Linetype, TextContent, TextHeight, BlockName, InsertPoint, Scale, Rotation, AttributeValue,
    BlockDefinition,

    // 레이어 차이(AC-105)
    LayerOn, LayerFrozen, LayerLocked,
}

/// <summary>바뀐 속성 하나. 위치만 옮겨진 경우 <see cref="Delta"/>에 이동량(B − A)이 담긴다.</summary>
public sealed record PropertyChange(PropertyKey Key, string? Before, string? After, Vector2? Delta = null);

public sealed record EntityDiff(
    int No, DiffKind Kind, EntityKind Type, Handle? HandleA, Handle? HandleB, string Layer, Point2 Location,
    Extents2? BoundsA, Extents2? BoundsB, IReadOnlyList<PropertyChange> Changes);

public sealed record LayerDiff(string Name, DiffKind Kind, IReadOnlyList<PropertyChange> Changes);

public sealed record DiffCounts(int Added, int Deleted, int Changed, int Unchanged);

/// <summary>A 핸들 ↔ B 핸들 대응(AC-66). 제외 레이어로 빠진 쌍은 없다.</summary>
public sealed class MatchMap
{
    private readonly Dictionary<Handle, Handle> _aToB;
    private readonly Dictionary<Handle, Handle> _bToA;

    internal MatchMap(Dictionary<Handle, Handle> aToB)
    {
        _aToB = aToB;
        _bToA = aToB.ToDictionary(kv => kv.Value, kv => kv.Key);
    }

    public int Count => _aToB.Count;

    public IReadOnlyDictionary<Handle, Handle> AToB => _aToB;

    public IReadOnlyDictionary<Handle, Handle> BToA => _bToA;
}

public sealed record CompareOptions
{
    public const double MaxTolerance = AppSettings.MaxTolerance;

    /// <summary>좌표·길이 허용 오차(도면 단위). 범위 0 초과 1000 이하(AC-58, AC-73).</summary>
    public double Tolerance { get; init; } = AppSettings.DefaultTolerance;

    /// <summary>A·B 어느 쪽 레이어든 이 목록에 있으면 결과에서 뺀다(대소문자 무시, AC-74).</summary>
    public IReadOnlySet<string> ExcludedLayers { get; init; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>색·선종류를 비교하지 않는다(레이어는 비교한다, AC-75).</summary>
    public bool GeometryOnly { get; init; }

    public bool IsToleranceValid => double.IsFinite(Tolerance) && Tolerance > 0 && Tolerance <= MaxTolerance;
}

public sealed record CompareResult(
    IReadOnlyList<EntityDiff> Diffs,
    IReadOnlyList<LayerDiff> LayerDiffs,
    DiffCounts Counts,
    MatchMap Matches,
    IReadOnlyDictionary<Handle, DiffKind> StatusA,
    IReadOnlyDictionary<Handle, DiffKind> StatusB,
    bool PaperSpaceIgnored = true);
