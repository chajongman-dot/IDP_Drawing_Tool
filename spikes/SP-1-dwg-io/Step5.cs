using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Tables;
using CSMath;

/// <summary>5단계: 원본 문서 유지 + 바뀐 객체만 반영 방식으로 편집한 파일 (architecture 3.3 방식 시뮬레이션)</summary>
static class Step5
{
    public record Edit(string Name, Func<CadDocument, HashSet<ulong>> Apply, Func<CadDocument, string> Check);

    static IEnumerable<T> Of<T>(CadDocument d) where T : Entity => d.Entities.Where(e => e.GetType() == typeof(T)).Cast<T>();   // Arc는 Circle의 하위 형식이라 OfType<Circle>은 Arc도 포함한다
    static T Nth<T>(CadDocument d, int n) where T : Entity => Dimension_Safe<T>(d).ElementAt(n);
    static IEnumerable<T> Dimension_Safe<T>(CadDocument d) where T : Entity => typeof(T) == typeof(Dimension) ? d.Entities.OfType<T>() : Of<T>(d);
    static void Move(Entity e, double dx, double dy) => e.ApplyTransform(Transform.CreateTranslation(new XYZ(dx, dy, 0)));

    static readonly Edit[] Edits =
    {
        new("move-basic", d =>
        {
            var t = new HashSet<ulong>();
            foreach (Entity e in new Entity[] { Nth<Line>(d,0), Nth<Circle>(d,0), Nth<Arc>(d,0), Nth<LwPolyline>(d,0), Nth<Polyline2D>(d,0), Nth<Ellipse>(d,0), Nth<Spline>(d,0), Nth<TextEntity>(d,0), Nth<MText>(d,0), Nth<Insert>(d,0) })
            { Move(e, 10, 20); t.Add(e.Handle); }
            return t;
        }, d => $"LINE#0 시작점={Nth<Line>(d,0).StartPoint}, CIRCLE#0 중심={Nth<Circle>(d,0).Center}, INSERT#0 삽입점={Nth<Insert>(d,0).InsertPoint}, TEXT#0 삽입점={Nth<TextEntity>(d,0).InsertPoint}"),
        new("move-hatch-dimension", d =>
        {
            var t = new HashSet<ulong>();
            var h = Nth<Hatch>(d,0); Move(h, 10, 20); t.Add(h.Handle);
            var dm = Nth<Dimension>(d,0); Move(dm, 10, 20); t.Add(dm.Handle);
            return t;
        }, d => $"HATCH#0 경계첫점={Nth<Hatch>(d,0).Paths.First().Edges.OfType<Hatch.BoundaryPath.Polyline>().First().Vertices.First()}, DIM#0 정의점={Nth<Dimension>(d,0).DefinitionPoint}, DIM 블록={Nth<Dimension>(d,0).Block?.Name} 블록 객체 수={Nth<Dimension>(d,0).Block?.Entities.Count()}"),
        new("delete", d =>
        {
            var l = Nth<Line>(d,1); var c = Nth<Circle>(d,1);
            var t = new HashSet<ulong> { l.Handle, c.Handle };
            d.Entities.Remove(l); d.Entities.Remove(c);
            return t;
        }, d => $"LINE 수={Of<Line>(d).Count()}, CIRCLE 수={Of<Circle>(d).Count()}"),
        new("copy", d =>
        {
            var t = new HashSet<ulong>();
            var c = (Circle)Nth<Circle>(d,0).Clone(); Move(c, 5, 5); d.Entities.Add(c); t.Add(c.Handle);
            var a = (Arc)Nth<Arc>(d,2).Clone(); Move(a, 5, 5); d.Entities.Add(a); t.Add(a.Handle);
            var tx = (TextEntity)Nth<TextEntity>(d,2).Clone(); Move(tx, 5, 5); d.Entities.Add(tx); t.Add(tx.Handle);
            var ins = (Insert)Nth<Insert>(d,2).Clone(); Move(ins, 5, 5); d.Entities.Add(ins); t.Add(ins.Handle);
            return t;
        }, d => $"CIRCLE 수={Of<Circle>(d).Count()}, ARC 수={Of<Arc>(d).Count()}, TEXT 수={Of<TextEntity>(d).Count()}, INSERT 수={Of<Insert>(d).Count()}"),
        new("copy-hatch-dimension-NAIVE", d =>
        {
            var t = new HashSet<ulong>();
            var h = (Hatch)Nth<Hatch>(d,1).Clone(); Move(h, 5, 5); d.Entities.Add(h); t.Add(h.Handle);
            var dm = (Dimension)Nth<Dimension>(d,1).Clone(); Move(dm, 5, 5); d.Entities.Add(dm); t.Add(dm.Handle);
            return t;
        }, d => $"HATCH 수={d.Entities.OfType<Hatch>().Count()}, DIMENSION 수={d.Entities.OfType<Dimension>().Count()}, 마지막 DIM 블록={d.Entities.OfType<Dimension>().Last().Block?.Name} 블록 객체 수={d.Entities.OfType<Dimension>().Last().Block?.Entities.Count()}, DIM 블록 이름들=" + string.Join(",", d.Entities.OfType<Dimension>().Select(x => x.Block?.Name))),
        new("copy-hatch-dimension-fixed", d =>
        {
            var t = new HashSet<ulong>();
            var h = (Hatch)Nth<Hatch>(d,1).Clone(); Move(h, 5, 5); d.Entities.Add(h); t.Add(h.Handle);
            var dm = (Dimension)Nth<Dimension>(d,1).Clone(); dm.Block = null!; Move(dm, 5, 5); d.Entities.Add(dm); ((DimensionLinear)dm).UpdateBlock(); t.Add(dm.Handle);
            return t;
        }, d => $"HATCH 수={d.Entities.OfType<Hatch>().Count()}, DIMENSION 수={d.Entities.OfType<Dimension>().Count()}, DIM 블록 이름들=" + string.Join(",", d.Entities.OfType<Dimension>().Select(x => x.Block?.Name))),
        new("add-line", d =>
        {
            var l = new Line { StartPoint = new XYZ(-100, -100, 0), EndPoint = new XYZ(-50, -80, 0), Layer = d.Layers["LY_CENTER"] };
            d.Entities.Add(l);
            return new HashSet<ulong> { l.Handle };
        }, d => $"마지막 LINE={Of<Line>(d).Last().StartPoint}->{Of<Line>(d).Last().EndPoint}, 레이어={Of<Line>(d).Last().Layer.Name}"),
        new("edit-text", d =>
        {
            var tx = Nth<TextEntity>(d,1); tx.Value = "수정된 문자 Edited 123";
            var mt = Nth<MText>(d,1); mt.Value = "수정된 여러 줄\\P둘째 줄 Edited";
            return new HashSet<ulong> { tx.Handle, mt.Handle };
        }, d => $"TEXT#1='{Nth<TextEntity>(d,1).Value}', MTEXT#1='{Nth<MText>(d,1).Value}'"),
        new("change-layer", d =>
        {
            var l = Nth<Line>(d,1); l.Layer = d.Layers["LY_CENTER"];
            var c = Nth<Circle>(d,1); c.Layer = d.Layers["LY_LOCKED"];
            return new HashSet<ulong> { l.Handle, c.Handle };
        }, d => $"LINE#1 레이어={Nth<Line>(d,1).Layer.Name}, CIRCLE#1 레이어={Nth<Circle>(d,1).Layer.Name}"),
    };

    public static void Run()
    {
        using var t = new Tee(U.Rep("step5-edit.md"));
        t.L("# SP-1 5단계: 원본 문서 유지 + 바뀐 객체만 반영 (읽은 CadDocument를 그대로 고쳐 쓰기)");
        t.L("원본 = basic-AC1032.dwg(1단계) 읽은 문서. 편집 후 쓰고 다시 읽어, (1) 편집 결과, (2) 손대지 않은 객체의 속성·핸들 변화, (3) 읽기 알림을 확인한다.");
        t.L("| 편집 | 판 | 파일 | 쓰기 | 재읽기 | 편집 결과 확인 | 손대지 않은 객체 수 | 속성 변화 객체 | 핸들 사라짐 | 읽기 알림 |");
        t.L("|---|---|---|---|---|---|---|---|---|---|");
        var details = new List<string>();
        foreach (var v in new[] { ACadVersion.AC1032, ACadVersion.AC1018, ACadVersion.AC1015 })
        {
            var edits = v == ACadVersion.AC1032 ? Edits.Concat(new[] { AllEdit }).ToArray() : new[] { AllEdit };
            foreach (var ed in edits)
            {
                string src = U.Out("fx", "basic-AC1032.dwg");
                var d = U.Read(src).Doc!;
                var before = Snapshotter.Take(d);
                HashSet<ulong> touched;
                string wr = "OK"; string path = U.Out("step5", $"edit-{ed.Name}-{v}.dwg");
                string check = "-";
                try { touched = ed.Apply(d); check = ed.Check(d); U.Write(d, path, v); }
                catch (Exception ex) { t.L($"| {ed.Name} | {v} | {Path.GetFileName(path)} | 예외 {ex.GetType().Name}: {ex.Message} | | | | | | |"); continue; }
                var rr = U.Read(path);
                if (rr.Doc == null) { t.L($"| {ed.Name} | {v} | {Path.GetFileName(path)} | {wr} | 실패 {rr.Error} | | | | | |"); continue; }
                var after = Snapshotter.Take(rr.Doc);
                // 손대지 않은 객체: 핸들로 대응
                var aBy = after.Entities.Where(e => !e.Owner.StartsWith("*D") ).GroupBy(e => e.Handle).ToDictionary(g => g.Key, g => g.First());
                int untouched = 0, changed = 0, gone = 0;
                foreach (var e in before.Entities)
                {
                    if (e.Owner.StartsWith("*D")) continue;
                    if (touched.Contains(e.Handle)) continue;
                    untouched++;
                    if (!aBy.TryGetValue(e.Handle, out var f)) { gone++; continue; }
                    bool any = false;
                    foreach (var key in e.Props.Keys.Union(f.Props.Keys))
                    {
                        e.Props.TryGetValue(key, out var x); f.Props.TryGetValue(key, out var y);
                        if (!Cmp.EqVal(x, y, out _)) { if (v == ACadVersion.AC1015 && key.Contains("Transparency")) continue; if (!any) details.Add($"- [{ed.Name} {v}] 손대지 않은 {e.Type}@{e.Handle:X} 속성 변화 {key}: {Cmp.Fmt(x)} -> {Cmp.Fmt(y)}"); any = true; }
                    }
                    if (any) changed++;
                }
                t.L($"| {ed.Name} | {v} | {Path.GetFileName(path)} | {wr} | {rr.Doc.Header.Version} | {check} | {untouched} | {changed} | {gone} | {rr.Notifs.Count} |");
            }
        }
        t.L();
        foreach (var x in details.Take(40)) t.L(x);
    }

    static readonly Edit AllEdit = new("all", d =>
    {
        var t = new HashSet<ulong>();
        foreach (var ed in Edits.Where(e => e.Name is not ("move-hatch-dimension" or "copy-hatch-dimension-NAIVE" or "copy-hatch-dimension-fixed")))
            foreach (var h in ed.Apply(d)) t.Add(h);
        return t;
    }, d => string.Join("; ", Edits.Where(e => e.Name is not ("move-hatch-dimension" or "copy-hatch-dimension-NAIVE" or "copy-hatch-dimension-fixed")).Select(e => $"[{e.Name}] {e.Check(d)}")));
}
