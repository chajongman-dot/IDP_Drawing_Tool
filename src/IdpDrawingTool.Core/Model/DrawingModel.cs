using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;

namespace IdpDrawingTool.Core.Model;

public sealed record DrawingUnits(string LinearUnit, int Decimals, string AngularUnit);

public sealed record DrawingHeader(
    DwgVersion SourceVersion, DrawingUnits Units, string CurrentLayer, Handle HandleSeed, string CodePage);

/// <summary>
/// 도면의 점 스타일(PDMODE·PDSIZE, F-46 AC-343). <see cref="Mode"/>는 0~4 기본 모양에 +32(원)·+64(사각형)·+96(둘 다).
/// <see cref="Size"/>: 양수 = 도면 단위(표식 한 변), 0 = 고정 화면 크기, 음수 = 화면 높이 대비 %. <see cref="Fallback"/>은 읽지 못했을 때의 십자 표식.
/// </summary>
public sealed record PointStyle(int Mode, double Size)
{
    public static PointStyle Fallback { get; } = new(2, 0);

    public int Base => Mode & 31;

    public bool HasCircle => (Mode & 32) != 0;

    public bool HasSquare => (Mode & 64) != 0;

    /// <summary>알려진 값(기본 0~4, 위 플래그 조합)인가.</summary>
    public bool IsKnown => Mode >= 0 && Mode <= 100 && Base <= 4 && (Mode & ~(31 | 32 | 64)) == 0 && double.IsFinite(Size);

    /// <summary>읽은 값이 알 수 없으면 <see cref="Fallback"/>.</summary>
    public static PointStyle From(int mode, double size)
    {
        var s = new PointStyle(mode, size);
        return s.IsKnown ? s : Fallback;
    }
}

public sealed record Layer(string Name, CadColor Color, string Linetype, bool IsOn, bool IsFrozen, bool IsLocked, Handle Handle);

public sealed record BlockDefinition(
    string Name, Point2 BasePoint, bool IsAnonymous, bool IsXref, string? XrefPath, EntityCollection Entities, Handle Handle);

public sealed record Layout(string Name, int TabOrder, EntityCollection PaperSpace);

public sealed record TextStyle(
    string Name, string? FontFile, string? BigFontFile, string? TrueTypeFamily, double WidthFactor, double Oblique);

/// <summary>문자 스타일 선택지 한 줄(스타일 + 그 글꼴 정보).</summary>
public sealed record TextStyleChoice(TextStyle Style, TextStyleFontInfo Font);

public enum StyleFontKind { TrueType, Shx, Unknown }

/// <summary>스타일이 쓰는 글꼴 요약(F-31, architecture 5.11.3). 이름은 도면 그대로이고 번역하지 않는다.</summary>
public sealed record TextStyleFontInfo(StyleFontKind Kind, string FontName, string? BigFontName)
{
    public static TextStyleFontInfo From(TextStyle s)
    {
        if (!string.IsNullOrWhiteSpace(s.TrueTypeFamily))
        {
            return new TextStyleFontInfo(StyleFontKind.TrueType, s.TrueTypeFamily, null);
        }

        var file = s.FontFile;
        if (string.IsNullOrWhiteSpace(file))
        {
            return new TextStyleFontInfo(StyleFontKind.Unknown, string.Empty, null);
        }

        var ext = Path.GetExtension(file.Replace('\\', '/'));
        if (string.Equals(ext, ".shx", StringComparison.OrdinalIgnoreCase))
        {
            return new TextStyleFontInfo(StyleFontKind.Shx, file, string.IsNullOrWhiteSpace(s.BigFontFile) ? null : s.BigFontFile);
        }

        if (ext.Equals(".ttf", StringComparison.OrdinalIgnoreCase) || ext.Equals(".ttc", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".otf", StringComparison.OrdinalIgnoreCase))
        {
            return new TextStyleFontInfo(StyleFontKind.TrueType, file, null);
        }

        return new TextStyleFontInfo(StyleFontKind.Unknown, file, null);
    }
}

/// <summary>
/// 도면 모델. 읽기는 공개, 변경은 편집 명령(<c>internal</c>)만 한다. 레이어 이름은 대소문자를 무시한다.
/// </summary>
public sealed class DrawingModel
{
    private readonly Dictionary<string, Layer> _layers;
    private readonly Dictionary<string, BlockDefinition> _blocks;
    private readonly Dictionary<string, TextStyle> _textStyles;
    private readonly List<Layout> _layouts;

    public DrawingModel(
        DrawingHeader header,
        IEnumerable<Layer> layers,
        IEnumerable<Entity> modelSpace,
        IEnumerable<BlockDefinition>? blocks = null,
        IEnumerable<Layout>? layouts = null,
        IEnumerable<TextStyle>? textStyles = null)
    {
        Header = header ?? throw new ArgumentNullException(nameof(header));
        _layers = new Dictionary<string, Layer>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in layers)
        {
            _layers[l.Name] = l;
        }

        _blocks = (blocks ?? []).ToDictionary(b => b.Name, StringComparer.OrdinalIgnoreCase);
        _textStyles = (textStyles ?? []).ToDictionary(s => s.Name, StringComparer.OrdinalIgnoreCase);
        _layouts = [.. layouts ?? []];
        ModelSpace = new EntityCollection(modelSpace);
    }

    public DrawingHeader Header { get; internal set; }

    public IReadOnlyDictionary<string, Layer> Layers => _layers;

    public IReadOnlyDictionary<string, BlockDefinition> Blocks => _blocks;

    public IReadOnlyDictionary<string, TextStyle> TextStyles => _textStyles;

    public IReadOnlyList<Layout> Layouts => _layouts;

    /// <summary>
    /// 도면에 정의된 선종류 이름. 기본 세 가지(ByLayer·ByBlock·Continuous)는 넣지 않는다(architecture 5.4.1).
    /// 어댑터가 열 때 채운다. 기본은 빈 목록.
    /// </summary>
    public IReadOnlyList<string> Linetypes { get; set; } = [];

    /// <summary>색·선종류 창의 선택지이자 명령 검증 기준: ByLayer·ByBlock·Continuous + <see cref="Linetypes"/>(대소문자 무시, 중복 없음).</summary>
    public IReadOnlyList<string> AvailableLinetypes()
    {
        var list = new List<string> { "ByLayer", "ByBlock", "Continuous" };
        var seen = new HashSet<string>(list, StringComparer.OrdinalIgnoreCase);
        foreach (var name in Linetypes)
        {
            if (seen.Add(name))
            {
                list.Add(name);
            }
        }

        return list;
    }

    /// <summary>도면의 현재 문자 스타일 이름(헤더). 어댑터가 열 때 채운다. 읽기 실패·없는 이름이면 null(F-31, architecture 5.11.3).</summary>
    public string? CurrentTextStyleName { get; set; }

    /// <summary>도면 점 스타일(F-46). 앱은 바꾸지 않고 저장 때 헤더 값을 그대로 둔다.</summary>
    public PointStyle PointStyle { get; set; } = PointStyle.Fallback;

    /// <summary>
    /// 문자 추가에서 고를 수 있는 스타일: 이름이 비지 않고 외부 참조 스타일('|' 포함)이 아닌 것, 이름 순서(대소문자 무시).
    /// </summary>
    public IReadOnlyList<TextStyleChoice> TextStyleChoices() =>
    [
        .. _textStyles.Values
            .Where(s => !string.IsNullOrWhiteSpace(s.Name) && !s.Name.Contains('|', StringComparison.Ordinal))
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .Select(s => new TextStyleChoice(s, TextStyleFontInfo.From(s))),
    ];

    public EntityCollection ModelSpace { get; }

    /// <summary>모형 공간에서 핸들로 찾는다(편집 1차 범위). 없으면 null.</summary>
    public Entity? Find(Handle handle) => ModelSpace.TryGet(handle, out var e) ? e : null;

    /// <summary>
    /// 저장 성공 뒤 어댑터가 도면의 현재 DWG 버전을 갱신한다(AC-108). 헤더의 다른 값은 그대로.
    /// </summary>
    public void SetSourceVersion(DwgVersion version) => Header = Header with { SourceVersion = version };

    /// <summary>블록 정의를 더하거나 같은 이름을 바꾼다(저장 뒤 어댑터가 확정한 익명 치수 블록, <c>EditSession.ApplyDimensionBlocks</c>).</summary>
    internal void SetBlock(BlockDefinition block) => _blocks[block.Name] = block;

    /// <summary>블록 정의를 지운다(심볼 삽입을 실행 취소할 때 그 명령이 만든 정의만).</summary>
    internal bool RemoveBlock(string name) => _blocks.Remove(name);

    public bool IsLayerLocked(string layerName) => _layers.TryGetValue(layerName, out var l) && l.IsLocked;
}
