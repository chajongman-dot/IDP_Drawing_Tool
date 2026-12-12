using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Compare;

/// <summary>
/// 두 도면 비교(architecture 5.5, AC-52~AC-75, AC-105). 모형 공간만 비교한다(AC-60, Q-20). 읽기 전용 도면도 비교할 수 있고
/// 입력 모델은 바꾸지 않는다(AC-53). 비교하는 동안 호출자는 두 모델을 편집하지 않아야 한다(S-2 진행 화면이 막는다).
/// </summary>
public sealed class CompareEngine
{
    private readonly ITextMetrics _metrics;

    public CompareEngine(ITextMetrics? metrics = null)
    {
        _metrics = metrics ?? ApproxTextMetrics.Instance;
    }

    /// <summary>
    /// 비교를 백그라운드에서 실행한다. 취소하면 <see cref="OperationCanceledException"/>.
    /// 허용 오차가 범위(0 초과 1000 이하) 밖이면 <see cref="ArgumentOutOfRangeException"/>(설정 검증은 <c>AppSettingsValidator</c>).
    /// </summary>
    public Task<CompareResult> CompareAsync(
        DrawingModel a, DrawingModel b, CompareOptions options, IProgress<ProgressInfo>? progress, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        ArgumentNullException.ThrowIfNull(options);
        if (!options.IsToleranceValid)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "tolerance must be in (0, 1000]");
        }

        return Task.Run(() => Compare(a, b, options, progress, ct), ct);
    }

    /// <summary>동기 비교(시험·성능 측정용). 규칙은 <see cref="CompareAsync"/>와 같다.</summary>
    public CompareResult Compare(DrawingModel a, DrawingModel b, CompareOptions options, IProgress<ProgressInfo>? progress, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        ArgumentNullException.ThrowIfNull(options);
        if (!options.IsToleranceValid)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "tolerance must be in (0, 1000]");
        }

        void Report(double f) => progress?.Report(new ProgressInfo(ProgressStage.Compare, Math.Clamp(f, 0, 1)));
        Report(0);
        var blocks = new BlockChangeCalculator(a, b, options, ct);
        var comparer = new EntityComparer(options.Tolerance, options.GeometryOnly, blocks.IsChanged);
        var matched = EntityMatcher.Match(a.ModelSpace, b.ModelSpace, comparer, ct, Report);
        ct.ThrowIfCancellationRequested();
        Report(0.8);

        var excluded = options.ExcludedLayers;
        var shapesA = new EntityShapes(a, _metrics);
        var shapesB = new EntityShapes(b, _metrics);
        var diffs = new List<EntityDiff>();
        var statusA = new Dictionary<Handle, DiffKind>();
        var statusB = new Dictionary<Handle, DiffKind>();
        var aToB = new Dictionary<Handle, Handle>();
        int unchanged = 0, changedCount = 0, added = 0, deleted = 0;

        foreach (var pair in matched.Pairs)
        {
            if (excluded.Contains(pair.A.Layer) || excluded.Contains(pair.B.Layer))
            {
                continue;
            }

            aToB[pair.A.Handle] = pair.B.Handle;
            if (pair.Changes.Count == 0)
            {
                unchanged++;
                statusA[pair.A.Handle] = DiffKind.Unchanged;
                statusB[pair.B.Handle] = DiffKind.Unchanged;
                continue;
            }

            changedCount++;
            statusA[pair.A.Handle] = DiffKind.Changed;
            statusB[pair.B.Handle] = DiffKind.Changed;
            var boundsB = shapesB.BoundsOf(pair.B);
            diffs.Add(new EntityDiff(
                0, DiffKind.Changed, pair.B.Kind, pair.A.Handle, pair.B.Handle, pair.B.Layer, Location(pair.B, boundsB),
                shapesA.BoundsOf(pair.A), boundsB, pair.Changes));
        }

        foreach (var e in matched.DeletedA)
        {
            if (excluded.Contains(e.Layer))
            {
                continue;
            }

            deleted++;
            statusA[e.Handle] = DiffKind.Deleted;
            var bounds = shapesA.BoundsOf(e);
            diffs.Add(new EntityDiff(0, DiffKind.Deleted, e.Kind, e.Handle, null, e.Layer, Location(e, bounds), bounds, null, []));
        }

        foreach (var e in matched.AddedB)
        {
            if (excluded.Contains(e.Layer))
            {
                continue;
            }

            added++;
            statusB[e.Handle] = DiffKind.Added;
            var bounds = shapesB.BoundsOf(e);
            diffs.Add(new EntityDiff(0, DiffKind.Added, e.Kind, null, e.Handle, e.Layer, Location(e, bounds), null, bounds, []));
        }

        Report(0.9);
        var sorted = Sort(diffs);
        var layerDiffs = LayerComparison.Compare(a, b, options);
        Report(1);
        return new CompareResult(
            sorted, layerDiffs, new DiffCounts(added, deleted, changedCount, unchanged), new MatchMap(aToB), statusA, statusB);
    }

    /// <summary>삭제 → 추가 → 변경, 그다음 Y 내림차순·X 오름차순(AC-71 정렬 [가정]). 같은 위치면 핸들 순. 번호는 이 순서(1부터).</summary>
    private static List<EntityDiff> Sort(List<EntityDiff> diffs)
    {
        static int Rank(DiffKind k) => k switch { DiffKind.Deleted => 0, DiffKind.Added => 1, _ => 2 };
        static ulong Key(EntityDiff d) => (d.HandleA ?? d.HandleB ?? Handle.None).Value;
        var ordered = diffs
            .OrderBy(d => Rank(d.Kind))
            .ThenByDescending(d => d.Location.Y)
            .ThenBy(d => d.Location.X)
            .ThenBy(Key)
            .ThenBy(d => d.HandleB?.Value ?? 0)
            .ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i] = ordered[i] with { No = i + 1 };
        }

        return ordered;
    }

    /// <summary>대표점: 선=중점, 원·호=중심, 문자·블록=삽입점, 그 밖=경계 상자 중심.</summary>
    internal static Point2 Location(Entity e, Extents2? bounds) => e switch
    {
        LineEntity l => new Point2((l.Start.X + l.End.X) / 2, (l.Start.Y + l.End.Y) / 2),
        CircleEntity c => c.Center,
        ArcEntity a => a.Center,
        TextEntity t => t.Insert,
        MTextEntity m => m.Insert,
        InsertEntity i => i.Insert,
        _ => bounds is { } b ? b.Center() : new Point2(0, 0),
    };
}

/// <summary>레이어 정의 비교(AC-105). 도면 설정(단위·한계 등)은 보지 않는다.</summary>
internal static class LayerComparison
{
    public static List<LayerDiff> Compare(DrawingModel a, DrawingModel b, CompareOptions options)
    {
        var result = new List<LayerDiff>();
        foreach (var la in a.Layers.Values)
        {
            if (options.ExcludedLayers.Contains(la.Name))
            {
                continue;
            }

            if (!b.Layers.TryGetValue(la.Name, out var lb))
            {
                result.Add(new LayerDiff(la.Name, DiffKind.Deleted, []));
                continue;
            }

            var changes = new List<PropertyChange>();
            if (!options.GeometryOnly)
            {
                if (la.Color != lb.Color)
                {
                    changes.Add(new PropertyChange(PropertyKey.Color, ColorText(la.Color), ColorText(lb.Color)));
                }

                if (!string.Equals(la.Linetype, lb.Linetype, StringComparison.OrdinalIgnoreCase))
                {
                    changes.Add(new PropertyChange(PropertyKey.Linetype, la.Linetype, lb.Linetype));
                }
            }

            AddFlag(changes, PropertyKey.LayerOn, la.IsOn, lb.IsOn);
            AddFlag(changes, PropertyKey.LayerFrozen, la.IsFrozen, lb.IsFrozen);
            AddFlag(changes, PropertyKey.LayerLocked, la.IsLocked, lb.IsLocked);
            if (changes.Count > 0)
            {
                result.Add(new LayerDiff(lb.Name, DiffKind.Changed, changes));
            }
        }

        foreach (var lb in b.Layers.Values)
        {
            if (!a.Layers.ContainsKey(lb.Name) && !options.ExcludedLayers.Contains(lb.Name))
            {
                result.Add(new LayerDiff(lb.Name, DiffKind.Added, []));
            }
        }

        return [.. result.OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)];
    }

    private static void AddFlag(List<PropertyChange> changes, PropertyKey key, bool before, bool after)
    {
        if (before != after)
        {
            changes.Add(new PropertyChange(key, before ? "true" : "false", after ? "true" : "false"));
        }
    }

    private static string ColorText(CadColor c) => c.Kind switch
    {
        ColorKind.ByLayer => "ByLayer",
        ColorKind.ByBlock => "ByBlock",
        ColorKind.Aci => c.Aci.ToString(System.Globalization.CultureInfo.InvariantCulture),
        _ => $"#{c.R:X2}{c.G:X2}{c.B:X2}",
    };
}
