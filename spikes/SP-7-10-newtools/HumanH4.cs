using System.Security.Cryptography;
using System.Text;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using CSMath;

/// <summary>사람이 ZWCAD 2024에서 확인할 H4-new-tools 파일 세트 (가상 도면만). MANIFEST.md는 이 폴더 안에 따로 쓴다.</summary>
static class HumanH4
{
    static void Save(CadDocument d, string path, ACadVersion v = ACadVersion.AC1032)
    {
        d.Header.Version = v;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var w = new DwgWriter(path, d);
        w.Write();
    }

    static void Label(CadDocument d, double x, double y, string text, double h = 4)
    {
        d.Entities.Add(new TextEntity { Value = text, InsertPoint = new XYZ(x, y, 0), Height = h, Layer = d.Layers["LY_CENTER"] });
    }

    static void PivotMark(CadDocument d, double x, double y)
    {
        d.Entities.Add(new Line { StartPoint = new XYZ(x - 6, y, 0), EndPoint = new XYZ(x + 6, y, 0), Color = new Color(1) });
        d.Entities.Add(new Line { StartPoint = new XYZ(x, y - 6, 0), EndPoint = new XYZ(x, y + 6, 0), Color = new Color(1) });
        d.Entities.Add(new TextEntity { Value = "PIVOT", InsertPoint = new XYZ(x + 3, y + 3, 0), Height = 3, Color = new Color(1) });
    }

    public static string Root => Path.GetDirectoryName(Path.GetDirectoryName(U.Out("human", "x")))! + "/human/H4-new-tools";

    static CadDocument RotatedFx(double rad)
    {
        var d = Sp7.BuildRot();
        var rig = Rig.Rotation(rad, Sp7.Pivot.X, Sp7.Pivot.Y);
        foreach (var e in d.Entities.ToList())
        {
            string kind = Sp7.Label(e);
            Sp7.Apply(Sp7.DefaultApproach(kind), e, rig, false);
        }
        return d;
    }

    public static void Run()
    {
        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../spikes/out/human/H4-new-tools"));
        if (Directory.Exists(root)) Directory.Delete(root, true);
        Directory.CreateDirectory(root);
        var items = new List<(string file, string what, string expect)>();
        void Add(string file, CadDocument d, string what, string expect, ACadVersion v = ACadVersion.AC1032) { Save(d, Path.Combine(root, file), v); items.Add((file, what, expect)); }

        // ---- H4-1 ARC
        foreach (var v in new[] { ACadVersion.AC1032, ACadVersion.AC1021 })
        {
            var d = new CadDocument(); Fixtures.AddLayers(d);
            double ox = 0;
            var cases = new (string id, string note, (double, double) A, (double, double) B, (double, double) C)[]
            {
                ("1", "반시계 180도", (10, 0), (0, 10), (-10, 0)),
                ("2", "시계 입력 180도(같은 호)", (-10, 0), (0, 10), (10, 0)),
                ("3", "270도 큰 호(경유점 아래)", (10, 0), (0, -10), (0, 10)),
                ("4", "350도에 가까운 호", (10, 0), (10 * Math.Cos(Math.PI * 175 / 180), 10 * Math.Sin(Math.PI * 175 / 180)), (10 * Math.Cos(Math.PI * 350 / 180), 10 * Math.Sin(Math.PI * 350 / 180))),
                ("6a", "작은 호 반지름 0.5(90도)", (0.5, 0), (0.5 * Math.Cos(Math.PI / 4), 0.5 * Math.Sin(Math.PI / 4)), (0, 0.5)),
            };
            foreach (var (id, note, A, B, C) in cases)
            {
                var g = ArcGeo.FromThreePoints(A, B, C)!.Value;
                d.Entities.Add(new Arc { Center = new XYZ(g.Cx + ox, g.Cy, 0), Radius = g.R, StartAngle = g.Start, EndAngle = g.End, Layer = d.Layers["LY_OUTLINE"] });
                void X(double x, double y, short col)
                {
                    double s = Math.Max(0.4, g.R * 0.08);
                    d.Entities.Add(new Line { StartPoint = new XYZ(x + ox - s, y, 0), EndPoint = new XYZ(x + ox + s, y, 0), Color = new Color(col) });
                    d.Entities.Add(new Line { StartPoint = new XYZ(x + ox, y - s, 0), EndPoint = new XYZ(x + ox, y + s, 0), Color = new Color(col) });
                }
                X(A.Item1, A.Item2, 1); X(B.Item1, B.Item2, 3); X(C.Item1, C.Item2, 5);
                Label(d, ox - 10, -g.R - 8 + (id == "6a" ? 6 : 0), $"case {id}: {note}", id == "6a" ? 0.4 : 2.5);
                ox += 40;
            }
            // 경계 입력 거절: 한 직선은 호가 없어야 하므로 도면에는 아무것도 그리지 않고 안내 문구만
            Label(d, 0, -40, "Marks: red=start A, green=through B, blue=end C. The arc must pass through all three marks.", 2.5);
            Add($"H4-1_arc-3point_{v}.dwg", d, $"3점 호 {v}: 사례 ①②③④⑥a (경유점이 있는 호가 세 표시를 모두 지나야 함)", "다섯 개 호가 가로로 40칸 간격. 각 호에 빨강(A)·초록(B)·파랑(C) 십자 표시. 모든 호가 세 십자를 지난다. ①②는 같은 반원(위쪽), ③은 3/4 원(경유점 B가 있는 아래·왼쪽을 지나는 큰 호; 오른쪽 위 사분면이 비어 있음), ④는 거의 한 바퀴(오른쪽 약 10도가 비어 있음), 6a는 반지름 0.5의 작은 호(확대해야 보임: ZOOM E 후 40칸 간격 맨 끝 부근 확대)", v);
        }

        // ---- H4-2 회전
        {
            var before = Sp7.BuildRot(); PivotMark(before, Sp7.Pivot.X, Sp7.Pivot.Y);
            Add("H4-2a_rotate-before_AC1032.dwg", before, "회전 전 원본(FX-ROT 가상 도면): LINE·CIRCLE·ARC 2·LWPOLYLINE·POLYLINE·ELLIPSE 2·SPLINE 2·TEXT 2·MTEXT·INSERT 2(속성 블록)·치수 5종·해치 3종", "모든 종류가 보인다. 빨간 십자 PIVOT(50,-20) 표시. 속성 블록 2개는 각각 속성값(AttrValue-0/1, M)이 블록 옆에 표시. 치수 5개(선형 2·정렬·반지름·각도 — 각도 치수는 가상 *D 블록)와 해치 3개(ANSI31 연관·SOLID·ANSI31 선·호 경계)가 모두 보인다");
            foreach (var (name, rad, file) in new[] { ("+30°", Math.PI / 6, "H4-2b_rotate+30_AC1032.dwg"), ("+90°", Math.PI / 2, "H4-2c_rotate+90_AC1032.dwg"), ("-45°", -Math.PI / 4, "H4-2d_rotate-45_AC1032.dwg") })
            {
                var d = RotatedFx(rad); PivotMark(d, Sp7.Pivot.X, Sp7.Pivot.Y);
                Add(file, d, $"회전 후: 모든 객체를 PIVOT 둘레로 {name} 회전한 파일(어댑터 방식: 종류별 속성 직접 쓰기, 치수는 정의점+선형 Rotation+*D 도형 강체 변환, 해치는 경계·무늬각·무늬선)", $"2a와 같은 모양이 PIVOT 둘레로 {name}(반시계 +) 돌아 있다. 치수선·화살촉·문자가 치수 위치와 어긋나지 않고, 치수 문자값이 2a와 같다(선형 60, 58.3, 정렬 58.3, 반지름 20, 각도 90°). 해치 무늬(45도선)가 해치와 함께 돌았다(ANSI31은 경계 변 기준 같은 각도 관계 유지). 속성 블록의 속성 글자가 블록과 함께 돌았다. 타원·스플라인 모양 같음. 거울 삽입(M)도 같은 회전");
            }
            var d21 = RotatedFx(Math.PI / 6); PivotMark(d21, Sp7.Pivot.X, Sp7.Pivot.Y);
            Add("H4-2e_rotate+30_AC1021.dwg", d21, "H4-2b와 같은 내용을 AC1021(2007) 형식으로", "H4-2b와 같아야 함", ACadVersion.AC1021);
            // 연속: 30 + 60
            var dd = Sp7.BuildRot(); foreach (var r in new[] { Rig.Rotation(Math.PI / 6, 50, -20), Rig.Rotation(Math.PI / 3, 50, -20) }) foreach (var e in dd.Entities.ToList()) Sp7.Apply(Sp7.DefaultApproach(Sp7.Label(e)), e, r, false);
            PivotMark(dd, 50, -20);
            Add("H4-2f_rotate-30-then-60_AC1032.dwg", dd, "+30° 다음 +60° 연속 회전(합 +90°)", "H4-2c(+90°)와 완전히 겹쳐 보인다(두 파일을 한 도면에 삽입/겹쳐 비교하거나 같은 위치 확인)");
        }

        // ---- H4-5 해치만 회전
        foreach (var clear in new[] { false, true })
        {
            var d = Sp7.BuildRot();
            var h = d.Entities.OfType<Hatch>().First(x => x.IsAssociative);
            Sp7.Manual(h, Rig.Rotation(Math.PI / 6, Sp7.Pivot.X, Sp7.Pivot.Y));
            if (clear) { h.IsAssociative = false; foreach (var pth in h.Paths) pth.Entities.Clear(); }
            Label(d, 100, 500, clear ? "ANSI31 hatch only rotated, association CLEARED" : "ANSI31 hatch only rotated, association KEPT", 3);
            Add(clear ? "H4-5b_hatch-only-assoc-cleared_AC1032.dwg" : "H4-5a_hatch-only-assoc-kept_AC1032.dwg", d,
                clear ? "연관 해치만 회전(경계 폴리선은 그대로), 연관 끊음(IsAssociative=false, 경계 참조 제거)" : "연관 해치만 회전(경계 폴리선은 그대로), 연관 유지(처리 없음)",
                "열림·AUDIT 오류 여부를 본다. 해치는 +30° 회전한 위치(원래 경계 사각형 밖), 원래 자리에는 경계 폴리선(사각형)만 남는다. 5a는 연관이 깨졌다는 경고/AUDIT 오류가 나는지, 5b는 경고 없이 열리는지 비교(어댑터는 5b 방식을 쓰는 것이 안전하다고 가정)");
        }

        // ---- H4-4 색·선종류
        Sp9.LtScale = 10;
        {
            var before = Sp9.BuildStyle();
            Label(before, -70, 0, "BYBLOCK", 3); Label(before, -70, 10, "ACI 1", 3); Label(before, -70, 20, "ACI 255", 3); Label(before, -70, 30, "BYLAYER", 3); Label(before, -70, 40, "TRUE(255,128,0)", 3);
            Add("H4-4a_style-before_AC1032.dwg", before, "색·선종류 변경 전(가상): 선 5개(색 BYBLOCK·ACI1·ACI255·BYLAYER·트루컬러), 트루컬러 원, 속성 블록, 선형 치수, 연관 해치, TEXT·MTEXT. 선종류 DASHED·CENTER·HIDDEN 정의됨(점선 길이는 보기 좋게 10배)", "모든 선이 실선(선종류 BYLAYER=Continuous). 위 5개 선의 색이 라벨과 맞음(BYBLOCK 선은 흰색/검정 기본색). 트루컬러 원은 연두(10,200,30)");
            var after = Sp9.BuildStyle();
            var ls = after.Entities.OfType<Line>().ToList();
            ls[0].LineType = after.LineTypes["DASHED"]; ls[0].Color = new Color(1);
            ls[1].LineType = after.LineTypes["CENTER"]; ls[1].Color = new Color(5);
            ls[2].LineType = after.LineTypes["HIDDEN"];
            ls[3].LineType = after.LineTypes["Continuous"]; ls[3].Color = Color.ByBlock;
            ls[4].Color = new Color(2); // 트루컬러 → ACI 2 (노랑)
            after.Entities.OfType<Circle>().First(c => c.Radius == 5).Color = new Color(1); // 트루컬러 → ACI 1 (빨강)
            var ins = after.Entities.OfType<Insert>().First(); ins.Color = new Color(1); ins.LineType = after.LineTypes["CENTER"];
            var h = after.Entities.OfType<Hatch>().First(); h.Color = new Color(5); h.LineType = after.LineTypes["HIDDEN"];
            after.Entities.OfType<TextEntity>().First(x => x.Value == "T").Color = new Color(1);
            after.Entities.OfType<MText>().First().Color = new Color(2);
            var dim = after.Entities.OfType<Dimension>().First(); dim.Color = new Color(1); dim.LineType = after.LineTypes["DASHED"];
            foreach (var e in dim.Block!.Entities) { e.Color = Color.ByBlock; e.LineType = LineType.ByBlock; }
            Label(after, -70, 0, "DASHED + ACI 1", 3); Label(after, -70, 10, "CENTER + ACI 5", 3); Label(after, -70, 20, "HIDDEN + ACI 255", 3); Label(after, -70, 30, "Continuous + BYBLOCK", 3); Label(after, -70, 40, "ACI 2 (was true color)", 3);
            Add("H4-4b_style-after_AC1032.dwg", after, "색·선종류 변경 후: 선 5개 변경(점선 DASHED·일점쇄선 CENTER·은선 HIDDEN·Continuous 명시·트루컬러→ACI2), 원 트루컬러→ACI1, 블록 참조 색 1+CENTER, 해치 색 5+HIDDEN, 문자 색 변경, 치수 색 1+DASHED(*D 내부 전부 ByBlock으로 맞춤)", "라벨대로: 첫 선 빨강 점선, 둘째 선 파랑(ACI5) 일점쇄선, 셋째 은선(짧은 점선), 넷째 실선, 다섯째 노랑 실선. 원은 빨강. 블록 참조는 빨강, 블록 안 BYBLOCK 선·원이 참조 색(빨강)·CENTER 선종류를 따르고, 안의 ACI2 선은 노랑 그대로, 속성 글자는 ACI3 초록 그대로. 해치(연관)는 색 5(파랑)+HIDDEN. 치수 전체(선·화살촉·문자)가 빨강 점선. 점선이 보이지 않으면(LTSCALE) `LTSCALE 1`·`REGEN` 후 다시 확인");
            // 치수 색: *D 그대로 vs ByBlock 맞춤
            var d6a = Sp9.BuildStyle(); var dim6a = d6a.Entities.OfType<Dimension>().First(); dim6a.Color = new Color(2);
            Label(d6a, 0, 80, "Dimension color changed to ACI 2 (yellow) only (the *D block left as generated: only 3 lines are BYBLOCK)", 2.5);
            Add("H4-6a_dim-color-default_AC1032.dwg", d6a, "치수 객체 색만 2(노랑)로 바꾸고 *D 블록은 ACadSharp가 만든 그대로(선 3개만 BYBLOCK, 화살촉·문자 등 7개는 BYLAYER)", "치수선·치수보조선(선 3개)만 노랑이고 화살촉·치수 문자는 레이어색(LY_OUTLINE=빨강)으로 남는다 — 6b와 비교(ZWCAD가 열 때 *D를 다시 만들면 전체가 노랑이 될 수도 있으며 그 경우도 결과로 적는다)");
            var d6b = Sp9.BuildStyle(); var dim6b = d6b.Entities.OfType<Dimension>().First(); dim6b.Color = new Color(2);
            foreach (var e in dim6b.Block!.Entities) { e.Color = Color.ByBlock; e.LineType = LineType.ByBlock; }
            Label(d6b, 0, 80, "Dimension color ACI 2 (yellow) and all *D block entities set to BYBLOCK", 2.5);
            Add("H4-6b_dim-color-forcebyblock_AC1032.dwg", d6b, "치수 색 2(노랑) + *D 내부 전부 BYBLOCK", "치수의 선·화살촉·문자가 모두 노랑이다(6a는 일부만 노랑, 나머지는 레이어색)");
        }
        Sp9.LtScale = 1;

        // ---- MANIFEST
        var sb = new StringBuilder();
        sb.AppendLine("# H4-new-tools 확인용 파일 세트 (가상 도면 전용)");
        sb.AppendLine();
        sb.AppendLine("- 만든 도구: ACadSharp 3.8.67 (`spikes/SP-7-10-newtools`, `dotnet run -- human` 으로 다시 만들 수 있음). 회사 도면·실제 이름 없음, 모든 값 가상.");
        sb.AppendLine("- 사용 절차: `docs/spikes/human-check-sp7-sp10.md`");
        sb.AppendLine("- `spikes/out/human/MANIFEST.md`(SP-1·SP-2 파일 목록)는 건드리지 않았다. 이 파일은 H4 폴더 전용이다.");
        sb.AppendLine("- 아래 '기대 모양'은 ACadSharp가 쓴 값을 적은 것이다. ZWCAD에서 다르게 보이면 그 차이가 확인 대상이다.");
        sb.AppendLine();
        sb.AppendLine("| 파일 | 내용 | 기대 모양 | 크기(B) | SHA-256 앞 16자 |");
        sb.AppendLine("|---|---|---|---|---|");
        foreach (var (file, what, expect) in items)
        {
            var bytes = File.ReadAllBytes(Path.Combine(root, file));
            var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()[..16];
            sb.AppendLine($"| `{file}` | {what} | {expect} | {bytes.Length} | {hash} |");
        }
        File.WriteAllText(Path.Combine(root, "MANIFEST.md"), sb.ToString(), new UTF8Encoding(false));
        // 스모크: 모든 파일을 ACadSharp와 제품 어댑터로 다시 연다
        foreach (var (file, _, _) in items)
        {
            var r = U.Read(Path.Combine(root, file));
            var m = Prod.Open(Path.Combine(root, file), out var err);
            Console.WriteLine($"  {file}: ACadSharp 객체 {r.Doc?.Entities.Count()}개, 읽기 알림 {r.Notifs.Count}건, 제품 어댑터 {(m is null ? "실패 " + err : "열림, 모델 객체 " + m.ModelSpace.Count)}");
        }
        Console.WriteLine($"H4 files: {items.Count} → {root}");
    }
}
