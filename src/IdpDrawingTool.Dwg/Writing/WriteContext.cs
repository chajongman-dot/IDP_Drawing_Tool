using IdpDrawingTool.Core.Model;
using Cad = ACadSharp.Entities;
using Tbl = ACadSharp.Tables;
using Xyz = CSMath.XYZ;

namespace IdpDrawingTool.Dwg.Writing;

/// <summary>
/// 한 번의 반영(<see cref="ChangeApplier.Apply"/>) 동안 <see cref="EntityWriter"/>가 쓰는 정보.
/// <see cref="Originals"/>는 세션 동안 유지된다: 회전·치수 블록처럼 Core 모델에 없는 값은 "읽은 직후 상태"에서
/// 누적 변환을 다시 계산해 써야 같은 결과가 나오기(여러 번 저장·Undo 후에도) 때문이다.
/// </summary>
internal sealed class WriteContext
{
    public WriteContext(IDictionary<ulong, object> originals, IReadOnlySet<ulong> pendingRealHandles, IReadOnlyDictionary<string, Tbl.BlockRecord>? newBlocks = null)
    {
        Originals = originals;
        PendingRealHandles = pendingRealHandles;
        NewBlocks = newBlocks ?? new Dictionary<string, Tbl.BlockRecord>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>이번 반영에서 새로 만드는 블록 정의(아직 문서에 넣기 전). 새 INSERT가 가리킬 수 있게 이름으로 찾는다(F-43).</summary>
    public IReadOnlyDictionary<string, Tbl.BlockRecord> NewBlocks { get; }

    /// <summary>객체 핸들 → 처음 손대기 전 상태(<see cref="HatchOriginal"/>·<see cref="SplineOriginal"/>·<see cref="DimensionOriginal"/>).</summary>
    public IDictionary<ulong, object> Originals { get; }

    /// <summary>이번 저장에서 손댄 실제 핸들(연관 해치의 경계 객체도 함께 돌았는지 판단).</summary>
    public IReadOnlySet<ulong> PendingRealHandles { get; }

    public static WriteContext Empty => new(new Dictionary<ulong, object>(), new HashSet<ulong>());

    public T GetOrCapture<T>(ulong key, Func<T> capture)
        where T : class
    {
        if (Originals.TryGetValue(key, out var found) && found is T typed)
        {
            return typed;
        }

        var created = capture();
        Originals[key] = created;
        return created;
    }
}

/// <summary>해치: 회전 전(이동만 된) 복제본. 무늬 선·시드점·경계 에지의 기준.</summary>
internal sealed record HatchOriginal(Cad.Hatch Copy);

/// <summary>맞춤점형 스플라인: 처음 시작·끝 접선(Core 에 없다).</summary>
internal sealed record SplineOriginal(Xyz Start, Xyz End);

/// <summary>치수: 처음 정의점 복제본과 *D 블록 도형 복제본(UpdateBlock 은 쓰지 않는다).</summary>
internal sealed record DimensionOriginal(Cad.Dimension Copy, IReadOnlyList<Cad.Entity> Shapes)
{
    public static DimensionOriginal Capture(Cad.Dimension dim) =>
        new((Cad.Dimension)dim.Clone(), dim.Block is null ? [] : [.. dim.Block.Entities.Select(e => (Cad.Entity)e.Clone())]);
}
