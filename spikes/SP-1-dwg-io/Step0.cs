using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using CSMath;

static class Step0
{
    public static void Run()
    {
        using var t = new Tee(U.Rep("step0.md"));
        t.L("# SP-1 0단계");
        // (1) 생성기 초안 그대로
        var doc = new CadDocument();
        var rect = new LwPolyline { IsClosed = true };
        rect.Vertices.Add(new LwPolyline.Vertex(new XY(0, 0)));
        rect.Vertices.Add(new LwPolyline.Vertex(new XY(200, 0)));
        rect.Vertices.Add(new LwPolyline.Vertex(new XY(200, 100)));
        rect.Vertices.Add(new LwPolyline.Vertex(new XY(0, 100)));
        doc.Entities.Add(rect);
        doc.Entities.Add(new Circle { Center = new XYZ(100, 50, 0), Radius = 30 });
        doc.Entities.Add(new Arc { Center = new XYZ(200, 100, 0), Radius = 25, StartAngle = Math.PI, EndAngle = Math.PI * 1.5 });
        doc.Entities.Add(new Line { StartPoint = new XYZ(100, -10, 0), EndPoint = new XYZ(100, 110, 0) });
        doc.Entities.Add(new Line { StartPoint = new XYZ(-10, 50, 0), EndPoint = new XYZ(210, 50, 0) });
        string o1 = U.Out("step0", "sample-from-generator.dwg");
        U.Write(doc, o1);
        Summ(t, o1);
        // (2) DXF -> DWG
        string dxf = Path.Combine(U.Root, "tests/fixtures/sample/sample.dxf");
        var d2 = DxfReader.Read(dxf, (s, e) => t.L($"  [dxf {e.NotificationType}] {e.Message}"));
        t.L($"DXF 읽기: 판={d2.Header.Version}, 모형 공간 객체 {d2.Entities.Count}: " + string.Join(", ", U.KindCounts(d2, true).Select(k => $"{k.Key} {k.Value}")));
        string o2 = U.Out("step0", "sample-from-dxf.dwg");
        var snapDxf = Snapshotter.Take(d2);
        U.Write(d2, o2);
        var cmp = Cmp.Compare(snapDxf, Snapshotter.Take(U.Read(o2).Doc!));
        t.L($"- DXF 읽은 문서 vs 쓴 DWG 다시 읽은 문서: 객체 {cmp.EntitiesA}->{cmp.EntitiesB}, 종류/수 불일치 {cmp.KindDiff}, 레이어 {cmp.LayerDiff}, 좌표 {cmp.CoordDiff}, 문자 {cmp.TextDiff}, 블록 {cmp.BlockDiff}, 기타속성 {cmp.OtherPropDiff}, 핸들 {cmp.HandleDiff}, 테이블 차이 {cmp.TableDiff}, 최대 좌표 차 {cmp.MaxCoordDelta:E1}");
        foreach (var (k, v2) in cmp.Agg) t.L($"  - [집계] {k}: {v2.n}건 (예 {v2.ex})");
        foreach (var n in cmp.Notes.Take(10)) t.L($"  - {n}");
        Summ(t, o2);
        // (3) 각 판으로 쓰기 (DXF 변환본)
        foreach (var v in U.AllVers)
        {
            var d = DxfReader.Read(dxf);
            string p = U.Out("step0", $"sample-from-dxf-{v}.dwg");
            U.Write(d, p, v);
            Summ(t, p);
        }
    }

    static void Summ(Tee t, string p)
    {
        var r = U.Read(p);
        if (r.Doc == null) { t.L($"- {Path.GetFileName(p)}: 읽기 실패 {r.Error}"); return; }
        t.L($"- {Path.GetFileName(p)}: {new FileInfo(p).Length}B, 판 {r.Doc.Header.Version}, 모형 공간 객체 {r.Doc.Entities.Count} ({string.Join(", ", U.KindCounts(r.Doc, true).Select(k => $"{k.Key} {k.Value}"))}), 레이어 [{string.Join(",", r.Doc.Layers.Select(l => l.Name))}], 알림 {r.Notifs.Count}");
    }
}
