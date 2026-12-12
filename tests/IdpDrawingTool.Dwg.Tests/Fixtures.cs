using System.Reflection;
using System.Security.Cryptography;
using ACadSharp;
using ACadSharp.IO;
using ACadSharp.Tables;
using IdpDrawingTool.Core.Files;
using Cad = ACadSharp.Entities;
using Xy = CSMath.XY;
using Xyz = CSMath.XYZ;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>시험이 ACadSharp 로 직접 만드는 가상 도면. 회사 도면·실제 이름은 쓰지 않는다.</summary>
internal static class Fixtures
{
    public const string LayerOutline = "LY_OUTLINE";
    public const string LayerCenter = "LY_CENTER";
    public const string LayerLocked = "LY_LOCKED";

    public static void AddLayers(CadDocument doc)
    {
        doc.Layers.Add(new Layer(LayerOutline) { Color = new Color(1) });
        doc.Layers.Add(new Layer(LayerCenter) { Color = new Color(5) });
        var off = new Layer("LY_OFF") { Color = new Color(3) };
        off.IsOn = false;
        doc.Layers.Add(off);
        var frozen = new Layer("LY_FROZEN") { Color = new Color(4) };
        frozen.Flags |= LayerFlags.Frozen;
        doc.Layers.Add(frozen);
        var locked = new Layer(LayerLocked) { Color = new Color(6) };
        locked.Flags |= LayerFlags.Locked;
        doc.Layers.Add(locked);
    }

    private static T Put<T>(CadDocument doc, T e, string layer, Color? color = null)
        where T : Cad.Entity
    {
        e.Layer = doc.Layers[layer];
        if (color.HasValue)
        {
            e.Color = color.Value;
        }

        doc.Entities.Add(e);
        return e;
    }

    /// <summary>AC-8의 12종 각 <paramref name="perKind"/>개(기본 3), 레이어 5개, ACI·BYLAYER·BYBLOCK 색. 모형 공간 객체 수 = 12 × perKind.</summary>
    public static CadDocument Basic(ACadVersion version = ACadVersion.AC1032, int perKind = 3)
    {
        var doc = new CadDocument();
        doc.Header.Version = version;
        AddLayers(doc);
        string[] layers = [LayerOutline, LayerCenter, "LY_OFF", "LY_FROZEN", LayerLocked];
        Color[] colors = [new Color(1), Color.ByLayer, Color.ByBlock, new Color(200), new Color(7)];

        var br = new BlockRecord("BLK_BASIC");
        br.Entities.Add(new Cad.Line { StartPoint = new Xyz(0, 0, 0), EndPoint = new Xyz(10, 0, 0) });
        br.Entities.Add(new Cad.Circle { Center = new Xyz(5, 5, 0), Radius = 3 });
        doc.BlockRecords.Add(br);

        for (var i = 0; i < perKind; i++)
        {
            var o = i * 100;
            var li = i % 3;
            Put(doc, new Cad.Line { StartPoint = new Xyz(o, 0, 0), EndPoint = new Xyz(o + 50.123456789, 40.5, 0) }, layers[li], colors[li]);
            Put(doc, new Cad.Circle { Center = new Xyz(o + 25, 25, 0), Radius = 10 + i }, layers[li + 1], colors[li + 1]);
            Put(doc, new Cad.Arc { Center = new Xyz(o + 25, 60, 0), Radius = 12 + i, StartAngle = 0.1 * (i + 1), EndAngle = 2.0 + i }, layers[li], colors[li + 2]);

            var lw = new Cad.LwPolyline { IsClosed = i != 1 };
            lw.Vertices.Add(new Cad.LwPolyline.Vertex(new Xy(o, 100)));
            lw.Vertices.Add(new Cad.LwPolyline.Vertex(new Xy(o + 30, 100)) { Bulge = 0.5 });
            lw.Vertices.Add(new Cad.LwPolyline.Vertex(new Xy(o + 30, 130)));
            lw.Vertices.Add(new Cad.LwPolyline.Vertex(new Xy(o, 130)));
            Put(doc, lw, layers[li], colors[li]);

            var pl = new Cad.Polyline2D { IsClosed = false };
            pl.Vertices.Add(new Cad.Vertex2D(new Xyz(o, 150, 0)));
            pl.Vertices.Add(new Cad.Vertex2D(new Xyz(o + 20, 160, 0)));
            pl.Vertices.Add(new Cad.Vertex2D(new Xyz(o + 40, 150, 0)) { Bulge = -0.3 });
            Put(doc, pl, layers[li + 1], colors[li]);

            Put(doc, new Cad.Ellipse { Center = new Xyz(o + 25, 200, 0), MajorAxisEndPoint = new Xyz(20 + i, 0, 0), RadiusRatio = 0.5, StartParameter = 0, EndParameter = Math.PI * 2 }, layers[li], colors[li]);

            var sp = new Cad.Spline { Degree = 3 };
            sp.ControlPoints.AddRange([new Xyz(o, 230, 0), new Xyz(o + 10, 250, 0), new Xyz(o + 30, 220, 0), new Xyz(o + 40, 240, 0)]);
            sp.Knots.AddRange([0, 0, 0, 0, 1, 1, 1, 1]);
            Put(doc, sp, layers[li], colors[li]);

            Put(doc, new Cad.TextEntity { Value = $"Text-{i} ABC", InsertPoint = new Xyz(o, 270, 0), Height = 5, Rotation = 0.1 * i, WidthFactor = 1.0 }, layers[li], colors[li]);
            Put(doc, new Cad.MText { Value = $"MText-{i}\\Pline2", InsertPoint = new Xyz(o, 300, 0), Height = 4, RectangleWidth = 60 }, layers[li], colors[li]);
            Put(doc, new Cad.Insert(br) { InsertPoint = new Xyz(i * 100, 330, 0), XScale = 1 + i, YScale = 1 + i, ZScale = 1, Rotation = 0.2 * i }, layers[li], colors[li]);

            var h = new Cad.Hatch { Pattern = i == 0 ? Cad.HatchPattern.Solid : new Cad.HatchPattern("ANSI31"), IsSolid = i == 0, PatternAngle = 0, PatternScale = 1 };
            var path = new Cad.Hatch.BoundaryPath();
            var poly = new Cad.Hatch.BoundaryPath.Polyline { IsClosed = true };
            poly.Vertices.Add(new Xyz(o, 400, 0));
            poly.Vertices.Add(new Xyz(o + 30, 400, 0));
            poly.Vertices.Add(new Xyz(o + 30, 430, 0));
            poly.Vertices.Add(new Xyz(o, 430, 0));
            path.Edges.Add(poly);
            h.Paths.Add(path);
            Put(doc, h, layers[li], colors[li]);

            var d = new Cad.DimensionLinear
            {
                FirstPoint = new Xyz(o, 460, 0),
                SecondPoint = new Xyz(o + 50, 460, 0),
                DefinitionPoint = new Xyz(o + 50, 470, 0),
                Offset = 10,
            };
            d.Style = doc.DimensionStyles["Standard"];
            Put(doc, d, layers[li], colors[li]);
            d.UpdateBlock();
        }

        return doc;
    }

    /// <summary>속성 있는 INSERT 를 가진 도면.</summary>
    public static CadDocument WithAttributes(ACadVersion version = ACadVersion.AC1032)
    {
        var doc = new CadDocument();
        doc.Header.Version = version;
        AddLayers(doc);
        var block = new BlockRecord("BLK_ATT");
        block.Entities.Add(new Cad.Circle { Center = new Xyz(0, 0, 0), Radius = 2 });
        var def = new Cad.AttributeDefinition { Tag = "TAG1", Prompt = "P", Value = "Default", InsertPoint = new Xyz(0, -5, 0), Height = 2 };
        block.Entities.Add(def);
        doc.BlockRecords.Add(block);
        for (var i = 0; i < 2; i++)
        {
            var ins = new Cad.Insert(block) { InsertPoint = new Xyz(i * 80, 0, 0), XScale = 1, YScale = 1, ZScale = 1, Layer = doc.Layers[LayerOutline] };
            doc.Entities.Add(ins);
            // Insert(block) 생성자가 ATTDEF 마다 속성을 이미 만든다. 그 속성의 값만 정한다.
            var attr = ins.Attributes.Single();
            attr.Value = $"AttrValue-{i}";
            attr.InsertPoint = new Xyz(i * 80, -5, 0);
        }

        return doc;
    }

    public static CadDocument Korean(ACadVersion version = ACadVersion.AC1032)
    {
        var doc = new CadDocument();
        doc.Header.Version = version;
        AddLayers(doc);
        doc.TextStyles.Add(new TextStyle("ST_TTF") { Filename = "malgun.ttf" });
        doc.TextStyles.Add(new TextStyle("ST_SHX1") { Filename = "txt.shx", BigFontFilename = "sample_kr.shx" });
        for (var i = 0; i < 3; i++)
        {
            var t = new Cad.TextEntity { Value = $"한글 문자 {i} 가나다라 ABC 123", InsertPoint = new Xyz(0, i * 20, 0), Height = 5, Layer = doc.Layers[LayerOutline] };
            t.Style = doc.TextStyles[i == 0 ? "ST_TTF" : "ST_SHX1"];
            doc.Entities.Add(t);
            doc.Entities.Add(new Cad.MText { Value = $"여러 줄 {i}\\P둘째 줄: 한글과 English", InsertPoint = new Xyz(100, i * 20, 0), Height = 4, RectangleWidth = 80, Layer = doc.Layers[LayerCenter] });
        }

        return doc;
    }

    public static void Write(CadDocument doc, string path, ACadVersion? version = null)
    {
        if (version.HasValue)
        {
            doc.Header.Version = version.Value;
        }

        using var w = new DwgWriter(path, doc);
        w.Write();
    }

    /// <summary>
    /// 메모리 문서의 HANDSEED 를 바꾼다(시험 입력 전용. 제품 코드는 리플렉션으로 핸들·HANDSEED 를 건드리지 않는다).
    /// ACadSharp 쓰기 장치는 쓸 때 HANDSEED 를 최대 핸들 위로 다시 올리므로 낮은 값을 파일로 만들 수 없다.
    /// </summary>
    public static void SetHandleSeed(CadDocument doc, ulong seed)
    {
        var prop = typeof(ACadSharp.Header.CadHeader).GetProperty("HandleSeed", BindingFlags.Public | BindingFlags.Instance)!;
        prop.SetValue(doc.Header, seed);
    }

    public static CadDocument ReadBack(string path) => DwgReader.Read(path);

    public static string Sha256(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
}

/// <summary>시험마다 새 임시 폴더. 끝나면 지운다.</summary>
internal sealed class TempDir : IDisposable
{
    public TempDir()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "idp-dwg-test-" + Guid.NewGuid().ToString("N")[..10]);
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string File(string name) => System.IO.Path.Combine(Path, name);

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
            // 정리 실패는 시험 결과와 무관하다.
        }
    }
}
