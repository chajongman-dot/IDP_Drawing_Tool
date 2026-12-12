using System.Text;

namespace IdpDrawingTool.Desktop.Rendering;

/// <summary>문자 표시용 정리: MTEXT 서식 코드와 %% 특수 코드를 화면에 보일 글자로 바꾼다(문자 내용은 로그에 남기지 않는다).</summary>
public static class MTextFormat
{
    /// <summary>MTEXT 원문 → 줄 목록. <c>\P</c>는 줄바꿈, <c>{ }</c>와 <c>\f…;</c> 같은 서식은 버린다.</summary>
    public static IReadOnlyList<string> ToLines(string raw)
    {
        var lines = new List<string>();
        var sb = new StringBuilder();
        for (var i = 0; i < raw.Length; i++)
        {
            var c = raw[i];
            if (c == '{' || c == '}')
            {
                continue;
            }

            if (c != '\\' || i + 1 >= raw.Length)
            {
                sb.Append(c);
                continue;
            }

            var n = raw[++i];
            switch (n)
            {
                case 'P' or 'p':
                    lines.Add(sb.ToString());
                    sb.Clear();
                    break;
                case '~':
                    sb.Append(' ');
                    break;
                case '\\' or '{' or '}':
                    sb.Append(n);
                    break;
                case 'U' when i + 6 < raw.Length && raw[i + 1] == '+' && int.TryParse(raw.AsSpan(i + 2, 4), System.Globalization.NumberStyles.HexNumber, null, out var cp):
                    sb.Append((char)cp);
                    i += 5;
                    break;
                case 'L' or 'l' or 'O' or 'o' or 'K' or 'k':
                    break;
                default:
                    var end = raw.IndexOf(';', i);
                    if (end > i)
                    {
                        i = end;
                    }

                    break;
            }
        }

        lines.Add(sb.ToString());
        return lines.Select(Clean).ToList();
    }

    /// <summary>TEXT 한 줄의 %%c(Ø) %%d(°) %%p(±) 치환, %%u·%%o(밑줄·윗줄)는 제거.</summary>
    public static string Clean(string text)
    {
        if (!text.Contains("%%", StringComparison.Ordinal))
        {
            return text;
        }

        return text
            .Replace("%%c", "Ø", StringComparison.OrdinalIgnoreCase)
            .Replace("%%d", "°", StringComparison.OrdinalIgnoreCase)
            .Replace("%%p", "±", StringComparison.OrdinalIgnoreCase)
            .Replace("%%u", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("%%o", string.Empty, StringComparison.OrdinalIgnoreCase);
    }
}
