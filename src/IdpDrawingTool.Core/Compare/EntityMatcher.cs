using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Compare;

internal sealed record MatchedPair(Entity A, Entity B, IReadOnlyList<PropertyChange> Changes);

internal sealed record MatchOutput(List<MatchedPair> Pairs, List<Entity> DeletedA, List<Entity> AddedB);

/// <summary>
/// 대응 찾기(AC-56). ① 핸들·종류가 같으면 대응(속성 비교로 동일/변경). ② ①의 나머지끼리만 종류·레이어·기하가 허용 오차 안에서
/// 모두 같은 쌍을 핸들 오름차순으로 1:1 "동일" 대응(변경은 만들지 않는다). ③ 나머지는 삭제/추가.
/// 격자 버킷(칸 = 2×허용 오차, 이웃 9칸 탐색)으로 평균 O(n)이고 정렬 비용 O(n log n)이다.
/// </summary>
internal static class EntityMatcher
{
    private const int CheckInterval = 1024;

    private readonly record struct BucketKey(EntityKind Kind, string Layer, long Cx, long Cy);

    private sealed class Bucket
    {
        public List<int> Items { get; } = [];

        public int Head { get; set; }
    }

    public static MatchOutput Match(
        IReadOnlyList<Entity> a, IReadOnlyList<Entity> b, EntityComparer comparer, CancellationToken ct, Action<double>? progress = null)
    {
        var pairs = new List<MatchedPair>();
        var byHandle = new Dictionary<Handle, int>(b.Count);
        for (var i = 0; i < b.Count; i++)
        {
            byHandle.TryAdd(b[i].Handle, i);
        }

        var matchedB = new bool[b.Count];
        var leftA = new List<Entity>();
        for (var i = 0; i < a.Count; i++)
        {
            if ((i & (CheckInterval - 1)) == 0)
            {
                ct.ThrowIfCancellationRequested();
                progress?.Invoke(0.4 * i / Math.Max(1, a.Count));
            }

            if (byHandle.TryGetValue(a[i].Handle, out var j) && !matchedB[j] && b[j].Kind == a[i].Kind)
            {
                matchedB[j] = true;
                pairs.Add(new MatchedPair(a[i], b[j], comparer.Compare(a[i], b[j])));
            }
            else
            {
                leftA.Add(a[i]);
            }
        }

        var leftB = new List<Entity>();
        for (var j = 0; j < b.Count; j++)
        {
            if (!matchedB[j])
            {
                leftB.Add(b[j]);
            }
        }

        GeometryFallback(leftA, leftB, comparer, pairs, ct, progress);
        return new MatchOutput(pairs, [.. leftA], leftB);
    }

    private static BucketKey? KeyOf(Entity e, double cell)
    {
        if (EntityComparer.Anchor(e) is not { } p)
        {
            return null;
        }

        var cx = Math.Floor(p.X / cell);
        var cy = Math.Floor(p.Y / cell);
        if (Math.Abs(cx) > 4e18 || Math.Abs(cy) > 4e18)
        {
            return null;
        }

        return new BucketKey(e.Kind, e.Layer.ToLowerInvariant(), (long)cx, (long)cy);
    }

    /// <summary>②: 남은 A·B 를 1:1 "동일"로만 대응. 짝이 된 것은 <paramref name="leftA"/>·<paramref name="leftB"/>에서 빠진다.</summary>
    private static void GeometryFallback(
        List<Entity> leftA, List<Entity> leftB, EntityComparer comparer, List<MatchedPair> pairs, CancellationToken ct, Action<double>? progress)
    {
        if (leftA.Count == 0 || leftB.Count == 0)
        {
            return;
        }

        var cell = Math.Max(2 * comparer.Tolerance, 1e-9);
        leftA.Sort(static (x, y) => x.Handle.CompareTo(y.Handle));
        leftB.Sort(static (x, y) => x.Handle.CompareTo(y.Handle));
        var buckets = new Dictionary<BucketKey, Bucket>();
        for (var j = 0; j < leftB.Count; j++)
        {
            if (KeyOf(leftB[j], cell) is { } key)
            {
                if (!buckets.TryGetValue(key, out var bucket))
                {
                    buckets[key] = bucket = new Bucket();
                }

                bucket.Items.Add(j);
            }
        }

        var usedB = new bool[leftB.Count];
        var keepA = new List<Entity>();
        for (var i = 0; i < leftA.Count; i++)
        {
            if ((i & (CheckInterval - 1)) == 0)
            {
                ct.ThrowIfCancellationRequested();
                progress?.Invoke(0.4 + (0.4 * i / leftA.Count));
            }

            var found = FindIdentical(leftA[i], leftB, buckets, usedB, comparer, cell);
            if (found < 0)
            {
                keepA.Add(leftA[i]);
            }
            else
            {
                usedB[found] = true;
                pairs.Add(new MatchedPair(leftA[i], leftB[found], []));
            }
        }

        leftA.Clear();
        leftA.AddRange(keepA);
        var rest = new List<Entity>();
        for (var j = 0; j < leftB.Count; j++)
        {
            if (!usedB[j])
            {
                rest.Add(leftB[j]);
            }
        }

        leftB.Clear();
        leftB.AddRange(rest);
    }

    private static int FindIdentical(
        Entity a, List<Entity> leftB, Dictionary<BucketKey, Bucket> buckets, bool[] usedB, EntityComparer comparer, double cell)
    {
        if (KeyOf(a, cell) is not { } key)
        {
            return -1;
        }

        var best = -1;
        for (var dx = -1; dx <= 1; dx++)
        {
            for (var dy = -1; dy <= 1; dy++)
            {
                if (!buckets.TryGetValue(key with { Cx = key.Cx + dx, Cy = key.Cy + dy }, out var bucket))
                {
                    continue;
                }

                while (bucket.Head < bucket.Items.Count && usedB[bucket.Items[bucket.Head]])
                {
                    bucket.Head++;
                }

                for (var k = bucket.Head; k < bucket.Items.Count; k++)
                {
                    var j = bucket.Items[k];
                    if (usedB[j] || (best >= 0 && j > best))
                    {
                        continue;
                    }

                    if (comparer.Compare(a, leftB[j]).Count == 0)
                    {
                        best = j;
                        break;
                    }
                }
            }
        }

        return best;
    }
}

/// <summary>
/// 블록 정의 변경 판정(AC-61). A·B 에 같은 이름으로 있는 블록의 내부를 ①~③ 규칙으로 비교하고, 중첩 블록이 바뀐 경우도 바뀐 것으로 본다.
/// 익명 치수 블록(<c>*D…</c>)은 제외한다(DIMENSION 자체 속성으로 비교).
/// </summary>
internal sealed class BlockChangeCalculator(DrawingModel a, DrawingModel b, CompareOptions options, CancellationToken ct)
{
    private readonly Dictionary<string, bool> _memo = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _visiting = new(StringComparer.OrdinalIgnoreCase);
    private EntityComparer? _comparer;

    public bool IsChanged(string name)
    {
        if (_memo.TryGetValue(name, out var known))
        {
            return known;
        }

        if (name.StartsWith("*D", StringComparison.OrdinalIgnoreCase)
            || !a.Blocks.TryGetValue(name, out var da) || !b.Blocks.TryGetValue(name, out var db) || da.IsXref || db.IsXref
            || !_visiting.Add(name))
        {
            return false;
        }

        _comparer ??= new EntityComparer(options.Tolerance, options.GeometryOnly, IsChanged);
        var changed = !_comparer.Near(da.BasePoint, db.BasePoint);
        if (!changed)
        {
            var ea = da.Entities.Where(e => !IsExcluded(e)).ToList();
            var eb = db.Entities.Where(e => !IsExcluded(e)).ToList();
            var output = EntityMatcher.Match(ea, eb, _comparer, ct);
            changed = output.DeletedA.Count > 0 || output.AddedB.Count > 0 || output.Pairs.Any(p => p.Changes.Count > 0);
        }

        _visiting.Remove(name);
        _memo[name] = changed;
        return changed;
    }

    private bool IsExcluded(Entity e) => options.ExcludedLayers.Contains(e.Layer);
}
