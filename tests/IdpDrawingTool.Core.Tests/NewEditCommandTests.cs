using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using static IdpDrawingTool.Core.Tests.TestData;

namespace IdpDrawingTool.Core.Tests;

/// <summary>새 편집 명령 4개와 ArcGeometry 시험(test-plan 1.7.1, N-C01~N-C30). 가상 도면만 쓴다.</summary>
public class NewEditCommandTests
{
    private const double Tol = 1e-9;
    private static readonly Point2 Origin = new(0, 0);

    private static double Err(double r, double coord = 0) => Math.Max(1e-9 * r, 4 * Math.Abs(Math.BitIncrement(Math.Abs(coord)) - Math.Abs(coord)));

    private static void NearP(Point2 expected, Point2 actual, double tol = Tol)
    {
        Assert.InRange(actual.X, expected.X - tol, expected.X + tol);
        Assert.InRange(actual.Y, expected.Y - tol, expected.Y + tol);
    }

    // 12종 샘플 (UNSUPPORTED 제외 11 + 폴리선 두 출처 구분 없이 11종)
    public static Entity[] Samples() =>
    [
        Line(1, "0", 3, 1, 8, 4),
        new CircleEntity(H(1), "0", CadColor.ByLayer, "ByLayer", new Point2(5, 2), 3),
        new ArcEntity(H(1), "0", CadColor.ByLayer, "ByLayer", new Point2(5, 2), 3, 0.5, 2.0),
        new PolylineEntity(H(1), "0", CadColor.ByLayer, "ByLayer", [new PolylineVertex(new Point2(1, 1), 0.5), new PolylineVertex(new Point2(6, 2), 0)], true, PolylineSource.Polyline2D, 0),
        new EllipseEntity(H(1), "0", CadColor.ByLayer, "ByLayer", new Point2(4, 4), new Vector2(5, 1), 0.5, 0.2, 5),
        new SplineEntity(H(1), "0", CadColor.ByLayer, "ByLayer", 3, [new Point2(1, 1), new Point2(2, 5), new Point2(7, 3)], [0, 0, 0, 0, 1, 1, 1, 1], [1, 2, 1], [new Point2(1, 1), new Point2(7, 3)], false),
        Text(1, "t"),
        MText(1, "m"),
        Insert(1, 2),
        new HatchEntity(H(1), "0", CadColor.ByLayer, "ByLayer", "ANSI31", false, [[new Point2(0, 0), new Point2(4, 0), new Point2(4, 4)]]),
        new DimensionEntity(H(1), "0", CadColor.ByLayer, "ByLayer", "Linear", [new Point2(0, 0), new Point2(4, 0)], 4, null, "*D1", new Vector2(1, 2)),
    ];

    public static TheoryData<int> SampleIndexes()
    {
        var d = new TheoryData<int>();
        for (var i = 0; i < Samples().Length; i++)
        {
            d.Add(i);
        }

        return d;
    }

    public static TheoryData<int, double> KindsByAngle()
    {
        var d = new TheoryData<int, double>();
        foreach (var angle in new[] { 90.0, 30.0, -45.0, 450.0 })
        {
            for (var i = 0; i < Samples().Length; i++)
            {
                d.Add(i, angle);
            }
        }

        return d;
    }

    private static IEnumerable<Point2> Points(Entity e) => e switch
    {
        LineEntity l => [l.Start, l.End],
        CircleEntity c => [c.Center],
        ArcEntity a => [a.Center],
        PolylineEntity p => p.Vertices.Select(v => v.Point),
        EllipseEntity el => [el.Center],
        SplineEntity s => s.ControlPoints.Concat(s.FitPoints ?? []),
        TextEntity t => [t.Insert],
        MTextEntity m => [m.Insert],
        InsertEntity i => i.Attributes.Select(a => a.Shape.Insert).Prepend(i.Insert),
        HatchEntity h => h.BoundaryLoops.SelectMany(l => l),
        DimensionEntity d => d.DefinitionPoints.Append(new Point2(d.BlockOffset.X, d.BlockOffset.Y)),
        _ => [],
    };

    private static Point2 Expected(Point2 p, Point2 pivot, double rad)
    {
        var (s, c) = Math.SinCos(rad);
        var dx = p.X - pivot.X;
        var dy = p.Y - pivot.Y;
        return new Point2(pivot.X + (c * dx) - (s * dy), pivot.Y + (s * dx) + (c * dy));
    }

    [Fact]
    [Trait("AC", "AC-122")]
    [Trait("Plan", "N-C01")]
    public void AC122_Rotate_LineEndpoint_90Deg_ExactZeroOne_OtherPropsSame()
    {
        var (s, m) = Open(Line(1, Wall, 0, 0, 10, 0));
        Assert.True(s.Stack.Execute(new RotateCommand([H(1)], Origin, Math.PI / 2)).IsSuccess);
        var l = Assert.IsType<LineEntity>(m.Find(H(1)));
        Assert.Equal(new Point2(0, 10), l.End);
        Assert.Equal(Line(1, Wall) with { Start = l.Start, End = l.End }, l);

        s.Stack.Undo();
        s.Stack.Execute(new RotateCommand([H(1)], Origin, -Math.PI / 2));
        Assert.Equal(new Point2(0, -10), ((LineEntity)m.Find(H(1))!).End);

        s.Stack.Undo();
        s.Stack.Execute(new RotateCommand([H(1)], Origin, Ents.Rad(12.5)));
        var l2 = (LineEntity)m.Find(H(1))!;
        NearP(Expected(new Point2(10, 0), Origin, Ents.Rad(12.5)), l2.End);
        Assert.Equal(10, Math.Sqrt((l2.End.X * l2.End.X) + (l2.End.Y * l2.End.Y)), 9);
    }

    [Theory]
    [MemberData(nameof(SampleIndexes))]
    [Trait("AC", "AC-125")]
    [Trait("Plan", "N-C02")]
    public void AC125_Rotate_EachKind_FollowsModelRule(int idx)
    {
        var e = Samples()[idx];
        var pivot = new Point2(2, -1);
        var theta = Ents.Rad(30);
        var (s, m) = Open(e);
        Assert.True(s.Stack.Execute(new RotateCommand([e.Handle], pivot, theta)).IsSuccess);
        var r = m.Find(e.Handle)!;
        Assert.Equal(e.Kind, r.Kind);
        Assert.Equal(e.Layer, r.Layer);
        Assert.Equal(e.Color, r.Color);

        foreach (var (a, b) in Points(e).Zip(Points(r)))
        {
            NearP(a is var p && e is DimensionEntity ? Expected(p, pivot, theta) : Expected(a, pivot, theta), b);
        }

        switch (e, r)
        {
            case (CircleEntity c0, CircleEntity c1):
                Assert.Equal(c0.Radius, c1.Radius);
                break;
            case (ArcEntity a0, ArcEntity a1):
                Assert.Equal(a0.Radius, a1.Radius);
                Assert.Equal(a0.StartAngle + theta, a1.StartAngle, 12);
                Assert.Equal(a0.EndAngle + theta, a1.EndAngle, 12);
                break;
            case (PolylineEntity p0, PolylineEntity p1):
                Assert.Equal(p0.Vertices.Select(v => v.Bulge), p1.Vertices.Select(v => v.Bulge));
                Assert.Equal(p0.IsClosed, p1.IsClosed);
                break;
            case (EllipseEntity e0, EllipseEntity e1):
                Assert.Equal(e0.RatioMinor, e1.RatioMinor);
                Assert.Equal((e0.StartParam, e0.EndParam), (e1.StartParam, e1.EndParam));
                var (sn, cs) = Math.SinCos(theta);
                Assert.Equal((cs * e0.MajorAxis.X) - (sn * e0.MajorAxis.Y), e1.MajorAxis.X, 12);
                Assert.Equal((sn * e0.MajorAxis.X) + (cs * e0.MajorAxis.Y), e1.MajorAxis.Y, 12);
                break;
            case (SplineEntity s0, SplineEntity s1):
                Assert.Equal(s0.Knots, s1.Knots);
                Assert.Equal(s0.Weights, s1.Weights);
                Assert.Equal(s0.Degree, s1.Degree);
                break;
            case (TextEntity t0, TextEntity t1):
                Assert.Equal(t0.Rotation + theta, t1.Rotation, 12);
                Assert.Equal((t0.Text, t0.Height), (t1.Text, t1.Height));
                break;
            case (MTextEntity m0, MTextEntity m1):
                Assert.Equal(m0.Rotation + theta, m1.Rotation, 12);
                Assert.Equal((m0.RawText, m0.Height), (m1.RawText, m1.Height));
                break;
            case (InsertEntity i0, InsertEntity i1):
                Assert.Equal(i0.Rotation + theta, i1.Rotation, 12);
                Assert.Equal((i0.BlockName, i0.Scale), (i1.BlockName, i1.Scale));
                Assert.Equal(i0.Attributes[0].Shape.Rotation + theta, i1.Attributes[0].Shape.Rotation, 12);
                break;
            default:
                break;
        }
    }

    [Theory]
    [MemberData(nameof(KindsByAngle))]
    [Trait("AC", "AC-122")]
    [Trait("Plan", "N-C03")]
    public void AC122_Rotate_KindsByAngle_Equals450Is90_NoNegativeZero(int idx, double deg)
    {
        var e = Samples()[idx];
        var pivot = Origin;
        var (s, m) = Open(e);
        Assert.True(s.Stack.Execute(new RotateCommand([e.Handle], pivot, Ents.Rad(deg))).IsSuccess);
        var r = m.Find(e.Handle)!;
        foreach (var (a, b) in Points(e).Zip(Points(r)))
        {
            NearP(Expected(a, pivot, Ents.Rad(deg)), b, 1e-9);
            Assert.False(double.IsNegative(b.X) && b.X == 0);
            Assert.False(double.IsNegative(b.Y) && b.Y == 0);
        }

        if (r is ArcEntity ar)
        {
            Assert.False(double.IsNegative(ar.StartAngle) && ar.StartAngle == 0);
            Assert.False(double.IsNegative(ar.EndAngle) && ar.EndAngle == 0);
            Assert.InRange(ar.StartAngle, 0, 2 * Math.PI);
        }

        if (deg == 450)
        {
            var (s2, m2) = Open(e);
            s2.Stack.Execute(new RotateCommand([e.Handle], pivot, Ents.Rad(90)));
            foreach (var (a, b) in Points(m2.Find(e.Handle)!).Zip(Points(r)))
            {
                NearP(a, b, 1e-12);
            }
        }
    }

    [Fact]
    [Trait("AC", "AC-122")]
    [Trait("Plan", "N-C03")]
    public void AC122_Rotate_MultiplesOf90_ExactCosSin_NoNegativeZero()
    {
        foreach (var k in new[] { -3, -2, -1, 1, 2, 3, 4, 5, 450.0 / 90 })
        {
            var (c, sn) = RotationMath.CosSin(k * Math.PI / 2);
            Assert.True(c is 0 or 1 or -1 && sn is 0 or 1 or -1);
        }

        var (s, m) = Open(Line(1, "0", 10, 0, 0, 10));
        s.Stack.Execute(new RotateCommand([H(1)], Origin, Math.PI));
        var l = (LineEntity)m.Find(H(1))!;
        Assert.Equal(new Point2(-10, 0), l.Start);
        Assert.False(double.IsNegative(l.Start.Y));
        Assert.False(double.IsNegative(l.End.X));
    }

    [Theory]
    [InlineData(0.0, false)]
    [InlineData(6.283185307179586, false)]
    [InlineData(-6.283185307179586, false)]
    [InlineData(12.566370614359172, false)]
    [InlineData(6.283185307279586, false)]
    [InlineData(6.283185309179586, true)]
    [Trait("AC", "AC-126")]
    [Trait("Plan", "N-C04")]
    public void AC126_Rotate_NoChangeBoundary(double angle, bool applies)
    {
        var (s, m) = Open(Line(1));
        var r = s.Stack.Execute(new RotateCommand([H(1)], Origin, angle));
        Assert.Equal(applies, r.IsSuccess);
        if (!applies)
        {
            Assert.Equal(ErrorCode.NoChange, r.Error);
            Assert.Equal(Line(1), m.Find(H(1)));
            Assert.False(s.Stack.CanUndo);
            Assert.False(s.IsDirty);
        }
        else
        {
            Assert.True(s.IsDirty);
        }
    }

    [Theory]
    [InlineData(double.NaN, 0.0, 0.0)]
    [InlineData(double.PositiveInfinity, 0.0, 0.0)]
    [InlineData(double.NegativeInfinity, 0.0, 0.0)]
    [InlineData(1.0, double.NaN, 0.0)]
    [InlineData(1.0, 0.0, double.PositiveInfinity)]
    [Trait("AC", "AC-126")]
    [Trait("Plan", "N-C05")]
    public void AC126_Rotate_NonFinite_InvalidArgument(double angle, double px, double py)
    {
        var (s, m) = Open(Line(1));
        var r = s.Stack.Execute(new RotateCommand([H(1)], new Point2(px, py), angle));
        Assert.Equal(ErrorCode.InvalidArgument, r.Error);
        Assert.Equal(Line(1), m.Find(H(1)));
        Assert.False(s.IsDirty);
    }

    [Fact]
    [Trait("AC", "AC-127")]
    [Trait("Plan", "N-C06")]
    public void AC127_Rotate_LockedLayerObjects_Skipped_AllLockedEmptyTarget()
    {
        var (s, m) = Open(Line(1, Wall), Line(2, Locked), Line(3, Locked));
        var cmd = new RotateCommand([H(1), H(2), H(3), H(99)], Origin, Math.PI / 2);
        Assert.True(s.Stack.Execute(cmd).IsSuccess);
        Assert.Equal(2, cmd.SkippedLocked);
        Assert.NotEqual(Line(1, Wall), m.Find(H(1)));
        Assert.Equal(Line(2, Locked), m.Find(H(2)));
        Assert.Equal([H(1)], cmd.TouchedHandles);

        var (s2, m2) = Open(Line(1, Locked));
        var c2 = new RotateCommand([H(1)], Origin, 1);
        Assert.Equal(ErrorCode.EmptyTarget, s2.Stack.Execute(c2).Error);
        Assert.Equal(1, c2.SkippedLocked);
        Assert.Equal(Line(1, Locked), m2.Find(H(1)));
    }

    [Fact]
    [Trait("AC", "AC-128")]
    [Trait("Plan", "N-C07")]
    public void AC128_Rotate_Unsupported_SkippedWithKindCounts_AllUnsupportedInvalidTarget()
    {
        UnsupportedEntity U(ulong h, string t) => new(H(h), "0", CadColor.ByLayer, "x", t, null);
        var (s, m) = Open(Line(1), U(2, "3DSOLID"), U(3, "3DSOLID"), U(4, "ACAD_PROXY"));
        var cmd = new RotateCommand([H(1), H(2), H(3), H(4)], Origin, 1);
        Assert.True(s.Stack.Execute(cmd).IsSuccess);
        Assert.Equal(2, cmd.SkippedUnsupported["3DSOLID"]);
        Assert.Equal(1, cmd.SkippedUnsupported["ACAD_PROXY"]);
        Assert.Equal(U(2, "3DSOLID"), m.Find(H(2)));

        var (s2, _) = Open(U(2, "3DSOLID"));
        Assert.Equal(ErrorCode.InvalidTarget, s2.Stack.Execute(new RotateCommand([H(2)], Origin, 1)).Error);
        Assert.False(s2.IsDirty);

        foreach (var e in Samples())
        {
            Assert.True(RotateCommand.IsRotatable(e));
        }

        Assert.False(RotateCommand.IsRotatable(U(2, "x")));
    }

    [Fact]
    [Trait("AC", "AC-129")]
    [Trait("Plan", "N-C08")]
    public void AC129_Rotate_Dimension_BlockRotationOffsetAccumulate_MatchesRigid_HatchLoop_InsertAttribHandles()
    {
        var dim = new DimensionEntity(H(1), "0", CadColor.ByLayer, "x", "Linear", [new Point2(0, 0), new Point2(4, 0)], 4, null, "*D1", Vector2.Zero);
        var (s, m) = Open(dim, Insert(2, 3));
        var pivot = new Point2(2, 1);
        var steps = new (bool Rot, double V1, double V2)[] { (true, Ents.Rad(30), 0), (false, 5, -2), (true, Ents.Rad(-45), 0), (false, -1, 7) };
        var pt = new Point2(3, 3); // *D 블록 안의 한 점
        var expected = pt;
        foreach (var (rot, v1, v2) in steps)
        {
            if (rot)
            {
                s.Stack.Execute(new RotateCommand([H(1)], pivot, v1));
                expected = Expected(expected, pivot, v1);
            }
            else
            {
                s.Stack.Execute(new MoveCommand([H(1)], new Vector2(v1, v2)));
                expected = new Point2(expected.X + v1, expected.Y + v2);
            }
        }

        var d = (DimensionEntity)m.Find(H(1))!;
        NearP(expected, d.BlockTransform().Apply(pt), 1e-12);
        Assert.Equal(RotationMath.NormalizeAngle(Ents.Rad(30 - 45)), d.BlockRotation, 12);

        var cmd = new RotateCommand([H(2)], Origin, 1);
        s.Stack.Execute(cmd);
        Assert.Contains(H(3), cmd.TouchedHandles);
        var (s2, m2) = Open(Insert(2, 3), new HatchEntity(H(5), "0", CadColor.ByLayer, "x", "ANSI31", false, [[new Point2(1, 0), new Point2(0, 1)]]));
        s2.Stack.Execute(new RotateCommand([H(5)], Origin, Math.PI / 2));
        var loop = ((HatchEntity)m2.Find(H(5))!).BoundaryLoops[0];
        Assert.Equal([new Point2(0, 1), new Point2(-1, 0)], loop);
    }

    [Fact]
    [Trait("AC", "AC-131")]
    [Trait("Plan", "N-C09")]
    public void AC131_Rotate_UndoRedo_OneStep_BitExact_HandlesUnchanged()
    {
        var originals = new Entity[] { Line(1, Wall, 1.1, 2.2, 3.3, 4.4), Text(2, "a", Wall), Insert(3, 4) };
        var (s, m) = Open(originals);
        var r = s.Stack.Execute(new RotateCommand([H(1), H(2), H(3)], new Point2(0.7, 0.3), 0.123456789));
        Assert.True(r.IsSuccess);
        Assert.Equal(1, s.Stack.UndoCount);
        Assert.True(s.IsDirty);
        var after = originals.Select(o => m.Find(o.Handle)!).ToList();
        Assert.All(originals.Zip(after), p => Assert.NotEqual(p.First, p.Second));
        s.Stack.Undo();
        Assert.All(originals, o => Assert.Same(o, m.Find(o.Handle)));
        s.Stack.Redo();
        Assert.All(originals.Zip(after), p => Assert.Equal(Points(p.Second), Points(m.Find(p.First.Handle)!)));
        Assert.Equal(((InsertEntity)after[2]).Rotation, ((InsertEntity)m.Find(H(3))!).Rotation);

        // 저장 전 새 객체(임시 핸들)를 회전해도 같은 임시 핸들, 대응표로 바꿔도 따라간다
        var (s2, m2) = Open();
        s2.Stack.Execute(new AddLineCommand(s2, new Point2(0, 0), new Point2(5, 0)));
        var temp = m2.ModelSpace[0].Handle;
        s2.Stack.Execute(new RotateCommand([temp], Origin, 1));
        Assert.Equal(temp, m2.ModelSpace[0].Handle);
        s2.ApplyHandleRemap(new Dictionary<Handle, Handle> { [temp] = H(0x500) });
        s2.Stack.Undo();
        s2.Stack.Redo();
        Assert.Equal(H(0x500), m2.ModelSpace[0].Handle);
        Assert.Single(m2.ModelSpace);
    }

    [Fact]
    [Trait("AC", "AC-130")]
    [Trait("AC", "AC-138")]
    [Trait("AC", "AC-146")]
    [Trait("AC", "AC-158")]
    [Trait("Category", "ReadOnly")]
    [Trait("Plan", "N-C10")]
    public void AC130_ReadOnlySession_AllNewCommands_DocumentReadOnly()
    {
        var m = NewModel(Line(1, Wall));
        var s = Session(m, ReadOnlyReason.HandleSeedInvalid);
        var cmds = new IEditCommand[]
        {
            new RotateCommand([H(1)], Origin, 1),
            new AddCircleCommand(s, Origin, 5),
            new AddArcCommand(s, new Point2(10, 0), new Point2(0, 10), new Point2(-10, 0)),
            new ChangeColorLinetypeCommand([H(1)], 1, null),
        };
        foreach (var c in cmds)
        {
            Assert.Equal(ErrorCode.DocumentReadOnly, s.Stack.Execute(c).Error);
        }

        Assert.Equal(0, s.Stack.UndoCount);
        Assert.Equal(Line(1, Wall), m.Find(H(1)));
        Assert.Single(m.ModelSpace);
    }

    [Fact]
    [Trait("AC", "AC-133")]
    [Trait("AC", "AC-137")]
    [Trait("Plan", "N-C11")]
    public void AC133_AddCircle_CurrentLayer_TempId_ByLayer_LockedAndMissingLayer()
    {
        var (s, m) = Open();
        s.SetCurrentLayer(Wall);
        Assert.True(s.Stack.Execute(new AddCircleCommand(s, new Point2(5, 5), 10)).IsSuccess);
        var c = Assert.IsType<CircleEntity>(Assert.Single(m.ModelSpace));
        Assert.Equal((new Point2(5, 5), 10.0, Wall), (c.Center, c.Radius, c.Layer));
        Assert.Equal((CadColor.ByLayer, "ByLayer"), (c.Color, c.Linetype));
        Assert.True(c.Handle.IsTemporary);

        // 잠김
        var (s2, m2) = Open();
        s2.SetCurrentLayer(Locked);
        Assert.Equal(ErrorCode.LayerLocked, s2.Stack.Execute(new AddCircleCommand(s2, Origin, 1)).Error);
        Assert.Empty(m2.ModelSpace);

        // 현재 레이어가 도면에 없음(헤더만 바꿈)
        var (s3, _) = Open();
        s3.Model.Header = s3.Model.Header with { CurrentLayer = "NOPE" };
        Assert.Equal(ErrorCode.LayerNotFound, s3.Stack.Execute(new AddCircleCommand(s3, Origin, 1)).Error);

        // 꺼짐·동결이어도 생성
        var layers = new[] { Ents.Lay("0"), Ents.Lay("OFF", on: false), Ents.Lay("FRZ", frozen: true) };
        foreach (var name in new[] { "OFF", "FRZ" })
        {
            var model = Ents.Doc([], null, layers);
            var sess = new EditSession(model);
            sess.SetCurrentLayer(name);
            Assert.True(sess.Stack.Execute(new AddCircleCommand(sess, Origin, 2)).IsSuccess);
            Assert.Single(model.ModelSpace);
        }
    }

    [Theory]
    [InlineData(0.0, false)]
    [InlineData(-1.0, false)]
    [InlineData(double.NaN, false)]
    [InlineData(double.PositiveInfinity, false)]
    [InlineData(double.NegativeInfinity, false)]
    [InlineData(1e9, true)]
    [InlineData(1000000001.0, false)]
    [InlineData(1e-9, true)]
    [Trait("AC", "AC-136")]
    [Trait("Plan", "N-C12")]
    public void AC136_AddCircle_RadiusBounds(double radius, bool ok)
    {
        var (s, m) = Open();
        var r = s.Stack.Execute(new AddCircleCommand(s, Origin, radius));
        Assert.Equal(ok, r.IsSuccess);
        Assert.Equal(ok ? 1 : 0, m.ModelSpace.Count);
        if (!ok)
        {
            Assert.Equal(ErrorCode.InvalidArgument, r.Error);
        }
    }

    [Fact]
    [Trait("AC", "AC-139")]
    [Trait("Plan", "N-C13")]
    public void AC139_AddCircle_UndoRedo_SameHandleAndCoords_TwoStepsForTwoCircles()
    {
        var (s, m) = Open();
        s.Stack.Execute(new AddCircleCommand(s, new Point2(1, 2), 3));
        var first = (CircleEntity)m.ModelSpace[0];
        s.Stack.Execute(new AddCircleCommand(s, new Point2(4, 5), 6));
        Assert.Equal(2, s.Stack.UndoCount);
        s.Stack.Undo();
        s.Stack.Undo();
        Assert.Empty(m.ModelSpace);
        s.Stack.Redo();
        Assert.Equal(first, m.ModelSpace[0]);
        Assert.NotEqual(first.Handle, NewIdAfter(s));
    }

    private static Handle NewIdAfter(EditSession s) => s.NewTempId();

    private static (double Err, double R) Dist(ArcGeometry g, params Point2[] pts)
    {
        var worst = 0.0;
        foreach (var p in pts)
        {
            var d = Math.Sqrt(Math.Pow(p.X - g.Center.X, 2) + Math.Pow(p.Y - g.Center.Y, 2));
            worst = Math.Max(worst, Math.Abs(d - g.Radius));
        }

        return (worst, g.Radius);
    }

    private static bool OnArc(ArcGeometry g, Point2 p)
    {
        var a = Math.Atan2(p.Y - g.Center.Y, p.X - g.Center.X);
        if (a < 0)
        {
            a += 2 * Math.PI;
        }

        var d = (a - g.StartAngle + (4 * Math.PI)) % (2 * Math.PI);
        var sweep = (g.EndAngle - g.StartAngle + (4 * Math.PI)) % (2 * Math.PI);
        return d <= sweep + 1e-9;
    }

    [Fact]
    [Trait("AC", "AC-140")]
    [Trait("Plan", "N-C14")]
    public void AC140_ArcGeometry_Semicircle()
    {
        var (a, b, c) = (new Point2(10, 0), new Point2(0, 10), new Point2(-10, 0));
        var g = ArcGeometry.FromThreePoints(a, b, c, 0.001, 1e9)!.Value;
        NearP(Origin, g.Center);
        Assert.Equal(10, g.Radius, 9);
        Assert.Equal(0, g.StartAngle, 12);
        Assert.Equal(Math.PI, g.EndAngle, 12);
        Assert.True(Dist(g, a, b, c).Err <= Err(10));
        Assert.True(OnArc(g, b));
    }

    [Fact]
    [Trait("AC", "AC-141")]
    [Trait("Plan", "N-C15")]
    public void AC141_ArcGeometry_ClockwiseInput_SameArc_ReverseOrderSameArc()
    {
        var ccw = ArcGeometry.FromThreePoints(new Point2(10, 0), new Point2(0, 10), new Point2(-10, 0))!.Value;
        var cw = ArcGeometry.FromThreePoints(new Point2(-10, 0), new Point2(0, 10), new Point2(10, 0))!.Value;
        NearP(ccw.Center, cw.Center);
        Assert.Equal(ccw.Radius, cw.Radius, 9);
        Assert.Equal(ccw.StartAngle, cw.StartAngle, 12);
        Assert.Equal(ccw.EndAngle, cw.EndAngle, 12);
        Assert.Equal(0, cw.StartAngle);
        Assert.Equal(Math.PI, cw.EndAngle, 12);
    }

    [Fact]
    [Trait("AC", "AC-142")]
    [Trait("Plan", "N-C16")]
    public void AC142_ArcGeometry_BigArc_270Deg_And350Deg()
    {
        var b = new Point2(0, -10);
        var g = ArcGeometry.FromThreePoints(new Point2(10, 0), b, new Point2(0, 10))!.Value;
        NearP(Origin, g.Center);
        Assert.Equal(10, g.Radius, 9);
        Assert.Equal(Math.PI / 2, g.StartAngle, 12);
        Assert.Equal(0, g.EndAngle, 12);
        var sweep = (g.EndAngle - g.StartAngle + (2 * Math.PI)) % (2 * Math.PI);
        Assert.Equal(g.Radius * 3 * Math.PI / 2, g.Radius * sweep, 8);
        Assert.True(OnArc(g, b));

        // 350도: A=5도, C=355도... 경유 180도 (반시계 5 -> 355)
        Point2 P(double deg) => new(10 * Math.Cos(Ents.Rad(deg)), 10 * Math.Sin(Ents.Rad(deg)));
        var g2 = ArcGeometry.FromThreePoints(P(5), P(180), P(355))!.Value;
        Assert.Equal(10, g2.Radius, 9);
        var sweep2 = (g2.EndAngle - g2.StartAngle + (2 * Math.PI)) % (2 * Math.PI);
        Assert.Equal(Ents.Rad(350), sweep2, 9);
        Assert.True(OnArc(g2, P(180)));
    }

    [Fact]
    [Trait("AC", "AC-143")]
    [Trait("Plan", "N-C17")]
    public void AC143_ArcGeometry_Boundaries()
    {
        // (a) C와 직선 AB 거리
        Assert.Null(ArcGeometry.FromThreePoints(new Point2(0, 0), new Point2(10, 0), new Point2(5, 0.001)));
        Assert.NotNull(ArcGeometry.FromThreePoints(new Point2(0, 0), new Point2(10, 0), new Point2(5, 0.0011)));
        // (b) 두 점 거리
        var p = new Point2(0, 0);
        var far = new Point2(0, 20);
        var q = new Point2(10, 10);
        var near = new Point2(0.001, 0);
        var nearOk = new Point2(0.0011, 0);
        Assert.Null(ArcGeometry.FromThreePoints(p, near, q));   // A-B
        Assert.NotNull(ArcGeometry.FromThreePoints(p, nearOk, q));
        Assert.Null(ArcGeometry.FromThreePoints(p, q, new Point2(0.001, 0))); // A-C
        Assert.Null(ArcGeometry.FromThreePoints(q, p, new Point2(0.001, 0)));
        Assert.Null(ArcGeometry.FromThreePoints(p, far, new Point2(0, 20.001))); // B-C
        Assert.NotNull(ArcGeometry.FromThreePoints(new Point2(10, 20), new Point2(0, 20), new Point2(0, 20.0011)));
        Assert.Null(ArcGeometry.FromThreePoints(p, p, q));
        // (c) 외접 반지름: 작은 호는 허용, 1e9 초과는 null(경계 1e9 자체는 부동소수 오차로 직접 만들기 어려워 양쪽에서 확인)
        Point2 OnCircle(double r, double deg) => new(r * Math.Cos(Ents.Rad(deg)), r * Math.Sin(Ents.Rad(deg)));
        foreach (var (r, ok) in new[] { (0.99e9, true), (1.01e9, false) })
        {
            var g = ArcGeometry.FromThreePoints(OnCircle(r, 89.9999), OnCircle(r, 90), OnCircle(r, 90.0001));
            Assert.Equal(ok, g is not null);
        }

        // (d) 완전 일직선
        Assert.Null(ArcGeometry.FromThreePoints(new Point2(0, 0), new Point2(5, 5), new Point2(10, 10)));
        Assert.Null(ArcGeometry.FromThreePoints(new Point2(0, 0), new Point2(10, 10), new Point2(5, 5)));

        // 명령으로는 DegenerateGeometry, 도면 불변
        var (s, m) = Open();
        var r2 = s.Stack.Execute(new AddArcCommand(s, new Point2(0, 0), new Point2(5, 5), new Point2(10, 10)));
        Assert.Equal(ErrorCode.DegenerateGeometry, r2.Error);
        Assert.Empty(m.ModelSpace);
        Assert.False(s.IsDirty);
    }

    [Theory]
    [InlineData(1e6)]
    [InlineData(1e9)]
    [Trait("AC", "AC-140")]
    [Trait("AC", "AC-143")]
    [Trait("Plan", "N-C18")]
    public void AC140_ArcGeometry_LargeCoordinates_Stable(double shift)
    {
        var baseA = new Point2(10, 0);
        var baseB = new Point2(0, -10);
        var baseC = new Point2(0, 10);
        var reference = ArcGeometry.FromThreePoints(baseA, baseB, baseC)!.Value;
        Point2 S(Point2 p) => new(p.X + shift, p.Y + shift);
        var g = ArcGeometry.FromThreePoints(S(baseA), S(baseB), S(baseC))!.Value;
        Assert.InRange(Math.Abs(g.Center.X - (reference.Center.X + shift)), 0, 1e-6 * reference.Radius);
        Assert.InRange(Math.Abs(g.Center.Y - (reference.Center.Y + shift)), 0, 1e-6 * reference.Radius);
        Assert.Equal(reference.Radius, g.Radius, 6);
        Assert.True(Dist(g, S(baseA), S(baseB), S(baseC)).Err <= Err(g.Radius, shift) + 1e-12);
        Assert.Equal(reference.StartAngle, g.StartAngle, 6);
        Assert.Equal(reference.EndAngle, g.EndAngle, 6);

        var cw = ArcGeometry.FromThreePoints(S(baseC), S(baseB), S(baseA))!.Value;
        Assert.Equal(g.StartAngle, cw.StartAngle, 9);
        Assert.Equal(g.EndAngle, cw.EndAngle, 9);
    }

    [Fact]
    [Trait("AC", "AC-136")]
    [Trait("AC", "AC-143")]
    [Trait("Plan", "N-C19")]
    public void AC136_AddArc_NonFinite_InvalidArgument_NegativeZeroOk()
    {
        var good = new[] { new Point2(10, 0), new Point2(0, 10), new Point2(-10, 0) };
        foreach (var bad in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            for (var i = 0; i < 3; i++)
            {
                foreach (var axis in new[] { 0, 1 })
                {
                    var pts = (Point2[])good.Clone();
                    pts[i] = axis == 0 ? pts[i] with { X = bad } : pts[i] with { Y = bad };
                    var (s, m) = Open();
                    Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(new AddArcCommand(s, pts[0], pts[1], pts[2])).Error);
                    Assert.Empty(m.ModelSpace);
                }
            }
        }

        var (s2, m2) = Open();
        Assert.True(s2.Stack.Execute(new AddArcCommand(s2, new Point2(10, -0.0), new Point2(-0.0, 10), new Point2(-10, -0.0))).IsSuccess);
        var arc = (ArcEntity)m2.ModelSpace[0];
        Assert.False(double.IsNegative(arc.StartAngle));
        Assert.False(double.IsNegative(arc.Center.X) && arc.Center.X == 0);
    }

    [Fact]
    [Trait("AC", "AC-145")]
    [Trait("AC", "AC-147")]
    [Trait("Plan", "N-C20")]
    public void AC145_AddArc_TempId_CurrentLayer_Locked_UndoRedo_TwoSteps()
    {
        var (s, m) = Open();
        s.SetCurrentLayer(Wall);
        Assert.True(s.Stack.Execute(new AddArcCommand(s, new Point2(10, 0), new Point2(0, 10), new Point2(-10, 0))).IsSuccess);
        var a = Assert.IsType<ArcEntity>(Assert.Single(m.ModelSpace));
        Assert.True(a.Handle.IsTemporary);
        Assert.Equal(Wall, a.Layer);
        Assert.Equal((CadColor.ByLayer, "ByLayer"), (a.Color, a.Linetype));
        s.Stack.Execute(new AddArcCommand(s, new Point2(-10, 0), new Point2(0, 10), new Point2(10, 0)));
        Assert.Equal(2, s.Stack.UndoCount);
        s.Stack.Undo();
        s.Stack.Undo();
        Assert.Empty(m.ModelSpace);
        s.Stack.Redo();
        Assert.Equal(a, m.ModelSpace[0]);

        var (s2, m2) = Open();
        s2.SetCurrentLayer(Locked);
        Assert.Equal(ErrorCode.LayerLocked, s2.Stack.Execute(new AddArcCommand(s2, new Point2(10, 0), new Point2(0, 10), new Point2(-10, 0))).Error);
        Assert.Empty(m2.ModelSpace);
    }

    [Theory]
    [InlineData(0, ColorKind.ByBlock)]
    [InlineData(1, ColorKind.Aci)]
    [InlineData(255, ColorKind.Aci)]
    [InlineData(256, ColorKind.ByLayer)]
    [Trait("AC", "AC-149")]
    [Trait("AC", "AC-150")]
    [Trait("Plan", "N-C21")]
    public void AC149_ChangeColor_ValidIndices_Succeed_RoundTrip_OtherPropsSame(int index, ColorKind kind)
    {
        var e = Line(1, Wall) with { Color = CadColor.FromAci(5), Linetype = "Continuous" };
        var (s, m) = Open(e);
        Assert.True(s.Stack.Execute(new ChangeColorLinetypeCommand([H(1)], index, null)).IsSuccess);
        var r = (LineEntity)m.Find(H(1))!;
        Assert.Equal(kind, r.Color.Kind);
        Assert.Equal(index, r.Color.ToIndex());
        Assert.Equal(CadColor.FromIndex(index), r.Color);
        Assert.Equal(e with { Color = r.Color }, r);
    }

    [Fact]
    [Trait("AC", "AC-149")]
    [Trait("AC", "AC-150")]
    [Trait("Plan", "N-C21")]
    public void AC150_ChangeColor_OutOfRangeAndBothNull_InvalidArgument_TrueColorToIndexNull()
    {
        var (s, m) = Open(Line(1));
        foreach (var bad in new int[] { -1, 257, int.MinValue, int.MaxValue })
        {
            Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(new ChangeColorLinetypeCommand([H(1)], bad, null)).Error);
        }

        Assert.Equal(ErrorCode.InvalidArgument, s.Stack.Execute(new ChangeColorLinetypeCommand([H(1)], null, null)).Error);
        Assert.Equal(Line(1), m.Find(H(1)));
        Assert.False(s.IsDirty);
        Assert.Null(CadColor.FromRgb(1, 2, 3).ToIndex());
        Assert.Throws<ArgumentOutOfRangeException>(() => CadColor.FromIndex(257));
        Assert.Throws<ArgumentOutOfRangeException>(() => CadColor.FromIndex(-1));
    }

    [Fact]
    [Trait("AC", "AC-151")]
    [Trait("Plan", "N-C22")]
    public void AC151_AvailableLinetypes_AlwaysThreeDefaults_MergedCaseInsensitive_NothingCreated()
    {
        var m = NewModel();
        Assert.Empty(m.Linetypes);
        Assert.Equal(["ByLayer", "ByBlock", "Continuous"], m.AvailableLinetypes());
        m.Linetypes = ["continuous", "DASHED", "dashed", "CENTER", "bylayer"];
        Assert.Equal(["ByLayer", "ByBlock", "Continuous", "DASHED", "CENTER"], m.AvailableLinetypes());
        Assert.Equal(["continuous", "DASHED", "dashed", "CENTER", "bylayer"], m.Linetypes); // 읽기만 한다
    }

    [Fact]
    [Trait("AC", "AC-152")]
    [Trait("AC", "AC-153")]
    [Trait("Category", "Regression")]
    [Trait("Plan", "N-C23")]
    public void AC152_ChangeLinetype_UnknownRejected_CaseInsensitiveCanonical()
    {
        var (s, m) = Open(Line(1));
        m.Linetypes = ["DASHED"];
        var r = s.Stack.Execute(new ChangeColorLinetypeCommand([H(1)], null, "NOSUCH"));
        Assert.Equal(ErrorCode.LinetypeNotFound, r.Error);
        Assert.Equal(Line(1), m.Find(H(1)));
        Assert.False(s.Stack.CanUndo);
        Assert.False(s.IsDirty);

        Assert.True(s.Stack.Execute(new ChangeColorLinetypeCommand([H(1)], null, "dashed")).IsSuccess);
        Assert.Equal("DASHED", m.Find(H(1))!.Linetype);
        Assert.Equal(["DASHED"], m.Linetypes);
    }

    [Fact]
    [Trait("AC", "AC-154")]
    [Trait("Plan", "N-C24")]
    public void AC154_ChangeColorLinetype_MultiObject_OneStep_UndoRestoresEachPrevious_PartialNull()
    {
        var a = Line(1, Wall) with { Color = CadColor.FromAci(1), Linetype = "ByLayer" };
        var b = Line(2, Wall) with { Color = CadColor.FromAci(2), Linetype = "DASHED" };
        var (s, m) = Open(a, b);
        m.Linetypes = ["DASHED", "CENTER"];
        Assert.True(s.Stack.Execute(new ChangeColorLinetypeCommand([H(1), H(2)], 3, "CENTER")).IsSuccess);
        Assert.Equal(1, s.Stack.UndoCount);
        Assert.All(new[] { H(1), H(2) }, h => Assert.Equal((CadColor.FromAci(3), "CENTER"), (m.Find(h)!.Color, m.Find(h)!.Linetype)));
        s.Stack.Undo();
        Assert.Equal(a, m.Find(H(1)));
        Assert.Equal(b, m.Find(H(2)));
        s.Stack.Redo();
        Assert.Equal("CENTER", m.Find(H(2))!.Linetype);
        s.Stack.Undo();

        s.Stack.Execute(new ChangeColorLinetypeCommand([H(1), H(2)], 9, null));
        Assert.Equal((CadColor.FromAci(9), "ByLayer"), (m.Find(H(1))!.Color, m.Find(H(1))!.Linetype));
        Assert.Equal("DASHED", m.Find(H(2))!.Linetype);
        s.Stack.Undo();
        s.Stack.Execute(new ChangeColorLinetypeCommand([H(1), H(2)], null, "CENTER"));
        Assert.Equal(CadColor.FromAci(1), m.Find(H(1))!.Color);
        Assert.Equal(CadColor.FromAci(2), m.Find(H(2))!.Color);
    }

    [Fact]
    [Trait("AC", "AC-155")]
    [Trait("Plan", "N-C25")]
    public void AC155_ChangeColor_LockedSkipped_AllLockedEmptyTarget()
    {
        var (s, m) = Open(Line(1, Wall), Line(2, Locked));
        var cmd = new ChangeColorLinetypeCommand([H(1), H(2)], 1, null);
        Assert.True(s.Stack.Execute(cmd).IsSuccess);
        Assert.Equal(1, cmd.SkippedLocked);
        Assert.Equal(Line(2, Locked), m.Find(H(2)));
        Assert.Equal([H(1)], cmd.TouchedHandles);

        var (s2, m2) = Open(Line(2, Locked));
        Assert.Equal(ErrorCode.EmptyTarget, s2.Stack.Execute(new ChangeColorLinetypeCommand([H(2)], 1, null)).Error);
        Assert.Equal(Line(2, Locked), m2.Find(H(2)));
        Assert.False(s2.IsDirty);
    }

    [Fact]
    [Trait("AC", "AC-156")]
    [Trait("Plan", "N-C26")]
    public void AC156_ChangeColor_AllSame_NoChange_PartialSame_OnlyDifferentTouched()
    {
        var a = Line(1, Wall) with { Color = CadColor.FromAci(1), Linetype = "ByLayer" };
        var b = Line(2, Wall) with { Color = CadColor.FromAci(2), Linetype = "ByLayer" };
        var (s, m) = Open(a, b);
        var r = s.Stack.Execute(new ChangeColorLinetypeCommand([H(1)], 1, "ByLayer"));
        Assert.Equal(ErrorCode.NoChange, r.Error);
        Assert.False(s.Stack.CanUndo);
        Assert.False(s.IsDirty);

        var cmd = new ChangeColorLinetypeCommand([H(1), H(2)], 1, null);
        Assert.True(s.Stack.Execute(cmd).IsSuccess);
        Assert.Equal([H(2)], cmd.TouchedHandles);
        Assert.DoesNotContain(H(1), s.PendingSaveHandles);
        s.Stack.Undo();
        Assert.Equal(b, m.Find(H(2)));
        Assert.Equal(a, m.Find(H(1)));
    }

    [Theory]
    [MemberData(nameof(SampleIndexes))]
    [Trait("AC", "AC-157")]
    [Trait("Plan", "N-C27")]
    public void AC157_ChangeColor_EachKind_WithStyleOnly(int idx)
    {
        var e = Samples()[idx];
        var (s, m) = Open(e);
        Assert.True(s.Stack.Execute(new ChangeColorLinetypeCommand([e.Handle], 5, "Continuous")).IsSuccess);
        var r = m.Find(e.Handle)!;
        Assert.Equal((CadColor.FromAci(5), "Continuous"), (r.Color, r.Linetype));
        Assert.Equal(e with { Color = r.Color, Linetype = r.Linetype }, r);
        if (e is InsertEntity ins)
        {
            Assert.Equal(ins.Attributes, ((InsertEntity)r).Attributes);
        }
    }

    [Fact]
    [Trait("AC", "AC-157")]
    [Trait("Plan", "N-C27")]
    public void AC157_ChangeColor_TrueColorToAci_UnsupportedAndDimensionExcludedBySetting()
    {
        var tc = Line(1, Wall) with { Color = CadColor.FromRgb(10, 20, 30) };
        var (s, m) = Open(tc);
        s.Stack.Execute(new ChangeColorLinetypeCommand([H(1)], 7, null));
        Assert.Equal(new CadColor(ColorKind.Aci, 7), m.Find(H(1))!.Color);

        var dim = new DimensionEntity(H(2), "0", CadColor.ByLayer, "ByLayer", "Linear", [new Point2(0, 0)], 4, null, "*D1", Vector2.Zero);
        var un = new UnsupportedEntity(H(3), "0", CadColor.ByLayer, "ByLayer", "ACAD_PROXY", null);
        var (s2, m2) = Open(dim, un, Line(4));
        var cmd = new ChangeColorLinetypeCommand([H(2), H(3), H(4)], 1, null) { StyleSupportsDimension = false };
        Assert.True(s2.Stack.Execute(cmd).IsSuccess);
        Assert.Equal(dim, m2.Find(H(2)));
        Assert.Equal(un, m2.Find(H(3)));
        Assert.Equal(1, cmd.SkippedUnsupported["Dimension"]);
        Assert.Equal(1, cmd.SkippedUnsupported["ACAD_PROXY"]);

        var (s3, _) = Open(dim);
        Assert.Equal(ErrorCode.InvalidTarget, s3.Stack.Execute(new ChangeColorLinetypeCommand([H(2)], 1, null) { StyleSupportsDimension = false }).Error);
        var (s4, m4) = Open(dim);
        Assert.True(s4.Stack.Execute(new ChangeColorLinetypeCommand([H(2)], 1, null)).IsSuccess);
        Assert.Equal(CadColor.FromAci(1), m4.Find(H(2))!.Color);
    }

    [Fact]
    [Trait("AC", "AC-159")]
    [Trait("Plan", "N-C28")]
    public void AC159_ChangeColor_UndoRedo_OneStep_HandlesUnchanged_ColorLookupFollows()
    {
        var a = Line(1, Wall) with { Color = CadColor.FromAci(4) };
        var (s, m) = Open(a);
        s.Stack.Execute(new ChangeColorLinetypeCommand([H(1)], 1, null));
        Assert.Equal(CadColor.FromAci(1), m.Find(H(1))!.Color);
        s.Stack.Undo();
        Assert.Equal(CadColor.FromAci(4), m.Find(H(1))!.Color);
        s.Stack.Redo();
        Assert.Equal(CadColor.FromAci(1), m.Find(H(1))!.Color);
        Assert.Equal(1, s.Stack.UndoCount);

        var (s2, m2) = Open();
        s2.Stack.Execute(new AddLineCommand(s2, new Point2(0, 0), new Point2(5, 0)));
        var temp = m2.ModelSpace[0].Handle;
        s2.Stack.Execute(new ChangeColorLinetypeCommand([temp], 2, null));
        s2.ApplyHandleRemap(new Dictionary<Handle, Handle> { [temp] = H(0x700) });
        s2.Stack.Undo();
        Assert.Equal(CadColor.ByLayer, m2.Find(H(0x700))!.Color);
        s2.Stack.Redo();
        Assert.Equal(CadColor.FromAci(2), m2.Find(H(0x700))!.Color);
    }

    [Fact]
    [Trait("AC", "AC-160")]
    [Trait("Plan", "N-C29")]
    public void AC160_Compare_ColorOnlyAndLinetypeOnly_ChangedUnlessGeometryOnly()
    {
        CompareResult Cmp(DrawingModel a, DrawingModel b, bool geoOnly = false) =>
            new CompareEngine().Compare(a, b, new CompareOptions { GeometryOnly = geoOnly }, null, CancellationToken.None);

        var before = Line(1, "0") with { Color = CadColor.ByLayer, Linetype = "ByLayer" };
        var colored = before with { Color = CadColor.FromAci(1) };
        var dashed = before with { Linetype = "DASHED" };

        var rc = Cmp(Ents.Doc(before), Ents.Doc(colored));
        Assert.Equal(1, rc.Counts.Changed);
        Assert.Contains(rc.Diffs.Single().Changes, c => c.Key == PropertyKey.Color);
        var rl = Cmp(Ents.Doc(before), Ents.Doc(dashed));
        Assert.Equal(1, rl.Counts.Changed);
        Assert.Contains(rl.Diffs.Single().Changes, c => c.Key == PropertyKey.Linetype);
        Assert.Equal(1, Cmp(Ents.Doc(before), Ents.Doc(colored), true).Counts.Unchanged);
        Assert.Equal(1, Cmp(Ents.Doc(before), Ents.Doc(dashed), true).Counts.Unchanged);
    }

    [Fact]
    [Trait("AC", "AC-174")]
    [Trait("Category", "Security")]
    [Trait("Plan", "N-C30")]
    public void AC174_NewCommands_NoCoordinatesInNamesOrErrors_NoNetworkReference()
    {
        var (s, _) = Open(Line(1, Wall));
        var secret = new Point2(123456.789, 987654.321);
        IEditCommand[] cmds =
        [
            new RotateCommand([H(1)], secret, 0.5),
            new AddCircleCommand(s, secret, 77.7),
            new AddArcCommand(s, secret, new Point2(secret.X + 5, secret.Y + 5), new Point2(secret.X + 10, secret.Y)),
            new ChangeColorLinetypeCommand([H(1)], 3, null),
        ];
        foreach (var c in cmds)
        {
            Assert.DoesNotContain("123456", c.Name);
            Assert.DoesNotContain("987654", c.Name);
            var r = s.Stack.Execute(c);
            Assert.DoesNotContain("123456", r.Error?.ToString() ?? string.Empty);
        }

        var network = new[] { "System.Net.Http", "System.Net.Sockets", "System.Net.Requests", "System.Net.WebClient", "System.Net.WebSockets", "System.Net.Mail", "System.Net.Security" };
        Assert.DoesNotContain(typeof(RotateCommand).Assembly.GetReferencedAssemblies(), a => network.Contains(a.Name!));
        Assert.DoesNotContain(typeof(RotateCommand).Assembly.GetReferencedAssemblies(), a => a.Name!.StartsWith("ACadSharp", StringComparison.Ordinal));
    }
}
