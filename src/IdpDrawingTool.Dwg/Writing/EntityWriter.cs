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
/// Core 엔티티 상태 → ACadSharp 객체. 새로 만들기(<see cref="Create"/>)와 기존 객체 맞추기(<see cref="Update"/>) 두 가지.
/// 손대지 않은 객체에는 호출되지 않는다(변경분만 반영, architecture 3.3).
/// </summary>
internal static partial class EntityWriter
{
    private const double MatchTolerance = 1e-9;

    /// <param name="InheritedOriginal">
    /// 복사한 해치·스플라인이 물려받는 "회전 전 처음 상태"(<see cref="HatchOriginal"/>·<see cref="SplineOriginal"/>). 반영기가 새 실제 핸들 키로
    /// <see cref="WriteContext.Originals"/>에 등록한다. 등록하지 않으면 복사본을 저장한 뒤 다시 편집할 때 이미 돈 상태를 처음 상태로 잡아 회전이 두 번 적용된다(리뷰 r1 B1).
    /// </param>
    internal sealed record Created(Cad.Entity Entity, Entity Core, DimensionOriginal? DimensionSource = null, object? InheritedOriginal = null)
    {
        /// <summary>치수는 <c>Add</c> 뒤 <c>UpdateBlock()</c>을 불러야 *D 블록이 만들어진다(SP-1 5단계).</summary>
        public bool NeedsBlockUpdate => Entity is Cad.Dimension;
    }

    /// <summary>
    /// 새 객체 만들기. <paramref name="source"/>가 있으면(복사한 객체의 원본, <c>EditSession.CopySources</c>) 원본을
    /// <c>Clone()</c>해 선종류 축척·두께 같은 Core 모델에 없는 속성을 유지하고 Core 상태로 맞춘다.
    /// </summary>
    public static Created Create(CadDocument doc, Entity core, WriteContext ctx, Cad.Entity? source = null, bool isNewText = false)
    {
        DimensionOriginal? dimensionSource = null;
        Cad.Entity entity;
        if (source is not null && TryClone(doc, core, source, ctx) is { } cloned)
        {
            entity = cloned;
        }
        else if (core is DimensionEntity dimCore)
        {
            var dim = CloneDimension(doc, dimCore, source as Cad.Dimension, ctx, out dimensionSource);
            entity = dim;
        }
        else
        {
            entity = CreateNew(doc, core, source, ctx, isNewText);
        }

        ApplyCommon(doc, entity, core);
        object? inherited = null;
        if (source is not null && core is HatchEntity or SplineEntity)
        {
            ctx.Originals.TryGetValue(source.Handle, out inherited);
        }

        return new Created(entity, core, dimensionSource, inherited);
    }

    /// <summary>새로 만든 객체에 원본의 높이(Z)·선종류 축척·선 굵기만 옮긴다(간격띄우기, 원에서 자른 호. AC-467).</summary>
    public static void Inherit(Cad.Entity entity, Cad.Entity original)
    {
        entity.LineTypeScale = original.LineTypeScale;
        entity.LineWeight = original.LineWeight;
        double? z = original switch
        {
            Cad.Line l => l.StartPoint.Z,
            Cad.Circle c => c.Center.Z,
            Cad.LwPolyline lw => lw.Elevation,
            Cad.Polyline2D p => p.Elevation,
            _ => null,
        };
        if (z is not { } height)
        {
            return;
        }

        switch (entity)
        {
            case Cad.Line line:
                line.StartPoint = new Xyz(line.StartPoint.X, line.StartPoint.Y, height);
                line.EndPoint = new Xyz(line.EndPoint.X, line.EndPoint.Y, height);
                break;
            case Cad.Circle circle:
                circle.Center = new Xyz(circle.Center.X, circle.Center.Y, height);
                break;
            case Cad.LwPolyline polyline:
                polyline.Elevation = height;
                break;
            case Cad.Polyline2D polyline2D:
                polyline2D.Elevation = height;
                break;
            default:
                break;
        }
    }

    private static Cad.Entity? TryClone(CadDocument doc, Entity core, Cad.Entity source, WriteContext ctx)
    {
        if (core.Kind is EntityKind.Hatch or EntityKind.Dimension or EntityKind.Unsupported
            || ModelMapper.MapEntity(source) is not { } mapped || mapped.Kind != core.Kind)
        {
            return null;
        }

        var clone = (Cad.Entity)source.Clone();
        UpdateCore(doc, clone, core, ctx, source.Handle);
        return clone;
    }

    private static Cad.Entity CreateNew(CadDocument doc, Entity core, Cad.Entity? source, WriteContext ctx, bool isNewText = false)
    {
        return core switch
        {
            LineEntity l => new Cad.Line { StartPoint = Z(l.Start), EndPoint = Z(l.End) },
            ArcEntity a => new Cad.Arc { Center = Z(a.Center), Radius = a.Radius, StartAngle = a.StartAngle, EndAngle = a.EndAngle },
            CircleEntity c => new Cad.Circle { Center = Z(c.Center), Radius = c.Radius },
            PolylineEntity p => CreatePolyline(p),
            EllipseEntity el => new Cad.Ellipse
            {
                Center = Z(el.Center),
                MajorAxisEndPoint = new Xyz(el.MajorAxis.X, el.MajorAxis.Y, 0),
                RadiusRatio = el.RatioMinor,
                StartParameter = el.StartParam,
                EndParameter = el.EndParam,
            },
            SplineEntity sp => CreateSpline(sp),
            TextEntity t => CreateText(doc, t, strictStyle: isNewText),
            MTextEntity m => new Cad.MText
            {
                Value = m.RawText,
                InsertPoint = Z(m.Insert),
                Height = m.Height,
                RectangleWidth = m.RefWidth,
                AlignmentPoint = new Xyz(Math.Cos(m.Rotation), Math.Sin(m.Rotation), 0),
                AttachmentPoint = (Cad.AttachmentPointType)m.Attachment,
                Style = StyleOrDefault(doc, m.Style),
            },
            InsertEntity ins => CreateInsert(doc, ins, ctx),
            HatchEntity h => CreateHatch(doc, h, source as Cad.Hatch, ctx),
            PointEntity pt => new Cad.Point { Location = Z(pt.Position) },
            SolidEntity so => ApplySolid(new Cad.Solid(), so),
            _ => throw new ApplyException(ErrorCode.InvalidTarget, $"cannot create {core.Kind}"),
        };
    }

    public static void Update(CadDocument doc, Cad.Entity target, Entity core, WriteContext ctx) =>
        UpdateCore(doc, target, core, ctx, target.Handle);

    /// <param name="snapshotKey">회전·치수 블록의 원래 상태를 찾는 키(복사본이면 원본 객체의 핸들).</param>
    private static void UpdateCore(CadDocument doc, Cad.Entity target, Entity core, WriteContext ctx, ulong snapshotKey)
    {
        var styleChanged = ApplyCommon(doc, target, core);
        switch (core)
        {
            case LineEntity l when target is Cad.Line line:
                line.StartPoint = Z(l.Start, line.StartPoint.Z);
                line.EndPoint = Z(l.End, line.EndPoint.Z);
                break;
            case ArcEntity a when target is Cad.Arc arc:
                arc.Center = Z(a.Center, arc.Center.Z);
                if (!SameAngle(arc.StartAngle, a.StartAngle))
                {
                    arc.StartAngle = a.StartAngle;
                }

                if (!SameAngle(arc.EndAngle, a.EndAngle))
                {
                    arc.EndAngle = a.EndAngle;
                }

                break;
            case CircleEntity c when target is Cad.Circle circle and not Cad.Arc:
                circle.Center = Z(c.Center, circle.Center.Z);
                break;
            case PolylineEntity p:
                UpdatePolyline(p, target);
                break;
            case EllipseEntity el when target is Cad.Ellipse ellipse:
                ellipse.Center = Z(el.Center, ellipse.Center.Z);
                if (Math.Abs(ellipse.MajorAxisEndPoint.X - el.MajorAxis.X) > 0 || Math.Abs(ellipse.MajorAxisEndPoint.Y - el.MajorAxis.Y) > 0)
                {
                    ellipse.MajorAxisEndPoint = new Xyz(el.MajorAxis.X, el.MajorAxis.Y, ellipse.MajorAxisEndPoint.Z);
                }

                break;
            case SplineEntity sp when target is Cad.Spline spline:
                UpdateSpline(sp, spline, ctx, snapshotKey);
                break;
            case TextEntity t when target is Cad.TextEntity text:
                text.Value = t.Text;
                text.InsertPoint = Z(t.Insert, text.InsertPoint.Z);
                if (Math.Abs(text.Height - t.Height) > 1e-12)
                {
                    text.Height = t.Height; // 문자 수정 모드(F-31)가 높이·스타일도 바꾼다.
                }

                if (!string.Equals(text.Style?.Name, t.Style, StringComparison.OrdinalIgnoreCase) && doc.TextStyles.TryGetValue(t.Style, out var style))
                {
                    text.Style = style; // 도면에 없는 이름이면 그대로 둔다(수정 명령이 이미 TextStyleNotFound로 거절한다).
                }

                if (t.AlignPoint is { } ap)
                {
                    text.AlignmentPoint = Z(ap, text.AlignmentPoint.Z);
                }

                if (!SameAngle(text.Rotation, t.Rotation))
                {
                    text.Rotation = t.Rotation;
                }

                break;
            case MTextEntity m when target is Cad.MText mtext:
                mtext.Value = m.RawText;
                mtext.InsertPoint = Z(m.Insert, mtext.InsertPoint.Z);
                RotateMTextTo(mtext, m.Rotation);
                break;
            case InsertEntity ins when target is Cad.Insert insert:
                UpdateInsert(ins, insert);
                break;
            case PointEntity pt when target is Cad.Point point:
                point.Location = Z(pt.Position, point.Location.Z);
                break;
            case SolidEntity so when target is Cad.Solid solid:
                ApplySolid(solid, so);
                break;
            case HatchEntity h when target is Cad.Hatch hatch:
                UpdateHatch(h, hatch, ctx, snapshotKey);
                break;
            case DimensionEntity d when target is Cad.Dimension dim:
                UpdateDimension(doc, d, dim, ctx, snapshotKey, styleChanged);
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// 레이어와 색·선종류를 Core 값에 맞춘다(새 객체·기존 객체 모두). 색이 같으면 건드리지 않는다.
    /// 선종류는 <b>항상 <c>doc.LineTypes.TryGetValue</c>가 준 문서 소유 객체</b>만 대입한다. 새 <c>LineType</c>을 만들지 않는다
    /// (ACadSharp가 빈 정의를 조용히 등록함, architecture 5.4.1 SP-9). 없으면 <see cref="ApplyException"/>.
    /// </summary>
    /// <returns>색 또는 선종류 값이 바뀌었는가.</returns>
    private static bool ApplyCommon(CadDocument doc, Cad.Entity entity, Entity core)
    {
        if (doc.Layers.TryGetValue(core.Layer, out var layer) && !ReferenceEquals(entity.Layer, layer))
        {
            entity.Layer = layer;
        }

        var changed = false;
        if (ColorMap.ToCore(entity.Color) != core.Color)
        {
            entity.Color = ColorMap.ToAcad(core.Color);
            entity.BookColor = null;
            changed = true;
        }

        if (!doc.LineTypes.TryGetValue(core.Linetype, out var lt))
        {
            throw new ApplyException(ErrorCode.SaveFailed, "linetype not defined in drawing");
        }

        if (!string.Equals(entity.LineType?.Name, lt.Name, StringComparison.OrdinalIgnoreCase))
        {
            changed = true;
        }

        if (!ReferenceEquals(entity.LineType, lt))
        {
            entity.LineType = lt;
        }

        return changed;
    }

    /// <summary>솔리드 꼭짓점을 맞춘다(기존 Z는 유지, 3점이면 4번째 = 3번째). 두께·법선은 건드리지 않는다.</summary>
    private static Cad.Solid ApplySolid(Cad.Solid solid, SolidEntity so)
    {
        var v = so.Vertices;
        solid.FirstCorner = Z(v[0], solid.FirstCorner.Z);
        solid.SecondCorner = Z(v[1], solid.SecondCorner.Z);
        solid.ThirdCorner = Z(v[2], solid.ThirdCorner.Z);
        solid.FourthCorner = v.Count >= 4 ? Z(v[3], solid.FourthCorner.Z) : Z(v[2], solid.FourthCorner.Z);
        return solid;
    }

    private static bool SameAngle(double a, double b) => Math.Abs(Math.IEEERemainder(a - b, 2 * Math.PI)) <= 1e-12;

    /// <summary>MTEXT 방향 벡터(<c>AlignmentPoint</c>)를 돌려 <paramref name="target"/> 각도로 만든다(<c>Rotation</c>은 읽기 전용). 같으면 그대로.</summary>
    private static void RotateMTextTo(Cad.MText mtext, double target)
    {
        var v = mtext.AlignmentPoint;
        var length = Math.Sqrt((v.X * v.X) + (v.Y * v.Y));
        if (length < 1e-12)
        {
            if (SameAngle(0, target))
            {
                return;
            }

            var (c0, s0) = RotationMath.CosSin(target);
            mtext.AlignmentPoint = new Xyz(c0, s0, v.Z);
            return;
        }

        var delta = Math.IEEERemainder(target - Math.Atan2(v.Y, v.X), 2 * Math.PI);
        if (Math.Abs(delta) <= 1e-12)
        {
            return;
        }

        var (cos, sin) = RotationMath.CosSin(delta);
        var r = RotationMath.RotateVector(new Vector2(v.X, v.Y), cos, sin);
        mtext.AlignmentPoint = new Xyz(r.X, r.Y, v.Z);
    }

    private static Cad.Entity CreatePolyline(PolylineEntity p)
    {
        if (p.Source == PolylineSource.LightWeight)
        {
            var lw = new Cad.LwPolyline { IsClosed = p.IsClosed, Elevation = p.Elevation };
            foreach (var v in p.Vertices)
            {
                lw.Vertices.Add(new Cad.LwPolyline.Vertex(new Xy(v.Point.X, v.Point.Y)) { Bulge = v.Bulge });
            }

            return lw;
        }

        var pl = new Cad.Polyline2D { IsClosed = p.IsClosed };
        foreach (var v in p.Vertices)
        {
            pl.Vertices.Add(new Cad.Vertex2D(new Xyz(v.Point.X, v.Point.Y, p.Elevation)) { Bulge = v.Bulge });
        }

        return pl;
    }

    private static Cad.Spline CreateSpline(SplineEntity sp)
    {
        var s = new Cad.Spline { Degree = sp.Degree, IsClosed = sp.IsClosed };
        s.ControlPoints.AddRange(sp.ControlPoints.Select(p => Z(p)));
        s.Knots.AddRange(sp.Knots);
        if (sp.Weights is { Count: > 0 })
        {
            s.Weights.AddRange(sp.Weights);
        }

        if (sp.FitPoints is { Count: > 0 })
        {
            s.FitPoints.AddRange(sp.FitPoints.Select(p => Z(p)));
        }

        return s;
    }

    /// <param name="strictStyle">
    /// 이 앱이 새로 추가한 문자(F-31, 복사본·복사본의 복사본은 해당 없음)는 스타일 이름이 도면에 없으면 조용히 Standard로 바꾸지 않고 저장을 거절한다(architecture 5.11.4 방어선).
    /// </param>
    private static Cad.TextEntity CreateText(CadDocument doc, TextEntity t, bool strictStyle = false)
    {
        if (strictStyle && !doc.TextStyles.Contains(t.Style))
        {
            throw new ApplyException(ErrorCode.InvalidTarget, "text style not found");
        }

        var text = new Cad.TextEntity
        {
            Value = t.Text,
            InsertPoint = Z(t.Insert),
            Height = t.Height,
            Rotation = t.Rotation,
            WidthFactor = t.WidthFactor,
            ObliqueAngle = t.Oblique,
            Style = StyleOrDefault(doc, t.Style),
            HorizontalAlignment = (Cad.TextHorizontalAlignment)t.HAlign,
            VerticalAlignment = (Cad.TextVerticalAlignmentType)t.VAlign,
        };
        if (t.AlignPoint is { } ap)
        {
            text.AlignmentPoint = Z(ap);
        }

        return text;
    }

    private static Cad.Insert CreateInsert(CadDocument doc, InsertEntity ins, WriteContext ctx)
    {
        if (!ctx.NewBlocks.TryGetValue(ins.BlockName, out var block) && !doc.BlockRecords.TryGetValue(ins.BlockName, out block))
        {
            throw new ApplyException(ErrorCode.InvalidTarget, "block definition not found");
        }

        var insert = new Cad.Insert(block)
        {
            InsertPoint = Z(ins.Insert),
            XScale = ins.Scale.X,
            YScale = ins.Scale.Y,
            ZScale = 1,
            Rotation = ins.Rotation,
        };
        // Insert(block) 생성자가 ATTDEF 마다 속성을 미리 만든다. 같은 태그의 것을 쓰고 남는 것은 지운다.
        var pre = insert.Attributes.ToList();
        foreach (var a in ins.Attributes)
        {
            var attr = pre.FirstOrDefault(p => string.Equals(p.Tag, a.Tag, StringComparison.OrdinalIgnoreCase));
            if (attr is not null)
            {
                pre.Remove(attr);
            }
            else
            {
                var def = block.AttributeDefinitions.FirstOrDefault(d => string.Equals(d.Tag, a.Tag, StringComparison.OrdinalIgnoreCase));
                attr = def is null ? new Cad.AttributeEntity { Tag = a.Tag } : new Cad.AttributeEntity(def);
                insert.Attributes.Add(attr);
            }

            attr.Value = a.Value;
            attr.InsertPoint = Z(a.Shape.Insert);
            attr.Height = a.Shape.Height;
            attr.Rotation = a.Shape.Rotation;
            attr.WidthFactor = a.Shape.WidthFactor;
            attr.Style = StyleOrDefault(doc, a.Shape.Style);
            if (doc.Layers.TryGetValue(a.Shape.Layer, out var layer))
            {
                attr.Layer = layer;
            }

            attr.Color = ColorMap.ToAcad(a.Shape.Color);
        }

        foreach (var extra in pre)
        {
            insert.Attributes.Remove(extra);
        }

        return insert;
    }

    private static Cad.Hatch CreateHatch(CadDocument doc, HatchEntity h, Cad.Hatch? explicitSource, WriteContext ctx)
    {
        if (explicitSource is not null && (h.Rotation != 0 || ctx.Originals.ContainsKey(explicitSource.Handle)))
        {
            // 회전했거나 원본이 이미 회전 처리된 복사본: 원본의 처음 상태에서 Core 변환을 직접 계산한다(평행이동 복사 경로로는 무늬 각도를 맞출 수 없다).
            var original = ctx.GetOrCapture(explicitSource.Handle, () => new HatchOriginal((Cad.Hatch)explicitSource.Clone()));
            var copy = (Cad.Hatch)explicitSource.Clone();
            PlaceHatch(copy, original.Copy, h);
            if (h.Rotation != 0)
            {
                BreakAssociation(copy);
            }

            return copy;
        }

        (Cad.Hatch Source, Vector2 Delta)? known = explicitSource is not null && SameShapeShifted(ModelMapper.HatchLoops(explicitSource), h.BoundaryLoops, out var d)
            ? (explicitSource, d)
            : null;
        if ((known ?? FindHatchSource(doc, h)) is { } found)
        {
            var clone = (Cad.Hatch)found.Source.Clone();
            clone.ApplyTranslation(new Xyz(found.Delta.X, found.Delta.Y, 0));
            return clone;
        }

        var hatch = new Cad.Hatch
        {
            Pattern = h.IsSolid ? Cad.HatchPattern.Solid : new Cad.HatchPattern(h.PatternName),
            IsSolid = h.IsSolid,
            PatternScale = 1,
        };
        foreach (var loop in h.BoundaryLoops)
        {
            var path = new Cad.Hatch.BoundaryPath();
            var poly = new Cad.Hatch.BoundaryPath.Polyline { IsClosed = true };
            foreach (var p in loop)
            {
                poly.Vertices.Add(new Xyz(p.X, p.Y, 0));
            }

            path.Edges.Add(poly);
            hatch.Paths.Add(path);
        }

        return hatch;
    }

    /// <summary>복사한 해치의 원본: 같은 무늬 이름·같은 경계 점 수에 모든 점이 같은 만큼 평행 이동한 해치.</summary>
    private static (Cad.Hatch Source, Vector2 Delta)? FindHatchSource(CadDocument doc, HatchEntity h)
    {
        foreach (var candidate in doc.Entities.OfType<Cad.Hatch>())
        {
            if (!string.Equals(candidate.Pattern?.Name ?? string.Empty, h.PatternName, StringComparison.Ordinal))
            {
                continue;
            }

            if (SameShapeShifted(ModelMapper.HatchLoops(candidate), h.BoundaryLoops, out var delta))
            {
                return (candidate, delta);
            }
        }

        return null;
    }

    private static bool SameShapeShifted(
        IReadOnlyList<IReadOnlyList<Point2>> from, IReadOnlyList<IReadOnlyList<Point2>> to, out Vector2 delta)
    {
        delta = Vector2.Zero;
        if (from.Count != to.Count || from.Count == 0 || from[0].Count == 0 || from[0].Count != to[0].Count)
        {
            return false;
        }

        delta = to[0][0] - from[0][0];
        for (var i = 0; i < from.Count; i++)
        {
            if (from[i].Count != to[i].Count)
            {
                return false;
            }

            for (var j = 0; j < from[i].Count; j++)
            {
                var d = to[i][j] - from[i][j];
                if (Math.Abs(d.X - delta.X) > MatchTolerance || Math.Abs(d.Y - delta.Y) > MatchTolerance)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// 정점 수가 같으면 위치와 bulge를 맞춘다. LWPOLYLINE의 수가 다르면 정점 목록을 다시 채운다(자르기, SP-17).
    /// 쓸 수 없는 경우는 조용히 넘기지 않고 <see cref="ApplyException"/>으로 저장을 실패시킨다(architecture 5.19.4).
    /// </summary>
    private static void UpdatePolyline(PolylineEntity p, Cad.Entity target)
    {
        EnsurePolylineWritable(p, target);
        switch (target)
        {
            case Cad.LwPolyline lw:
                if (lw.Vertices.Count == p.Vertices.Count)
                {
                    for (var i = 0; i < p.Vertices.Count; i++)
                    {
                        lw.Vertices[i].Location = new Xy(p.Vertices[i].Point.X, p.Vertices[i].Point.Y);
                        lw.Vertices[i].Bulge = p.Vertices[i].Bulge;
                    }
                }
                else
                {
                    lw.Vertices.Clear();
                    foreach (var v in p.Vertices)
                    {
                        lw.Vertices.Add(new Cad.LwPolyline.Vertex(new Xy(v.Point.X, v.Point.Y)) { Bulge = v.Bulge });
                    }
                }

                if (lw.IsClosed != p.IsClosed)
                {
                    lw.IsClosed = p.IsClosed;
                }

                break;
            case Cad.Polyline2D p2:
                var i2 = 0;
                foreach (var vertex in p2.Vertices)
                {
                    var v = p.Vertices[i2++];
                    vertex.Location = new Xyz(v.Point.X, v.Point.Y, vertex.Location.Z);
                    vertex.Bulge = v.Bulge;
                }

                if (p2.IsClosed != p.IsClosed)
                {
                    p2.IsClosed = p.IsClosed;
                }

                break;
            default:
                break;
        }
    }

    /// <summary>파일의 폴리선에 Core의 정점 목록을 그대로 쓸 수 있는가. 문서를 건드리지 않는다.</summary>
    internal static void EnsurePolylineWritable(PolylineEntity p, Cad.Entity target)
    {
        var writable = target switch
        {
            Cad.LwPolyline lw => lw.Vertices.Count == p.Vertices.Count || !ModelMapper.HasWidth(lw),
            Cad.Polyline2D p2 => p2.Vertices.Count() == p.Vertices.Count,
            _ => true,
        };
        if (!writable)
        {
            throw new ApplyException(ErrorCode.SaveFailed, "polyline vertex count cannot be changed");
        }
    }

    private static void UpdateSpline(SplineEntity sp, Cad.Spline spline, WriteContext ctx, ulong key)
    {
        if (spline.ControlPoints.Count == sp.ControlPoints.Count)
        {
            for (var i = 0; i < sp.ControlPoints.Count; i++)
            {
                spline.ControlPoints[i] = Z(sp.ControlPoints[i], spline.ControlPoints[i].Z);
            }
        }

        if (sp.FitPoints is not null && spline.FitPoints.Count == sp.FitPoints.Count)
        {
            for (var i = 0; i < sp.FitPoints.Count; i++)
            {
                spline.FitPoints[i] = Z(sp.FitPoints[i], spline.FitPoints[i].Z);
            }
        }

        // 맞춤점형은 시작·끝 접선도 같은 각도로 돈다. Core 에는 접선이 없으므로 처음 상태를 기억해 두고 누적 회전각으로 계산한다.
        if (spline.FitPoints.Count > 0 && (sp.Rotation != 0 || ctx.Originals.ContainsKey(key)))
        {
            var original = ctx.GetOrCapture(key, () => new SplineOriginal(spline.StartTangent, spline.EndTangent));
            var (cos, sin) = RotationMath.CosSin(sp.Rotation);
            spline.StartTangent = RotateXyVector(original.Start, cos, sin);
            spline.EndTangent = RotateXyVector(original.End, cos, sin);
        }
    }

    private static Xyz RotateXyVector(Xyz v, double cos, double sin)
    {
        var r = RotationMath.RotateVector(new Vector2(v.X, v.Y), cos, sin);
        return new Xyz(r.X, r.Y, v.Z);
    }

    private static void UpdateInsert(InsertEntity ins, Cad.Insert insert)
    {
        insert.InsertPoint = Z(ins.Insert, insert.InsertPoint.Z);
        if (insert.XScale != ins.Scale.X)
        {
            insert.XScale = ins.Scale.X;
        }

        if (insert.YScale != ins.Scale.Y)
        {
            insert.YScale = ins.Scale.Y;
        }

        if (!SameAngle(insert.Rotation, ins.Rotation))
        {
            insert.Rotation = ins.Rotation;
        }

        var attrs = insert.Attributes.ToList();
        for (var i = 0; i < ins.Attributes.Count && i < attrs.Count; i++)
        {
            var shape = ins.Attributes[i].Shape;
            attrs[i].Value = ins.Attributes[i].Value;
            attrs[i].InsertPoint = Z(shape.Insert, attrs[i].InsertPoint.Z);
            if (shape.AlignPoint is { } ap)
            {
                attrs[i].AlignmentPoint = Z(ap, attrs[i].AlignmentPoint.Z);
            }

            if (!SameAngle(attrs[i].Rotation, shape.Rotation))
            {
                attrs[i].Rotation = shape.Rotation;
            }
        }
    }

    private static void TranslateToMatch(Cad.Entity target, IReadOnlyList<IReadOnlyList<Point2>> from, IReadOnlyList<IReadOnlyList<Point2>> to)
    {
        if (from.Count == 0 || to.Count == 0 || from[0].Count == 0 || to[0].Count == 0)
        {
            return;
        }

        var delta = to[0][0] - from[0][0];
        if (delta.X != 0 || delta.Y != 0)
        {
            target.ApplyTranslation(new Xyz(delta.X, delta.Y, 0));
        }
    }

    private static Tbl.TextStyle StyleOrDefault(CadDocument doc, string name) =>
        doc.TextStyles.TryGetValue(name, out var style) ? style : doc.TextStyles["Standard"];

    private static Xyz Z(Point2 p, double z = 0) => new(p.X, p.Y, z);
}
