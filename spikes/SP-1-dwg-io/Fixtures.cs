using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Objects;
using ACadSharp.Tables;
using ACadSharp.XData;
using CSMath;

/// <summary>ACadSharp로 직접 만드는 가상 도면 (FX-BASIC / FX-NESTED / FX-KOREAN 대용). 모든 값은 가상이다.</summary>
static class Fixtures
{
    public static void AddLayers(CadDocument doc)
    {
        doc.Layers.Add(new Layer("LY_OUTLINE") { Color = new Color(1) });
        doc.Layers.Add(new Layer("LY_CENTER") { Color = new Color(5) });
        var off = new Layer("LY_OFF") { Color = new Color(3) };
        off.IsOn = false;
        doc.Layers.Add(off);
        var frozen = new Layer("LY_FROZEN") { Color = new Color(4) };
        frozen.Flags |= LayerFlags.Frozen;
        doc.Layers.Add(frozen);
        var locked = new Layer("LY_LOCKED") { Color = new Color(6) };
        locked.Flags |= LayerFlags.Locked;
        doc.Layers.Add(locked);
    }

    static T Put<T>(CadDocument doc, T e, string layer, Color? color = null) where T : Entity
    {
        e.Layer = doc.Layers[layer];
        if (color.HasValue) e.Color = color.Value;
        doc.Entities.Add(e);
        return e;
    }

    /// <summary>FX-BASIC 대용: AC-8의 12종 각 3개 이상, 레이어 5개, ACI/BYLAYER/BYBLOCK 색.</summary>
    public static CadDocument Basic(ACadVersion v = ACadVersion.AC1032)
    {
        var doc = new CadDocument();
        doc.Header.Version = v;
        AddLayers(doc);
        string[] layers = { "LY_OUTLINE", "LY_CENTER", "LY_OFF", "LY_FROZEN", "LY_LOCKED" };
        Color[] colors = { new Color(1), Color.ByLayer, Color.ByBlock, new Color(200), new Color(7) };

        for (int i = 0; i < 3; i++)
        {
            double o = i * 100;
            Put(doc, new Line { StartPoint = new XYZ(o, 0, 0), EndPoint = new XYZ(o + 50.123456789, 40.5, 0) }, layers[i], colors[i]);
            Put(doc, new Circle { Center = new XYZ(o + 25, 25, 0), Radius = 10 + i }, layers[i + 1], colors[i + 1]);
            Put(doc, new Arc { Center = new XYZ(o + 25, 60, 0), Radius = 12 + i, StartAngle = 0.1 * (i + 1), EndAngle = 2.0 + i }, layers[i], colors[i + 2]);

            var lw = new LwPolyline { IsClosed = i != 1 };
            lw.Vertices.Add(new LwPolyline.Vertex(new XY(o, 100)));
            lw.Vertices.Add(new LwPolyline.Vertex(new XY(o + 30, 100)) { Bulge = 0.5 });
            lw.Vertices.Add(new LwPolyline.Vertex(new XY(o + 30, 130)));
            lw.Vertices.Add(new LwPolyline.Vertex(new XY(o, 130)));
            Put(doc, lw, layers[i], colors[i]);

            var pl = new Polyline2D { IsClosed = false };
            pl.Vertices.Add(new Vertex2D(new XYZ(o, 150, 0)));
            pl.Vertices.Add(new Vertex2D(new XYZ(o + 20, 160, 0)));
            pl.Vertices.Add(new Vertex2D(new XYZ(o + 40, 150, 0)) { Bulge = -0.3 });
            Put(doc, pl, layers[i + 1], colors[i]);

            Put(doc, new Ellipse { Center = new XYZ(o + 25, 200, 0), MajorAxisEndPoint = new XYZ(20 + i, 0, 0), RadiusRatio = 0.5, StartParameter = 0, EndParameter = Math.PI * 2 }, layers[i], colors[i]);

            var sp = new Spline { Degree = 3 };
            sp.ControlPoints.AddRange(new[] { new XYZ(o, 230, 0), new XYZ(o + 10, 250, 0), new XYZ(o + 30, 220, 0), new XYZ(o + 40, 240, 0) });
            sp.Knots.AddRange(new double[] { 0, 0, 0, 0, 1, 1, 1, 1 });
            Put(doc, sp, layers[i], colors[i]);

            Put(doc, new TextEntity { Value = $"Text-{i} ABC", InsertPoint = new XYZ(o, 270, 0), Height = 5, Rotation = 0.1 * i, WidthFactor = 1.0 }, layers[i], colors[i]);
            Put(doc, new MText { Value = $"MText-{i}\\Pline2", InsertPoint = new XYZ(o, 300, 0), Height = 4, RectangleWidth = 60 }, layers[i], colors[i]);
        }

        // INSERT 3개 (블록 정의: BLK_BASIC)
        var br = new BlockRecord("BLK_BASIC");
        br.Entities.Add(new Line { StartPoint = new XYZ(0, 0, 0), EndPoint = new XYZ(10, 0, 0) });
        br.Entities.Add(new Circle { Center = new XYZ(5, 5, 0), Radius = 3 });
        doc.BlockRecords.Add(br);
        for (int i = 0; i < 3; i++)
            Put(doc, new Insert(br) { InsertPoint = new XYZ(i * 100, 330, 0), XScale = 1 + i, YScale = 1 + i, ZScale = 1, Rotation = 0.2 * i }, layers[i], colors[i]);

        // HATCH 3개 (닫힌 폴리선 경계, 솔리드/패턴, 비연관)
        for (int i = 0; i < 3; i++)
        {
            double o = i * 100;
            var h = new Hatch { Pattern = i == 0 ? HatchPattern.Solid : new HatchPattern("ANSI31") { }, IsSolid = i == 0, PatternAngle = 0, PatternScale = 1 };
            var path = new Hatch.BoundaryPath();
            var poly = new Hatch.BoundaryPath.Polyline();
            poly.Vertices.Add(new XYZ(o, 400, 0));
            poly.Vertices.Add(new XYZ(o + 30, 400, 0));
            poly.Vertices.Add(new XYZ(o + 30, 430, 0));
            poly.Vertices.Add(new XYZ(o, 430, 0));
            poly.IsClosed = true;
            path.Edges.Add(poly);
            h.Paths.Add(path);
            Put(doc, h, layers[i], colors[i]);
        }

        // DIMENSION 3개 (선형)
        for (int i = 0; i < 3; i++)
        {
            double o = i * 100;
            var d = new DimensionLinear
            {
                FirstPoint = new XYZ(o, 460, 0),
                SecondPoint = new XYZ(o + 50, 460, 0),
                DefinitionPoint = new XYZ(o + 50, 470, 0),
                Offset = 10,
            };
            d.Style = doc.DimensionStyles["Standard"];
            Put(doc, d, layers[i], colors[i]);
            d.UpdateBlock();
        }
        return doc;
    }

    /// <summary>FX-NESTED 대용: 3단 중첩 블록, 축척·회전, 속성.</summary>
    public static CadDocument Nested(ACadVersion v = ACadVersion.AC1032)
    {
        var doc = new CadDocument();
        doc.Header.Version = v;
        AddLayers(doc);

        var c = new BlockRecord("BLK_C");
        c.Entities.Add(new Circle { Center = new XYZ(0, 0, 0), Radius = 2 });
        c.Entities.Add(new Line { StartPoint = new XYZ(-3, 0, 0), EndPoint = new XYZ(3, 0, 0) });
        doc.BlockRecords.Add(c);

        var b = new BlockRecord("BLK_B");
        b.Entities.Add(new Insert(c) { InsertPoint = new XYZ(10, 0, 0), XScale = 2, YScale = 2, ZScale = 2, Rotation = 0.5 });
        b.Entities.Add(new Line { StartPoint = new XYZ(0, 0, 0), EndPoint = new XYZ(20, 0, 0) });
        doc.BlockRecords.Add(b);

        var a = new BlockRecord("BLK_A");
        a.Entities.Add(new Insert(b) { InsertPoint = new XYZ(5, 5, 0), XScale = 1.5, YScale = 1.5, ZScale = 1, Rotation = Math.PI / 6 });
        a.Entities.Add(new Insert(b) { InsertPoint = new XYZ(-5, 5, 0), XScale = -1, YScale = 1, ZScale = 1, Rotation = 0 });
        var attdef = new AttributeDefinition { Tag = "TAG1", Prompt = "Prompt1", Value = "DefaultValue", InsertPoint = new XYZ(0, -5, 0), Height = 2 };
        a.Entities.Add(attdef);
        doc.BlockRecords.Add(a);

        for (int i = 0; i < 3; i++)
        {
            var ins = new Insert(a) { InsertPoint = new XYZ(i * 80, 0, 0), XScale = 1 + i * 0.5, YScale = 1 + i * 0.5, ZScale = 1, Rotation = i * 0.4, Layer = doc.Layers["LY_OUTLINE"] };
            doc.Entities.Add(ins);
            var att = new AttributeEntity(attdef) { Value = $"AttrValue-{i}", InsertPoint = new XYZ(i * 80, -5, 0) };
            ins.Attributes.Add(att);
        }
        return doc;
    }

    /// <summary>FX-KOREAN 대용: 한글 TEXT/MTEXT, TrueType 스타일 1개 + SHX 스타일 2개(가상 이름).</summary>
    public static CadDocument Korean(ACadVersion v = ACadVersion.AC1032)
    {
        var doc = new CadDocument();
        doc.Header.Version = v;
        AddLayers(doc);
        doc.TextStyles.Add(new TextStyle("ST_TTF") { Filename = "malgun.ttf" });
        doc.TextStyles.Add(new TextStyle("ST_SHX1") { Filename = "txt.shx", BigFontFilename = "sample_kr.shx" });
        doc.TextStyles.Add(new TextStyle("ST_SHX2") { Filename = "sample_kr.shx" });
        string[] styles = { "ST_TTF", "ST_SHX1", "ST_SHX2" };
        for (int i = 0; i < 3; i++)
        {
            var t = new TextEntity { Value = $"한글 문자 {i} 가나다라 ABC 123", InsertPoint = new XYZ(0, i * 20, 0), Height = 5, Layer = doc.Layers["LY_OUTLINE"] };
            t.Style = doc.TextStyles[styles[i]];
            doc.Entities.Add(t);
            var m = new MText { Value = $"여러 줄 문자 {i}\\P둘째 줄: 한글과 English", InsertPoint = new XYZ(100, i * 20, 0), Height = 4, RectangleWidth = 80, Layer = doc.Layers["LY_CENTER"] };
            m.Style = doc.TextStyles[styles[i]];
            doc.Entities.Add(m);
        }
        return doc;
    }

    /// <summary>손실 항목 확인용: 사전·XDATA·그룹·레이아웃/뷰포트·치수 스타일·연관 해치·XRECORD를 넣은 문서.</summary>
    public static CadDocument Rich(ACadVersion v = ACadVersion.AC1032)
    {
        var doc = Basic(v);
        // 사용자 사전 + XRECORD
        var dict = new CadDictionary("SPIKE_DICT");
        var xr = new XRecord("SPIKE_XREC");
        xr.CreateEntry(1, "virtual-string");
        xr.CreateEntry(40, 3.14159);
        dict.Add("SPIKE_XREC", xr);
        doc.RootDictionary.Add(dict);
        // XDATA
        var app = new AppId("SPIKE_APP");
        doc.AppIds.Add(app);
        var first = doc.Entities.OfType<Line>().First();
        var xd = new ExtendedData(new ExtendedDataRecord[] { new ExtendedDataString("xdata-string"), new ExtendedDataInteger16(42), new ExtendedDataReal(2.5) });
        first.ExtendedData.Add(app, xd);
        // 그룹
        var g = new Group("SPIKE_GROUP");
        doc.Groups.Add(g);
        g.Add(doc.Entities.OfType<Circle>().First());
        g.Add(doc.Entities.OfType<Arc>().First());
        // 사용자 치수 스타일
        var ds = new DimensionStyle("DS_SPIKE") { TextHeight = 3.5, ArrowSize = 2.5 };
        doc.DimensionStyles.Add(ds);
        // 레이아웃 + 뷰포트
        var lay = new Layout("SPIKE_LAYOUT");
        doc.Layouts.Add(lay);
        lay.AssociatedBlock.Entities.Add(new Line { StartPoint = new XYZ(0, 0, 0), EndPoint = new XYZ(100, 100, 0) });
        var vp = new Viewport { Center = new XYZ(100, 100, 0), Width = 100, Height = 80, ViewCenter = new XY(50, 50), ViewHeight = 200 };
        lay.AssociatedBlock.Entities.Add(vp);
        return doc;
    }
}
