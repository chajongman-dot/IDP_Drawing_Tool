using System.Globalization;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Desktop.Services;

/// <summary>
/// 선택 언어로 만드는 비교 문구 공급자(F-40, architecture 5.10.3). S-6 화면과 CSV 내보내기가 같은 공급자를 쓴다(AC-184).
/// 문구는 부를 때마다 <see cref="Strings"/>에서 읽으므로 언어를 바꾸면 다음 호출부터 새 언어다.
/// 한국어 출력은 Core의 <see cref="KoreanDiffTextFormatter"/>와 같아야 한다(시험이 두 곳을 맞춰 본다).
/// 도면 값(레이어·블록 이름·문자 내용)은 번역하지 않는다.
/// </summary>
public sealed class LocalizedDiffTextFormatter : IDiffTextFormatter
{
    private const int TextPreviewLength = 20;

    public static LocalizedDiffTextFormatter Instance { get; } = new();

    public IReadOnlyList<string> Headers =>
    [
        Strings.Get("csv.header.no"), Strings.Get("csv.header.kind"), Strings.Get("csv.header.entity"), Strings.Get("csv.header.layer"),
        Strings.Get("csv.header.handleA"), Strings.Get("csv.header.handleB"), Strings.Get("csv.header.x"), Strings.Get("csv.header.y"),
        Strings.Get("csv.header.summary"),
    ];

    /// <summary>CSV의 "차이 종류" 값. 화면 표기(<c>diff.kind.*</c>)의 기호(− + ~ =) 없는 낱말이다.</summary>
    public string KindName(DiffKind kind) => Strings.Get("csv.kind." + kind);

    public string EntityName(EntityKind kind) => Strings.Get("entity.kind." + kind);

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

        return changes.Count == 1
            ? One(changes[0])
            : Strings.Format("diff.summary.more", ("first", One(changes[0])), ("k", changes.Count - 1));
    }

    private static string Preview(string? s)
    {
        s ??= string.Empty;
        return s.Length <= TextPreviewLength ? s : s[..TextPreviewLength] + "…";
    }

    private static string Flag(string? v) => Strings.Get(v == "true" ? "diff.summary.on" : "diff.summary.off");

    private static string Pair(string key, string? before, string? after) =>
        Strings.Format(key, ("before", before), ("after", after));

    private static string One(PropertyChange c)
    {
        if (c.Delta is { } d && c.Key is PropertyKey.Geometry or PropertyKey.InsertPoint)
        {
            return Strings.Format(
                "diff.summary.move",
                ("dx", d.X.ToString("F3", CultureInfo.InvariantCulture)),
                ("dy", d.Y.ToString("F3", CultureInfo.InvariantCulture)));
        }

        return c.Key switch
        {
            PropertyKey.Radius => Pair("diff.summary.radius", c.Before, c.After),
            PropertyKey.Layer => Pair("diff.summary.layer", c.Before, c.After),
            PropertyKey.Color => Pair("diff.summary.color", c.Before, c.After),
            PropertyKey.Linetype => Pair("diff.summary.linetype", c.Before, c.After),
            PropertyKey.TextContent => Pair("diff.summary.textContent", Preview(c.Before), Preview(c.After)),
            PropertyKey.TextHeight => Pair("diff.summary.textHeight", c.Before, c.After),
            PropertyKey.BlockName => Pair("diff.summary.blockName", c.Before, c.After),
            PropertyKey.InsertPoint => Pair("diff.summary.insertPoint", c.Before, c.After),
            PropertyKey.Scale => Pair("diff.summary.scale", c.Before, c.After),
            PropertyKey.Rotation => Pair("diff.summary.rotation", c.Before, c.After),
            PropertyKey.AttributeValue => Pair("diff.summary.attributeValue", c.Before, c.After),
            PropertyKey.BlockDefinition => Strings.Get("diff.summary.blockDefinition"),
            PropertyKey.LayerOn => Pair("diff.summary.layerOn", Flag(c.Before), Flag(c.After)),
            PropertyKey.LayerFrozen => Pair("diff.summary.layerFrozen", Flag(c.Before), Flag(c.After)),
            PropertyKey.LayerLocked => Pair("diff.summary.layerLocked", Flag(c.Before), Flag(c.After)),
            _ => Strings.Get("diff.summary.shape"),
        };
    }
}
