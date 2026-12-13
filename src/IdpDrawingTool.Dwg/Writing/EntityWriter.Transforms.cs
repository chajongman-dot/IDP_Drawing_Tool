using ACadSharp;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Dwg.Reading;
using Cad = ACadSharp.Entities;
using Tbl = ACadSharp.Tables;
using Xy = CSMath.XY;
using Xyz = CSMath.XYZ;

namespace IdpDrawingTool.Dwg.Writing;

/// <summary>
/// 해치·치수의 회전·이동 반영(architecture 5.4.1 표). <c>ApplyTransform</c>·<c>ApplyRotation</c>·<c>UpdateBlock()</c>은 쓰지 않는다:
/// ACadSharp 가 각도 속성에 회전각을 반대 부호로 더하고(SP-7) 치수 도형을 엉뚱한 곳에 다시 만들기 때문이다.
/// 예외 2곳(둘 다 *D 도형을 되돌릴 처음 상태가 없을 때): (1) <c>UpdateDimension</c>에서 기존 치수에 *D 블록이 아예 없을 때,
/// (2) 반영기(<c>ChangeApplier</c>)가 새 치수를 <c>Add</c>한 직후 블록 레코드를 만들 때(이어서 <see cref="FinishDimensionBlock"/>이 도형을 덮어쓴다).
/// 처음 상태(<see cref="WriteContext.Originals"/>)에 Core 가 계산한 강체 변환을 적용해 <b>같은 결과를 몇 번 써도 같게</b> 한다.
/// </summary>
internal static partial class EntityWriter
{
    /// <summary>
    /// 강체 변환 <c>p → To + R(p − From)</c>. 기준점 쌍(처음 상태의 점과 Core 가 돌려준 점)에서 시작하므로 좌표가 1e9여도
    /// 큰 수끼리의 뺄셈이 먼저 일어나 오차가 한 번의 반올림으로 줄어든다(SP-7: 점 쌍에서 각도를 복원하는 방식은 0.44 오차).
    /// 회전각은 점에서 구하지 않고 Core 의 누적 회전각(정확한 cos·sin)을 쓴다.
    /// </summary>
    private readonly record struct Rigid(double FromX, double FromY, double ToX, double ToY, double Cos, double Sin, double Theta)
    {
        public Xy P(double x, double y)
        {
            var dx = x - FromX;
            var dy = y - FromY;
            return new Xy(ToX + (Cos * dx) - (Sin * dy), ToY + (Sin * dx) + (Cos * dy));
        }

        public Xy V(double x, double y) => new((Cos * x) - (Sin * y), (Sin * x) + (Cos * y));

        public Xyz P(Xyz p)
        {
            var q = P(p.X, p.Y);
            return new Xyz(q.X, q.Y, p.Z);
        }

        public Xyz V(Xyz v)
        {
            var q = V(v.X, v.Y);
            return new Xyz(q.X, q.Y, v.Z);
        }

        public double Angle(double angle) => Theta == 0 ? angle : RotationMath.NormalizeAngle(angle + Theta);
    }

    // ---------------------------------------------------------------- 해치

    private static void UpdateHatch(HatchEntity h, Cad.Hatch hatch, WriteContext ctx, ulong key)
    {
        if (h.Rotation == 0 && !ctx.Originals.ContainsKey(key))
        {
            // 한 번도 돌지 않은 해치는 기존 평행이동 경로(복사 해치 포함 AC-90·91 시험이 이 경로를 쓴다).
            TranslateToMatch(hatch, ModelMapper.HatchLoops(hatch), h.BoundaryLoops);
            return;
        }

        var original = ctx.GetOrCapture(key, () => new HatchOriginal((Cad.Hatch)hatch.Clone()));
        PlaceHatch(hatch, original.Copy, h);
        // 연관 해치만 돌면(경계 객체는 선택에 없음) 돌지 않은 경계를 가리키게 되므로 연관을 끊는다 [가정, architecture 5.4.1].
        if (h.Rotation != 0 && hatch.IsAssociative
            && !hatch.Paths.All(p => p.Entities.All(e => ctx.PendingRealHandles.Contains(e.Handle))))
        {
            BreakAssociation(hatch);
        }
    }

    private static void BreakAssociation(Cad.Hatch hatch)
    {
        hatch.IsAssociative = false;
        foreach (var path in hatch.Paths)
        {
            path.Entities.Clear();
        }
    }

    /// <summary>
    /// <paramref name="dst"/>(보통 <paramref name="src"/>의 같은 모양 복제본)를 <paramref name="src"/>에 Core 변환을 적용한 모양으로 쓴다.
    /// 경계 에지·무늬 선·<c>PatternAngle</c>·시드점. <c>PatternAngle</c> 세터는 무늬 선도 함께 돌리므로 세터를 먼저 부르고 무늬 선을 덮어쓴다(SP-7).
    /// </summary>
    private static void PlaceHatch(Cad.Hatch dst, Cad.Hatch src, HatchEntity h)
    {
        var loops = ModelMapper.HatchLoops(src);
        if (loops.Count == 0 || loops[0].Count == 0 || h.BoundaryLoops.Count == 0 || h.BoundaryLoops[0].Count == 0)
        {
            return;
        }

        var from = loops[0][0];
        var to = h.BoundaryLoops[0][0];
        var (cos, sin) = RotationMath.CosSin(h.Rotation);
        var r = new Rigid(from.X, from.Y, to.X, to.Y, cos, sin, h.Rotation);

        for (var i = 0; i < src.Paths.Count && i < dst.Paths.Count; i++)
        {
            var sedges = src.Paths[i].Edges;
            var dedges = dst.Paths[i].Edges;
            for (var j = 0; j < sedges.Count && j < dedges.Count; j++)
            {
                PlaceHatchEdge(dedges[j], sedges[j], r);
            }
        }

        var lines = src.Pattern.Lines.Select(pl => (pl.Angle, pl.BasePoint, pl.Offset)).ToList();
        dst.PatternAngle = r.Angle(src.PatternAngle);
        for (var i = 0; i < lines.Count && i < dst.Pattern.Lines.Count; i++)
        {
            var line = dst.Pattern.Lines[i];
            line.Angle = r.Angle(lines[i].Angle);
            line.BasePoint = r.P(lines[i].BasePoint.X, lines[i].BasePoint.Y);
            line.Offset = r.V(lines[i].Offset.X, lines[i].Offset.Y);
        }

        for (var i = 0; i < src.SeedPoints.Count && i < dst.SeedPoints.Count; i++)
        {
            dst.SeedPoints[i] = r.P(src.SeedPoints[i].X, src.SeedPoints[i].Y);
        }
    }

    private static void PlaceHatchEdge(Cad.Hatch.BoundaryPath.Edge dst, Cad.Hatch.BoundaryPath.Edge src, Rigid r)
    {
        switch (src)
        {
            case Cad.Hatch.BoundaryPath.Polyline sp when dst is Cad.Hatch.BoundaryPath.Polyline dp:
                for (var k = 0; k < sp.Vertices.Count && k < dp.Vertices.Count; k++)
                {
                    var q = r.P(sp.Vertices[k].X, sp.Vertices[k].Y);
                    dp.Vertices[k] = new Xyz(q.X, q.Y, sp.Vertices[k].Z); // Z = bulge 는 그대로
                }

                break;
            case Cad.Hatch.BoundaryPath.Line sl when dst is Cad.Hatch.BoundaryPath.Line dl:
                dl.Start = r.P(sl.Start.X, sl.Start.Y);
                dl.End = r.P(sl.End.X, sl.End.Y);
                break;
            case Cad.Hatch.BoundaryPath.Arc sa when dst is Cad.Hatch.BoundaryPath.Arc da:
                da.Center = r.P(sa.Center.X, sa.Center.Y);
                da.StartAngle = r.Angle(sa.StartAngle);
                da.EndAngle = r.Angle(sa.EndAngle);
                break;
            case Cad.Hatch.BoundaryPath.Ellipse se when dst is Cad.Hatch.BoundaryPath.Ellipse de:
                de.Center = r.P(se.Center.X, se.Center.Y);
                de.MajorAxisEndPoint = r.V(se.MajorAxisEndPoint.X, se.MajorAxisEndPoint.Y);
                break;
            case Cad.Hatch.BoundaryPath.Spline ss when dst is Cad.Hatch.BoundaryPath.Spline ds:
                for (var k = 0; k < ss.ControlPoints.Count && k < ds.ControlPoints.Count; k++)
                {
                    var q = r.P(ss.ControlPoints[k].X, ss.ControlPoints[k].Y);
                    ds.ControlPoints[k] = new Xyz(q.X, q.Y, ss.ControlPoints[k].Z);
                }

                for (var k = 0; k < ss.FitPoints.Count && k < ds.FitPoints.Count; k++)
                {
                    ds.FitPoints[k] = r.P(ss.FitPoints[k].X, ss.FitPoints[k].Y);
                }

                break;
            default:
                break;
        }
    }

    // ---------------------------------------------------------------- 치수

    /// <summary>
    /// 치수 이동·회전·복사 반영. 정의점을 Core 값으로 쓰고 <c>*D</c> 내부 도형은 처음 상태에 같은 강체 변환을 적용한다.
    /// 반지름 치수의 *D 가 엉뚱한 곳에 다시 만들어지고 각도 치수의 *D 가 따라오지 않던 기존 결함(SP-7)을 고친다.
    /// </summary>
    private static void UpdateDimension(CadDocument doc, DimensionEntity d, Cad.Dimension dim, WriteContext ctx, ulong key, bool styleChanged)
    {
        if (d.DefinitionPoints.Count == 0)
        {
            return;
        }

        var original = ctx.GetOrCapture(key, () => DimensionOriginal.Capture(dim));
        var rigid = DimensionRigid(d, original.Copy);
        WriteDimensionPoints(dim, original.Copy, d, rigid);
        if (dim.Block is null)
        {
            dim.UpdateBlock();
            return;
        }

        var live = dim.Block.Entities.ToList();
        if (live.Count == original.Shapes.Count)
        {
            for (var i = 0; i < live.Count; i++)
            {
                PlaceShape(live[i], original.Shapes[i], rigid);
            }
        }

        if (styleChanged)
        {
            SetShapesByBlock(doc, dim.Block);
        }
    }

    private static Rigid DimensionRigid(DimensionEntity d, Cad.Dimension original)
    {
        var (cos, sin) = RotationMath.CosSin(d.BlockRotation);
        var to = d.DefinitionPoints[0];
        return new Rigid(original.DefinitionPoint.X, original.DefinitionPoint.Y, to.X, to.Y, cos, sin, d.BlockRotation);
    }

    private static void WriteDimensionPoints(Cad.Dimension dim, Cad.Dimension original, DimensionEntity d, Rigid r)
    {
        Xyz Pick(int index, Xyz source) =>
            index < d.DefinitionPoints.Count ? Z(d.DefinitionPoints[index], source.Z) : r.P(source);

        dim.DefinitionPoint = Pick(0, original.DefinitionPoint);
        dim.TextMiddlePoint = Pick(1, original.TextMiddlePoint);
        switch (dim)
        {
            case Cad.DimensionLinear dl when original is Cad.DimensionLinear ol:
                dl.FirstPoint = Pick(2, ol.FirstPoint);
                dl.SecondPoint = Pick(3, ol.SecondPoint);
                dl.Rotation = r.Angle(ol.Rotation);
                break;
            case Cad.DimensionAligned da when original is Cad.DimensionAligned oa:
                da.FirstPoint = Pick(2, oa.FirstPoint);
                da.SecondPoint = Pick(3, oa.SecondPoint);
                break;
            case Cad.DimensionRadius dr when original is Cad.DimensionRadius orad:
                dr.AngleVertex = r.P(orad.AngleVertex);
                break;
            case Cad.DimensionDiameter dd when original is Cad.DimensionDiameter odia:
                dd.AngleVertex = r.P(odia.AngleVertex);
                break;
            case Cad.DimensionAngular2Line a2 when original is Cad.DimensionAngular2Line o2:
                a2.FirstPoint = Pick(2, o2.FirstPoint);
                a2.SecondPoint = Pick(3, o2.SecondPoint);
                a2.AngleVertex = Pick(4, o2.AngleVertex);
                a2.DimensionArc = r.P(o2.DimensionArc);
                break;
            case Cad.DimensionAngular3Pt a3 when original is Cad.DimensionAngular3Pt o3:
                a3.FirstPoint = Pick(2, o3.FirstPoint);
                a3.SecondPoint = Pick(3, o3.SecondPoint);
                a3.AngleVertex = Pick(4, o3.AngleVertex);
                break;
            case Cad.DimensionOrdinate dor when original is Cad.DimensionOrdinate oor:
                dor.FeatureLocation = r.P(oor.FeatureLocation);
                dor.LeaderEndpoint = r.P(oor.LeaderEndpoint);
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// 치수 복사: <c>Clone()</c> → <c>Block = null</c> → 정의점 쓰기. 이어서 <c>Add</c> → <c>UpdateBlock()</c>(블록 레코드만 만든다)
    /// → <see cref="FinishDimensionBlock"/>이 *D 도형을 원본 도형의 강체 변환으로 채운다(호출은 반영기, SP-1·SP-6).
    /// </summary>
    private static Cad.Dimension CloneDimension(CadDocument doc, DimensionEntity d, Cad.Dimension? explicitSource, WriteContext ctx, out DimensionOriginal original)
    {
        var source = explicitSource ?? doc.Entities.OfType<Cad.Dimension>()
            .FirstOrDefault(x => x.Block is not null && string.Equals(x.Block.Name, d.BlockName, StringComparison.OrdinalIgnoreCase));
        if (source is null || d.DefinitionPoints.Count == 0)
        {
            throw new ApplyException(ErrorCode.InvalidTarget, "source dimension not found");
        }

        original = ctx.GetOrCapture(source.Handle, () => DimensionOriginal.Capture(source));
        var clone = (Cad.Dimension)source.Clone();
        clone.Block = null!;
        WriteDimensionPoints(clone, original.Copy, d, DimensionRigid(d, original.Copy));
        return clone;
    }

    /// <summary>
    /// 복사한 치수의 새 *D 블록을 원본 *D 도형을 강체 변환한 도형으로 채운다. <c>UpdateBlock()</c>이 만든 도형은 버린다.
    /// 치수 자신의 색·선종류가 기본이 아니면 도형을 ByBlock 으로 맞춘다(architecture 5.4.1 치수의 색·선종류).
    /// </summary>
    internal static void FinishDimensionBlock(CadDocument doc, Cad.Dimension dim, Created item)
    {
        if (item.DimensionSource is not { Shapes.Count: > 0 } original || item.Core is not DimensionEntity d)
        {
            return;
        }

        // 각도 치수는 UpdateBlock()이 블록을 만들지 않는다(SP-7). 새 익명 블록 레코드를 직접 만든다.
        var block = dim.Block;
        if (block is null)
        {
            var next = doc.BlockRecords
                .Select(b => b.Name)
                .Where(n => n.StartsWith("*D", StringComparison.OrdinalIgnoreCase) && long.TryParse(n.AsSpan(2), out _))
                .Select(n => long.Parse(n.AsSpan(2), System.Globalization.CultureInfo.InvariantCulture))
                .DefaultIfEmpty(0)
                .Max() + 1;
            block = new Tbl.BlockRecord("*D" + next.ToString(System.Globalization.CultureInfo.InvariantCulture));
            doc.BlockRecords.Add(block);
            dim.Block = block;
        }

        var rigid = DimensionRigid(d, original.Copy);
        foreach (var old in block.Entities.ToList())
        {
            block.Entities.Remove(old);
        }

        foreach (var shape in original.Shapes)
        {
            var copy = (Cad.Entity)shape.Clone();
            PlaceShape(copy, shape, rigid);
            block.Entities.Add(copy);
        }

        if (d.Color.Kind != ColorKind.ByLayer || !string.Equals(d.Linetype, "ByLayer", StringComparison.OrdinalIgnoreCase))
        {
            SetShapesByBlock(doc, block);
        }
    }

    /// <summary>치수 *D 내부 도형 중 화살촉·문자·점은 BYLAYER 라 치수 객체의 색·선종류를 따르지 않는다. 모두 ByBlock 으로(SP-9).</summary>
    private static void SetShapesByBlock(CadDocument doc, Tbl.BlockRecord block)
    {
        doc.LineTypes.TryGetValue("ByBlock", out var byBlock);
        foreach (var e in block.Entities)
        {
            if (!e.Color.IsByBlock)
            {
                e.Color = Color.ByBlock;
            }

            if (byBlock is not null && !ReferenceEquals(e.LineType, byBlock))
            {
                e.LineType = byBlock;
            }
        }
    }

    /// <summary>*D 내부 도형 하나: <paramref name="src"/>(처음 상태)에 변환을 적용해 <paramref name="dst"/>에 쓴다. 색·선종류·레이어는 건드리지 않는다.</summary>
    private static void PlaceShape(Cad.Entity dst, Cad.Entity src, Rigid r)
    {
        switch (src)
        {
            case Cad.Line s when dst is Cad.Line d:
                d.StartPoint = r.P(s.StartPoint);
                d.EndPoint = r.P(s.EndPoint);
                break;
            case Cad.Solid s when dst is Cad.Solid d:
                d.FirstCorner = r.P(s.FirstCorner);
                d.SecondCorner = r.P(s.SecondCorner);
                d.ThirdCorner = r.P(s.ThirdCorner);
                d.FourthCorner = r.P(s.FourthCorner);
                break;
            case Cad.MText s when dst is Cad.MText d:
                d.InsertPoint = r.P(s.InsertPoint);
                d.AlignmentPoint = r.V(s.AlignmentPoint); // MText.Rotation 은 읽기 전용: 방향 벡터를 돌린다
                break;
            case Cad.Point s when dst is Cad.Point d:
                d.Location = r.P(s.Location);
                break;
            case Cad.Arc s when dst is Cad.Arc d:
                d.Center = r.P(s.Center);
                d.StartAngle = r.Angle(s.StartAngle);
                d.EndAngle = r.Angle(s.EndAngle);
                break;
            case Cad.Circle s when dst is Cad.Circle d:
                d.Center = r.P(s.Center);
                break;
            case Cad.TextEntity s when dst is Cad.TextEntity d:
                d.InsertPoint = r.P(s.InsertPoint);
                d.AlignmentPoint = r.P(s.AlignmentPoint);
                d.Rotation = r.Angle(s.Rotation);
                break;
            case Cad.LwPolyline s when dst is Cad.LwPolyline d:
                for (var i = 0; i < s.Vertices.Count && i < d.Vertices.Count; i++)
                {
                    d.Vertices[i].Location = r.P(s.Vertices[i].Location.X, s.Vertices[i].Location.Y);
                }

                break;
            default:
                break;
        }
    }
}
