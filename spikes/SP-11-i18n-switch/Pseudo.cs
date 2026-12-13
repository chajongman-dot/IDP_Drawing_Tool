using System.Text;
using System.Text.RegularExpressions;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>의사 현지화: 한글 글자 수 n 을 영문 대·소문자 혼합 k·n 자로 바꾼다. 자리표시자 {…}·숫자·기호·액세스 키는 유지.</summary>
internal static class Pseudo
{
    // 영어 UI 에서 흔한 단어(대문자 시작, W·m·i 가 섞이도록)로 만든 흐름. 한 값마다 시작 단어를 키 해시로 달리해 글자 분포를 고르게 한다.
    private static readonly string[] Words =
    [
        "Window", "Between", "Zoom", "Maximum", "Object", "Position", "Layer", "Change", "Minimum", "Tolerance", "Display", "Edit",
        "Move", "Copy", "Original", "Comparison", "Result", "Shortcut", "Unsaved", "Fonts", "Linetype", "Color", "Settings", "Cancel", "Record", "Width", "Simple", "Mixed",
    ];

    private static readonly Regex AccessKey = new(@"\(_([A-Za-z])\)$", RegexOptions.Compiled);

    public static bool IsHangul(char c) => (c >= '가' && c <= '힣') || (c >= 'ㄱ' && c <= 'ㆎ');

    public static int HangulCount(string s) => s.Count(IsHangul);

    public static string Make(string key, string ko, double k)
    {
        var access = AccessKey.Match(ko);
        var src = access.Success ? ko[..access.Index] : ko;
        uint hash = 2166136261;
        foreach (var ch in key)
        {
            hash = (hash ^ ch) * 16777619;
        }

        var wi = (int)(hash % (uint)Words.Length);
        var sb = new StringBuilder();
        for (var i = 0; i < src.Length;)
        {
            if (!IsHangul(src[i]))
            {
                sb.Append(src[i]);
                i++;
                continue;
            }

            var j = i;
            while (j < src.Length && IsHangul(src[j]))
            {
                j++;
            }

            var m = (int)Math.Ceiling(k * (j - i));
            sb.Append(Chunk(m, ref wi));
            i = j;
        }

        var result = sb.ToString();
        if (access.Success && result.Length > 0)
        {
            result = "_" + access.Groups[1].Value + (result.Length > 1 ? result[1..] : string.Empty);
        }

        return result;
    }

    private static string Chunk(int m, ref int wi)
    {
        var sb = new StringBuilder();
        while (sb.Length < m)
        {
            var w = Words[wi % Words.Length];
            wi++;
            var sep = sb.Length > 0 && m > 6 ? " " : string.Empty;
            var room = m - sb.Length - sep.Length;
            if (room <= 0)
            {
                break;
            }

            sb.Append(sep).Append(w.Length <= room ? w : w[..room]);
        }

        return sb.ToString();
    }
}
