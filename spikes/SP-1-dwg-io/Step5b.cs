using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Tables;
using CSMath;

/// <summary>5단계 보충(SP-6 예비): 치수 이동·복사 때 *D 블록 지오메트리와 블록 공유</summary>
static class Step5b
{
    static string BlockSig(Dimension d)
    {
        if (d.Block == null) return "블록 없음";
        var b = d.Block.Entities.OfType<Line>().FirstOrDefault();
        var ext = d.Block.Entities.Select(e => e.GetBoundingBox()).ToList();
        double minx = ext.Min(x => x.Min.X), miny = ext.Min(x => x.Min.Y);
        return $"{d.Block.Name}[{d.Block.Entities.Count()}개] 블록 경계 최소=({minx:0.###},{miny:0.###})";
    }

    public static void Run()
    {
        using var t = new Tee(U.Rep("step5b-dimension.md"));
        t.L("# SP-1 5단계 보충: 치수(DIMENSION) 이동·복사의 *D 블록");
        string src = U.Out("fx", "basic-AC1032.dwg");

        // 이동
        var d = U.Read(src).Doc!;
        var dim = d.Entities.OfType<Dimension>().First();
        t.L($"- 원본 DIM#0: 정의점={dim.DefinitionPoint}, {BlockSig(dim)}");
        dim.ApplyTransform(Transform.CreateTranslation(new XYZ(10, 20, 0)));
        t.L($"- ApplyTransform(+10,+20) 후: 정의점={dim.DefinitionPoint}, {BlockSig(dim)}  (블록 경계가 +10,+20 만큼 움직였는가는 위 최소값으로 판단)");
        dim.UpdateBlock();
        t.L($"- 이어서 UpdateBlock() 후: {BlockSig(dim)}");
        string p = U.Out("step5", "edit-dim-move-updateblock.dwg"); U.Write(d, p);
        var rd = U.Read(p).Doc!;
        t.L($"- 쓰고 다시 읽은 뒤: 정의점={rd.Entities.OfType<Dimension>().First().DefinitionPoint}, {BlockSig(rd.Entities.OfType<Dimension>().First())}");

        // 복사
        d = U.Read(src).Doc!;
        var dims0 = d.Entities.OfType<Dimension>().ToList();
        t.L($"- 복사 전 DIM 블록들: {string.Join(" / ", dims0.Select(BlockSig))}");
        var clone = (Dimension)dims0[1].Clone();
        t.L($"- Clone() 직후 복제본: {BlockSig(clone)} (원본 DIM#1 블록 {dims0[1].Block?.Name})");
        clone.ApplyTransform(Transform.CreateTranslation(new XYZ(5, 5, 0)));
        d.Entities.Add(clone);
        t.L($"- 문서에 넣은 뒤: 원본 DIM#1 {BlockSig(dims0[1])}, 복제본 {BlockSig(clone)}");
        t.L($"- 같은 블록 객체를 공유하는가(참조 동일): {ReferenceEquals(dims0[1].Block, clone.Block)}");
        clone.UpdateBlock();
        t.L($"- 복제본 UpdateBlock() 후: 원본 {BlockSig(dims0[1])}, 복제본 {BlockSig(clone)}, 참조 동일={ReferenceEquals(dims0[1].Block, clone.Block)}");
        p = U.Out("step5", "edit-dim-copy-updateblock.dwg"); U.Write(d, p);
        rd = U.Read(p).Doc!;
        t.L($"- 쓰고 다시 읽은 뒤 DIM 블록들: {string.Join(" / ", rd.Entities.OfType<Dimension>().Select(BlockSig))}");
        // *D 블록 이름 목록
        t.L($"- 읽은 파일의 *D 블록 레코드: {string.Join(",", rd.BlockRecords.Where(b => b.Name.StartsWith("*D")).Select(b => b.Name))}");
    
        // 해결 시도 A: 복제본의 Block을 비우고 문서에 넣은 뒤 UpdateBlock
        d = U.Read(src).Doc!;
        dims0 = d.Entities.OfType<Dimension>().ToList();
        clone = (Dimension)dims0[1].Clone();
        string errA = "";
        try
        {
            clone.Block = null!;
            clone.ApplyTransform(Transform.CreateTranslation(new XYZ(5, 5, 0)));
            d.Entities.Add(clone);
            clone.UpdateBlock();
        }
        catch (Exception ex) { errA = ex.GetType().Name + ": " + ex.Message; }
        t.L($"- [해결 시도 A: Block=null 후 추가·UpdateBlock] 예외={(errA == "" ? "없음" : errA)}; 원본 {BlockSig(dims0[1])}, 복제본 {(clone.Block == null ? "블록 없음" : BlockSig(clone))}, 참조 동일={ReferenceEquals(dims0[1].Block, clone.Block)}");
        p = U.Out("step5", "edit-dim-copy-fixA.dwg");
        try { U.Write(d, p); var rd2 = U.Read(p).Doc!; t.L($"  쓰고 다시 읽은 뒤 DIM 블록들: {string.Join(" / ", rd2.Entities.OfType<Dimension>().Select(BlockSig))}"); } catch (Exception ex) { t.L($"  쓰기/읽기 예외 {ex.GetType().Name}: {ex.Message}"); }

        // 해결 시도 B: 복제본에 블록 레코드를 복제해 붙임
        d = U.Read(src).Doc!;
        dims0 = d.Entities.OfType<Dimension>().ToList();
        clone = (Dimension)dims0[1].Clone();
        string errB = "";
        try
        {
            var nb = new BlockRecord("*D_NEW_SPIKE");
            foreach (var e in dims0[1].Block!.Entities) nb.Entities.Add((Entity)e.Clone());
            d.BlockRecords.Add(nb);
            clone.Block = nb;
            clone.ApplyTransform(Transform.CreateTranslation(new XYZ(5, 5, 0)));
            d.Entities.Add(clone);
            clone.UpdateBlock();
        }
        catch (Exception ex) { errB = ex.GetType().Name + ": " + ex.Message; }
        t.L($"- [해결 시도 B: 블록 레코드를 따로 만들어 붙임] 예외={(errB == "" ? "없음" : errB)}; 원본 {BlockSig(dims0[1])}, 복제본 {(clone.Block == null ? "블록 없음" : BlockSig(clone))}, 참조 동일={ReferenceEquals(dims0[1].Block, clone.Block)}");
        p = U.Out("step5", "edit-dim-copy-fixB.dwg");
        try { U.Write(d, p); var rd2 = U.Read(p).Doc!; t.L($"  쓰고 다시 읽은 뒤 DIM 블록들: {string.Join(" / ", rd2.Entities.OfType<Dimension>().Select(BlockSig))}; *D 블록: {string.Join(",", rd2.BlockRecords.Where(b => b.Name.StartsWith("*D")).Select(b => b.Name))}"); } catch (Exception ex) { t.L($"  쓰기/읽기 예외 {ex.GetType().Name}: {ex.Message}"); }
    }
}
