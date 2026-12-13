using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Symbols;

/// <summary>심볼 출처. 내장은 코드로 정의하고, 내 심볼(F-44, 구현 단위 ②)은 라이브러리 파일에서 읽는다.</summary>
public enum SymbolSource { Builtin, User }

/// <summary>
/// 도면에 블록 정의+INSERT로 들어가는 심볼의 정의(architecture 5.14.2). 모양은 원점(0,0) 기준이고 레이어 "0"·색·선종류 ByBlock이다.
/// 내장 심볼은 -0.5~0.5 안의 선·원·호·폴리선만 쓰고 문자·속성이 없다.
/// </summary>
public sealed record SymbolDefinition(
    string Id, SymbolSource Source, string BlockBaseName, string? NameKey, string? UserName,
    IReadOnlyList<Entity> Shapes, Extents2 Extent)
{
    /// <summary>블록 정의 이름 접두사. 앱 심볼 판정(AC-302)에 쓴다.</summary>
    public const string BuiltinPrefix = "IDP_SYM_";

    public const string UserPrefix = "IDP_USR_";
}
