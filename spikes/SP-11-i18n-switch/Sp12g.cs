using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Tests;

public class Sp12G
{
    [AvaloniaFact]
    public void Step_Glyphs_Fonts_AvgWidth()
    {
        var sb = new StringBuilder("# SP-12 원 데이터: 글꼴·글리프·글자 폭\n\n");
        sb.AppendLine($"- OS {Environment.OSVersion}, Avalonia 기본 글꼴 `{FontManager.Current.DefaultFontFamily.Name}`, 설치 글꼴 수 {SKFontManager.Default.FontFamilyCount}\n");
        var candidates = new[] { "Segoe UI", "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans KR", "Helvetica Neue", "Arial", "Menlo" };
        var specials = new[] { ('°', "도(°)"), ('×', "곱(×)"), ('…', "말줄임(…)"), ('−', "마이너스(−) U+2212"), ('²', "제곱(²)"), ('·', "가운뎃점(·)"), ('+', "+"), ('~', "~"), ('=', "="), ('✓', "✓"), ('✕', "✕"), ('●', "●"), ('○', "○"), ('⚠', "⚠"), ('ⓘ', "ⓘ"), ('⛔', "⛔"), ('◆', "◆"), ('▶', "▶"), ('□', "□"), ('△', "△"), ('→', "→"), ('«', "«") };
        sb.AppendLine("## 글꼴 후보별 글리프 포함 여부 (SkiaSharp 로 해당 글꼴 파일 직접 조회; 설치 안 된 글꼴은 `미설치`)\n");
        sb.Append("| 글리프 |");
        foreach (var c in candidates)
        {
            sb.Append($" {c} |");
        }

        sb.AppendLine("\n|---|" + string.Concat(candidates.Select(_ => "---|")));
        var faces = candidates.ToDictionary(c => c, c => SKFontManager.Default.MatchFamily(c, SKFontStyle.Normal));
        faces = faces.ToDictionary(kv => kv.Key, kv => kv.Value is { } t && string.Equals(t.FamilyName, kv.Key, StringComparison.OrdinalIgnoreCase) ? kv.Value : null)!;
        foreach (var (ch, name) in specials.Concat([('가', "한글 '가'"), ('W', "Latin 'W'")]))
        {
            sb.Append($"| {name} U+{(int)ch:X4} |");
            foreach (var c in candidates)
            {
                sb.Append(faces[c] is null ? " 미설치 |" : faces[c]!.ContainsGlyph(ch) ? " O |" : " **X** |");
            }

            sb.AppendLine();
        }

        sb.AppendLine();
        // 제품 사전에서 쓰는 비ASCII·비한글 글자 전부 → 기본 글꼴 체인에서 대체 글꼴(MatchCharacter) 필요 여부
        var chars = Lab.KoPairs().SelectMany(p => p.Value.EnumerateRunes()).Where(r => r.Value > 127 && !(r.Value <= 0xFFFF && Pseudo.IsHangul((char)r.Value))).Select(r => r.Value).Distinct().OrderBy(c => c).ToList();
        sb.AppendLine($"## 제품 문구 사전(641키)에 쓰인 비ASCII·비한글 글자 {chars.Count}종: {string.Concat(chars.Select(char.ConvertFromUtf32))}\n");
        var def = SKTypeface.Default;
        sb.AppendLine($"- Skia 기본 글꼴 `{def.FamilyName}` 이 직접 가진 글자: {string.Concat(chars.Where(c => def.ContainsGlyph(c)).Select(char.ConvertFromUtf32))}");
        var needFallback = chars.Where(c => !def.ContainsGlyph(c)).ToList();
        sb.AppendLine($"- 기본 글꼴에 없어 대체 글꼴이 필요한 글자: {string.Concat(needFallback.Select(char.ConvertFromUtf32))}");
        foreach (var c in needFallback)
        {
            var fb = SKFontManager.Default.MatchCharacter(def.FamilyName, c);
            sb.AppendLine($"  - U+{c:X4} `{char.ConvertFromUtf32(c)}` → 대체 글꼴 {(fb is null ? "**없음(두부 글자 가능)**" : fb.FamilyName)}");
        }

        // 줄 높이: 같은 FontFamily 목록으로 한/영/혼합 줄 높이
        sb.AppendLine("\n## 줄 높이(DesiredSize.Height, FontSize 14): 언어 전환 때 레이아웃 점프가 생기는지\n");
        sb.AppendLine("| FontFamily | 한국어 `도면 열기` | English `Open drawing` | 혼합 `열기 Open` | 기호 `° × … − ²` | 한글+영문+기호 |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var fam in new[] { "(제품 현재: 지정 없음)", "Segoe UI, Malgun Gothic, Apple SD Gothic Neo, Noto Sans KR", "Apple SD Gothic Neo", "Helvetica Neue", "Arial" })
        {
            double H(string s)
            {
                var tb = new TextBlock { Text = s, FontSize = 14 };
                if (!fam.StartsWith('('))
                {
                    tb.FontFamily = new FontFamily(fam);
                }

                var w = new Window { Content = tb, Width = 400, Height = 100 };
                w.Show();
                tb.Measure(Size.Infinity);
                var h = tb.DesiredSize.Height;
                w.Close();
                return h;
            }

            sb.AppendLine($"| {fam} | {H("도면 열기"):F2} | {H("Open drawing"):F2} | {H("열기 Open"):F2} | {H("° × … − ²"):F2} | {H("도면 Open ° × … −"):F2} |");
        }

        // 평균 글자 폭
        sb.AppendLine("\n## 평균 글자 폭 (FormattedText, FontSize 14, 제품 기본 글꼴)\n");
        double W(string s) => Audit.Natural(s, new Typeface(FontManager.Current.DefaultFontFamily), 14);
        var hangulSample = string.Concat(Lab.KoPairs().SelectMany(p => p.Value).Where(Pseudo.IsHangul).Take(2000));
        var hangulAvg = W(hangulSample) / hangulSample.Length;
        var pseudoSample = string.Join(" ", Lab.KoPairs().Where(p => Pseudo.HangulCount(p.Value) > 0).Take(300).Select(p => Pseudo.Make(p.Key, p.Value, 2.0)));
        var pseudoAvg = W(pseudoSample) / pseudoSample.Length;
        var realSample = string.Join(" ", RealEn.Map.Values.Where(v => !v.Contains('ⓘ', StringComparison.Ordinal)));
        var realAvg = W(realSample) / realSample.Length;
        sb.AppendLine($"- 한글 1자 평균 {hangulAvg:F2}px (= {hangulAvg / 14:F2}em)");
        sb.AppendLine($"- 의사 영어(공백 포함) 1자 평균 {pseudoAvg:F2}px → 한글 대비 {pseudoAvg / hangulAvg:F2}배 (글자 수 2.0배면 폭 {2.0 * pseudoAvg / hangulAvg:F2}배, 2.5배면 {2.5 * pseudoAvg / hangulAvg:F2}배)");
        sb.AppendLine($"- 실제 영어 후보 58개 문구(공백 포함) 1자 평균 {realAvg:F2}px → 한글 대비 {realAvg / hangulAvg:F2}배");
        var ratio = new List<double>();
        foreach (var (k, en) in RealEn.Map)
        {
            var ko = Lab.KoPairs().First(p => p.Key == k).Value;
            var koText = System.Text.RegularExpressions.Regex.Replace(ko, @"\(_[A-Za-z]\)$", string.Empty);
            if (Pseudo.HangulCount(ko) == 0)
            {
                continue;
            }

            ratio.Add(W(en.Replace("_", string.Empty, StringComparison.Ordinal)) / W(koText));
        }

        sb.AppendLine($"- 실제 영어 후보 대 한국어 **폭 비** (영어 폭 / 한국어 폭, {ratio.Count}개): 중앙값 {ratio.OrderBy(x => x).ElementAt(ratio.Count / 2):F2}, 최대 {ratio.Max():F2}, 최소 {ratio.Min():F2}, 1.3 초과 {ratio.Count(r => r > 1.3)}개");
        var lengthRatios = new List<(string K, double Len, double Width)>();
        foreach (var (k, en) in RealEn.Map)
        {
            var ko = Lab.KoPairs().First(p => p.Key == k).Value;
            var n = Pseudo.HangulCount(ko);
            if (n == 0)
            {
                continue;
            }

            lengthRatios.Add((k, (double)en.Replace("_", string.Empty, StringComparison.Ordinal).Length / n, W(en.Replace("_", string.Empty, StringComparison.Ordinal)) / W(System.Text.RegularExpressions.Regex.Replace(ko, @"\(_[A-Za-z]\)$", string.Empty))));
        }

        sb.AppendLine($"- 실제 영어 글자 수 / 한글 글자 수: 중앙값 {lengthRatios.Select(x => x.Len).OrderBy(x => x).ElementAt(lengthRatios.Count / 2):F2}, 최대 {lengthRatios.Max(x => x.Len):F2} ({lengthRatios.MaxBy(x => x.Len).K})");
        sb.AppendLine("- 폭 비 상위 8개:");
        foreach (var x in lengthRatios.OrderByDescending(x => x.Width).Take(8))
        {
            sb.AppendLine($"  - `{x.K}` 폭 비 {x.Width:F2}, 글자 수 비 {x.Len:F2}");
        }

        Lab.Write("sp12-glyphs-fonts.md", sb);
    }
}
