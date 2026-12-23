using System.Globalization;
using System.Text;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Compare;

/// <summary>CSV·목록에 쓰는 문구 공급자. 문구의 출처는 ui-guide 문구 사전이고 Desktop 이 다른 구현을 끼울 수 있다.</summary>
public interface IDiffTextFormatter
{
    IReadOnlyList<string> Headers { get; }

    string KindName(DiffKind kind);

    string EntityName(EntityKind kind);

    /// <summary>변경 요약. <paramref name="full"/> = false 이면 첫 항목 + "외 N개", true 이면 모두.</summary>
    string Summarize(IReadOnlyList<PropertyChange> changes, bool full);

    string Coordinate(double value);
}

/// <summary>ui-guide 6절(S-6)의 한글 문구를 쓰는 기본 구현.</summary>
public sealed class KoreanDiffTextFormatter : IDiffTextFormatter
{
    private const int TextPreviewLength = 20;

    public IReadOnlyList<string> Headers { get; } =
        ["번호", "차이 종류", "객체 종류", "레이어", "핸들 A", "핸들 B", "위치 X", "위치 Y", "변경 요약"];

    public string KindName(DiffKind kind) => kind switch
    {
        DiffKind.Deleted => "삭제",
        DiffKind.Added => "추가",
        DiffKind.Changed => "변경",
        _ => "동일",
    };

    public string EntityName(EntityKind kind) => kind switch
    {
        EntityKind.Line => "선",
        EntityKind.Circle => "원",
        EntityKind.Arc => "호",
        EntityKind.Polyline => "폴리선",
        EntityKind.Ellipse => "타원",
        EntityKind.Spline => "스플라인",
        EntityKind.Text => "문자",
        EntityKind.MText => "여러 줄 문자",
        EntityKind.Insert => "블록 참조",
        EntityKind.Hatch => "해치",
        EntityKind.Dimension => "치수",
        EntityKind.Point => "점",
        EntityKind.Solid => "솔리드",
        _ => "기타",
    };

    public string Coordinate(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

    public string Summarize(IReadOnlyList<PropertyChange> changes, bool full)
    {
        if (changes.Count == 0)
        {
            return string.Empty;
        }

        if (full)
        {
            return string.Join("; ", changes.Select(One));
        }

        return changes.Count == 1 ? One(changes[0]) : $"{One(changes[0])} 외 {changes.Count - 1}개";
    }

    private static string Preview(string? s)
    {
        s ??= string.Empty;
        return s.Length <= TextPreviewLength ? s : s[..TextPreviewLength] + "…";
    }

    private static string Flag(string? v) => v == "true" ? "켜짐" : "꺼짐";

    private static string One(PropertyChange c)
    {
        if (c.Delta is { } d && c.Key is PropertyKey.Geometry or PropertyKey.InsertPoint)
        {
            return $"위치 이동 (ΔX {d.X.ToString("F3", CultureInfo.InvariantCulture)}, ΔY {d.Y.ToString("F3", CultureInfo.InvariantCulture)})";
        }

        return c.Key switch
        {
            PropertyKey.Radius => $"반지름 {c.Before} → {c.After}",
            PropertyKey.Layer => $"레이어 {c.Before} → {c.After}",
            PropertyKey.Color => $"색 {c.Before} → {c.After}",
            PropertyKey.Linetype => $"선종류 {c.Before} → {c.After}",
            PropertyKey.TextContent => $"문자 '{Preview(c.Before)}' → '{Preview(c.After)}'",
            PropertyKey.TextHeight => $"문자 높이 {c.Before} → {c.After}",
            PropertyKey.BlockName => $"블록 이름 {c.Before} → {c.After}",
            PropertyKey.InsertPoint => $"삽입점 {c.Before} → {c.After}",
            PropertyKey.Scale => $"축척 {c.Before} → {c.After}",
            PropertyKey.Rotation => $"회전 {c.Before} → {c.After}",
            PropertyKey.AttributeValue => $"속성값 {c.Before} → {c.After}",
            PropertyKey.BlockDefinition => "블록 정의 변경",
            PropertyKey.LayerOn => $"표시 {Flag(c.Before)} → {Flag(c.After)}",
            PropertyKey.LayerFrozen => $"동결 {Flag(c.Before)} → {Flag(c.After)}",
            PropertyKey.LayerLocked => $"잠금 {Flag(c.Before)} → {Flag(c.After)}",
            _ => "형상 변경",
        };
    }
}

/// <summary>
/// 차이 목록 CSV(AC-76). UTF-8 BOM(엑셀에서 한글 유지), CRLF, 쉼표·따옴표·줄바꿈 값은 따옴표로 감싼다.
/// 수식 주입 방지(architecture 7절): 문자 값이 <c>= + - @</c>(그리고 탭·CR)로 시작하면 앞에 <c>'</c>를 붙인다. 숫자 열은 건드리지 않는다.
/// </summary>
public static class DiffCsvWriter
{
    private static readonly char[] FormulaStarts = ['=', '+', '-', '@', '\t', '\r'];

    /// <summary>전체 차이 목록(필터와 무관)을 쓴다. 0건이면 머리글만 쓴다. 스트림은 닫지 않는다.</summary>
    public static void Write(CompareResult result, Stream output, IDiffTextFormatter? formatter = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(output);
        var f = formatter ?? new KoreanDiffTextFormatter();
        using var writer = new StreamWriter(output, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), 4096, leaveOpen: true) { NewLine = "\r\n" };
        writer.WriteLine(string.Join(',', f.Headers.Select(h => Quote(Guard(h)))));
        foreach (var d in result.Diffs)
        {
            var cells = new[]
            {
                d.No.ToString(CultureInfo.InvariantCulture),
                Quote(Guard(f.KindName(d.Kind))),
                Quote(Guard(f.EntityName(d.Type))),
                Quote(Guard(d.Layer)),
                Quote(Guard(d.HandleA?.ToString() ?? string.Empty)),
                Quote(Guard(d.HandleB?.ToString() ?? string.Empty)),
                f.Coordinate(d.Location.X),
                f.Coordinate(d.Location.Y),
                Quote(Guard(f.Summarize(d.Changes, full: true))),
            };
            writer.WriteLine(string.Join(',', cells));
        }

        writer.Flush();
    }

    /// <summary>수식으로 읽힐 수 있는 문자 값 앞에 <c>'</c>를 붙인다.</summary>
    internal static string Guard(string value) =>
        value.Length > 0 && Array.IndexOf(FormulaStarts, value[0]) >= 0 ? "'" + value : value;

    internal static string Quote(string value) =>
        value.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : value;
}
