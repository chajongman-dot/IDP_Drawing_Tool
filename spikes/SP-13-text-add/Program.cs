using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Tables;
using CSMath;
using System.Text;

// SP-13: 문자 추가(F-31) 기술 검증. TEXT 새로 만들기, 스타일·회전·한글·색, 버전별 왕복, 스타일 목록·현재 스타일, SHX.
System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
var sb = new StringBuilder();
int pass = 0, fail = 0;
void Chk(string name, bool ok, string detail = "") { if (ok) pass++; else fail++; var l = $"{(ok ? "PASS" : "FAIL")} {name} {detail}"; Console.WriteLine(l); sb.AppendLine(l); }

string longText = new string('가', 128) + new string('A', 128); // 256자
var cases = new (string Name, string Text, double H, double RotDeg, string Style, Color Col)[]
{
    ("t0", "Hello", 2.5, 0, "Standard", Color.ByLayer),
    ("t90", "수직 90도", 2.5, 90, "ST_KR", Color.ByLayer),
    ("t45", "임의 45.5도 °±Ø", 3.75, 45.5, "ST_KR", new Color(1)),
    ("t270", "  앞뒤 공백  ", 1.0, 270, "Standard", new Color(255)),
    ("raw", "%%d %%c \\fArial;\\P 제어코드 그대로", 2.5, 0, "Standard", Color.ByBlock),
    ("shx", "SHX 스타일 한글 내용", 2.5, 0, "ST_SHX", Color.ByLayer),
    ("long", longText, 2.5, 0, "ST_KR", Color.ByLayer),
    ("tiny", "작은 글자", 0.0001, 0, "Standard", Color.ByLayer),
    ("neg", "음수각 정규화는 Core 몫", 2.5, 315, "Standard", Color.ByLayer),
};

CadDocument Build(ACadVersion v)
{
    var doc = new CadDocument();
    doc.Header.Version = v;
    var lay = new Layer("LY_TEXT") { Color = new Color(3) };
    doc.Layers.Add(lay);
    var kr = new TextStyle("ST_KR") { Filename = "malgun.ttf" };
    var shx = new TextStyle("ST_SHX") { Filename = "simplex.shx", BigFontFilename = "hanguldb.shx" };
    doc.TextStyles.Add(kr);
    doc.TextStyles.Add(shx);
    doc.Header.CurrentTextStyleName = "ST_KR";
    foreach (var c in cases)
    {
        doc.Entities.Add(new TextEntity
        {
            Value = c.Text, InsertPoint = new XYZ(10 + cases.ToList().FindIndex(x => x.Name == c.Name) * 5, 20.123456789, 0),
            Height = c.H, Rotation = c.RotDeg * Math.PI / 180.0, Style = doc.TextStyles[c.Style],
            Color = c.Col, Layer = lay,
        });
    }
    return doc;
}

var outDir = U.Out("sp13", "x");
outDir = Path.GetDirectoryName(outDir)!;
var versions = new[] { ACadVersion.AC1021, ACadVersion.AC1032, ACadVersion.AC1024, ACadVersion.AC1027 };
foreach (var v in versions)
{
    var p = Path.Combine(outDir, $"sp13_{v}.dwg");
    var doc = Build(v);
    try { U.Write(doc, p, v); } catch (Exception ex) { Chk($"{v} write", false, ex.Message); continue; }
    var rr = U.Read(p);
    if (rr.Doc is null) { Chk($"{v} read", false, rr.Error ?? ""); continue; }
    Chk($"{v} read", true, $"notifs={rr.Notifs.Count(n => n.StartsWith("Error") || n.Contains("Exception"))} errors");
    var texts = rr.Doc.Entities.OfType<TextEntity>().ToList();
    Chk($"{v} count", texts.Count == cases.Length, $"{texts.Count}/{cases.Length}");
    for (int i = 0; i < cases.Length && i < texts.Count; i++)
    {
        var c = cases[i]; var t = texts[i];
        double rotDeg = t.Rotation * 180 / Math.PI;
        bool colOk = c.Col.IsByBlock == t.Color.IsByBlock && (c.Col.IsByLayer == t.Color.IsByLayer) && (c.Col.IsByLayer || c.Col.IsByBlock || c.Col.Index == t.Color.Index);
        bool ok = t.Value == c.Text && Math.Abs(t.Height - c.H) < 1e-9 && Math.Abs(rotDeg - c.RotDeg) < 1e-6
            && t.Style.Name == c.Style && colOk && t.Layer.Name == "LY_TEXT"
            && Math.Abs(t.InsertPoint.Y - 20.123456789) < 1e-9 && t.Mirror == 0 || false;
        Chk($"{v} {c.Name}", t.Value == c.Text && Math.Abs(t.Height - c.H) < 1e-9 && Math.Abs(rotDeg - c.RotDeg) < 1e-6
            && t.Style.Name == c.Style && colOk && t.Layer.Name == "LY_TEXT" && Math.Abs(t.InsertPoint.Y - 20.123456789) < 1e-9,
            $"val={(t.Value == c.Text)} h={t.Height} rot={rotDeg:F6} style={t.Style.Name} color(idx={t.Color.Index},byLayer={t.Color.IsByLayer},byBlock={t.Color.IsByBlock}) layer={t.Layer.Name} wf={t.WidthFactor} obl={t.ObliqueAngle} lt={t.LineType?.Name}");
    }
    // 스타일 목록·현재 스타일
    var names = rr.Doc.TextStyles.Select(s => $"{s.Name}[{s.Filename}|{s.BigFontFilename}]").ToList();
    Chk($"{v} styles", rr.Doc.TextStyles.Contains("Standard") && rr.Doc.TextStyles.Contains("ST_KR") && rr.Doc.TextStyles.Contains("ST_SHX"), string.Join(", ", names));
    Chk($"{v} currentStyle", rr.Doc.Header.CurrentTextStyleName == "ST_KR", $"name='{rr.Doc.Header.CurrentTextStyleName}' obj='{rr.Doc.Header.CurrentTextStyle?.Name}'");
    var kr = rr.Doc.TextStyles["ST_KR"]; var sx = rr.Doc.TextStyles["ST_SHX"];
    Chk($"{v} fontFiles", kr.Filename == "malgun.ttf" && sx.Filename == "simplex.shx" && sx.BigFontFilename == "hanguldb.shx", $"kr='{kr.Filename}' shx='{sx.Filename}'/'{sx.BigFontFilename}'");
    // 기존 스타일 개수 불변(새 스타일 안 생김)
    Chk($"{v} noNewStyle", rr.Doc.TextStyles.Count() == 3, $"count={rr.Doc.TextStyles.Count()}");
}

// 새 도면(CadDocument 기본)에서 현재 스타일·스타일 목록 기본값
{
    var d = new CadDocument();
    Chk("default doc styles", d.TextStyles.Contains("Standard"), $"names={string.Join(",", d.TextStyles.Select(s => s.Name))} current='{d.Header.CurrentTextStyleName}' obj={(d.Header.CurrentTextStyle?.Name ?? "null")}");
}
// 존재하지 않는 현재 스타일 이름을 가진 도면(손상 상황): 이름은 읽히나 조회 실패 시 폴백이 필요한지
{
    var d = Build(ACadVersion.AC1032);
    var p = Path.Combine(outDir, "sp13_badcurrent.dwg");
    try { d.Header.CurrentTextStyleName = "NOPE"; Chk("badCurrent setter", false, "예외 없음(예상 밖)"); } catch (KeyNotFoundException) { Chk("badCurrent setter throws KeyNotFound(존재하지 않는 이름 지정 불가)", true); }
    try { U.Write(d, p, ACadVersion.AC1032); var r = U.Read(p); Chk("badCurrent read", r.Doc != null, $"name='{r.Doc?.Header.CurrentTextStyleName}' obj={(r.Doc?.Header.CurrentTextStyle?.Name ?? "null")}"); }
    catch (Exception ex) { Chk("badCurrent write/read", true, "예외로 거부: " + ex.GetType().Name + " " + ex.Message); }
}
// 기존 도면 위에 TEXT 추가(읽은 문서에 Add → 저장 → 재열기, 핸들 부여)
{
    var p0 = Path.Combine(outDir, "sp13_AC1032.dwg");
    var rr = U.Read(p0);
    var doc = rr.Doc!;
    int before = doc.Entities.Count();
    var t = new TextEntity { Value = "추가된 문자", InsertPoint = new XYZ(1, 2, 0), Height = 2.5, Rotation = Math.PI / 2, Style = doc.TextStyles["ST_KR"], Layer = doc.Layers["LY_TEXT"] };
    doc.Entities.Add(t);
    Chk("added handle assigned", t.Handle != 0, $"handle={t.Handle:X}");
    var p1 = Path.Combine(outDir, "sp13_added.dwg");
    U.Write(doc, p1, ACadVersion.AC1032);
    var r2 = U.Read(p1);
    var added = r2.Doc!.Entities.OfType<TextEntity>().FirstOrDefault(x => x.Value == "추가된 문자");
    Chk("added roundtrip", added != null && Math.Abs(added.Rotation - Math.PI / 2) < 1e-9 && r2.Doc.Entities.Count() == before + 1 && added.Style.Name == "ST_KR", $"count {before}->{r2.Doc.Entities.Count()}");
    // 기본 LineType, Color 기본값 확인
    Chk("added defaults", added != null && added.Color.IsByLayer && (added.LineType?.Name ?? "ByLayer") == "ByLayer", $"lt={added?.LineType?.Name} color.IsByLayer={added?.Color.IsByLayer}");
}
// 색 경계: 0/1/255/256 (SP-9 재확인은 생략), TEXT 트루컬러 아님
// 기본 TEXT 생성자의 기본값 확인
{
    var t = new TextEntity();
    Console.WriteLine($"default TextEntity: h={t.Height} wf={t.WidthFactor} obl={t.ObliqueAngle} style={t.Style?.Name} color.IsByLayer={t.Color.IsByLayer} hAlign={t.HorizontalAlignment} vAlign={t.VerticalAlignment}");
    sb.AppendLine($"default TextEntity: h={t.Height} wf={t.WidthFactor} obl={t.ObliqueAngle} style={t.Style?.Name} byLayer={t.Color.IsByLayer} hAlign={t.HorizontalAlignment} vAlign={t.VerticalAlignment}");
}
Console.WriteLine($"TOTAL pass={pass} fail={fail}");
sb.AppendLine($"TOTAL pass={pass} fail={fail}");
File.WriteAllText(U.Rep("sp13-text-add.md"), sb.ToString());
