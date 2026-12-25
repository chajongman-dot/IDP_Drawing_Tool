using ACadSharp;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using Cad = ACadSharp.Entities;
using Tbl = ACadSharp.Tables;
using Xyz = CSMath.XYZ;

namespace IdpDrawingTool.Dwg.Reading;

internal sealed record MappedDocument(
    DrawingModel Model,
    IReadOnlyDictionary<string, int> Skipped,
    IReadOnlyList<string> ExternalReferences,
    int UnreadInfoCount,
    IReadOnlyList<string> Fonts);

/// <summary>ACadSharp 문서 → Core 도면 모델(architecture 5.2 어댑터 읽기 주의). ACadSharp 형식은 이 안에서만 쓴다.</summary>
internal static class ModelMapper
{
    private const int ArcSegments = 24;

    public static DwgVersion ToDwgVersion(ACadVersion version) =>
        DwgVersionExtensions.TryParseCode(version.ToString(), out var v) ? v : throw new NotSupportedException(version.ToString());

    public static ACadVersion ToAcadVersion(DwgVersion version) => Enum.Parse<ACadVersion>(version.Code());

    public static MappedDocument Map(CadDocument document, DwgVersion version, IProgress<ProgressInfo>? progress, CancellationToken ct)
    {
        var skipped = new Dictionary<string, int>(StringComparer.Ordinal);
        var unread = 0;
        var xrefs = new List<string>();
        var header = document.Header;
        var drawingHeader = new DrawingHeader(
            version,
            new DrawingUnits(header.LinearUnitFormat.ToString(), header.LinearUnitPrecision, header.AngularUnit.ToString()),
            header.CurrentLayerName ?? "0",
            new Handle(header.HandleSeed),
            header.CodePage ?? string.Empty);

        var layers = document.Layers.Select(MapLayer).ToList();
        var styles = document.TextStyles.Select(MapStyle).ToList();
        var fonts = styles.SelectMany(s => new[] { s.FontFile, s.BigFontFile })
            .Where(f => !string.IsNullOrWhiteSpace(f)).Select(f => f!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var paperBlocks = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var layouts = new List<Layout>();
        foreach (var layout in document.Layouts)
        {
            ct.ThrowIfCancellationRequested();
            var block = layout.AssociatedBlock;
            if (block is null || ReferenceEquals(block, document.ModelSpace) || !paperBlocks.Add(block))
            {
                continue;
            }

            layouts.Add(new Layout(layout.Name, layout.TabOrder, new EntityCollection(MapEntities(block.Entities, skipped, ref unread, count: true, ct))));
        }

        var total = Math.Max(1, document.BlockRecords.Sum(b => b.Entities.Count));
        var done = 0;
        var blocks = new List<BlockDefinition>();
        foreach (var record in document.BlockRecords)
        {
            ct.ThrowIfCancellationRequested();
            if (ReferenceEquals(record, document.ModelSpace) || paperBlocks.Contains(record))
            {
                continue;
            }

            var name = record.Name;
            var isAnonymous = name.StartsWith('*');
            var xrefPath = record.BlockEntity?.XRefPath;
            var isXref = record.Flags.HasFlag(ACadSharp.Blocks.BlockTypeFlags.XRef) || !string.IsNullOrEmpty(xrefPath);
            if (isXref && !string.IsNullOrEmpty(xrefPath))
            {
                xrefs.Add(FileNameOnly(xrefPath));
            }

            var baseP = record.BlockEntity?.BasePoint ?? default;
            var entities = MapEntities(record.Entities, skipped, ref unread, count: !isAnonymous, ct);
            blocks.Add(new BlockDefinition(name, new Point2(baseP.X, baseP.Y), isAnonymous, isXref, isXref ? FileNameOnly(xrefPath) : null, new EntityCollection(entities), new Handle(record.Handle)));
            done += record.Entities.Count;
            progress?.Report(new ProgressInfo(ProgressStage.Convert, Math.Min(0.9, (double)done / total * 0.9)));
        }

        var modelSpace = MapEntities(document.ModelSpace.Entities, skipped, ref unread, count: true, ct);
        progress?.Report(new ProgressInfo(ProgressStage.Convert, 1.0));
        var model = new DrawingModel(drawingHeader, layers, modelSpace, blocks, layouts, styles)
        {
            CurrentTextStyleName = ReadCurrentTextStyleName(document, styles),
            PointStyle = ReadPointStyle(document),
            Linetypes = [.. document.LineTypes.Select(l => l.Name).Where(n => !IsBuiltInLinetype(n))],
        };
        return new MappedDocument(model, skipped, xrefs.Distinct(StringComparer.OrdinalIgnoreCase).ToList(), unread, fonts);
    }

    /// <summary>헤더의 PDMODE·PDSIZE(F-46). 읽기 실패·알 수 없는 값이면 십자 표식(<see cref="PointStyle.Fallback"/>).</summary>
    /// <summary>일정 폭 또는 정점의 시작·끝 폭 중 0이 아닌 것이 있는가(architecture 5.19.3).</summary>
    internal static bool HasWidth(Cad.LwPolyline lw) => lw.ConstantWidth != 0 || lw.Vertices.Any(v => v.StartWidth != 0 || v.EndWidth != 0);

    internal static bool HasWidth(Cad.Polyline2D p) => p.StartWidth != 0 || p.EndWidth != 0 || p.Vertices.Any(v => v.StartWidth != 0 || v.EndWidth != 0);

    private static PointStyle ReadPointStyle(CadDocument document)
    {
        try
        {
            return PointStyle.From(Convert.ToInt32(document.Header.PointDisplayMode, System.Globalization.CultureInfo.InvariantCulture), document.Header.PointDisplaySize);
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or NullReferenceException or ArgumentException or OverflowException or FormatException)
        {
            return PointStyle.Fallback;
        }
    }

    /// <summary>헤더의 현재 문자 스타일 이름(F-31, architecture 5.11.3). 읽기 실패·목록에 없는 이름이면 null. 앱은 이 값을 쓰지 않는다(읽기 전용).</summary>
    private static string? ReadCurrentTextStyleName(CadDocument document, List<TextStyle> styles)
    {
        try
        {
            var name = document.Header.CurrentTextStyleName;
            return !string.IsNullOrWhiteSpace(name) && styles.Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)) ? name : null;
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or NullReferenceException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>기본 세 가지(ByLayer·ByBlock·Continuous)는 <c>DrawingModel.Linetypes</c>에 넣지 않는다(architecture 5.4.1).</summary>
    private static bool IsBuiltInLinetype(string name) =>
        string.Equals(name, "ByLayer", StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, "ByBlock", StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, "Continuous", StringComparison.OrdinalIgnoreCase);

    /// <summary>블록 레코드 하나를 Core 블록 정의로(저장 뒤 새로 생긴 익명 치수 블록을 Core 에 알릴 때).</summary>
    internal static BlockDefinition MapBlock(Tbl.BlockRecord record)
    {
        var skipped = new Dictionary<string, int>(StringComparer.Ordinal);
        var unread = 0;
        var baseP = record.BlockEntity?.BasePoint ?? default;
        var entities = MapEntities(record.Entities, skipped, ref unread, count: false, CancellationToken.None);
        return new BlockDefinition(
            record.Name, new Point2(baseP.X, baseP.Y), record.Name.StartsWith('*'), false, null, new EntityCollection(entities), new Handle(record.Handle));
    }

    private static List<Entity> MapEntities(
        IEnumerable<Cad.Entity> source, Dictionary<string, int> skipped, ref int unread, bool count, CancellationToken ct)
    {
        var list = new List<Entity>();
        var n = 0;
        foreach (var e in source)
        {
            if ((++n & 0x3FF) == 0)
            {
                ct.ThrowIfCancellationRequested();
            }

            if (e is Cad.UnknownEntity)
            {
                unread++;
            }

            var mapped = MapEntity(e);
            if (mapped is null)
            {
                continue;
            }

            if (mapped is UnsupportedEntity u && count)
            {
                skipped[u.SourceTypeName] = skipped.GetValueOrDefault(u.SourceTypeName) + 1;
            }

            list.Add(mapped);
        }

        return list;
    }

    /// <summary>
    /// 한 엔티티 변환. 구체 형식부터 검사한다(<c>Arc</c>는 <c>Circle</c>의 하위 형식, 속성은 <c>TextEntity</c>의 하위 형식).
    /// 화면 객체가 아닌 VIEWPORT·ATTDEF는 null(집계 대상 아님).
    /// </summary>
    internal static Entity? MapEntity(Cad.Entity e)
    {
        var h = new Handle(e.Handle);
        var layer = e.Layer?.Name ?? "0";
        var color = ColorMap.ToCore(e.Color);
        var lt = e.LineType?.Name ?? "ByLayer";
        return e switch
        {
            Cad.Arc a => new ArcEntity(h, layer, color, lt, P(a.Center), a.Radius, a.StartAngle, a.EndAngle),
            Cad.Circle c => new CircleEntity(h, layer, color, lt, P(c.Center), c.Radius),
            Cad.Line l => new LineEntity(h, layer, color, lt, P(l.StartPoint), P(l.EndPoint)),
            Cad.LwPolyline lw => new PolylineEntity(
                h, layer, color, lt, lw.Vertices.Select(v => new PolylineVertex(new Point2(v.Location.X, v.Location.Y), v.Bulge)).ToArray(),
                lw.IsClosed, PolylineSource.LightWeight, lw.Elevation)
            { HasWidth = HasWidth(lw) },
            Cad.Polyline2D p2 => new PolylineEntity(
                h, layer, color, lt, p2.Vertices.Select(v => new PolylineVertex(new Point2(v.Location.X, v.Location.Y), v.Bulge)).ToArray(),
                p2.IsClosed, PolylineSource.Polyline2D, p2.Elevation)
            { HasWidth = HasWidth(p2) },
            Cad.Ellipse el => new EllipseEntity(
                h, layer, color, lt, P(el.Center), new Vector2(el.MajorAxisEndPoint.X, el.MajorAxisEndPoint.Y), el.RadiusRatio,
                el.StartParameter, el.EndParameter),
            Cad.Spline sp => MapSpline(sp, h, layer, color, lt),
            Cad.AttributeBase => null,
            Cad.TextEntity t => MapText(t, h, layer, color, lt),
            Cad.MText m => new MTextEntity(
                h, layer, color, lt, m.Value ?? string.Empty, P(m.InsertPoint), m.Height, m.RectangleWidth, m.Rotation,
                (int)m.AttachmentPoint, m.Style?.Name ?? "Standard"),
            Cad.Insert ins => MapInsert(ins, h, layer, color, lt),
            Cad.Hatch hatch => new HatchEntity(
                h, layer, color, lt, hatch.Pattern?.Name ?? string.Empty, hatch.IsSolid, HatchLoops(hatch)),
            Cad.Dimension d => MapDimension(d, h, layer, color, lt),
            Cad.Point pt => IsSane(pt.Location)
                ? new PointEntity(h, layer, color, lt, P(pt.Location))
                : new UnsupportedEntity(h, layer, color, lt, "POINT", null),
            Cad.Solid so => MapSolid(so, h, layer, color, lt),
            Cad.Viewport => null,
            _ => new UnsupportedEntity(h, layer, color, lt, DxfName(e), Bounds(e)),
        };
    }

    /// <summary>좌표가 유한하고 극단 값(1e15 초과)이 아닌가. 아니면 그리기·선택에서 멈추지 않도록 건너뛴다(AC-359).</summary>
    private static bool IsSane(Xyz p) =>
        double.IsFinite(p.X) && double.IsFinite(p.Y) && Math.Abs(p.X) <= 1e15 && Math.Abs(p.Y) <= 1e15;

    /// <summary>3번째·4번째 점이 같으면 삼각형(점 3개), 아니면 4개를 DXF 저장 순서대로 둔다.</summary>
    private static Entity MapSolid(Cad.Solid so, Handle h, string layer, CadColor color, string lt)
    {
        if (!IsSane(so.FirstCorner) || !IsSane(so.SecondCorner) || !IsSane(so.ThirdCorner) || !IsSane(so.FourthCorner))
        {
            return new UnsupportedEntity(h, layer, color, lt, "SOLID", null); // 비정상 좌표는 건너뛰고 "표시하지 못한 객체"로 센다(AC-359).
        }

        var pts = so.ThirdCorner.X == so.FourthCorner.X && so.ThirdCorner.Y == so.FourthCorner.Y
            ? new[] { P(so.FirstCorner), P(so.SecondCorner), P(so.ThirdCorner) }
            : [P(so.FirstCorner), P(so.SecondCorner), P(so.ThirdCorner), P(so.FourthCorner)];
        return new SolidEntity(h, layer, color, lt, pts);
    }

    internal static List<IReadOnlyList<Point2>> HatchLoops(Cad.Hatch hatch)
    {
        var loops = new List<IReadOnlyList<Point2>>();
        foreach (var path in hatch.Paths)
        {
            var pts = new List<Point2>();
            foreach (var edge in path.Edges)
            {
                switch (edge)
                {
                    case Cad.Hatch.BoundaryPath.Polyline pl:
                        pts.AddRange(pl.Vertices.Select(v => new Point2(v.X, v.Y)));
                        break;
                    case Cad.Hatch.BoundaryPath.Line l:
                        pts.Add(new Point2(l.Start.X, l.Start.Y));
                        pts.Add(new Point2(l.End.X, l.End.Y));
                        break;
                    case Cad.Hatch.BoundaryPath.Arc a:
                        SampleArc(pts, a);
                        break;
                    case Cad.Hatch.BoundaryPath.Ellipse el:
                        SampleEllipse(pts, el);
                        break;
                    case Cad.Hatch.BoundaryPath.Spline s:
                        pts.AddRange((s.FitPoints.Count > 0 ? s.FitPoints : s.ControlPoints.Select(c => new CSMath.XY(c.X, c.Y)).ToList())
                            .Select(p => new Point2(p.X, p.Y)));
                        break;
                    default:
                        break;
                }
            }

            if (pts.Count > 0)
            {
                loops.Add(pts);
            }
        }

        return loops;
    }

    private static void SampleArc(List<Point2> pts, Cad.Hatch.BoundaryPath.Arc a)
    {
        var s = a.StartAngle;
        var e = a.EndAngle;
        if (a.CounterClockWise)
        {
            while (e <= s)
            {
                e += Math.Tau;
            }
        }
        else
        {
            while (e >= s)
            {
                e -= Math.Tau;
            }
        }

        for (var i = 0; i <= ArcSegments; i++)
        {
            var ang = s + ((e - s) * i / ArcSegments);
            pts.Add(new Point2(a.Center.X + (a.Radius * Math.Cos(ang)), a.Center.Y + (a.Radius * Math.Sin(ang))));
        }
    }

    private static void SampleEllipse(List<Point2> pts, Cad.Hatch.BoundaryPath.Ellipse el)
    {
        var major = el.MajorAxisEndPoint;
        var a = Math.Sqrt((major.X * major.X) + (major.Y * major.Y));
        var rot = Math.Atan2(major.Y, major.X);
        var b = a * el.RadiusRatio;
        var s = el.StartAngle;
        var e = el.EndAngle;
        while (e <= s)
        {
            e += Math.Tau;
        }

        for (var i = 0; i <= ArcSegments; i++)
        {
            var t = s + ((e - s) * i / ArcSegments);
            var x = a * Math.Cos(t);
            var y = b * Math.Sin(t);
            pts.Add(new Point2(
                el.Center.X + (x * Math.Cos(rot)) - (y * Math.Sin(rot)),
                el.Center.Y + (x * Math.Sin(rot)) + (y * Math.Cos(rot))));
        }
    }

    private static SplineEntity MapSpline(Cad.Spline sp, Handle h, string layer, CadColor color, string lt) =>
        new(h, layer, color, lt, sp.Degree, sp.ControlPoints.Select(P).ToArray(), sp.Knots.ToArray(),
            sp.Weights.Count > 0 ? sp.Weights.ToArray() : null,
            sp.FitPoints.Count > 0 ? sp.FitPoints.Select(P).ToArray() : null, sp.IsClosed);

    private static TextEntity MapText(Cad.TextEntity t, Handle h, string layer, CadColor color, string lt)
    {
        var hAlign = (int)t.HorizontalAlignment;
        var vAlign = (int)t.VerticalAlignment;
        Point2? align = hAlign != 0 || vAlign != 0 ? P(t.AlignmentPoint) : null;
        return new TextEntity(
            h, layer, color, lt, t.Value ?? string.Empty, P(t.InsertPoint), t.Height, t.Rotation, t.WidthFactor, t.ObliqueAngle,
            t.Style?.Name ?? "Standard", hAlign, vAlign, align);
    }

    private static InsertEntity MapInsert(Cad.Insert ins, Handle h, string layer, CadColor color, string lt)
    {
        var attrs = new List<AttributeRef>();
        foreach (var a in ins.Attributes)
        {
            var shape = MapText(a, new Handle(a.Handle), a.Layer?.Name ?? layer, ColorMap.ToCore(a.Color), a.LineType?.Name ?? "ByLayer");
            attrs.Add(new AttributeRef(a.Tag ?? string.Empty, a.Value ?? string.Empty, shape));
        }

        return new InsertEntity(
            h, layer, color, lt, ins.Block?.Name ?? string.Empty, P(ins.InsertPoint), new Vector2(ins.XScale, ins.YScale), ins.Rotation, attrs);
    }

    private static DimensionEntity MapDimension(Cad.Dimension d, Handle h, string layer, CadColor color, string lt)
    {
        var pts = new List<Point2> { P(d.DefinitionPoint), P(d.TextMiddlePoint) };
        switch (d)
        {
            case Cad.DimensionAligned al:
                pts.Add(P(al.FirstPoint));
                pts.Add(P(al.SecondPoint));
                break;
            case Cad.DimensionAngular2Line a2:
                pts.Add(P(a2.FirstPoint));
                pts.Add(P(a2.SecondPoint));
                pts.Add(P(a2.AngleVertex));
                break;
            case Cad.DimensionAngular3Pt a3:
                pts.Add(P(a3.FirstPoint));
                pts.Add(P(a3.SecondPoint));
                pts.Add(P(a3.AngleVertex));
                break;
            default:
                break;
        }

        return new DimensionEntity(
            h, layer, color, lt, d.GetType().Name, pts, d.Measurement, string.IsNullOrEmpty(d.Text) ? null : d.Text,
            d.Block?.Name ?? string.Empty, Vector2.Zero);
    }

    private static Layer MapLayer(Tbl.Layer l) =>
        new(l.Name, ColorMap.ToCore(l.Color), l.LineType?.Name ?? "Continuous", l.IsOn,
            l.Flags.HasFlag(Tbl.LayerFlags.Frozen), l.Flags.HasFlag(Tbl.LayerFlags.Locked), new Handle(l.Handle));

    private static TextStyle MapStyle(Tbl.TextStyle s) =>
        new(s.Name, NullIfEmpty(s.Filename), NullIfEmpty(s.BigFontFilename), TrueTypeFamily(s), s.Width, s.ObliqueAngle);

    private static string? TrueTypeFamily(Tbl.TextStyle style)
    {
        try
        {
            foreach (var pair in style.ExtendedData)
            {
                foreach (var record in pair.Value.Records.OfType<ACadSharp.XData.ExtendedDataString>())
                {
                    if (!string.IsNullOrWhiteSpace(record.Value))
                    {
                        return record.Value;
                    }
                }
            }
        }
        catch (InvalidOperationException)
        {
            // 확장 데이터 읽기 실패는 글꼴 이름만 비우고 넘어간다.
        }

        return null;
    }

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;

    private static string FileNameOnly(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return string.Empty;
        }

        var i = path.LastIndexOfAny(['\\', '/']);
        return i >= 0 ? path[(i + 1)..] : path;
    }

    private static string DxfName(Cad.Entity e) =>
        e is Cad.UnknownEntity u && !string.IsNullOrEmpty(u.DxfClass?.DxfName) ? u.DxfClass.DxfName : e.ObjectName;

    private static Extents2? Bounds(Cad.Entity e)
    {
        try
        {
            var bb = e.GetBoundingBox();
            return new Extents2(new Point2(bb.Min.X, bb.Min.Y), new Point2(bb.Max.X, bb.Max.Y));
        }
        catch (Exception ex) when (ex is NotImplementedException or NotSupportedException or InvalidOperationException or NullReferenceException)
        {
            return null;
        }
    }

    private static Point2 P(Xyz p) => new(p.X, p.Y);
}
