using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Objects;
using ACadSharp.Tables;
using ACadSharp.XData;
using CSMath;

/// <summary>3단계: 왕복에서 유지/손실되는 정보 항목을 하나씩 확인한다.</summary>
static class Step3
{
    record Item(string Name, Func<CadDocument, string> Probe);

    static CadDocument Build(ACadVersion v)
    {
        var doc = Fixtures.Rich(v);
        // 연관 해치: 경계가 원 객체 + IsAssociative
        var circ = new Circle { Center = new XYZ(500, 500, 0), Radius = 20, Layer = doc.Layers["LY_OUTLINE"] };
        doc.Entities.Add(circ);
        var h = new Hatch { Pattern = HatchPattern.Solid, IsSolid = true, IsAssociative = true };
        var path = new Hatch.BoundaryPath();
        path.Entities.Add(circ);
        h.Paths.Add(path);
        doc.Entities.Add(h);
        h.Paths.First().UpdateEdges();
        return doc;
    }

    static readonly Item[] Items =
    {
        new("사전: 사용자 사전 SPIKE_DICT 존재", d => d.RootDictionary.ContainsKey("SPIKE_DICT") ? "있음" : "없음"),
        new("사전: SPIKE_DICT 안 XRECORD 항목", d => d.RootDictionary.TryGetEntry<CadDictionary>("SPIKE_DICT", out var cd) && cd.TryGetEntry<XRecord>("SPIKE_XREC", out var x) ? string.Join(";", x.Entries.Select(e => $"{e.Code}={e.Value}")) : "없음"),
        new("사전: 루트 사전 항목 이름 목록", d => string.Join(",", d.RootDictionary.EntryNames.OrderBy(x => x))),
        new("XDATA: 첫 LINE의 SPIKE_APP", d => { var l = d.Entities.OfType<Line>().First(); return l.ExtendedData.Any(k => k.Key.Name == "SPIKE_APP") ? string.Join(";", l.ExtendedData.First(k => k.Key.Name == "SPIKE_APP").Value.Records.Select(r => r.GetType().Name + "=" + r.GetType().GetProperty("Value")?.GetValue(r))) : "없음"; }),
        new("그룹: SPIKE_GROUP 멤버 수", d => d.Groups.Any(g => g.Name == "SPIKE_GROUP") ? d.Groups.First(g => g.Name == "SPIKE_GROUP").Entities.Count().ToString() : "그룹 없음"),
        new("레이아웃: 이름 목록", d => string.Join(",", d.Layouts.Select(l => l.Name))),
        new("레이아웃: SPIKE_LAYOUT 종이 공간 객체", d => d.Layouts.FirstOrDefault(l => l.Name == "SPIKE_LAYOUT") is { } l ? string.Join(",", l.AssociatedBlock.Entities.Select(e => e.ObjectName)) : "없음"),
        new("뷰포트: SPIKE_LAYOUT.Viewports 수", d => d.Layouts.FirstOrDefault(l => l.Name == "SPIKE_LAYOUT") is { } l ? l.Viewports.Count().ToString() : "없음"),
        new("치수 스타일: DS_SPIKE TextHeight/ArrowSize", d => d.DimensionStyles.Contains("DS_SPIKE") ? $"{d.DimensionStyles["DS_SPIKE"].TextHeight}/{d.DimensionStyles["DS_SPIKE"].ArrowSize}" : "없음"),
        new("치수: DIMENSION 3개의 익명 블록(*D) 내용 수", d => string.Join("/", d.Entities.OfType<Dimension>().Select(x => x.Block?.Name + ":" + (x.Block?.Entities.Count() ?? -1)))),
        new("해치 연관성: IsAssociative와 경계 객체 참조", d => { var h = d.Entities.OfType<Hatch>().Last(); return $"IsAssociative={h.IsAssociative}, 경계 객체 수={h.Paths.Sum(p => p.Entities.Count())}, 경계 에지 수={h.Paths.Sum(p => p.Edges.Count)}"; }),
        new("해치 연관성: 경계 원의 Reactors 수", d => { var c = d.Entities.OfType<Circle>().Last(); return c.Reactors.Count().ToString(); }),
        new("레이어 상태: LY_OFF IsOn / LY_FROZEN Frozen / LY_LOCKED Locked", d => $"{d.Layers["LY_OFF"].IsOn}/{d.Layers["LY_FROZEN"].Flags.HasFlag(LayerFlags.Frozen)}/{d.Layers["LY_LOCKED"].Flags.HasFlag(LayerFlags.Locked)}"),
        new("블록 정의: BLK_BASIC 객체 수", d => d.BlockRecords["BLK_BASIC"].Entities.Count().ToString()),
        new("블록 정의: *Model_Space 객체 수", d => d.ModelSpace.Entities.Count().ToString()),
        new("헤더: HANDSEED", d => d.Header.HandleSeed.ToString("X")),
        new("헤더: 코드 페이지", d => d.Header.CodePage),
        new("요약 정보(SummaryInfo) Title", d => d.SummaryInfo?.Title ?? "(null)"),
        new("CLAYER", d => d.Header.CurrentLayerName),
        new("선종류 목록", d => string.Join(",", d.LineTypes.Select(l => l.Name))),
        new("색 BYBLOCK/BYLAYER 객체 수", d => $"{d.Entities.Count(e => e.Color.IsByBlock)}/{d.Entities.Count(e => e.Color.IsByLayer)}"),
    };

    public static void Run()
    {
        using var t = new Tee(U.Rep("step3-loss.md"));
        t.L("# SP-1 3단계: 왕복 손실 항목 (메모리 생성 -> 쓰기 -> 읽기(1세대) -> 쓰기 -> 읽기(2세대))");
        foreach (var v in new[] { ACadVersion.AC1032, ACadVersion.AC1018 })
        {
            string p0 = U.Out("loss", $"rich-{v}-gen1.dwg"); string p1 = U.Out("loss", $"rich-{v}-gen2.dwg");
            var mem = Build(v);
            U.Write(mem, p0);
            var g1 = U.Read(p0);
            U.Write(g1.Doc!, p1, v);
            var g2 = U.Read(p1);
            t.L();
            t.L($"## {v}  (1세대 읽기 알림 {g1.Notifs.Count}건, 2세대 읽기 알림 {g2.Notifs.Count}건)");
            foreach (var n in g1.Notifs.Concat(g2.Notifs).Take(10)) t.L($"- 알림: {n}");
            t.L("| 항목 | 메모리(쓰기 전) | 1세대(읽은 직후) | 2세대 | 판정 |");
            t.L("|---|---|---|---|---|");
            foreach (var it in Items)
            {
                string a = Safe(it, mem), b = Safe(it, g1.Doc!), c = Safe(it, g2.Doc!);
                string verdict = a == b && b == c ? "유지" : (b == c ? "1세대에서 변함(쓰기·읽기 과정)" : "세대마다 다름");
                t.L($"| {it.Name} | {a} | {b} | {c} | {verdict} |");
            }
        }
        t.L();
        t.L("## 읽기 설정 기본값 (미지원 객체 처리)");
        var cfg = new ACadSharp.IO.DwgReaderConfiguration();
        t.L($"- DwgReaderConfiguration 기본값: Failsafe={cfg.Failsafe}, KeepUnknownEntities={cfg.KeepUnknownEntities}, KeepUnknownNonGraphicalObjects={cfg.KeepUnknownNonGraphicalObjects}, IgnoreProxyGraphics={cfg.IgnoreProxyGraphics}, CrcCheck={cfg.CrcCheck}, ReadSummaryInfo={cfg.ReadSummaryInfo}");
        t.L("- 프록시 객체·알 수 없는 객체: 이 환경에서 만들 수 있는 실제 파일이 없어 **검증하지 못함**(ACadSharp가 만든 파일에는 프록시가 없다). 회사 PC 실파일 또는 공개 샘플 DWG가 필요.");
    }

    static string Safe(Item it, CadDocument d) { try { return it.Probe(d).Replace("|", "/").Replace("\n", " "); } catch (Exception ex) { return "예외 " + ex.GetType().Name + ": " + ex.Message; } }
}
