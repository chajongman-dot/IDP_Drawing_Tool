using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>속성 패널(읽기 전용, AC-28~AC-30). 값을 바꾸는 입력 컨트롤은 없다.</summary>
public sealed partial class PropertyPanelViewModel : ViewModelBase
{
    private readonly DrawingModel _model;

    public PropertyPanelViewModel(DrawingModel model)
    {
        _model = model;
        Refresh(new HashSet<Handle>());
    }

    public ObservableCollection<PropertyRow> Rows { get; } = [];

    [ObservableProperty]
    private string _header = string.Empty;

    [ObservableProperty]
    private bool _isEmpty = true;

    private IReadOnlySet<Handle> _last = new HashSet<Handle>();

    /// <summary>선택 대상에서 만든 문구 목록이라 언어가 바뀌면 만드는 메서드를 다시 부른다(5.10.2 (b)).</summary>
    protected override void OnLanguageChangedCore() => Refresh(_last);

    public void Refresh(IReadOnlySet<Handle> selection)
    {
        _last = selection;
        Rows.Clear();
        var entities = selection.Select(_model.Find).OfType<Entity>().ToList();
        IsEmpty = entities.Count == 0;
        if (entities.Count == 0)
        {
            Header = Strings.Get("empty.selection");
            return;
        }

        if (entities.Count > 1)
        {
            Header = Strings.Format("prop.selectionCount", ("n", entities.Count));
            var summary = string.Join(
                Strings.Get("prop.kindSeparator"),
                entities.GroupBy(e => e.Kind).OrderByDescending(g => g.Count())
                    .Select(g => Strings.Format("prop.kindCount", ("kind", KindName(g.Key)), ("n", g.Count()))));
            Rows.Add(new PropertyRow(string.Empty, summary));
            return;
        }

        var e = entities[0];
        Header = KindName(e.Kind) + " (" + TypeName(e.Kind) + ")";
        Rows.Add(new PropertyRow(Strings.Get("prop.section.general"), string.Empty, IsSection: true));
        Rows.Add(new PropertyRow(Strings.Get("prop.layer"), e.Layer));
        Rows.Add(new PropertyRow(Strings.Get("prop.color"), ColorText(e)));
        Rows.Add(new PropertyRow(Strings.Get("prop.linetype"), e.Linetype));
        Rows.Add(HandleRow(e.Handle));
        Rows.Add(new PropertyRow(Strings.Get("prop.section.geometry"), string.Empty, IsSection: true));
        foreach (var row in Geometry(e))
        {
            Rows.Add(row);
        }
    }

    public static string KindName(EntityKind kind) => Strings.Get("label.entityKind." + kind);

    private static string TypeName(EntityKind kind) => kind switch
    {
        EntityKind.Line => "LINE",
        EntityKind.Circle => "CIRCLE",
        EntityKind.Arc => "ARC",
        EntityKind.Polyline => "LWPOLYLINE",
        EntityKind.Ellipse => "ELLIPSE",
        EntityKind.Spline => "SPLINE",
        EntityKind.Text => "TEXT",
        EntityKind.MText => "MTEXT",
        EntityKind.Insert => "INSERT",
        EntityKind.Hatch => "HATCH",
        EntityKind.Dimension => "DIMENSION",
        EntityKind.Point => "POINT",
        EntityKind.Solid => "SOLID",
        _ => string.Empty,
    };

    /// <summary>핸들 값 규칙(ui-guide S-4): 저장된 객체는 16진, 임시 ID는 숫자를 숨기고 "(저장 전)".</summary>
    private static PropertyRow HandleRow(Handle h) => h.IsTemporary
        ? new PropertyRow(Strings.Get("prop.handle"), Strings.Get("label.handle.pending"), IsItalic: true, ValueAutomationId: "S4.Props.Handle", Tooltip: Strings.Get("tip.handle.pending"))
        : new PropertyRow(Strings.Get("prop.handle"), h.ToString(), IsMono: true, ValueAutomationId: "S4.Props.Handle");

    private string ColorText(Entity e)
    {
        switch (e.Color.Kind)
        {
            case ColorKind.ByLayer:
                var aci = _model.Layers.TryGetValue(e.Layer, out var l) && l.Color.Kind == ColorKind.Aci ? l.Color.Aci : 7;
                return Strings.Get("prop.color.byLayer") + "(" + aci.ToString(CultureInfo.InvariantCulture) + ")";
            case ColorKind.ByBlock:
                return Strings.Get("prop.color.byBlock");
            case ColorKind.TrueColor:
                return Strings.Get("prop.color.trueColor") + " " + string.Join(',', e.Color.R, e.Color.G, e.Color.B);
            default:
                return e.Color.Aci.ToString(CultureInfo.InvariantCulture);
        }
    }

    private string F(double v) => Measure.Format(v, _model.Header.Units);

    private string P(Point2 p) => F(p.X) + ", " + F(p.Y);

    private PropertyRow Num(string key, double v) => new(Strings.Get(key), F(v), IsMono: true);

    private PropertyRow Pt(string key, Point2 p) => new(Strings.Get(key), P(p), IsMono: true);

    private string YesNo(bool b) => Strings.Get(b ? "prop.yes" : "prop.no");

    private IEnumerable<PropertyRow> Geometry(Entity e)
    {
        switch (e)
        {
            case LineEntity l:
                yield return Pt("prop.startPoint", l.Start);
                yield return Pt("prop.endPoint", l.End);
                yield return Num("prop.length", Measure.Distance(l.Start, l.End).Distance);
                break;
            case CircleEntity c:
                yield return Pt("prop.center", c.Center);
                yield return Num("prop.radius", c.Radius);
                break;
            case ArcEntity a:
                yield return Pt("prop.center", a.Center);
                yield return Num("prop.radius", a.Radius);
                yield return Num("prop.startAngle", a.StartAngle * 180 / Math.PI);
                yield return Num("prop.endAngle", a.EndAngle * 180 / Math.PI);
                break;
            case PolylineEntity p:
                yield return new PropertyRow(Strings.Get("prop.vertexCount"), p.Vertices.Count.ToString(CultureInfo.InvariantCulture), IsMono: true);
                yield return new PropertyRow(Strings.Get("prop.closed"), YesNo(p.IsClosed));
                yield return Num("prop.length", PolylineLength(p));
                break;
            case EllipseEntity el:
                yield return Pt("prop.center", el.Center);
                yield return Num("prop.majorAxis", Math.Sqrt((el.MajorAxis.X * el.MajorAxis.X) + (el.MajorAxis.Y * el.MajorAxis.Y)));
                yield return new PropertyRow(Strings.Get("prop.ratio"), el.RatioMinor.ToString("0.###", CultureInfo.InvariantCulture), IsMono: true);
                break;
            case SplineEntity s:
                yield return new PropertyRow(Strings.Get("prop.degree"), s.Degree.ToString(CultureInfo.InvariantCulture), IsMono: true);
                yield return new PropertyRow(Strings.Get("prop.controlPoints"), s.ControlPoints.Count.ToString(CultureInfo.InvariantCulture), IsMono: true);
                yield return new PropertyRow(Strings.Get("prop.closed"), YesNo(s.IsClosed));
                break;
            case TextEntity t:
                yield return new PropertyRow(Strings.Get("prop.text"), t.Text);
                yield return Pt("prop.insert", t.Insert);
                yield return Num("prop.height", t.Height);
                yield return Num("prop.rotation", t.Rotation * 180 / Math.PI);
                break;
            case MTextEntity m:
                yield return new PropertyRow(Strings.Get("prop.text"), string.Join(" / ", MTextPlain(m.RawText)));
                yield return Pt("prop.insert", m.Insert);
                yield return Num("prop.height", m.Height);
                yield return Num("prop.rotation", m.Rotation * 180 / Math.PI);
                break;
            case InsertEntity i:
                yield return new PropertyRow(Strings.Get("prop.blockName"), i.BlockName);
                yield return Pt("prop.insert", i.Insert);
                yield return new PropertyRow(Strings.Get("prop.scale"), F(i.Scale.X) + ", " + F(i.Scale.Y), IsMono: true);
                yield return Num("prop.rotation", i.Rotation * 180 / Math.PI);
                break;
            case HatchEntity h:
                yield return new PropertyRow(Strings.Get("prop.pattern"), h.PatternName);
                yield return new PropertyRow(Strings.Get("prop.solid"), YesNo(h.IsSolid));
                yield return new PropertyRow(Strings.Get("prop.loops"), h.BoundaryLoops.Count.ToString(CultureInfo.InvariantCulture), IsMono: true);
                break;
            case PointEntity pt:
                yield return Pt("prop.position", pt.Position);
                break;
            case SolidEntity so:
                for (var i = 0; i < so.Vertices.Count; i++)
                {
                    yield return new PropertyRow(Strings.Get("prop.vertex") + " " + (i + 1).ToString(CultureInfo.InvariantCulture), P(so.Vertices[i]), IsMono: true);
                }

                break;
            case DimensionEntity d:
                yield return new PropertyRow(Strings.Get("prop.dimKind"), d.DimKind);
                yield return Num("prop.measurement", d.Measurement);
                break;
        }
    }

    private static IReadOnlyList<string> MTextPlain(string raw) => Rendering.MTextFormat.ToLines(raw);

    /// <summary>폴리선 길이(벌지 호 포함, AC-28).</summary>
    public static double PolylineLength(PolylineEntity p)
    {
        double len = 0;
        var v = p.Vertices;
        var n = p.IsClosed ? v.Count : v.Count - 1;
        for (var i = 0; i < n; i++)
        {
            var a = v[i].Point;
            var b = v[(i + 1) % v.Count].Point;
            var chord = Math.Sqrt(((b.X - a.X) * (b.X - a.X)) + ((b.Y - a.Y) * (b.Y - a.Y)));
            var bulge = v[i].Bulge;
            len += bulge == 0 || chord == 0 ? chord : Math.Abs(chord / (2 * Math.Sin(2 * Math.Atan(bulge))) * 4 * Math.Atan(bulge));
        }

        return len;
    }
}
