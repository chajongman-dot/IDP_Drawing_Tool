using System.Security.Cryptography;
using System.Text;
using ACadSharp;
using ACadSharp.Entities;

/// <summary>회사 PC ZWCAD 2024에서 열어 볼 확인용 파일 세트를 만든다 (가상 도면만).</summary>
static class Human
{
    public static void Run()
    {
        string root = U.Out("human", "x"); root = Path.GetDirectoryName(root)!;
        if (Directory.Exists(root)) Directory.Delete(root, true);
        var items = new List<(string rel, string src, string what, string expect)>();
        void Add(string dir, string name, string src, string what, string expect)
        {
            string dst = Path.Combine(root, dir, name);
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
            File.Copy(src, dst, true);
            items.Add(($"{dir}/{name}", src, what, expect));
        }
        string O(params string[] p) => U.Out(p);

        // 0. 첫 확인
        Add("H0-first", "H0-1_sample-generator_AC1032.dwg", O("step0", "sample-from-generator.dwg"), "생성기 초안이 만든 가장 작은 DWG (AC1032)", "모형 공간에 닫힌 사각형(0,0~200,100), 원(중심 100,50 반지름 30), 호(중심 200,100 반지름 25, 180~270도), 선 2개(100,-10~100,110 / -10,50~210,50). 총 5개");
        Add("H0-first", "H0-2_sample-from-dxf_AC1032.dwg", O("step0", "sample-from-dxf.dwg"), "사람이 만든 sample.dxf를 ACadSharp로 읽어 DWG(AC1032)로 쓴 파일", "위 5개 + 타원(중심 100,50)과 문자 'Sample Drawing / 샘플 도면'(높이 8). 총 7개. 레이어 OUTLINE·CENTER·TEXT");

        // 1. 판별 (basic 왕복 결과)
        foreach (var v in U.AllVers)
            Add("H1-versions", $"H1-basic_{v}.dwg", O("roundtrip", $"basic-from-AC1032-to-{v}.dwg"), $"FX-BASIC 대용(가상 12종 도면)을 {v} 형식으로 쓴 파일", BasicExpect);
        Add("H1-versions", "H1-nested_AC1032.dwg", O("roundtrip", "nested-from-AC1032-to-AC1032.dwg"), "FX-NESTED 대용: 3단 중첩 블록(BLK_A > BLK_B > BLK_C), 축척·회전, 속성 TAG1", "모형 공간에 BLK_A 삽입 3개(x=0, 80, 160), 각각 속성값 AttrValue-0/1/2가 아래(y=-5)에 보임. 블록 안에 BLK_B 2개, 그 안에 BLK_C(원+선)");
        Add("H1-versions", "H1-nested_AC1015.dwg", O("roundtrip", "nested-from-AC1032-to-AC1015.dwg"), "위와 같은 내용을 AC1015로", "AC1032 판과 같은 모양");
        foreach (var v in new[] { ACadVersion.AC1021, ACadVersion.AC1032, ACadVersion.AC1018, ACadVersion.AC1015 })
            Add("H1-versions", $"H1-korean_{v}.dwg", O("roundtrip", $"korean-from-AC1032-to-{v}.dwg"), $"FX-KOREAN 대용: 한글 TEXT·MTEXT 3쌍을 {v}로", v is ACadVersion.AC1018 or ACadVersion.AC1015 ? "**한글이 '?'로 바뀐 상태가 정상(알려진 한계)**: TEXT 값 '?? ?? 0 ???? ABC 123' 형태. ZWCAD에서 어떻게 보이는지 확인" : "TEXT 3개('한글 문자 N 가나다라 ABC 123', y=0,20,40)와 MTEXT 3개(x=100, 두 줄: '여러 줄 문자 N' / '둘째 줄: 한글과 English'). 한글이 깨지지 않아야 함. 글꼴 스타일 ST_TTF·ST_SHX1·ST_SHX2는 가상 이름이라 대체 글꼴로 보일 수 있음");
        Add("H1-versions", "H1-rich_AC1032.dwg", O("loss", "rich-AC1032-gen2.dwg"), "손실 항목 시험 도면(사용자 사전·XDATA·그룹·레이아웃 SPIKE_LAYOUT·치수 스타일·연관 해치 포함) 2세대 왕복본", "모형 공간은 FX-BASIC 대용과 같고 맨 오른쪽 위(500,500)에 원+연관 솔리드 해치. 레이아웃 탭 Model, Layout1, SPIKE_LAYOUT 3개. 경고 없이 열려야 함");

        // 2. 편집 반영
        foreach (var n in new[] { "move-basic", "move-hatch-dimension", "delete", "copy", "copy-hatch-dimension-fixed", "copy-hatch-dimension-NAIVE", "add-line", "edit-text", "change-layer", "all" })
            Add("H2-edits", $"H2-edit-{n}_AC1032.dwg", O("step5", $"edit-{n}-AC1032.dwg"), $"FX-BASIC 대용을 읽어 '{n}' 편집만 반영해 쓴 파일(원본 문서 유지 방식)", EditExpect(n));
        Add("H2-edits", "H2-edit-all_AC1018.dwg", O("step5", "edit-all-AC1018.dwg"), "위 'all'을 AC1018로", EditExpect("all"));
        Add("H2-edits", "H2-edit-all_AC1015.dwg", O("step5", "edit-all-AC1015.dwg"), "위 'all'을 AC1015로", EditExpect("all"));
        Add("H2-edits", "H2-edit-dim-move-updateblock_AC1032.dwg", O("step5", "edit-dim-move-updateblock.dwg"), "치수 1개를 이동하고 치수 블록을 다시 만든 파일", "왼쪽 아래 치수(FX-BASIC에서 (0,460)~(50,460))가 오른쪽 위로 (10,20)만큼 이동해 보여야 하고, 치수선·글자가 치수 위치와 어긋나지 않아야 함");

        // 3. SP-2
        Add("H3-sp2", "FX-BASIC.dwg", O("fx", "basic-AC1032.dwg"), "FX-REV를 만들 때 ZWCAD에서 여는 원본(AC1032). 핸들 대응률 계산의 기준 A", BasicExpect);
        Add("H3-sp2", "FX-APPSAVED.dwg", O("step5", "edit-all-AC1032.dwg"), "앱이 저장한 파일 역할(편집 반영본). ZWCAD에서 열어 다른 이름으로 저장한 FX-ZW-RESAVE.dwg의 핸들이 그대로인지 확인하는 기준 A'", EditExpect("all"));

        // FX-BASIC 핸들 목록
        var d = U.Read(O("fx", "basic-AC1032.dwg")).Doc!;
        var sb = new StringBuilder();
        sb.AppendLine("# FX-BASIC.dwg 객체 목록 (가상 도면). 핸들은 16진수. ZWCAD LIST 명령에 나오는 핸들과 같아야 한다.");
        sb.AppendLine("# 번호\t핸들\t종류\t레이어\t대표 위치(첫 좌표)\t소유 공간");
        int n2 = 1;
        foreach (var br in d.BlockRecords.Where(b => !b.Name.StartsWith("*D") && b.Name != "*Paper_Space").OrderBy(b => b.Name == "*Model_Space" ? 0 : 1))
            foreach (var e in br.Entities)
            {
                var bb = e.GetBoundingBox();
                sb.AppendLine($"{n2++}\t{e.Handle:X}\t{e.ObjectName}\t{e.Layer.Name}\t({bb.Min.X:0.##}, {bb.Min.Y:0.##})\t{br.Name}");
            }
        File.WriteAllText(Path.Combine(root, "H3-sp2", "FX-BASIC-handles.txt"), sb.ToString(), new UTF8Encoding(false));

        // MANIFEST
        var m = new StringBuilder();
        m.AppendLine("# 확인용 파일 세트 (가상 도면 전용)");
        m.AppendLine();
        m.AppendLine("- 만든 도구: ACadSharp 3.8.67 (`spikes/SP-1-dwg-io`, `dotnet run -- human`으로 다시 만들 수 있음). 회사 도면·실제 이름 없음, 모든 값 가상.");
        m.AppendLine("- 사용 절차: `docs/spikes/human-check-sp1-sp2.md`");
        m.AppendLine("- 아래 '기대 모양'은 ACadSharp가 쓴 값을 적은 것이다. ZWCAD에서 다르게 보이면 그 차이가 확인 대상이다.");
        m.AppendLine();
        m.AppendLine("| 파일 | 내용 | 기대 모양 | 크기(B) | SHA-256 앞 16자 |");
        m.AppendLine("|---|---|---|---|---|");
        foreach (var (rel, _, what, expect) in items)
        {
            string p = Path.Combine(root, rel);
            string h = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant()[..16];
            m.AppendLine($"| `{rel}` | {what} | {expect} | {new FileInfo(p).Length} | {h} |");
        }
        m.AppendLine("| `H3-sp2/FX-BASIC-handles.txt` | FX-BASIC.dwg 객체 목록(핸들·종류·레이어·위치) | - | - | - |");
        File.WriteAllText(Path.Combine(root, "MANIFEST.md"), m.ToString(), new UTF8Encoding(false));
        Console.WriteLine($"확인용 파일 {items.Count}개 -> {root}");
    }

    const string BasicExpect = "모형 공간 객체 36개: 12종(LINE·CIRCLE·ARC·LWPOLYLINE·POLYLINE·ELLIPSE·SPLINE·TEXT·MTEXT·INSERT·HATCH·DIMENSION) 각 3개가 x=0,100,200 세 줄로, y=0(선·원), 60(호), 100(폴리선), 150, 200(타원), 230(스플라인), 270(문자), 300(MTEXT), 330(블록), 400(해치), 460(치수) 순으로 아래에서 위로 배치. 레이어 LY_OUTLINE·LY_CENTER·LY_OFF(꺼짐)·LY_FROZEN(동결)·LY_LOCKED(잠김) 5개. x=0 열은 모두 보이고, x=100 열은 원·폴리선(2개)만 꺼짐/동결이라 안 보이며, x=200 열은 거의 전부 꺼짐/동결 레이어라 안 보인다(레이어 목록에서 켜면 보임). 이것이 정상";

    static string EditExpect(string n) => n switch
    {
        "move-basic" => "FX-BASIC에서 각 종류 첫 객체(선·원·호·LWPOLYLINE·POLYLINE·타원·스플라인·TEXT·MTEXT·INSERT)가 (+10,+20) 이동",
        "move-hatch-dimension" => "첫 해치와 첫 치수가 (+10,+20) 이동. 치수선·문자가 치수 위치와 어긋나는지 확인(SP-6 예비)",
        "delete" => "두 번째 LINE과 두 번째 원(호 제외)이 지워짐",
        "copy" => "원·호·TEXT·INSERT 각 1개가 (+5,+5) 위치에 복사됨(총 4종 4개 증가)",
        "copy-hatch-dimension-fixed" => "해치 1개와 치수 1개가 (+5,+5)에 복사됨. 원본 치수는 제자리(치수 블록을 따로 만든 올바른 방식)",
        "copy-hatch-dimension-NAIVE" => "**일부러 틀리게 복사한 파일**: 복사한 치수가 원본과 같은 치수 블록을 공유해 원본 치수(두 번째, x=100 열)도 (+5,+5) 어긋나 보일 수 있음. ZWCAD에서 어떻게 보이는지 확인",
        "add-line" => "(-100,-100)~(-50,-80)에 LY_CENTER 레이어의 선 1개 추가",
        "edit-text" => "두 번째 TEXT가 '수정된 문자 Edited 123', 두 번째 MTEXT가 '수정된 여러 줄 / 둘째 줄 Edited'",
        "change-layer" => "두 번째 LINE이 LY_CENTER, 두 번째 원이 LY_LOCKED 레이어로 변경(색이 바뀌어 보일 수 있음)",
        "all" => "move-basic + delete + copy + add-line + edit-text + change-layer를 모두 적용",
        _ => "-",
    };
}
