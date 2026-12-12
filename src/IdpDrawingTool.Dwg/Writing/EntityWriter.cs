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
internal static class EntityWriter
{
    private const double MatchTolerance = 1e-9;

    internal sealed record Created(Cad.Entity Entity, Entity Core)
    {
        /// <summary>치수는 <c>Add</c> 뒤 <c>UpdateBlock()</c>을 불러야 *D 블록이 만들어진다(SP-1 5단계).</summary>
        public bool NeedsBlockUpdate => Entity is Cad.Dimension;
    }

    /// <summary>
    /// 새 객체 만들기. <paramref name="source"/>가 있으면(복사한 객체의 원본, <c>EditSession.CopySources</c>) 원본을
    /// <c>Clone()</c>해 선종류 축척·두께 같은 Core 모델에 없는 속성을 유지하고 Core 상태로 맞춘다.
    /// </summary>
    public static Created Create(CadDocument doc, Entity core, Cad.Entity? source = null)
    {
        var entity = source is not null && TryClone(doc, core, source) is { } cloned ? cloned : CreateNew(doc, core, source);
        ApplyCommon(doc, entity, core);
        return new Created(entity, core);
    }

    private static Cad.Entity? TryClone(CadDocument doc, Entity core, Cad.Entity source)
    {
        if (core.Kind is EntityKind.Hatch or EntityKind.Dimension or EntityKind.Unsupported
            || ModelMapper.MapEntity(source) is not { } mapped || mapped.Kind != core.Kind)
        {
            return null;
        }

        var clone = (Cad.Entity)source.Clone();
        Update(doc, clone, core);
        return clone;
    }

    private static Cad.Entity CreateNew(CadDocument doc, Entity core, Cad.Entity? source)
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
            TextEntity t => CreateText(doc, t),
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
            InsertEntity ins => CreateInsert(doc, ins),
            HatchEntity h => CreateHatch(doc, h, source as Cad.Hatch),
            DimensionEntity d => CloneDimension(doc, d, source as Cad.Dimension),
            _ => throw new ApplyException(ErrorCode.InvalidTarget, $"cannot create {core.Kind}"),
        };
    }

    public static void Update(CadDocument doc, Cad.Entity target, Entity core)
    {
        ApplyCommon(doc, target, core);
        switch (core)
        {
            case LineEntity l when target is Cad.Line line:
                line.StartPoint = Z(l.Start, line.StartPoint.Z);
                line.EndPoint = Z(l.End, line.EndPoint.Z);
                break;
            case ArcEntity a when target is Cad.Arc arc:
                arc.Center = Z(a.Center, arc.Center.Z);
                break;
            case CircleEntity c when target is Cad.Circle circle and not Cad.Arc:
                circle.Center = Z(c.Center, circle.Center.Z);
                break;
            case PolylineEntity p:
                UpdatePolyline(p, target);
                break;
            case EllipseEntity el when target is Cad.Ellipse ellipse:
                ellipse.Center = Z(el.Center, ellipse.Center.Z);
                break;
            case SplineEntity sp when target is Cad.Spline spline:
                UpdateSpline(sp, spline);
                break;
            case TextEntity t when target is Cad.TextEntity text:
                text.Value = t.Text;
                text.InsertPoint = Z(t.Insert, text.InsertPoint.Z);
                if (t.AlignPoint is { } ap)
                {
                    text.AlignmentPoint = Z(ap, text.AlignmentPoint.Z);
                }

                break;
            case MTextEntity m when target is Cad.MText mtext:
                mtext.Value = m.RawText;
                mtext.InsertPoint = Z(m.Insert, mtext.InsertPoint.Z);
                break;
            case InsertEntity ins when target is Cad.Insert insert:
                UpdateInsert(ins, insert);
                break;
            case HatchEntity h when target is Cad.Hatch hatch:
                TranslateToMatch(hatch, ModelMapper.HatchLoops(hatch), h.BoundaryLoops);
                break;
            case DimensionEntity d when target is Cad.Dimension dim:
                UpdateDimension(d, dim);
                break;
            default:
                break;
        }
    }

    private static void ApplyCommon(CadDocument doc, Cad.Entity entity, Entity core)
    {
        if (doc.Layers.TryGetValue(core.Layer, out var layer) && !ReferenceEquals(entity.Layer, layer))
        {
            entity.Layer = layer;
        }

        if (entity.Document is null)
        {
            entity.Color = ColorMap.ToAcad(core.Color);
            if (!string.Equals(core.Linetype, "ByLayer", StringComparison.OrdinalIgnoreCase)
                && doc.LineTypes.TryGetValue(core.Linetype, out var lt))
            {
                entity.LineType = lt;
            }
        }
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

    private static Cad.TextEntity CreateText(CadDocument doc, TextEntity t)
    {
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

    private static Cad.Insert CreateInsert(CadDocument doc, InsertEntity ins)
    {
        if (!doc.BlockRecords.TryGetValue(ins.BlockName, out var block))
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

    private static Cad.Hatch CreateHatch(CadDocument doc, HatchEntity h, Cad.Hatch? explicitSource)
    {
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

    /// <summary>치수 복사: <c>Clone()</c> → <c>Block = null</c> → 이동. 이어서 <c>Add</c> → <c>UpdateBlock()</c>(호출은 반영기, SP-1·SP-6).</summary>
    private static Cad.Dimension CloneDimension(CadDocument doc, DimensionEntity d, Cad.Dimension? explicitSource)
    {
        var source = explicitSource ?? doc.Entities.OfType<Cad.Dimension>()
            .FirstOrDefault(x => x.Block is not null && string.Equals(x.Block.Name, d.BlockName, StringComparison.OrdinalIgnoreCase));
        if (source is null || d.DefinitionPoints.Count == 0)
        {
            throw new ApplyException(ErrorCode.InvalidTarget, "source dimension not found");
        }

        var clone = (Cad.Dimension)source.Clone();
        clone.Block = null!;
        var delta = d.DefinitionPoints[0] - new Point2(source.DefinitionPoint.X, source.DefinitionPoint.Y);
        clone.ApplyTranslation(new Xyz(delta.X, delta.Y, 0));
        return clone;
    }

    private static void UpdateDimension(DimensionEntity d, Cad.Dimension dim)
    {
        if (d.DefinitionPoints.Count == 0)
        {
            return;
        }

        var delta = d.DefinitionPoints[0] - new Point2(dim.DefinitionPoint.X, dim.DefinitionPoint.Y);
        var moved = delta.X != 0 || delta.Y != 0;
        if (moved)
        {
            dim.ApplyTranslation(new Xyz(delta.X, delta.Y, 0));
        }

        if (moved || dim.Block is null)
        {
            dim.UpdateBlock();
        }
    }

    private static void UpdatePolyline(PolylineEntity p, Cad.Entity target)
    {
        switch (target)
        {
            case Cad.LwPolyline lw when lw.Vertices.Count == p.Vertices.Count:
                for (var i = 0; i < p.Vertices.Count; i++)
                {
                    lw.Vertices[i].Location = new Xy(p.Vertices[i].Point.X, p.Vertices[i].Point.Y);
                }

                break;
            case Cad.Polyline2D p2 when p2.Vertices.Count == p.Vertices.Count:
                for (var i = 0; i < p.Vertices.Count; i++)
                {
                    p2.Vertices[i].Location = new Xyz(p.Vertices[i].Point.X, p.Vertices[i].Point.Y, p2.Vertices[i].Location.Z);
                }

                break;
            default:
                break;
        }
    }

    private static void UpdateSpline(SplineEntity sp, Cad.Spline spline)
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
    }

    private static void UpdateInsert(InsertEntity ins, Cad.Insert insert)
    {
        insert.InsertPoint = Z(ins.Insert, insert.InsertPoint.Z);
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
