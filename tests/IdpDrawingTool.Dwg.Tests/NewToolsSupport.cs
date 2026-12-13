using System.Globalization;
using ACadSharp;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using Cad = ACadSharp.Entities;
using Xy = CSMath.XY;
using Xyz = CSMath.XYZ;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>새 편집 기능(회전·원·호·색선종류) 시험용 도우미. 가상 도면만 쓴다(docs/test-plan.md 1.7절).</summary>
internal static class NewFixtures
{
    public const string Rot = "H4-2a_rotate-before_AC1032.dwg";
    public const string Style = "H4-4a_style-before_AC1032.dwg";
    public const string DimDefault = "H4-6a_dim-color-default_AC1032.dwg";
    public const string DimByBlock = "H4-6b_dim-color-forcebyblock_AC1032.dwg";
    public const string Arc1032 = "H4-1_arc-3point_AC1032.dwg";
    public const string Arc1021 = "H4-1_arc-3point_AC1021.dwg";

    /// <summary><c>spikes/out/human/H4-new-tools</c>에서 복사한 사본의 SHA-256(복사 때 확인한 값).</summary>
    private static readonly Dictionary<string, string> Hashes = new(StringComparer.Ordinal)
    {
        [Rot] = "7fef3c8345eec67148353ccd792ff422f9cd87e9130ece77131df2c3ecbfc11b",
        [Style] = "1eb836516bf196f22b3853081136b6d64d2c8c161145067acccecf331a8c3966",
        [DimDefault] = "008c2138f97962d03ef8e3a869287a82670f764c4fa7c3d7ffb525ea7ccde075",
        [DimByBlock] = "0a3e9f233878a90376aa5114fa155a94da5d0e390b351ae23f2aff94e7bcdd21",
        [Arc1032] = "69bc1a6de7b45f1b6bcd8754b292c81e417b26059bba38f54a245d9fd16133cd",
        [Arc1021] = "caaded88360b6f4453ad5ec014de54430cd8d34482ac3b6233366bb9b7c6789c",
    };

    public static string SourcePath(string name)
    {
        var path = Path.Combine(TestSupport.RepoRoot(), "tests", "fixtures", "newtools", name);
        Assert.Equal(Hashes[name], Fixtures.Sha256(path).ToLowerInvariant());
        return path;
    }

    /// <summary>사본을 임시 폴더에 만든다(원본 픽스처는 읽기만 한다).</summary>
    public static string CopyTo(TempDir dir, string name, string? as_ = null)
    {
        var target = dir.File(as_ ?? name);
        File.Copy(SourcePath(name), target);
        return target;
    }
}

/// <summary>회전·이동 합성의 기대 변환(해석 계산). 단계마다 기준점 둘레 회전 또는 평행이동.</summary>
internal sealed class Rig
{
    private readonly List<(double Angle, double A, double B)> _steps = [];

    public static Rig Rotation(double px, double py, double angle) => new Rig().ThenRotate(px, py, angle);

    public static Rig Translation(double dx, double dy) => new Rig().ThenMove(dx, dy);

    public static Rig Identity => new();

    public double Theta => _steps.Sum(s => s.Angle);

    public Rig ThenRotate(double px, double py, double angle)
    {
        _steps.Add((angle, px, py));
        return this;
    }

    public Rig ThenMove(double dx, double dy)
    {
        _steps.Add((double.NaN, dx, dy));
        return this;
    }

    public (double X, double Y) P(double x, double y)
    {
        foreach (var (angle, a, b) in _steps)
        {
            if (double.IsNaN(angle))
            {
                x += a;
                y += b;
                continue;
            }

            var (sin, cos) = Math.SinCos(angle);
            var dx = x - a;
            var dy = y - b;
            x = a + (cos * dx) - (sin * dy);
            y = b + (sin * dx) + (cos * dy);
        }

        return (x, y);
    }

    public (double X, double Y) V(double x, double y)
    {
        foreach (var (angle, _, _) in _steps)
        {
            if (double.IsNaN(angle))
            {
                continue;
            }

            var (sin, cos) = Math.SinCos(angle);
            (x, y) = ((cos * x) - (sin * y), (sin * x) + (cos * y));
        }

        return (x, y);
    }
}

/// <summary>엔티티의 비교용 특징 값: 점(강체 변환), 방향 벡터(회전만), 각도(+ 회전각), 불변 스칼라.</summary>
internal sealed class Sig
{
    public List<(double X, double Y)> P { get; } = [];

    public List<(double X, double Y)> V { get; } = [];

    public List<double> A { get; } = [];

    public List<double> S { get; } = [];

    public static double AngDiff(double a, double b) => Math.Abs(Math.IEEERemainder(a - b, 2 * Math.PI));

    public static double Ulp(double v) => Math.BitIncrement(Math.Abs(v)) - Math.Abs(v);

    private static (double, double) Pt(Xyz p) => (p.X, p.Y);

    private static (double, double) Pt(Xy p) => (p.X, p.Y);

    public static Sig Of(Cad.Entity e, bool includeBlock = true)
    {
        var s = new Sig();
        switch (e)
        {
            case Cad.Line l:
                s.P.Add(Pt(l.StartPoint));
                s.P.Add(Pt(l.EndPoint));
                break;
            case Cad.Arc a:
                s.P.Add(Pt(a.Center));
                s.A.Add(a.StartAngle);
                s.A.Add(a.EndAngle);
                s.S.Add(a.Radius);
                s.P.Add((a.Center.X + (a.Radius * Math.Cos(a.StartAngle)), a.Center.Y + (a.Radius * Math.Sin(a.StartAngle))));
                s.P.Add((a.Center.X + (a.Radius * Math.Cos(a.EndAngle)), a.Center.Y + (a.Radius * Math.Sin(a.EndAngle))));
                break;
            case Cad.Circle c:
                s.P.Add(Pt(c.Center));
                s.S.Add(c.Radius);
                break;
            case Cad.LwPolyline lw:
                foreach (var v in lw.Vertices)
                {
                    s.P.Add(Pt(v.Location));
                    s.S.Add(v.Bulge);
                }

                s.S.Add(lw.IsClosed ? 1 : 0);
                break;
            case Cad.Polyline2D p2:
                foreach (var v in p2.Vertices)
                {
                    s.P.Add(Pt(v.Location));
                    s.S.Add(v.Bulge);
                }

                break;
            case Cad.Ellipse el:
                s.P.Add(Pt(el.Center));
                s.V.Add(Pt(el.MajorAxisEndPoint));
                s.S.Add(el.RadiusRatio);
                s.S.Add(el.StartParameter);
                s.S.Add(el.EndParameter);
                foreach (var v in el.PolygonalVertexes(48))
                {
                    s.P.Add(Pt(v));
                }

                break;
            case Cad.Spline sp:
                foreach (var v in sp.ControlPoints)
                {
                    s.P.Add(Pt(v));
                }

                foreach (var v in sp.FitPoints)
                {
                    s.P.Add(Pt(v));
                }

                s.S.AddRange(sp.Knots);
                s.S.AddRange(sp.Weights);
                s.S.Add(sp.Degree);
                if (sp.FitPoints.Count > 0)
                {
                    s.V.Add(Pt(sp.StartTangent));
                    s.V.Add(Pt(sp.EndTangent));
                }

                break;
            case Cad.TextEntity t:
                s.P.Add(Pt(t.InsertPoint));
                s.A.Add(t.Rotation);
                s.S.Add(t.Height);
                s.S.Add(t.WidthFactor);
                s.S.Add(t.ObliqueAngle);
                if (t.HorizontalAlignment != Cad.TextHorizontalAlignment.Left)
                {
                    s.P.Add(Pt(t.AlignmentPoint));
                }

                break;
            case Cad.MText m:
                s.P.Add(Pt(m.InsertPoint));
                s.V.Add(Pt(m.AlignmentPoint));
                s.S.Add(m.Height);
                s.S.Add(m.RectangleWidth);
                break;
            case Cad.Insert i:
                s.P.Add(Pt(i.InsertPoint));
                s.A.Add(i.Rotation);
                s.S.Add(i.XScale);
                s.S.Add(i.YScale);
                foreach (var a in i.Attributes)
                {
                    s.P.Add(Pt(a.InsertPoint));
                    s.A.Add(a.Rotation);
                    s.S.Add(a.Height);
                    s.S.Add(a.Value.Length);
                }

                break;
            case Cad.Dimension d:
                s.P.Add(Pt(d.DefinitionPoint));
                s.P.Add(Pt(d.TextMiddlePoint));
                s.S.Add(d.Measurement);
                switch (d)
                {
                    case Cad.DimensionLinear dl:
                        s.P.Add(Pt(dl.FirstPoint));
                        s.P.Add(Pt(dl.SecondPoint));
                        s.A.Add(dl.Rotation);
                        break;
                    case Cad.DimensionAligned da:
                        s.P.Add(Pt(da.FirstPoint));
                        s.P.Add(Pt(da.SecondPoint));
                        break;
                    case Cad.DimensionRadius dr:
                        s.P.Add(Pt(dr.AngleVertex));
                        break;
                    case Cad.DimensionDiameter dd:
                        s.P.Add(Pt(dd.AngleVertex));
                        break;
                    case Cad.DimensionAngular2Line dg:
                        s.P.Add(Pt(dg.FirstPoint));
                        s.P.Add(Pt(dg.SecondPoint));
                        s.P.Add(Pt(dg.AngleVertex));
                        s.P.Add(Pt(dg.DimensionArc));
                        break;
                    default:
                        break;
                }

                if (d.Block is not null && includeBlock)
                {
                    foreach (var shape in d.Block.Entities)
                    {
                        s.AddShape(shape);
                    }

                    s.S.Add(d.Block.Entities.Count);
                }

                break;
            case Cad.Hatch h:
                if (!h.IsSolid)
                {
                    s.A.Add(h.PatternAngle);
                }

                s.S.Add(h.PatternScale);
                foreach (var path in h.Paths)
                {
                    foreach (var edge in path.Edges)
                    {
                        switch (edge)
                        {
                            case Cad.Hatch.BoundaryPath.Polyline pl:
                                foreach (var v in pl.Vertices)
                                {
                                    s.P.Add((v.X, v.Y));
                                    s.S.Add(v.Z);
                                }

                                break;
                            case Cad.Hatch.BoundaryPath.Line le:
                                s.P.Add(Pt(le.Start));
                                s.P.Add(Pt(le.End));
                                break;
                            case Cad.Hatch.BoundaryPath.Arc ar:
                                s.P.Add(Pt(ar.Center));
                                s.A.Add(ar.StartAngle);
                                s.A.Add(ar.EndAngle);
                                s.S.Add(ar.Radius);
                                break;
                            default:
                                break;
                        }
                    }
                }

                foreach (var pl in h.Pattern.Lines)
                {
                    s.A.Add(pl.Angle);
                    s.P.Add(Pt(pl.BasePoint));
                    s.V.Add(Pt(pl.Offset));
                }

                foreach (var sd in h.SeedPoints)
                {
                    s.P.Add(Pt(sd));
                }

                break;
            default:
                break;
        }

        return s;
    }

    public static Sig OfShape(Cad.Entity shape)
    {
        var s = new Sig();
        s.AddShape(shape);
        return s;
    }

    private void AddShape(Cad.Entity be)
    {
        switch (be)
        {
            case Cad.Line bl:
                P.Add(Pt(bl.StartPoint));
                P.Add(Pt(bl.EndPoint));
                break;
            case Cad.Solid so:
                P.Add(Pt(so.FirstCorner));
                P.Add(Pt(so.SecondCorner));
                P.Add(Pt(so.ThirdCorner));
                P.Add(Pt(so.FourthCorner));
                break;
            case Cad.MText bm:
                P.Add(Pt(bm.InsertPoint));
                V.Add(Pt(bm.AlignmentPoint));
                break;
            case Cad.Point bp:
                P.Add(Pt(bp.Location));
                break;
            case Cad.Arc ba:
                P.Add(Pt(ba.Center));
                A.Add(ba.StartAngle);
                A.Add(ba.EndAngle);
                S.Add(ba.Radius);
                break;
            case Cad.TextEntity bt:
                P.Add(Pt(bt.InsertPoint));
                A.Add(bt.Rotation);
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// <paramref name="expected"/>(처음 값)에 <paramref name="rig"/>를 적용한 값과 <paramref name="actual"/>을 비교한다.
    /// 점 허용 오차는 <c>max(posTol, 4·ulp(좌표))</c>, 벡터·각도·스칼라는 1e-9.
    /// </summary>
    public static string? Compare(Sig expected, Sig actual, Rig rig, double posTol = 1e-9)
    {
        if (expected.P.Count != actual.P.Count || expected.V.Count != actual.V.Count || expected.A.Count != actual.A.Count || expected.S.Count != actual.S.Count)
        {
            return $"count P {expected.P.Count}/{actual.P.Count} V {expected.V.Count}/{actual.V.Count} A {expected.A.Count}/{actual.A.Count} S {expected.S.Count}/{actual.S.Count}";
        }

        for (var i = 0; i < expected.P.Count; i++)
        {
            var (ex, ey) = rig.P(expected.P[i].X, expected.P[i].Y);
            var tol = Math.Max(posTol, 4 * Math.Max(Ulp(ex), Ulp(ey)));
            if (Math.Abs(ex - actual.P[i].X) > tol || Math.Abs(ey - actual.P[i].Y) > tol)
            {
                return string.Create(CultureInfo.InvariantCulture, $"P[{i}] expected ({ex:R},{ey:R}) actual ({actual.P[i].X:R},{actual.P[i].Y:R})");
            }
        }

        for (var i = 0; i < expected.V.Count; i++)
        {
            var (ex, ey) = rig.V(expected.V[i].X, expected.V[i].Y);
            if (Math.Abs(ex - actual.V[i].X) > 1e-9 || Math.Abs(ey - actual.V[i].Y) > 1e-9)
            {
                return string.Create(CultureInfo.InvariantCulture, $"V[{i}] expected ({ex:R},{ey:R}) actual ({actual.V[i].X:R},{actual.V[i].Y:R})");
            }
        }

        for (var i = 0; i < expected.A.Count; i++)
        {
            if (AngDiff(expected.A[i] + rig.Theta, actual.A[i]) > 1e-9)
            {
                return string.Create(CultureInfo.InvariantCulture, $"A[{i}] expected {expected.A[i] + rig.Theta:R} actual {actual.A[i]:R}");
            }
        }

        for (var i = 0; i < expected.S.Count; i++)
        {
            if (Math.Abs(expected.S[i] - actual.S[i]) > Math.Max(1e-9, posTol))
            {
                return string.Create(CultureInfo.InvariantCulture, $"S[{i}] expected {expected.S[i]:R} actual {actual.S[i]:R}");
            }
        }

        return null;
    }
}
