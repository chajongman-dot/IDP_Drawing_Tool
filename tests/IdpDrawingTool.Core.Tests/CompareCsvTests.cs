using System.Text;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Model;
using static IdpDrawingTool.Core.Tests.Ents;

namespace IdpDrawingTool.Core.Tests;

public class CompareCsvTests
{
    private static byte[] Export(DrawingModel a, DrawingModel b)
    {
        var r = new CompareEngine().Compare(a, b, new CompareOptions(), null, CancellationToken.None);
        using var ms = new MemoryStream();
        DiffCsvWriter.Write(r, ms);
        return ms.ToArray();
    }

    private static string[] Lines(byte[] bytes) => new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    [Trait("AC", "AC-76")]
    public void AC76_Csv_HeaderColumns_Utf8Bom_KoreanReadBack()
    {
        var bytes = Export(Doc(Tx(1, "고정 구멍", 0, 0, "치수")), Doc(Tx(1, "고정 구멍 4-Ø10", 0, 0, "치수")));
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        var lines = Lines(bytes);
        Assert.Equal("번호,차이 종류,객체 종류,레이어,핸들 A,핸들 B,위치 X,위치 Y,변경 요약", lines[0]);
        Assert.Equal("1,변경,문자,치수,1,1,0,0,문자 '고정 구멍' → '고정 구멍 4-Ø10'", lines[1]);
    }

    [Fact]
    [Trait("AC", "AC-76")]
    public void AC76_Csv_ZeroDiffs_HeaderOnly()
    {
        var lines = Lines(Export(Doc(Ln(1, 0, 0, 1, 1)), Doc(Ln(1, 0, 0, 1, 1))));
        Assert.Single(lines);
    }

    [Fact]
    [Trait("AC", "AC-76")]
    public void AC76_Csv_QuotesCommasNewlines_Escaped()
    {
        var a = Doc(Tx(1, "a", 0, 0, "L,1"), Tx(2, "p", 0, 20), Tx(3, "q", 0, 30));
        var b = Doc(Tx(1, "a", 0, 0, "L,1"), Tx(2, "줄1\n줄2", 0, 20), Tx(3, "큰\"따옴표\",쉼표", 0, 30));
        var text = new UTF8Encoding(false).GetString(Export(a, b), 3, Export(a, b).Length - 3);
        Assert.Contains("\"문자 'p' → '줄1\n줄2'\"", text);
        Assert.Contains("\"문자 'q' → '큰\"\"따옴표\"\",쉼표'\"", text);
    }

    [Theory]
    [Trait("AC", "AC-76")]
    [InlineData("=1+1")]
    [InlineData("+cmd")]
    [InlineData("-2+3")]
    [InlineData("@SUM(A1)")]
    [InlineData("\tTAB")]
    public void AC76_Csv_FormulaInjection_Prefixed(string layer)
    {
        var a = Doc([Ln(1, 0, 0, 1, 1, layer)], null, [Lay("0"), Lay(layer)]);
        var b = Doc([], null, [Lay("0"), Lay(layer)]);
        var cols = ParseRow(Lines(Export(a, b))[1]);
        Assert.Equal("'" + layer, cols[3]);
    }

    [Fact]
    [Trait("AC", "AC-76")]
    public void AC76_Csv_NegativeCoordinatesStayNumeric_NotPrefixed()
    {
        var b = Doc(Ln(5, -10.5, -20, -10.5, -20.0000001));
        var cols = ParseRow(Lines(Export(Doc(), b))[1]);
        Assert.Equal("-10.5", cols[6]);
        Assert.Equal("-20", cols[7]);
    }

    [Fact]
    [Trait("AC", "AC-76")]
    public void AC76_Csv_AddedDeleted_EmptyHandleSideAndSummary()
    {
        var cols = ParseRow(Lines(Export(Doc(Ci(0xAB, 1, 2, 3)), Doc()))[1]);
        Assert.Equal(["1", "삭제", "원", "0", "AB", "", "1", "2", ""], cols);
    }

    [Fact]
    [Trait("AC", "AC-69")]
    public void AC69_Summary_Formats_FirstPlusOthers_AndMoveDelta()
    {
        var f = new KoreanDiffTextFormatter();
        var r = new CompareEngine().Compare(
            Doc(Ci(1, 0, 0, 5), Ci(2, 0, 0, 5, "A"), Tx(3, "012345678901234567890123", 0, 0)),
            Doc(Ci(1, 0, 0, 6), Ci(2, 10, 0, 5, "B"), Tx(3, "x", 0, 0)),
            new CompareOptions(), null, CancellationToken.None);
        var byHandle = r.Diffs.ToDictionary(d => d.HandleA!.Value);
        Assert.Equal("반지름 5 → 6", f.Summarize(byHandle[H(1)].Changes, false));
        Assert.Equal("레이어 A → B 외 1개", f.Summarize(byHandle[H(2)].Changes, false));
        Assert.Equal("레이어 A → B; 위치 이동 (ΔX 10.000, ΔY 0.000)", f.Summarize(byHandle[H(2)].Changes, true));
        Assert.Equal("문자 '01234567890123456789…' → 'x'", f.Summarize(byHandle[H(3)].Changes, false));
    }

    private static List<string> ParseRow(string line)
    {
        var cells = new List<string>();
        var sb = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                {
                    sb.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    quoted = false;
                }
                else
                {
                    sb.Append(c);
                }
            }
            else if (c == '"')
            {
                quoted = true;
            }
            else if (c == ',')
            {
                cells.Add(sb.ToString());
                sb.Clear();
            }
            else
            {
                sb.Append(c);
            }
        }

        cells.Add(sb.ToString());
        return cells;
    }
}
