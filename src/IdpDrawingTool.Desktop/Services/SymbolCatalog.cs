using IdpDrawingTool.Core.Symbols;

namespace IdpDrawingTool.Desktop.Services;

/// <summary>심볼 창 목록의 한 줄(S-14). 표시 이름은 내장이면 문구 사전 키, 내 심볼이면 사용자가 정한 이름 그대로(번역하지 않음, AC-322).</summary>
public sealed record SymbolListItem(SymbolDefinition Definition)
{
    public string Id => Definition.Id;

    public string Display => Definition.NameKey is { } key ? Strings.Get(key) : Definition.UserName ?? Definition.Id;

    /// <summary>"내장" / "내 심볼" 구분 글자(AC-287·AC-318 확장 자리).</summary>
    public string SourceLabel => Strings.Get(Definition.Source == SymbolSource.Builtin ? "dlg.symbol.source.builtin" : "dlg.symbol.source.user");

    public string Line => Display + " · " + SourceLabel;

    public string AutomationId => "S14.Symbol.List.Item." + Id;
}

/// <summary>
/// 심볼 창에 보일 심볼 목록: 내장(위, 정의 순서) 다음에 내 심볼(이름순). 내 심볼은 구현 단위 ②(F-44)에서 라이브러리 저장소가 채운다.
/// </summary>
public static class SymbolCatalog
{
    public static IReadOnlyList<SymbolListItem> Build(IEnumerable<SymbolDefinition>? userSymbols = null) =>
    [
        .. BuiltinSymbols.All.Select(d => new SymbolListItem(d)),
        .. (userSymbols ?? []).OrderBy(d => d.UserName, StringComparer.OrdinalIgnoreCase).Select(d => new SymbolListItem(d)),
    ];
}
