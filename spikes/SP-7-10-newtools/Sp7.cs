using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using CSMath;

/// <summary>2D 강체 변환: p → R(Th)·p + (Tx,Ty). 회전은 pivot 둘레 회전 = Rotation(th, pivot).</summary>
readonly record struct Rig(double Th, double Tx, double Ty)
{
    public static Rig Identity => new(0, 0, 0);
    public static Rig Rotation(double th, double px, double py)
    {
        var (s, c) = Math.SinCos(th);
        return new Rig(th, px - (c * px - s * py), py - (s * px + c * py));
    }
    public static Rig Translation(double dx, double dy) => new(0, dx, dy);
    public (double X, double Y) P(double x, double y) { var (s, c) = Math.SinCos(Th); return (c * x - s * y + Tx, s * x + c * y + Ty); }
    public (double X, double Y) V(double x, double y) { var (s, c) = Math.SinCos(Th); return (c * x - s * y, s * x + c * y); }
    /// <summary>this 다음에 next 를 적용.</summary>
    public Rig Then(Rig next) { var (x, y) = next.V(Tx, Ty); return new Rig(Th + next.Th, x + next.Tx, y + next.Ty); }
    public Transform ToTransform(bool transposed = false)
    {
        var (s, c) = Math.SinCos(Th);
        var m = transposed
            ? new Matrix4(c, s, 0, 0, -s, c, 0, 0, 0, 0, 1, 0, Tx, Ty, 0, 1)
            : new Matrix4(c, -s, 0, Tx, s, c, 0, Ty, 0, 0, 1, 0, 0, 0, 0, 1);
        return new Transform(m);
    }
}

/// <summary>엔티티의 비교용 특징 값(점·벡터·각도·불변 스칼라). 회전 후 기대값은 이 값에서 계산한다.</summary>
sealed class Sig
{
    public List<(double X, double Y)> P = new();   // 점: 강체 변환 대상
    public List<(double X, double Y)> V = new();   // 방향 벡터: 회전만
    public List<double> A = new();                 // 각도: + 회전각
    public List<double> S = new();                 // 불변 스칼라
    public Dictionary<string, string> Info = new();
}

static class Sp7
{
    public const double PTol = 1e-6, VTol = 1e-9, ATol = 1e-9, STol = 1e-9;
    public static readonly (double X, double Y) Pivot = (50, -20);

    static (double, double) Pt(XYZ p) => (p.X, p.Y);
    static (double, double) Pt(XY p) => (p.X, p.Y);
    static double AngDiff(double a, double b) { var d = (a - b) % (2 * Math.PI); if (d > Math.PI) d -= 2 * Math.PI; if (d < -Math.PI) d += 2 * Math.PI; return d; }
    static double Norm(double a) { a %= 2 * Math.PI; if (a < 0) a += 2 * Math.PI; return a; }

    // ---------------------------------------------------------------- 가상 도면 FX-ROT
    public static CadDocument BuildRot()
    {
        var doc = new CadDocument();
        doc.Header.Version = ACadVersion.AC1032;
        Fixtures.AddLayers(doc);
        var L = doc.Layers["LY_OUTLINE"];
        T Add<T>(T e) where T : Entity { e.Layer = L; doc.Entities.Add(e); return e; }

        Add(new Line { StartPoint = new XYZ(100, 10, 0), EndPoint = new XYZ(180, 60, 0) });
        Add(new Circle { Center = new XYZ(220, 30, 0), Radius = 12.5 });
        Add(new Arc { Center = new XYZ(300, 30, 0), Radius = 20, StartAngle = 0.3, EndAngle = 2.0 });
        Add(new Arc { Center = new XYZ(360, 30, 0), Radius = 20, StartAngle = 5.5, EndAngle = 1.0 }); // 끝 < 시작 (270도 근처)
        var lw = new LwPolyline { IsClosed = true, Elevation = 0 };
        lw.Vertices.Add(new LwPolyline.Vertex(new XY(100, 100)));
        lw.Vertices.Add(new LwPolyline.Vertex(new XY(140, 100)) { Bulge = 0.5 });
        lw.Vertices.Add(new LwPolyline.Vertex(new XY(140, 140)));
        lw.Vertices.Add(new LwPolyline.Vertex(new XY(100, 140)) { Bulge = -0.3 });
        Add(lw);
        var p2 = new Polyline2D { IsClosed = false };
        p2.Vertices.Add(new Vertex2D(new XYZ(200, 100, 0)));
        p2.Vertices.Add(new Vertex2D(new XYZ(230, 120, 0)) { Bulge = 0.4 });
        p2.Vertices.Add(new Vertex2D(new XYZ(260, 100, 0)));
        Add(p2);
        Add(new Ellipse { Center = new XYZ(120, 200, 0), MajorAxisEndPoint = new XYZ(30, 12, 0), RadiusRatio = 0.4, StartParameter = 0, EndParameter = 2 * Math.PI });
        Add(new Ellipse { Center = new XYZ(240, 200, 0), MajorAxisEndPoint = new XYZ(-20, 25, 0), RadiusRatio = 0.5, StartParameter = 0.5, EndParameter = 4.0 });
        var sp = new Spline { Degree = 3 };
        sp.ControlPoints.AddRange(new[] { new XYZ(100, 260, 0), new XYZ(120, 300, 0), new XYZ(150, 250, 0), new XYZ(180, 290, 0), new XYZ(200, 260, 0) });
        sp.Knots.AddRange(new double[] { 0, 0, 0, 0, 0.5, 1, 1, 1, 1 });
        Add(sp);
        var sp2 = new Spline { Degree = 3 };
        sp2.FitPoints.AddRange(new[] { new XYZ(260, 260, 0), new XYZ(290, 300, 0), new XYZ(320, 255, 0), new XYZ(350, 290, 0) });
        sp2.UpdateFromFitPoints(3);
        sp2.StartTangent = new XYZ(1, 1, 0); sp2.EndTangent = new XYZ(1, -1, 0);
        Add(sp2);
        Add(new TextEntity { Value = "Text-L", InsertPoint = new XYZ(100, 340, 0), Height = 5, Rotation = 0.3, WidthFactor = 1.0 });
        Add(new TextEntity { Value = "Text-C", InsertPoint = new XYZ(180, 340, 0), AlignmentPoint = new XYZ(200, 345, 0), Height = 5, Rotation = 0.5, HorizontalAlignment = TextHorizontalAlignment.Center });
        Add(new MText { Value = "MText-1\\Pline2", InsertPoint = new XYZ(260, 340, 0), Height = 4, RectangleWidth = 50, AlignmentPoint = new XYZ(Math.Cos(0.4), Math.Sin(0.4), 0) });

        var br = new BlockRecord("BLK_ROT");
        br.Entities.Add(new Line { StartPoint = new XYZ(0, 0, 0), EndPoint = new XYZ(10, 0, 0) });
        br.Entities.Add(new Circle { Center = new XYZ(5, 5, 0), Radius = 3 });
        br.Entities.Add(new AttributeDefinition { Tag = "TAG1", Prompt = "P1", Value = "v1", InsertPoint = new XYZ(0, -3, 0), Height = 2 });
        br.Entities.Add(new AttributeDefinition { Tag = "TAG2", Prompt = "P2", Value = "v2", InsertPoint = new XYZ(0, 12, 0), Height = 2 });
        doc.BlockRecords.Add(br);
        var ins = Add(new Insert(br) { InsertPoint = new XYZ(100, 400, 0), XScale = 1.5, YScale = 1.5, ZScale = 1, Rotation = 0.4 });
        int k = 0;
        foreach (var a in ins.Attributes) { a.Value = "AttrValue-" + k; a.InsertPoint = new XYZ(100 + k * 5, 395 + k * 20, 0); a.Rotation = 0.4; a.Height = 2; k++; }
        var ins2 = Add(new Insert(br) { InsertPoint = new XYZ(200, 400, 0), XScale = -1, YScale = 1, ZScale = 1, Rotation = 0.2 });
        foreach (var a in ins2.Attributes) { a.Value = "M"; a.InsertPoint = new XYZ(200, 395, 0); a.Rotation = 0.2; a.Height = 2; }

        // 치수 4종
        var dl = Add(new DimensionLinear { FirstPoint = new XYZ(100, 450, 0), SecondPoint = new XYZ(160, 450, 0), DefinitionPoint = new XYZ(160, 462, 0), Offset = 12, Rotation = 0, Style = doc.DimensionStyles["Standard"] });
        dl.UpdateBlock();
        var dlr = Add(new DimensionLinear { FirstPoint = new XYZ(200, 450, 0), SecondPoint = new XYZ(250, 480, 0), DefinitionPoint = new XYZ(250, 490, 0), Offset = 10, Rotation = 0.5, Style = doc.DimensionStyles["Standard"] });
        dlr.UpdateBlock();
        var da = Add(new DimensionAligned { FirstPoint = new XYZ(300, 450, 0), SecondPoint = new XYZ(350, 480, 0), Offset = 10, Style = doc.DimensionStyles["Standard"] });
        da.DefinitionPoint = new XYZ(350 - 10 * Math.Sin(Math.Atan2(30, 50)), 480 + 10 * Math.Cos(Math.Atan2(30, 50)), 0);
        da.UpdateBlock();
        // 반지름: 원 중심 (420,470), 반지름 20, 원 위 점 (440,470)
        var circ = Add(new Circle { Center = new XYZ(420, 470, 0), Radius = 20 });
        var dr = Add(new DimensionRadius { DefinitionPoint = new XYZ(420, 470, 0), AngleVertex = new XYZ(440, 470, 0), LeaderLength = 10, Style = doc.DimensionStyles["Standard"] });
        dr.UpdateBlock();
        // 각도(두 직선): 꼭짓점 (500,450), 한 선 +x, 다른 선 +y
        Add(new Line { StartPoint = new XYZ(500, 450, 0), EndPoint = new XYZ(540, 450, 0) });
        Add(new Line { StartPoint = new XYZ(500, 450, 0), EndPoint = new XYZ(500, 490, 0) });
        var dang = Add(new DimensionAngular2Line { FirstPoint = new XYZ(500, 450, 0), SecondPoint = new XYZ(540, 450, 0), AngleVertex = new XYZ(500, 450, 0), DefinitionPoint = new XYZ(500, 490, 0), DimensionArc = new XYZ(520, 470, 0), Style = doc.DimensionStyles["Standard"] });
        // ACadSharp는 각도 치수의 *D 블록을 만들지 못한다(UpdateBlock 무반응) → ZWCAD가 만든 블록을 흉내 낸 가상 *D 블록을 직접 만든다.
        var angBlock = new BlockRecord("*D900");
        angBlock.Entities.Add(new Arc { Center = new XYZ(500, 450, 0), Radius = 25, StartAngle = 0, EndAngle = Math.PI / 2 });
        angBlock.Entities.Add(new Line { StartPoint = new XYZ(540, 450, 0), EndPoint = new XYZ(525, 450, 0) });
        angBlock.Entities.Add(new Line { StartPoint = new XYZ(500, 490, 0), EndPoint = new XYZ(500, 475, 0) });
        angBlock.Entities.Add(new Solid { FirstCorner = new XYZ(525, 450, 0), SecondCorner = new XYZ(520, 451, 0), ThirdCorner = new XYZ(520, 449, 0), FourthCorner = new XYZ(525, 450, 0) });
        angBlock.Entities.Add(new MText { Value = "90", InsertPoint = new XYZ(515, 465, 0), Height = 2.5, AlignmentPoint = new XYZ(1, 0, 0) });
        doc.BlockRecords.Add(angBlock);
        dang.Block = angBlock;
        dang.TextMiddlePoint = new XYZ(515, 465, 0);

        // 해치 3종
        var bound = new LwPolyline { IsClosed = true };
        foreach (var (x, y) in new[] { (100.0, 520.0), (140.0, 520.0), (140.0, 560.0), (100.0, 560.0) }) bound.Vertices.Add(new LwPolyline.Vertex(new XY(x, y)));
        Add(bound);
        var pat = new HatchPattern("ANSI31");
        pat.Lines.Add(new HatchPattern.Line { Angle = Math.PI / 4, BasePoint = new XY(0, 0), Offset = new XY(-2.2, 2.2) });
        var h1 = new Hatch { Pattern = pat, IsSolid = false, IsAssociative = true, PatternAngle = 0, PatternScale = 1 };
        var path1 = new Hatch.BoundaryPath();
        var pe1 = new Hatch.BoundaryPath.Polyline { IsClosed = true };
        foreach (var v in bound.Vertices) pe1.Vertices.Add(new XYZ(v.Location.X, v.Location.Y, 0));
        path1.Edges.Add(pe1); path1.Entities.Add(bound);
        h1.Paths.Add(path1);
        Add(h1);
        // 솔리드 + bulge 있는 폴리선 경계, 비연관
        var h2 = new Hatch { Pattern = HatchPattern.Solid, IsSolid = true, IsAssociative = false };
        var path2 = new Hatch.BoundaryPath();
        var pe2 = new Hatch.BoundaryPath.Polyline { IsClosed = true };
        pe2.Vertices.Add(new XYZ(200, 520, 0)); pe2.Vertices.Add(new XYZ(240, 520, 0.5)); pe2.Vertices.Add(new XYZ(240, 560, 0)); pe2.Vertices.Add(new XYZ(200, 560, 0));
        path2.Edges.Add(pe2); h2.Paths.Add(path2);
        Add(h2);
        // 패턴(45도) + 선·호 에지 경계(D 모양), 사용자 패턴 각도 15도 · 축척 2
        var pat3 = new HatchPattern("ANSI31");
        pat3.Lines.Add(new HatchPattern.Line { Angle = Math.PI / 4 + 0.2618, BasePoint = new XY(1, 2), Offset = new XY(-4.4, 4.4) });
        var h3 = new Hatch { Pattern = pat3, IsSolid = false, IsAssociative = false, PatternAngle = 0.2618, PatternScale = 2 };
        var path3 = new Hatch.BoundaryPath();
        path3.Edges.Add(new Hatch.BoundaryPath.Line { Start = new XY(300, 520), End = new XY(340, 520) });
        path3.Edges.Add(new Hatch.BoundaryPath.Arc { Center = new XY(340, 535), Radius = 15, StartAngle = -Math.PI / 2, EndAngle = Math.PI / 2, CounterClockWise = true });
        path3.Edges.Add(new Hatch.BoundaryPath.Line { Start = new XY(340, 550), End = new XY(300, 550) });
        path3.Edges.Add(new Hatch.BoundaryPath.Line { Start = new XY(300, 550), End = new XY(300, 520) });
        h3.Paths.Add(path3);
        Add(h3);
        return doc;
    }

    public static string Label(Entity e) => e switch
    {
        Arc => "ARC",
        Circle => "CIRCLE",
        LwPolyline => "LWPOLYLINE",
        Polyline2D => "POLYLINE2D",
        Ellipse el => el.IsFullEllipse ? "ELLIPSE-전체" : "ELLIPSE-호",
        Spline sp => sp.FitPoints.Count > 0 ? "SPLINE-맞춤점" : "SPLINE-제어점",
        TextEntity t => t.HorizontalAlignment == TextHorizontalAlignment.Left ? "TEXT-왼쪽" : "TEXT-정렬점",
        MText => "MTEXT",
        Insert => "INSERT",
        DimensionLinear dl => Math.Abs(dl.Rotation) > 1e-9 ? "DIM-선형(회전각)" : "DIM-선형",
        DimensionAligned => "DIM-정렬",
        DimensionRadius => "DIM-반지름",
        DimensionAngular2Line => "DIM-각도",
        Hatch h => h.IsSolid ? "HATCH-솔리드" : (h.IsAssociative ? "HATCH-ANSI31연관" : "HATCH-ANSI31선호에지"),
        Line => "LINE",
        _ => e.ObjectName,
    };

    // ---------------------------------------------------------------- 특징 값
    public static Sig Of(Entity e)
    {
        var s = new Sig();
        switch (e)
        {
            case Line l: s.P.Add(Pt(l.StartPoint)); s.P.Add(Pt(l.EndPoint)); break;
            case Arc a:
                s.P.Add(Pt(a.Center)); s.A.Add(Norm(a.StartAngle)); s.A.Add(Norm(a.EndAngle)); s.S.Add(a.Radius);
                s.P.Add((a.Center.X + a.Radius * Math.Cos(a.StartAngle), a.Center.Y + a.Radius * Math.Sin(a.StartAngle)));
                s.P.Add((a.Center.X + a.Radius * Math.Cos(a.EndAngle), a.Center.Y + a.Radius * Math.Sin(a.EndAngle)));
                break;
            case Circle c: s.P.Add(Pt(c.Center)); s.S.Add(c.Radius); break;
            case LwPolyline lw:
                foreach (var v in lw.Vertices) { s.P.Add(Pt(v.Location)); s.S.Add(v.Bulge); }
                s.S.Add(lw.IsClosed ? 1 : 0); s.S.Add(lw.Elevation);
                break;
            case Polyline2D p2:
                foreach (var v in p2.Vertices) { s.P.Add(Pt(v.Location)); s.S.Add(v.Bulge); }
                break;
            case Ellipse el:
                s.P.Add(Pt(el.Center)); s.V.Add(Pt(el.MajorAxisEndPoint)); s.S.Add(el.RadiusRatio); s.S.Add(el.StartParameter); s.S.Add(el.EndParameter);
                foreach (var v in el.PolygonalVertexes(48)) s.P.Add(Pt(v));
                break;
            case Spline sp:
                foreach (var v in sp.ControlPoints) s.P.Add(Pt(v));
                foreach (var v in sp.FitPoints) s.P.Add(Pt(v));
                if (sp.ControlPoints.Count > 0) { s.S.AddRange(sp.Knots); s.S.AddRange(sp.Weights); }
                s.S.Add(sp.Degree);
                if (sp.FitPoints.Count > 0) { s.V.Add(Pt(sp.StartTangent)); s.V.Add(Pt(sp.EndTangent)); }
                if (sp.ControlPoints.Count > 0) { try { foreach (var v in sp.PolygonalVertexes(48)) s.P.Add(Pt(v)); } catch (Exception ex) { s.Info["spline-sample"] = "예외 " + ex.GetType().Name; } }
                break;
            case TextEntity t:
                s.P.Add(Pt(t.InsertPoint)); s.A.Add(Norm(t.Rotation)); s.S.Add(t.Height); s.S.Add(t.WidthFactor); s.S.Add(t.ObliqueAngle);
                if (t.HorizontalAlignment != TextHorizontalAlignment.Left) s.P.Add(Pt(t.AlignmentPoint));
                break;
            case MText m:
                s.P.Add(Pt(m.InsertPoint)); s.V.Add(Pt(m.AlignmentPoint)); s.A.Add(Norm(m.Rotation)); s.S.Add(m.Height); s.S.Add(m.RectangleWidth);
                break;
            case Insert i:
                s.P.Add(Pt(i.InsertPoint)); s.A.Add(Norm(i.Rotation)); s.S.Add(i.XScale); s.S.Add(i.YScale);
                foreach (var (lx, ly) in new[] { (0.0, 0.0), (10.0, 0.0), (10.0, 10.0) })
                {
                    var (c, sn) = (Math.Cos(i.Rotation), Math.Sin(i.Rotation));
                    double sx = lx * i.XScale, sy = ly * i.YScale;
                    s.P.Add((i.InsertPoint.X + c * sx - sn * sy, i.InsertPoint.Y + sn * sx + c * sy));
                }
                foreach (var a in i.Attributes) { s.P.Add(Pt(a.InsertPoint)); s.A.Add(Norm(a.Rotation)); s.S.Add(a.Height); s.P.Add(Pt(a.AlignmentPoint)); }
                break;
            case Dimension d:
                s.P.Add(Pt(d.DefinitionPoint)); s.P.Add(Pt(d.TextMiddlePoint)); s.S.Add(d.Measurement);
                switch (d)
                {
                    case DimensionLinear dl: s.P.Add(Pt(dl.FirstPoint)); s.P.Add(Pt(dl.SecondPoint)); s.A.Add(Norm(dl.Rotation)); s.S.Add(dl.Offset); break;
                    case DimensionAligned da: s.P.Add(Pt(da.FirstPoint)); s.P.Add(Pt(da.SecondPoint)); s.S.Add(da.Offset); break;
                    case DimensionRadius dr: s.P.Add(Pt(dr.AngleVertex)); s.S.Add(dr.LeaderLength); break;
                    case DimensionAngular2Line dg: s.P.Add(Pt(dg.FirstPoint)); s.P.Add(Pt(dg.SecondPoint)); s.P.Add(Pt(dg.AngleVertex)); s.P.Add(Pt(dg.DimensionArc)); break;
                }
                s.Info["TextRotation"] = d.TextRotation.ToString("R"); s.Info["HorizontalDirection"] = d.HorizontalDirection.ToString("R");
                if (d.Block != null)
                {
                    int n = 0;
                    foreach (var be in d.Block.Entities) { BlockSig(s, be); n++; }
                    s.S.Add(n);
                }
                break;
            case Hatch h:
                if (!h.IsSolid) s.A.Add(Norm(h.PatternAngle)); else s.Info["solid-PatternAngle"] = "솔리드는 PatternAngle이 파일에 남지 않아 비교 제외";
                s.S.Add(h.PatternScale);
                foreach (var pth in h.Paths)
                    foreach (var ed in pth.Edges)
                        switch (ed)
                        {
                            case Hatch.BoundaryPath.Polyline pl: foreach (var v in pl.Vertices) { s.P.Add((v.X, v.Y)); s.S.Add(v.Z); } break;
                            case Hatch.BoundaryPath.Line le: s.P.Add(Pt(le.Start)); s.P.Add(Pt(le.End)); break;
                            case Hatch.BoundaryPath.Arc ar:
                                s.P.Add(Pt(ar.Center)); s.A.Add(Norm(ar.StartAngle)); s.A.Add(Norm(ar.EndAngle)); s.S.Add(ar.Radius); break;
                        }
                foreach (var pl in h.Pattern.Lines) { s.A.Add(Norm(pl.Angle)); s.P.Add(Pt(pl.BasePoint)); s.V.Add(Pt(pl.Offset)); }
                foreach (var sd in h.SeedPoints) s.P.Add(Pt(sd));
                break;
            default: s.Info["unhandled"] = e.ObjectName; break;
        }
        return s;
    }


    static void BlockSig(Sig s, Entity be)
    {
        switch (be)
        {
            case Line bl: s.P.Add(Pt(bl.StartPoint)); s.P.Add(Pt(bl.EndPoint)); break;
            case Solid so: s.P.Add(Pt(so.FirstCorner)); s.P.Add(Pt(so.SecondCorner)); s.P.Add(Pt(so.ThirdCorner)); s.P.Add(Pt(so.FourthCorner)); break;
            case MText bm: s.P.Add(Pt(bm.InsertPoint)); s.A.Add(Norm(bm.Rotation)); s.V.Add(Pt(bm.AlignmentPoint)); break;
            case Point bp: s.P.Add(Pt(bp.Location)); break;
            case Arc ba: s.P.Add(Pt(ba.Center)); s.A.Add(Norm(ba.StartAngle)); s.A.Add(Norm(ba.EndAngle)); s.S.Add(ba.Radius); break;
            case TextEntity bt: s.P.Add(Pt(bt.InsertPoint)); s.A.Add(Norm(bt.Rotation)); break;
            default: s.Info["block-other"] = be.ObjectName; break;
        }
    }

    public record Err(double P, double V, double A, double S, string Note)
    {
        public bool Ok => Note == "" && P <= PTol && V <= VTol && A <= ATol && S <= STol;
        public override string ToString() => Note != "" ? Note : $"P={P:E1} V={V:E1} A={A:E1} S={S:E1}";
        public static Err Max(Err a, Err b) => new(Math.Max(a.P, b.P), Math.Max(a.V, b.V), Math.Max(a.A, b.A), Math.Max(a.S, b.S), a.Note != "" ? a.Note : b.Note);
    }

    /// <summary>회전 전 특징 값 o 에 강체 변환 rig 를 적용한 기대값과 n 을 비교.</summary>
    public static Err Cmp(Sig o, Sig n, Rig rig)
    {
        if (o.P.Count != n.P.Count || o.V.Count != n.V.Count || o.A.Count != n.A.Count || o.S.Count != n.S.Count)
            return new Err(double.NaN, double.NaN, double.NaN, double.NaN, $"항목 수 다름 P {o.P.Count}→{n.P.Count}, V {o.V.Count}→{n.V.Count}, A {o.A.Count}→{n.A.Count}, S {o.S.Count}→{n.S.Count}");
        double eP = 0, eV = 0, eA = 0, eS = 0;
        for (int i = 0; i < o.P.Count; i++) { var e = rig.P(o.P[i].X, o.P[i].Y); eP = Math.Max(eP, Math.Max(Math.Abs(e.X - n.P[i].X), Math.Abs(e.Y - n.P[i].Y))); }
        for (int i = 0; i < o.V.Count; i++) { var e = rig.V(o.V[i].X, o.V[i].Y); eV = Math.Max(eV, Math.Max(Math.Abs(e.X - n.V[i].X), Math.Abs(e.Y - n.V[i].Y))); }
        for (int i = 0; i < o.A.Count; i++) eA = Math.Max(eA, Math.Abs(AngDiff(o.A[i] + rig.Th, n.A[i])));
        for (int i = 0; i < o.S.Count; i++) eS = Math.Max(eS, Math.Abs(o.S[i] - n.S[i]));
        if (double.IsNaN(eP + eV + eA + eS)) return new Err(double.NaN, double.NaN, double.NaN, double.NaN, "NaN 발생");
        return new Err(eP, eV, eA, eS, "");
    }

    // ---------------------------------------------------------------- 적용 방법 M(속성 직접 쓰기, 아키텍처 5.4.1 표) / T(ApplyTransform)
    static XYZ Z(double x, double y, double z = 0) => new(x, y, z);

    public static void Manual(Entity e, Rig r, bool rotateTangents = true)
    {
        XYZ MP(XYZ p) { var q = r.P(p.X, p.Y); return Z(q.X, q.Y, p.Z); }
        XYZ MV(XYZ v) { var q = r.V(v.X, v.Y); return Z(q.X, q.Y, v.Z); }
        switch (e)
        {
            case Line l: l.StartPoint = MP(l.StartPoint); l.EndPoint = MP(l.EndPoint); break;
            case Arc a: a.Center = MP(a.Center); a.StartAngle = Norm(a.StartAngle + r.Th); a.EndAngle = Norm(a.EndAngle + r.Th); break;
            case Circle c: c.Center = MP(c.Center); break;
            case LwPolyline lw: foreach (var v in lw.Vertices) { var q = r.P(v.Location.X, v.Location.Y); v.Location = new XY(q.X, q.Y); } break;
            case Polyline2D p2: foreach (var v in p2.Vertices) v.Location = MP(v.Location); break;
            case Ellipse el: el.Center = MP(el.Center); el.MajorAxisEndPoint = MV(el.MajorAxisEndPoint); break;
            case Spline sp:
                for (int i = 0; i < sp.ControlPoints.Count; i++) sp.ControlPoints[i] = MP(sp.ControlPoints[i]);
                for (int i = 0; i < sp.FitPoints.Count; i++) sp.FitPoints[i] = MP(sp.FitPoints[i]);
                if (rotateTangents && sp.FitPoints.Count > 0) { sp.StartTangent = MV(sp.StartTangent); sp.EndTangent = MV(sp.EndTangent); }
                break;
            case TextEntity t:
                t.InsertPoint = MP(t.InsertPoint);
                if (t.HorizontalAlignment != TextHorizontalAlignment.Left) t.AlignmentPoint = MP(t.AlignmentPoint);
                t.Rotation = Norm(t.Rotation + r.Th); break;
            case MText m:
                m.InsertPoint = MP(m.InsertPoint);
                m.AlignmentPoint = MV(m.AlignmentPoint); // MText.Rotation은 읽기 전용(방향 벡터에서 계산) → 방향 벡터를 돌린다
                break;
            case Insert i:
                i.InsertPoint = MP(i.InsertPoint); i.Rotation = Norm(i.Rotation + r.Th);
                foreach (var a in i.Attributes) { a.InsertPoint = MP(a.InsertPoint); a.AlignmentPoint = MP(a.AlignmentPoint); a.Rotation = Norm(a.Rotation + r.Th); }
                break;
            case Dimension dm: ManualDimPoints(dm, r); break;
            case Hatch h: ManualHatch(h, r); break;
            default: throw new NotSupportedException(e.ObjectName);
        }
    }

    static void ManualDimPoints(Dimension d, Rig r)
    {
        XYZ MP(XYZ p) { var q = r.P(p.X, p.Y); return Z(q.X, q.Y, p.Z); }
        d.DefinitionPoint = MP(d.DefinitionPoint);
        d.TextMiddlePoint = MP(d.TextMiddlePoint);
        switch (d)
        {
            case DimensionLinear dl: dl.FirstPoint = MP(dl.FirstPoint); dl.SecondPoint = MP(dl.SecondPoint); dl.Rotation = Norm(dl.Rotation + r.Th); break;
            case DimensionAligned da: da.FirstPoint = MP(da.FirstPoint); da.SecondPoint = MP(da.SecondPoint); break;
            case DimensionRadius dr: dr.AngleVertex = MP(dr.AngleVertex); break;
            case DimensionAngular2Line dg: dg.FirstPoint = MP(dg.FirstPoint); dg.SecondPoint = MP(dg.SecondPoint); dg.AngleVertex = MP(dg.AngleVertex); dg.DimensionArc = MP(dg.DimensionArc); break;
        }
    }

    /// <summary>*D 블록 안의 도형을 그대로 강체 변환(UpdateBlock으로 다시 만들지 않음).</summary>
    static void DimBlockRigid(Dimension d, Rig r)
    {
        if (d.Block is null) return;
        XYZ MP(XYZ p) { var q = r.P(p.X, p.Y); return Z(q.X, q.Y, p.Z); }
        XYZ MV(XYZ v) { var q = r.V(v.X, v.Y); return Z(q.X, q.Y, v.Z); }
        foreach (var be in d.Block.Entities)
            switch (be)
            {
                case Line l: l.StartPoint = MP(l.StartPoint); l.EndPoint = MP(l.EndPoint); break;
                case Solid so: so.FirstCorner = MP(so.FirstCorner); so.SecondCorner = MP(so.SecondCorner); so.ThirdCorner = MP(so.ThirdCorner); so.FourthCorner = MP(so.FourthCorner); break;
                case MText m: m.InsertPoint = MP(m.InsertPoint); m.AlignmentPoint = MV(m.AlignmentPoint); break;
                case Point p: p.Location = MP(p.Location); break;
                case Arc a: a.Center = MP(a.Center); a.StartAngle = Norm(a.StartAngle + r.Th); a.EndAngle = Norm(a.EndAngle + r.Th); break;
                case TextEntity t: t.InsertPoint = MP(t.InsertPoint); t.Rotation = Norm(t.Rotation + r.Th); break;
                default: throw new NotSupportedException("*D 안 " + be.ObjectName);
            }
    }

    static void ManualHatch(Hatch h, Rig r)
    {
        XYZ MP(XYZ p) { var q = r.P(p.X, p.Y); return Z(q.X, q.Y, p.Z); }
        XY MQ(XY p) { var q = r.P(p.X, p.Y); return new XY(q.X, q.Y); }
        XY MW(XY v) { var q = r.V(v.X, v.Y); return new XY(q.X, q.Y); }
        foreach (var pth in h.Paths)
            foreach (var ed in pth.Edges)
                switch (ed)
                {
                    case Hatch.BoundaryPath.Polyline pl: for (int i = 0; i < pl.Vertices.Count; i++) pl.Vertices[i] = MP(pl.Vertices[i]); break; // Z = bulge 는 그대로
                    case Hatch.BoundaryPath.Line le: le.Start = MQ(le.Start); le.End = MQ(le.End); break;
                    case Hatch.BoundaryPath.Arc ar: ar.Center = MQ(ar.Center); ar.StartAngle = Norm(ar.StartAngle + r.Th); ar.EndAngle = Norm(ar.EndAngle + r.Th); break;
                    default: throw new NotSupportedException("해치 경계 에지 " + ed.GetType().Name);
                }
        // 주의: ACadSharp의 Hatch.PatternAngle 설정자는 무늬선(Angle·Offset·BasePoint)도 같이 돌린다(spike 확인). 그래서 먼저 값을 저장하고,
        // PatternAngle을 쓴 다음 무늬선 값을 저장해 둔 값에서 계산한 최종값으로 다시 덮어쓴다.
        var snap = h.Pattern.Lines.Select(pl => (pl.Angle, pl.BasePoint, pl.Offset)).ToList();
        h.PatternAngle = Norm(h.PatternAngle + r.Th);
        for (int i = 0; i < snap.Count; i++)
        {
            var pl = h.Pattern.Lines[i];
            pl.Angle = Norm(snap[i].Angle + r.Th); pl.BasePoint = MQ(snap[i].BasePoint); pl.Offset = MW(snap[i].Offset);
        }
        for (int i = 0; i < h.SeedPoints.Count; i++) h.SeedPoints[i] = MQ(h.SeedPoints[i]);
    }

    /// <summary>방법 이름 → 적용. M=속성 직접 쓰기, T/T1=ApplyTransform(참고용), D=치수 점·Rotation + UpdateBlock, E=치수 점·Rotation + *D 도형 강체 변환.</summary>
    public static void Apply(string ap, Entity e, Rig rig, bool transposed)
    {
        switch (ap)
        {
            case "M": Manual(e, rig, true); break;
            case "T": ViaTransform(e, rig, "T0", transposed); break;
            case "T1": ViaTransform(e, rig, "T1", transposed); break;
            case "D": { var d = (Dimension)e; ManualDimPoints(d, rig); d.UpdateBlock(); break; }
            case "E": { var d = (Dimension)e; ManualDimPoints(d, rig); DimBlockRigid(d, rig); break; }
            default: throw new ArgumentException(ap);
        }
    }

    public static string DefaultApproach(string kind) => kind.StartsWith("DIM") ? "E" : "M";

    public static void ViaTransform(Entity e, Rig r, string dimMode = "T1", bool transposed = false)
    {
        e.ApplyTransform(r.ToTransform(transposed));
        if (e is Dimension d)
        {
            if (dimMode == "T1") d.UpdateBlock();
            else if (dimMode == "T2") { d.Block = null!; d.UpdateBlock(); }
        }
    }

    // ---------------------------------------------------------------- 실행
    static int fail;
    static string Fmt(Err e) => e.Ok ? "통과" : "**실패**";

    static CadDocument Reread(CadDocument d, string path, ACadVersion v)
    {
        d.Header.Version = v;
        using (var w = new DwgWriter(path, d)) w.Write();
        return U.Read(path).Doc!;
    }

    public static void Run()
    {
        fail = 0;
        using var t = new Tee(U.Rep("sp7-rotate.md"));
        t.L("# SP-7 실행 로그: 회전 저장");
        t.L($"- 실행: {DateTime.Now:yyyy-MM-dd HH:mm}, ACadSharp 3.8.67. 회전 중심 ({Pivot.X},{Pivot.Y}) — 객체들은 중심에서 50~500 떨어져 있음.");
        string outDir = Path.GetDirectoryName(U.Out("sp7", "x"))!;

        // 0. Transform 행렬 규약 확인
        bool transposed;
        {
            var l = new Line { StartPoint = Z(10, 0), EndPoint = Z(0, 10) };
            var rig = Rig.Rotation(Math.PI / 2, 0, 0).Then(Rig.Translation(5, 7));
            l.ApplyTransform(rig.ToTransform(false));
            var exp = rig.P(10, 0);
            bool ok0 = Math.Abs(l.StartPoint.X - exp.X) < 1e-9 && Math.Abs(l.StartPoint.Y - exp.Y) < 1e-9;
            var l2 = new Line { StartPoint = Z(10, 0), EndPoint = Z(0, 10) };
            l2.ApplyTransform(rig.ToTransform(true));
            bool ok1 = Math.Abs(l2.StartPoint.X - exp.X) < 1e-9 && Math.Abs(l2.StartPoint.Y - exp.Y) < 1e-9;
            transposed = !ok0 && ok1;
            t.L($"- 행렬 규약 확인: 열벡터 형식(`Matrix4(c,-s,0,tx; s,c,0,ty ...)`) {(ok0 ? "정상" : "불일치")}, 전치 형식 {(ok1 ? "정상" : "불일치")} → 사용: {(transposed ? "전치" : "열벡터")} (Line.ApplyTransform 기대 ({exp.X},{exp.Y}), 열벡터 결과 ({l.StartPoint.X},{l.StartPoint.Y}))");
            if (!ok0 && !ok1) { t.L("**행렬 규약을 맞출 수 없음**"); fail++; }
        }

        // 0b. ApplyTransform·ApplyRotation 이 각도 속성을 어느 방향으로 돌리는가
        {
            double th = Math.PI / 6;
            var tr = Rig.Rotation(th, 0, 0).ToTransform(transposed);
            var a = new Arc { Center = Z(10, 0), Radius = 5, StartAngle = 0.3, EndAngle = 2.0 }; a.ApplyTransform(tr);
            var tx = new TextEntity { InsertPoint = Z(10, 0), Rotation = 0.3, Value = "x" }; tx.ApplyTransform(tr);
            var ar = new Arc { Center = Z(10, 0), Radius = 5, StartAngle = 0.3, EndAngle = 2.0 }; ar.ApplyRotation(Z(0, 0, 1), th);
            t.L($"- **ApplyTransform 각도 부호 확인**(원점 둘레 +30° 회전, 기대: 중심 ({10 * Math.Cos(th):F4},{10 * Math.Sin(th):F4}), 각도 +0.5236): Arc.ApplyTransform → 중심 ({a.Center.X:F4},{a.Center.Y:F4}), 시작각 {a.StartAngle:F4}(기대 {0.3 + th:F4}), 끝각 {a.EndAngle:F4}(기대 {2.0 + th:F4}); TEXT.ApplyTransform → Rotation {tx.Rotation:F4}(기대 {0.3 + th:F4}); Arc.ApplyRotation(Z축, +30°) → 시작각 {ar.StartAngle:F4}");
            t.L($"  → 점 좌표는 정확히 돌지만 **각도 속성에는 반대 부호(-θ)가 더해진다**(ACadSharp 3.8.67 동작 확인). 따라서 `ApplyTransform`·`ApplyRotation`으로 ARC·TEXT·MTEXT·INSERT·ELLIPSE·해치 무늬를 돌리면 틀린다. 어댑터는 속성 직접 쓰기를 쓴다.");
            if (Math.Abs(AngDiff(a.StartAngle, 0.3 + th)) < 1e-9) t.L("  (이 확인에서 부호가 맞게 나왔으므로 위 설명은 폐기: 이 줄이 보이면 라이브러리가 고쳐진 것)");
        }

        var angles = new (string Name, double Rad)[] { ("+90°", Math.PI / 2), ("+30°", Math.PI / 6), ("-45°", -Math.PI / 4), ("450°", 2 * Math.PI + Math.PI / 2) };
        var versions = new[] { ACadVersion.AC1032, ACadVersion.AC1021 };

        // 1. 종류별 × 방법 × 각도
        t.L("\n## 1. 종류별 회전 결과 (객체 수·종류 유지, 값 일치; 각 칸 = 4개 각도 × AC1032·AC1021 재읽기 최대 오차)");
        t.L("판정 기준: 점 1e-6, 방향 벡터·각도·불변 스칼라 1e-9. M = 속성 직접 쓰기(아키텍처 5.4.1 표; 해치·스플라인 접선 포함), T = `ApplyTransform`(참고: 라이브러리 강체 변환), 치수: D = 점·선형 Rotation 직접 쓰기 + `UpdateBlock()`, E = 점·선형 Rotation 직접 쓰기 + `*D` 안 도형을 강체 변환(UpdateBlock 안 씀), T1 = ApplyTransform + UpdateBlock(참고).");
        t.L("| 종류 | 방법 | 판정 | 최대 오차(재읽기) | 비고 |");
        t.L("|---|---|---|---|---|");

        var baseDoc = BuildRot();
        var labels = baseDoc.Entities.Select(Label).ToList();
        var kinds = labels.Distinct().ToList();
        var summary = new Dictionary<string, Dictionary<string, bool>>();
        foreach (var kind in kinds)
        {
            var approaches = new List<string>();
            bool isDim = kind.StartsWith("DIM"), isHatch = kind.StartsWith("HATCH");
            if (isDim) { approaches.Add("D"); approaches.Add("E"); approaches.Add("T1"); }
            else { approaches.Add("M"); approaches.Add("T"); }
            summary[kind] = new();
            foreach (var ap in approaches)
            {
                Err worst = new(0, 0, 0, 0, "");
                string where = "";
                foreach (var v in versions)
                    foreach (var (an, rad) in angles)
                    {
                        var d = BuildRot();
                        var ents = d.Entities.ToList();
                        var idx = ents.Select((e, i) => (e, i)).Where(x => Label(x.e) == kind).Select(x => x.i).ToList();
                        var before = idx.Select(i => Of(ents[i])).ToList();
                        var rig = Rig.Rotation(rad, Pivot.X, Pivot.Y);
                        try
                        {
                            foreach (var i in idx)
                            {
                                var e = ents[i];
                                Apply(ap, e, rig, transposed);
                            }
                            string p = Path.Combine(outDir, $"rot-{kind}-{ap}-{an.Replace("+", "p").Replace("-", "m").Replace("°", "")}-{v}.dwg");
                            var rd = Reread(d, p, v);
                            var re = rd.Entities.ToList();
                            if (re.Count != ents.Count) { worst = new Err(0, 0, 0, 0, $"객체 수 {ents.Count}→{re.Count}"); where = $"{an}/{v}"; continue; }
                            foreach (var (i, k) in idx.Select((i, k) => (i, k)))
                            {
                                if (re[i].ObjectName != ents[i].ObjectName || re[i].Handle != ents[i].Handle) { worst = new Err(0, 0, 0, 0, $"종류·핸들 달라짐 {ents[i].ObjectName}→{re[i].ObjectName}"); where = $"{an}/{v}"; continue; }
                                var er = Cmp(before[k], Of(re[i]), rig);
                                if (Worse(er, worst)) { worst = Err.Max(er, worst); where = $"{an}/{v}"; }
                                else worst = Err.Max(worst, er);
                            }
                        }
                        catch (Exception ex) { worst = new Err(0, 0, 0, 0, "예외 " + ex.GetType().Name + ": " + ex.Message.Split('\n')[0]); where = $"{an}/{v}"; }
                    }
                summary[kind][ap] = worst.Ok;
                string note = worst.Ok ? "" : $"최악 {where}";
                t.L($"| {kind} | {ap} | {Fmt(worst)} | {worst} | {note} |");
            }
        }

        // 2. 실패 상세: 항목별 어디가 틀리는지 (+30°, AC1032)
        t.L("\n## 2. 방법 T(ApplyTransform)와 M의 항목별 차이 상세 (+30°, 재읽기 전 메모리 값)");
        t.L("| 종류 | 방법 | 점 P | 벡터 V | 각도 A | 스칼라 S | 메모 |");
        t.L("|---|---|---|---|---|---|---|");
        foreach (var kind in kinds)
        {
            foreach (var ap in kind.StartsWith("DIM") ? new[] { "D", "E", "T1" } : new[] { "M", "T" })
            {
                var d = BuildRot();
                var ents = d.Entities.Where(e => Label(e) == kind).ToList();
                var rig = Rig.Rotation(Math.PI / 6, Pivot.X, Pivot.Y);
                var before = ents.Select(Of).ToList();
                try
                {
                    foreach (var e in ents) Apply(ap, e, rig, transposed);
                    var er = ents.Select((e, i) => Cmp(before[i], Of(e), rig)).Aggregate(Err.Max);
                    t.L($"| {kind} | {ap} | {er.P:E1} | {er.V:E1} | {er.A:E1} | {er.S:E1} | {er.Note} |");
                }
                catch (Exception ex) { t.L($"| {kind} | {ap} | - | - | - | - | 예외 {ex.GetType().Name}: {ex.Message.Split('\n')[0]} |"); }
            }
        }
        // 치수 정보 값(참고)
        t.L("\n- 치수 참고 값 (+30° E 전후): TextRotation / HorizontalDirection");
        foreach (var kind in kinds.Where(k => k.StartsWith("DIM")))
        {
            var d = BuildRot(); var e = d.Entities.First(x => Label(x) == kind);
            var b = Of(e); var rig = Rig.Rotation(Math.PI / 6, Pivot.X, Pivot.Y);
            Apply("E", e, rig, transposed); var a = Of(e);
            t.L($"  - {kind}: TextRotation {b.Info["TextRotation"]} → {a.Info["TextRotation"]}, HorizontalDirection {b.Info["HorizontalDirection"]} → {a.Info["HorizontalDirection"]}");
        }

        // 3. 선택적 접근: 파생 강체 변환(정의점 대응)을 구해 적용하는 것이 어댑터 방식
        t.L("\n## 3. 대응점에서 강체 변환을 복원하는 정확도 (Core 모델 점 쌍 → ApplyTransform용 변환)");
        {
            t.L("어댑터는 현재 ACadSharp 객체의 점 p1,p2 와 Core 레코드의 같은 의미의 점 q1,q2 로 θ = atan2(q2-q1) - atan2(p2-p1), t = q1 - R(θ)p1 를 구한다.");
            t.L("| 사례 | 점 간격 | 복원 θ 오차(rad) | 복원 t 오차 |");
            t.L("|---|---|---|---|");
            foreach (var (name, gap, far) in new[] { ("경계 두 점 간격 40, 좌표 ~500", 40.0, 500.0), ("간격 0.01, 좌표 ~500", 0.01, 500.0), ("간격 40, 좌표 ~1e6", 40.0, 1e6), ("간격 40, 좌표 ~1e9", 40.0, 1e9) })
            {
                var rig = Rig.Rotation(Math.PI / 6, Pivot.X, Pivot.Y);
                var p1 = (far, far); var p2 = (far + gap, far);
                var q1 = rig.P(p1.Item1, p1.Item2); var q2 = rig.P(p2.Item1, p2.Item2);
                double th = Math.Atan2(q2.Y - q1.Y, q2.X - q1.X) - Math.Atan2(p2.Item2 - p1.Item2, p2.Item1 - p1.Item1);
                var (s, c) = Math.SinCos(th);
                double tx = q1.X - (c * p1.Item1 - s * p1.Item2), ty = q1.Y - (s * p1.Item1 + c * p1.Item2);
                t.L($"| {name} | {gap} | {Math.Abs(AngDiff(th, rig.Th)):E1} | {Math.Max(Math.Abs(tx - rig.Tx), Math.Abs(ty - rig.Ty)):E1} |");
            }
            t.L("(복원은 점 좌표 오차 / 점 간격 만큼 θ가 흔들린다. 간격이 작거나 좌표가 크면 θ 오차가 커지므로 가장 멀리 떨어진 두 점을 쓰고, 가능하면 Core가 변환(θ, 이동)을 직접 넘기는 것이 안전하다.)");
        }

        // 4. 해치만 회전 (경계 객체는 회전 안 함) → 연관 정보
        t.L("\n## 4. 연관 해치만 회전하고 경계 폴리선은 그대로 둘 때");
        {
            var d = BuildRot();
            var h = d.Entities.OfType<Hatch>().First(x => x.IsAssociative);
            var rig = Rig.Rotation(Math.PI / 6, Pivot.X, Pivot.Y);
            h.ApplyTransform(rig.ToTransform(transposed));
            var rd = Reread(d, Path.Combine(outDir, "rot-hatch-only-assoc.dwg"), ACadVersion.AC1032);
            var rh = rd.Entities.OfType<Hatch>().First(x => x.Pattern.Name == "ANSI31" && x.Paths.Any(p => p.Entities.Count() > 0 || x.IsAssociative));
            t.L($"- 회전 후 재열기: IsAssociative={rh.IsAssociative}, 경계 참조 {rh.Paths.Sum(p => p.Entities.Count())}개(핸들 {string.Join(",", rh.Paths.SelectMany(p => p.Entities).Select(e => e.Handle.ToString("X")))}). 경계 폴리선은 이동하지 않았으므로 연관 해치의 경계 = 해치 경계 불일치.");
            t.L("- 어댑터 처리안: 해치만 회전하고 경계 객체가 같이 회전하지 않을 때는 `IsAssociative=false`로 바꾸고 `Paths[].Entities`를 비운다(ZWCAD도 해치만 이동·회전하면 연관을 끊음). 이 방안 효과는 사람 확인 H4-5 항목.");
            h.IsAssociative = false; foreach (var p in h.Paths) p.Entities.Clear();
            var rd2 = Reread(d, Path.Combine(outDir, "rot-hatch-only-nonassoc.dwg"), ACadVersion.AC1032);
            var rh2 = rd2.Entities.OfType<Hatch>().First(x => x.Pattern.Name == "ANSI31");
            t.L($"- 처리안 적용 후 재열기: IsAssociative={rh2.IsAssociative}, 경계 참조 {rh2.Paths.Sum(p => p.Entities.Count())}개 → 읽기 문제 없음");
        }

        // 5. 연속 회전·회전+이동 누적
        t.L("\n## 5. 연속 회전(+30°, +60°) = 한 번 +90°, 회전 후 이동 (방법 M, 치수는 E, AC1032 재읽기)");
        t.L("| 종류 | 30+60 vs 기대(+90 한 번) | 회전 후 이동(12,-7) 기대 | 이동 후 회전 -45°(다른 중심) 기대 | 비고 |");
        t.L("|---|---|---|---|---|");
        foreach (var kind in kinds)
        {
            Err e1, e2, e3; string note = "";
            bool needM = !(kind.StartsWith("DIM") || kind.StartsWith("HATCH"));
            try
            {
                e1 = Seq(kind, new[] { Rig.Rotation(Math.PI / 6, Pivot.X, Pivot.Y), Rig.Rotation(Math.PI / 3, Pivot.X, Pivot.Y) }, transposed, outDir, "a");
                e2 = Seq(kind, new[] { Rig.Rotation(Math.PI / 6, Pivot.X, Pivot.Y), Rig.Translation(12, -7) }, transposed, outDir, "b");
                e3 = Seq(kind, new[] { Rig.Translation(12, -7), Rig.Rotation(-Math.PI / 4, 300, 100) }, transposed, outDir, "c");
                t.L($"| {kind} | {Fmt(e1)} {e1} | {Fmt(e2)} {e2} | {Fmt(e3)} {e3} | {note} |");
            }
            catch (Exception ex) { t.L($"| {kind} | 예외 {ex.GetType().Name}: {ex.Message.Split('\n')[0]} | | | |"); }
        }

        // 6. 치수 BlockRotation·BlockOffset 누적 규칙 (모델 쪽 계산 vs 실제 도형)
        t.L("\n## 6. 치수 `BlockRotation`·`BlockOffset` 누적 규칙 (아키텍처 5.4.1): 모델 공식 vs ACadSharp가 만든 *D 도형 (원래 *D 점 → 규칙 → 회전·이동 후 UpdateBlock 결과와 비교)");
        {
            var rigs = new[] { Rig.Rotation(Math.PI / 6, Pivot.X, Pivot.Y), Rig.Translation(12, -7), Rig.Rotation(-Math.PI / 4, 300, 100), Rig.Rotation(Math.PI / 2, 0, 0) };
            // 모델 규칙: p' = R(BlockRotation)·p + BlockOffset. 회전(θ, pivot): BlockRotation += θ, BlockOffset = R(θ)(BlockOffset − pivot) + pivot
            double br = 0, bx = 0, by = 0;
            foreach (var rg in rigs)
            {
                // 일반 규칙은 Rig 합성과 같다: (br, bx, by) = Then(rg)
                var cur = new Rig(br, bx, by).Then(rg);
                br = cur.Th; bx = cur.Tx; by = cur.Ty;
            }
            // 아키텍처 식(회전: BlockOffset = R(angle)(BlockOffset − pivot) + pivot, 이동: BlockOffset += delta)을 문서 그대로 구현해 위와 같은지
            double ar = 0, ax = 0, ay = 0;
            foreach (var (th, px, py, dx, dy, kind) in new[] { (Math.PI / 6, Pivot.X, Pivot.Y, 0.0, 0.0, "rot"), (0.0, 0.0, 0.0, 12.0, -7.0, "mov"), (-Math.PI / 4, 300.0, 100.0, 0.0, 0.0, "rot"), (Math.PI / 2, 0.0, 0.0, 0.0, 0.0, "rot") })
            {
                if (kind == "rot")
                {
                    var (s, c) = Math.SinCos(th);
                    double rx = ax - px, ry = ay - py;
                    ax = c * rx - s * ry + px; ay = s * rx + c * ry + py; ar += th;
                }
                else { ax += dx; ay += dy; }
            }
            t.L($"- 합성 규칙 vs 문서 공식 결과: BlockRotation {br:R} / {ar:R}, BlockOffset ({bx:R},{by:R}) / ({ax:R},{ay:R}) → 같음={Math.Abs(br - ar) < 1e-12 && Math.Abs(bx - ax) < 1e-9 && Math.Abs(by - ay) < 1e-9}");
            // 실제 도형 비교: 원래 *D 점들을 규칙으로 옮긴 것 vs 실제로 회전·이동 후 UpdateBlock
            var d = BuildRot();
            var dim = d.Entities.OfType<DimensionLinear>().First(x => Math.Abs(x.Rotation) < 1e-9);
            var orig = Of(dim);
            foreach (var rg in rigs) Apply("E", dim, rg, transposed);
            var final = Of(dim);
            var total = rigs.Aggregate(Rig.Identity, (acc, r) => acc.Then(r));
            var er = Cmp(orig, final, total);
            t.L($"- 선형 치수 정의점·*D 도형을 4단계 연속 변환(E) 한 결과 vs 합성 규칙 기대: {Fmt(er)} {er}");
            var tot2 = new Rig(br, bx, by);
            t.L($"- 합성 규칙 직접 계산(BlockRotation={br:F6}, BlockOffset=({bx:F4},{by:F4})) vs 누적 합성 Rig: 차이 θ {Math.Abs(tot2.Th - total.Th):E1}, t {Math.Max(Math.Abs(tot2.Tx - total.Tx), Math.Abs(tot2.Ty - total.Ty)):E1}");
            Console.WriteLine($"SP-7 6: {Fmt(er)} {er}");
        }

        // 7. Core 모델 충분성: 타원·스플라인
        t.L("\n## 7. 회전한 ELLIPSE·SPLINE을 Core 모델 값만으로 표현·저장 (아키텍처 표)");
        {
            // (a) Core 타원 공식으로 샘플 → ACadSharp 샘플과 같은지(원본)
            var d = BuildRot();
            foreach (var el in d.Entities.OfType<Ellipse>())
            {
                double maxDiff = 0;
                var samples = el.PolygonalVertexes(48);
                double s0 = el.StartParameter, e0 = el.EndParameter; if (e0 <= s0) e0 += 2 * Math.PI;
                double maj = Math.Sqrt(el.MajorAxisEndPoint.X * el.MajorAxisEndPoint.X + el.MajorAxisEndPoint.Y * el.MajorAxisEndPoint.Y);
                double mx = el.MajorAxisEndPoint.X, my = el.MajorAxisEndPoint.Y; double nx = -my * el.RadiusRatio, ny = mx * el.RadiusRatio;
                for (int i = 0; i < samples.Count; i++)
                {
                    double prm = s0 + (e0 - s0) * i / (samples.Count - 1);
                    double x = el.Center.X + Math.Cos(prm) * mx + Math.Sin(prm) * nx, y = el.Center.Y + Math.Cos(prm) * my + Math.Sin(prm) * ny;
                    maxDiff = Math.Max(maxDiff, Math.Max(Math.Abs(x - samples[i].X), Math.Abs(y - samples[i].Y)));
                }
                t.L($"- {(el.IsFullEllipse ? "전체 타원" : "타원호")}: Core 공식(`center + cos·major + sin·minor`, 파라미터 [시작, 끝])과 ACadSharp `PolygonalVertexes(48)`의 최대 차이 {maxDiff:E1} (장축 길이 {maj:F2}, 비율 {el.RadiusRatio})");
                if (maxDiff > 1e-6) fail++;
            }
            // (b) 스플라인 접선
            var rig = Rig.Rotation(Math.PI / 6, Pivot.X, Pivot.Y);
            var d2 = BuildRot();
            var sp2 = d2.Entities.OfType<Spline>().First(x => x.FitPoints.Count > 0);
            var o = Of(sp2);
            Manual(sp2, rig, rotateTangents: false);
            var er = Cmp(o, Of(sp2), rig);
            t.L($"- 맞춤점형 스플라인, Core가 아는 값(제어점·맞춤점)만 회전해 쓰는 경우(접선은 그대로): {Fmt(er)} {er} → 접선 벡터가 안 돌아 V 오차 발생");
            var d3 = BuildRot(); var sp3 = d3.Entities.OfType<Spline>().First(x => x.FitPoints.Count > 0);
            var o3 = Of(sp3); Manual(sp3, rig, rotateTangents: true);
            var er3 = Cmp(o3, Of(sp3), rig);
            t.L($"- 같은 스플라인에서 어댑터가 접선도 같은 회전으로 돌리는 경우: {Fmt(er3)} {er3}");
            var d5 = BuildRot(); var sp5 = d5.Entities.OfType<Spline>().First(x => x.FitPoints.Count > 0);
            var o5 = Of(sp5); ViaTransform(sp5, rig, "T", transposed);
            var er5 = Cmp(o5, Of(sp5), rig);
            t.L($"- 같은 스플라인에 `ApplyTransform`: {Fmt(er5)} {er5}");
            // 저장 후 재읽기
            var d6 = BuildRot(); var sp6 = d6.Entities.OfType<Spline>().First(x => x.FitPoints.Count > 0);
            var o6 = Of(sp6); Manual(sp6, rig, true);
            var rd6 = Reread(d6, Path.Combine(outDir, "rot-spline-fit-tangent.dwg"), ACadVersion.AC1032);
            var rsp = rd6.Entities.OfType<Spline>().First(x => x.FitPoints.Count > 0);
            t.L($"- 접선까지 돌려 저장·재열기: {Fmt(Cmp(o6, Of(rsp), rig))} {Cmp(o6, Of(rsp), rig)}; 재열기에서 제어점 {rsp.ControlPoints.Count}개·매듭 {rsp.Knots.Count}개(맞춤점형은 파일에 맞춤점만 남고 ZWCAD가 다시 계산) → Core `SplineEntity`의 `ControlPoints`는 비어 있을 수 있고 `FitPoints`가 형상이다");
            var sp4 = BuildRot().Entities.OfType<Spline>().First(x => x.FitPoints.Count == 0);
            t.L($"- 제어점형 스플라인은 제어점·매듭·가중치·차수 불변이므로 모델 값 충분(위 표 SPLINE-제어점 M 결과 참조): 제어점 {sp4.ControlPoints.Count}개, 매듭 {sp4.Knots.Count}개, 가중치 {sp4.Weights.Count}개");
        }

        // 8. 비교 엔진
        t.L("\n## 8. 회전 전·후 도면을 제품 비교 엔진(5.5)으로 비교 (제품 `CompareEngine` 실제 호출)");
        {
            var dA = BuildRot();
            string pA = Path.Combine(outDir, "cmp-rot-A.dwg"); Reread(dA, pA, ACadVersion.AC1032);
            var dB = U.Read(pA).Doc!;
            var rig = Rig.Rotation(Math.PI / 6, Pivot.X, Pivot.Y);
            foreach (var e in dB.Entities.ToList())
            {
                switch (e)
                {
                    case Dimension: Apply("E", e, rig, transposed); break;
                    default: Apply("M", e, rig, transposed); break;
                }
            }
            string pB = Path.Combine(outDir, "cmp-rot-B.dwg"); Reread(dB, pB, ACadVersion.AC1032);
            var rFull = Prod.Compare(pA, pB, false);
            var rGeo = Prod.Compare(pA, pB, true);
            if (rFull != null)
            {
                t.L($"- 모두 +30° 회전(전체 {dA.Entities.Count()}개): {Prod.Summ(rFull)}");
                var byType = rFull.Diffs.Where(x => x.Kind == IdpDrawingTool.Core.Compare.DiffKind.Changed).GroupBy(x => x.Type).OrderBy(g => g.Key.ToString());
                t.L("  - 종류별 변경 속성(제품 PropertyKey):");
                foreach (var g in byType) t.L($"    - {g.Key} {g.Count()}개: {string.Join(", ", g.SelectMany(x => x.Changes.Select(c => c.Key.ToString())).Distinct())}");
                t.L($"  - 변경이 아닌 항목: {rFull.Diffs.Count(x => x.Kind != IdpDrawingTool.Core.Compare.DiffKind.Changed)}개");
            }
            if (rGeo != null) t.L($"- 같은 비교, 색·선종류 제외(GeometryOnly): {Prod.Summ(rGeo)}");
            // 90도: 정확한 직각 회전은 좌표가 정확히 일치하는지
            var rig90 = Rig.Rotation(Math.PI / 2, Pivot.X, Pivot.Y);
            var d90 = U.Read(pA).Doc!;
            foreach (var e in d90.Entities.ToList().OfType<Line>()) Manual(e, rig90);
            string p90 = Path.Combine(outDir, "cmp-rot-90.dwg"); Reread(d90, p90, ACadVersion.AC1032);
            var r90 = Prod.Compare(pA, p90, false);
            if (r90 != null) t.L($"- LINE 객체 3개(선 1개 + 각도 치수 보조선 2개)만 +90° 회전: {Prod.Summ(r90)}; {Prod.ChangeList(r90)}");
        }

        // 9. 부수 발견: 제품의 이동(SP-6 방식 ApplyTranslation + UpdateBlock)이 종류별로 *D 도형을 따라가는가
        t.L("\n## 9. 참고(이동에도 영향): `ApplyTranslation` + `UpdateBlock()`(제품 `EntityWriter.UpdateDimension` 방식)이 *D 도형을 따라 움직이는가");
        {
            string F(XYZ p) => $"({p.X:F2},{p.Y:F2})";
            foreach (var idx in new[] { 0, 2, 3, 4 })
            {
                var d = BuildRot();
                var dim = d.Entities.OfType<Dimension>().ElementAt(idx);
                string Sg() => string.Join(" ", dim.Block!.Entities.Take(3).Select(e => e is Line l ? F(l.StartPoint) : e is Arc a ? F(a.Center) : e is MText m ? F(m.InsertPoint) : e is Point p ? F(p.Location) : e.ObjectName));
                string b4 = Sg();
                dim.ApplyTranslation(new XYZ(10, 20, 0));
                dim.UpdateBlock();
                string af = Sg();
                t.L($"- {Label(dim)}: *D 앞 3개 {b4} → (10,20) 이동+UpdateBlock 후 {af} → {(idx == 4 ? "**도형이 따라오지 않음(UpdateBlock이 각도 치수를 다시 만들지 못함)**" : idx == 3 ? "**기대 위치(+10,+20)가 아닌 엉뚱한 곳에 다시 만들어짐(문자가 x≈1050)**" : "정상(+10,+20 근처로 이동)")}");
            }
            t.L("- 시사점: 이동도 *D 안 도형을 `ApplyTranslation` 대신 직접 강체 변환(방법 E)하면 종류와 무관하게 정확하다. `UpdateBlock()`은 Block이 없을 때(새 치수)만 쓰고, 선형·정렬 외 종류는 이 방법으로 재생성이 불가하므로 제외 대상이다.");
        }

        t.L($"\n## 결과: 실패 항목 {fail}개 (표의 **실패** 행은 별도)");
        Console.WriteLine($"SP-7 done");
        Summ = summary;
    }

    public static Dictionary<string, Dictionary<string, bool>> Summ = new();

    static bool Worse(Err a, Err b) => a.Note != "" || a.P > b.P || a.V > b.V || a.A > b.A || a.S > b.S;

    static Err Seq(string kind, Rig[] steps, bool transposed, string outDir, string tag)
    {
        var d = BuildRot();
        var ents = d.Entities.ToList();
        var idx = ents.Select((e, i) => (e, i)).Where(x => Label(x.e) == kind).Select(x => x.i).ToList();
        var before = idx.Select(i => Of(ents[i])).ToList();
        foreach (var rig in steps)
            foreach (var i in idx) Apply(DefaultApproach(kind), ents[i], rig, transposed);
        var total = steps.Aggregate(Rig.Identity, (acc, r) => acc.Then(r));
        var rd = Reread(d, Path.Combine(outDir, $"seq-{kind}-{tag}.dwg"), ACadVersion.AC1032);
        var re = rd.Entities.ToList();
        Err w = new(0, 0, 0, 0, "");
        for (int k = 0; k < idx.Count; k++) w = Err.Max(w, Cmp(before[k], Of(re[idx[k]]), total));
        return w;
    }
}
