using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;

namespace IdpDrawingTool.Core.Model;

public sealed record DrawingUnits(string LinearUnit, int Decimals, string AngularUnit);

public sealed record DrawingHeader(
    DwgVersion SourceVersion, DrawingUnits Units, string CurrentLayer, Handle HandleSeed, string CodePage);

public sealed record Layer(string Name, CadColor Color, string Linetype, bool IsOn, bool IsFrozen, bool IsLocked, Handle Handle);

public sealed record BlockDefinition(
    string Name, Point2 BasePoint, bool IsAnonymous, bool IsXref, string? XrefPath, EntityCollection Entities, Handle Handle);

public sealed record Layout(string Name, int TabOrder, EntityCollection PaperSpace);

public sealed record TextStyle(
    string Name, string? FontFile, string? BigFontFile, string? TrueTypeFamily, double WidthFactor, double Oblique);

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

    public EntityCollection ModelSpace { get; }

    /// <summary>모형 공간에서 핸들로 찾는다(편집 1차 범위). 없으면 null.</summary>
    public Entity? Find(Handle handle) => ModelSpace.TryGet(handle, out var e) ? e : null;

    /// <summary>
    /// 저장 성공 뒤 어댑터가 도면의 현재 DWG 버전을 갱신한다(AC-108). 헤더의 다른 값은 그대로.
    /// </summary>
    public void SetSourceVersion(DwgVersion version) => Header = Header with { SourceVersion = version };

    /// <summary>블록 정의를 더하거나 같은 이름을 바꾼다(저장 뒤 어댑터가 확정한 익명 치수 블록, <c>EditSession.ApplyDimensionBlocks</c>).</summary>
    internal void SetBlock(BlockDefinition block) => _blocks[block.Name] = block;

    public bool IsLayerLocked(string layerName) => _layers.TryGetValue(layerName, out var l) && l.IsLocked;
}
