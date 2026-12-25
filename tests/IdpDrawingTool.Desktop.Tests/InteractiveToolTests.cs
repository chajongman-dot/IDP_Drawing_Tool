using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>단위 ④ 대화형 도구: 회전(R)·원(O)·호(A)의 상태 기계·미리보기·안내·오류(test-plan 1.7.4 N-T01~N-T14). 가상 도면만 쓴다.</summary>
public class InteractiveToolTests
{
    private static DrawingModel MixedModel() => Sample.Model(
    [
        Sample.Line(1, 0, 0, 30, 0),
        Sample.Line(2, 0, 10, 30, 10),
        Sample.Line(3, 0, 20, 30, 20, Sample.Locked),
        new UnsupportedEntity(Sample.H(4), Sample.Outline, CadColor.ByLayer, "ByLayer", "ACAD_PROXY", new Extents2(new Point2(0, 0), new Point2(1, 1))),
    ]);

    private static async Task<Harness> OpenedAsync(ReadOnlyReason? readOnly = null, DrawingModel? model = null)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("도구.dwg", Sample.Doc(model ?? Sample.TwelveKinds(), readOnly)));
        Harness.Pump();
        return h;
    }

    private static LineEntity Line(DrawingViewModel d, ulong h) => (LineEntity)d.Model.Find(Sample.H(h))!;

    private static void AssertNear(Point2 expected, Point2 actual) =>
        Assert.True(Math.Abs(expected.X - actual.X) < 1e-9 && Math.Abs(expected.Y - actual.Y) < 1e-9, $"{expected} != {actual}");

    private static void HotKey(Harness h, PhysicalKey physical, Key key, RawInputModifiers mods = RawInputModifiers.None, string? symbol = null)
    {
        h.Find<DrawingCanvas>("Canvas.Main").Focus();
        h.Window.KeyPress(key, mods, physical, symbol);
        h.Window.KeyRelease(key, mods, physical, symbol);
        Harness.Pump();
    }

    // ---- 회전 ------------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-121")]
    [Trait("Plan", "N-T01")]
    public async Task S4_AC121_Rotate_SkipsSelectionWhenSelected_OtherwiseAsksFirst_PromptsPerStage()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Vm.StartEditCommand.Execute("Rotate");
        Assert.Equal(EditStage.SelectObjects, d.Edit.Stage);
        Assert.Equal(Strings.Format("prompt.selectThenEnter", ("command", Strings.Get("tool.rotate"))), d.Prompt);
        d.Session.Selection.Set([Sample.H(1)]);
        d.Edit.Enter();
        Assert.Equal(EditStage.BasePoint, d.Edit.Stage);
        Assert.Equal(Strings.Get("prompt.rotateBase"), d.Prompt);
        Assert.True(d.Edit.NeedsPoint);
        d.Edit.Cancel();

        h.Vm.StartEditCommand.Execute("Rotate"); // 선택이 있으면 선택 단계를 건너뛴다.
        Assert.Equal(EditStage.BasePoint, d.Edit.Stage);
        Assert.True(d.Edit.SubmitPoint(new Point2(0, 0)));
        Assert.Equal(EditStage.RotateAngle, d.Edit.Stage);
        Assert.Equal(Strings.Get("prompt.rotateAngle"), d.Prompt);
        Assert.Equal(Strings.Get("prompt.placeholder.angle"), d.Edit.InputPlaceholder);
        Assert.True(d.Edit.SubmitPoint(new Point2(10, 0)));
        Assert.Equal(EditStage.RotateEnd, d.Edit.Stage);
        Assert.Equal(Strings.Get("prompt.rotateEnd"), d.Prompt);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-122")]
    [Trait("AC", "AC-123")]
    [Trait("Plan", "N-T02")]
    public async Task S4_AC123_Rotate_TypedAngleAndMouseAngle_PreviewDoesNotChangeModel_UndoOneStep()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Rotate");
        d.Edit.SubmitPoint(new Point2(0, 0));

        // 숫자 입력은 Enter 전에도 유령 미리보기, 지우면 사라진다. 모델은 바뀌지 않는다.
        d.Edit.InputText = "30";
        Assert.Equal(30, d.Edit.PreviewRotationDegrees!.Value, 9);
        Assert.Contains(Sample.H(1), d.Edit.GhostHandles);
        Assert.Contains("+30.000", d.Edit.PreviewLabel, StringComparison.Ordinal);
        Assert.Equal(new Point2(30, 0), Line(d, 1).End);
        d.Edit.InputText = string.Empty;
        Assert.Null(d.Edit.PreviewRotationDegrees);

        // 마우스: 시작 방향 (10,0) → 끝 방향 (0,10) = +90.
        d.Edit.SubmitPoint(new Point2(10, 0));
        d.UpdateCursor(new Point2(0, 10));
        Assert.Equal(90, d.Edit.PreviewRotationDegrees!.Value, 9);
        Assert.Equal(new Point2(30, 0), Line(d, 1).End);
        Assert.False(d.CanUndo);
        d.Edit.InputText = "-45"; // 숫자 입력이 마우스 지정을 대체한다.
        Assert.Equal(-45, d.Edit.PreviewRotationDegrees!.Value, 9);
        d.Edit.InputText = string.Empty;
        Assert.True(d.Edit.SubmitPoint(new Point2(0, 10)));
        AssertNear(new Point2(0, 30), Line(d, 1).End);
        Assert.False(d.Edit.IsActive);
        Assert.Contains(Sample.H(1), d.Session.Selection.Handles); // 선택 유지
        Assert.Equal(Strings.Format("status.rotated", ("n", 1), ("angle", "90.000")), h.Vm.StatusMessage);
        Assert.Equal(1, d.Session.Stack.UndoCount);
        d.Undo();
        Assert.Equal(new Point2(30, 0), Line(d, 1).End);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-122")]
    [Trait("Plan", "N-T02")]
    public async Task S4_AC122_Rotate_TypedNumbers_CounterClockwisePositive_NegativeClockwise_Decimal()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Rotate");
        Assert.True(h.Vm.SubmitInput("0,0"));
        Assert.True(h.Vm.SubmitInput("-90"));
        AssertNear(new Point2(0, -30), Line(d, 1).End);
        Assert.Equal(Strings.Format("status.rotated", ("n", 1), ("angle", "-90.000")), h.Vm.StatusMessage);

        h.Vm.StartEditCommand.Execute("Rotate");
        Assert.True(h.Vm.SubmitInput("@0,0")); // 기준점은 점 입력 문법을 따른다.
        Assert.True(h.Vm.SubmitInput("90.5"));
        Assert.Equal(0.5, Math.Atan2(Line(d, 1).End.Y, Line(d, 1).End.X) * 180 / Math.PI, 9); // -90 + 90.5
    }

    [AvaloniaTheory]
    [InlineData(0.001, false)]
    [InlineData(0.0011, true)]
    [Trait("AC", "AC-124")]
    [Trait("Plan", "N-T03")]
    public async Task S4_AC124_Rotate_DirectionPointTooCloseToPivot_Rejected_StageStays(double distance, bool accepted)
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Rotate");
        d.Edit.SubmitPoint(new Point2(5, 5));
        Assert.Equal(accepted, d.Edit.SubmitPoint(new Point2(5 + distance, 5))); // 시작 방향
        if (!accepted)
        {
            Assert.Equal(Strings.Get("err.rotateDirection"), d.Edit.ErrorText);
            Assert.Equal(EditStage.RotateAngle, d.Edit.Stage);
            Assert.True(d.Edit.IsActive);
            Assert.False(d.IsDirty);
            Assert.False(d.CanUndo);
            Assert.True(d.Edit.SubmitPoint(new Point2(15, 5))); // 다음 입력이 오면 오류를 지우고 이어 간다.
            Assert.Null(d.Edit.ErrorText);
        }

        Assert.Equal(EditStage.RotateEnd, d.Edit.Stage);
        Assert.Equal(distance <= 0.001, !d.Edit.SubmitPoint(new Point2(5, 5 + distance))); // 끝 방향도 같은 규칙
        Assert.Equal(distance > 0.001, !d.Edit.IsActive);
        if (distance <= 0.001)
        {
            Assert.Equal(EditStage.RotateEnd, d.Edit.Stage);
            Assert.False(d.CanUndo);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-126")]
    [Trait("Plan", "N-T04")]
    public async Task S4_AC126_Rotate_ZeroAndFullTurn_NoChange_450Is90_BadTextRejected()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Rotate");
        d.Edit.SubmitPoint(new Point2(0, 0));
        foreach (var text in new[] { "0", "360", "-720" })
        {
            Assert.False(h.Vm.SubmitInput(text), text);
            Assert.Equal(Strings.Get("err.NoChange.rotate"), d.Edit.ErrorText);
            Assert.Equal(EditStage.RotateAngle, d.Edit.Stage);
            Assert.False(d.CanUndo);
            Assert.False(d.IsDirty);
        }

        foreach (var text in new[] { "abc", "NaN", "∞", "1e5", string.Empty, "1,2", "90°°", "°", "@30" })
        {
            Assert.False(h.Vm.SubmitInput(text), text);
            Assert.Equal(Strings.Get("err.InvalidArgument.angle"), d.Edit.ErrorText);
            Assert.Equal(EditStage.RotateAngle, d.Edit.Stage);
            Assert.False(d.CanUndo);
        }

        foreach (var text in new[] { "1000000000001", "-1000000000001", "1000000000000.5", new string('9', 400) })
        {
            Assert.False(h.Vm.SubmitInput(text), text);
            Assert.Equal(Strings.Get("prompt.error.tooLarge"), d.Edit.ErrorText);
            Assert.Equal(EditStage.RotateAngle, d.Edit.Stage);
            Assert.False(d.CanUndo);
        }

        Assert.True(h.Vm.SubmitInput("450"));
        AssertNear(new Point2(0, 30), Line(d, 1).End);
        Assert.Equal(1, d.Session.Stack.UndoCount);
    }

    [AvaloniaTheory]
    [InlineData("90°")]
    [InlineData("-45°")]
    [InlineData("1000000000000")]
    [InlineData("-1000000000000°")]
    [Trait("AC", "AC-126")]
    [Trait("Plan", "N-T04")]
    public async Task S4_AC126_Rotate_DegreeSignAndMagnitudeBoundary_Accepted(string text)
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Rotate");
        d.Edit.SubmitPoint(new Point2(0, 0));
        Assert.True(h.Vm.SubmitInput(text), text);
        Assert.Equal(1, d.Session.Stack.UndoCount);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-126")]
    [Trait("Plan", "N-T04")]
    public async Task S4_AC126_Rotate_MouseDirectionsGivingZeroAngle_NoChange_StaysAtEndStage()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Rotate");
        d.Edit.SubmitPoint(new Point2(0, 0));
        d.Edit.SubmitPoint(new Point2(10, 0));
        Assert.False(d.Edit.SubmitPoint(new Point2(20, 0)));
        Assert.Equal(Strings.Get("err.NoChange.rotate"), d.Edit.ErrorText);
        Assert.Equal(EditStage.RotateEnd, d.Edit.Stage);
        Assert.False(d.CanUndo);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-127")]
    [Trait("AC", "AC-128")]
    [Trait("Plan", "N-T05")]
    public async Task S4_AC127_Rotate_SkipsLockedAndUnsupported_ReportsCounts_AllExcludedRefused()
    {
        using var h = await OpenedAsync(model: MixedModel());
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1), Sample.H(2), Sample.H(3), Sample.H(4)]);
        h.Vm.StartEditCommand.Execute("Rotate");
        Assert.Equal(EditStage.BasePoint, d.Edit.Stage);
        Assert.Equal(Strings.Format("prompt.warn.excludedKinds", ("command", Strings.Get("tool.rotate")), ("n", 1), ("kinds", Strings.Get("label.entityKind.Unsupported") + " 1")), d.Edit.WarningText); // 시작 때 제외 종류 안내
        d.Edit.SubmitPoint(new Point2(0, 0));
        Assert.True(h.Vm.SubmitInput("90"));
        AssertNear(new Point2(0, 30), Line(d, 1).End);
        AssertNear(new Point2(-10, 30), Line(d, 2).End);
        Assert.Equal(new Point2(30, 20), Line(d, 3).End); // 잠긴 레이어는 그대로
        var status = h.Vm.StatusMessage;
        Assert.Contains(Strings.Format("status.skippedLocked", ("n", 1)), status, StringComparison.Ordinal);
        Assert.Contains(Strings.Format("status.skippedUnsupported", ("n", 1), ("kinds", "ACAD_PROXY 1")), status, StringComparison.Ordinal);
        Assert.Equal(1, d.Session.Stack.UndoCount);

        // 모두 제외되면 시작하지 않고 거부 안내, 도면 불변.
        d.Session.Selection.Set([Sample.H(4)]);
        h.Vm.StartEditCommand.Execute("Rotate");
        Assert.False(d.Edit.IsActive);
        Assert.Equal(Strings.Get("err.InvalidTarget.rotate"), d.Edit.ErrorText);
        d.Session.Selection.Set([Sample.H(3)]);
        h.Vm.StartEditCommand.Execute("Rotate");
        Assert.False(d.Edit.IsActive);
        Assert.Equal(Strings.Format("err.EmptyTarget.locked", ("command", Strings.Get("tool.rotate"))), d.Edit.ErrorText);
        Assert.Equal(1, d.Session.Stack.UndoCount);
    }

    [AvaloniaTheory]
    [InlineData("Rotate")]
    [InlineData("Circle")]
    [InlineData("Arc")]
    [Trait("AC", "AC-132")]
    [Trait("Plan", "N-T06")]
    public async Task S4_AC132_EscAtAnyStage_CancelsCommand_KeepsSelectionAndStack(string tool)
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        var count = d.Model.ModelSpace.Count;
        var points = new[] { new Point2(0, 0), new Point2(10, 0), new Point2(0, 10) };
        for (var upTo = 0; upTo <= 3; upTo++)
        {
            h.Vm.StartEditCommand.Execute(tool);
            Assert.True(d.Edit.IsActive);
            for (var i = 0; i < Math.Min(upTo, tool == "Circle" ? 1 : 2); i++)
            {
                d.Edit.SubmitPoint(points[i]);
            }

            if (tool == "Rotate" && upTo >= 2)
            {
                Assert.Equal(EditStage.RotateEnd, d.Edit.Stage);
            }

            d.Escape();
            Assert.False(d.Edit.IsActive);
            Assert.Equal(count, d.Model.ModelSpace.Count);
            Assert.False(d.CanUndo);
            Assert.False(d.IsDirty);
            Assert.Equal([Sample.H(1)], d.Session.Selection.Handles);
        }

        // 객체 선택 단계의 Esc(선택 없이 시작)
        d.Session.Selection.Clear();
        h.Vm.StartEditCommand.Execute("Rotate");
        Assert.Equal(EditStage.SelectObjects, d.Edit.Stage);
        d.Escape();
        Assert.False(d.Edit.IsActive);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-130")]
    [Trait("Plan", "N-T07")]
    public async Task S4_AC130_Rotate_ReadOnlyBlocked_SavingMidCommandIgnored()
    {
        using (var ro = await OpenedAsync(ReadOnlyReason.HandleSeedInvalid))
        {
            var d = ro.Vm.Drawing!;
            d.Session.Selection.Set([Sample.H(1)]);
            HotKey(ro, PhysicalKey.R, Key.R);
            Assert.False(d.Edit.IsActive);
            Assert.Equal(Strings.Get("status.readOnlyBlocked"), ro.Vm.StatusMessage);
            Assert.False(ro.Vm.IsEditEnabled);
        }

        using var h = await OpenedAsync();
        var dd = h.Vm.Drawing!;
        dd.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Rotate");
        dd.Edit.SubmitPoint(new Point2(0, 0));
        dd.IsSaving = true; // 저장이 시작됨
        Assert.False(h.Vm.SubmitInput("90"));
        Assert.False(dd.Edit.IsActive);
        Assert.Equal(new Point2(30, 0), Line(dd, 1).End);
        Assert.Equal(Strings.Get("status.saving"), h.Vm.StatusMessage);
        h.Vm.StartEditCommand.Execute("Rotate");
        Assert.False(dd.Edit.IsActive); // 저장 중에는 시작하지 않는다
        dd.IsSaving = false;
        dd.IsSaveBlocked = true;
        h.Vm.StartEditCommand.Execute("Circle");
        Assert.False(dd.Edit.IsActive);
    }

    // ---- 원 --------------------------------------------------------------------------

    private static CircleEntity? NewCircle(DrawingViewModel d, int before) =>
        d.Model.ModelSpace.Count > before ? d.Model.ModelSpace.OfType<CircleEntity>().FirstOrDefault(c => c.Handle.IsTemporary) : null;

    [AvaloniaFact]
    [Trait("AC", "AC-133")]
    [Trait("AC", "AC-134")]
    [Trait("Plan", "N-T08")]
    public async Task S4_AC133_Circle_CenterThenRadiusPoint_PreviewThenDraws_ToolStays()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var before = d.Model.ModelSpace.Count;
        h.Vm.StartEditCommand.Execute("Circle");
        Assert.Equal(EditStage.CircleCenter, d.Edit.Stage);
        Assert.Equal(Strings.Get("prompt.circleCenter"), d.Prompt);
        d.Edit.SubmitPoint(new Point2(100, 100));
        Assert.Equal(Strings.Get("prompt.circleRadius"), d.Prompt);
        Assert.Equal(Strings.Get("prompt.placeholder.radius"), d.Edit.InputPlaceholder);
        d.UpdateCursor(new Point2(125, 100));
        var preview = d.Edit.PreviewCircle!.Value;
        Assert.Equal(new Point2(100, 100), preview.Center);
        Assert.Equal(25, preview.Radius, 9);
        Assert.Equal(Strings.Format("prompt.label.radius", ("r", "25.000")), d.Edit.PreviewLabel);
        Assert.Equal(before, d.Model.ModelSpace.Count); // 미리보기는 도면을 바꾸지 않는다.

        Assert.True(d.Edit.SubmitPoint(new Point2(100, 125)));
        var circle = NewCircle(d, before)!;
        Assert.Equal(new Point2(100, 100), circle.Center);
        Assert.Equal(25, circle.Radius, 9);
        Assert.Equal(d.Session.CurrentLayer, circle.Layer);
        Assert.Equal(CadColor.ByLayer, circle.Color);
        EditAsserts.Rearmed(d.Edit, EditTool.Circle); // 한 개 그린 뒤에도 원 도구 유지
        Assert.Equal(Strings.Format("status.circleDrawn", ("r", "25.000")), h.Vm.StatusMessage);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-134")]
    [Trait("Plan", "N-T08")]
    public async Task S4_AC134_Circle_TypedRadius_AndTypedPoint_ProduceSameCircle_PreviewWhileTyping()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var before = d.Model.ModelSpace.Count;
        h.Vm.StartEditCommand.Execute("Circle");
        Assert.True(h.Vm.SubmitInput("5,5"));
        d.Edit.InputText = "10";
        Assert.Equal(10, d.Edit.PreviewCircle!.Value.Radius, 9); // Enter 전 미리보기
        Assert.True(h.Vm.SubmitInput("10"));
        var circle = NewCircle(d, before)!;
        Assert.Equal(new Point2(5, 5), circle.Center);
        Assert.Equal(10, circle.Radius, 9);
        d.Undo();

        h.Vm.StartEditCommand.Execute("Circle");
        h.Vm.SubmitInput("5,5");
        Assert.True(h.Vm.SubmitInput("@10,0")); // 점 입력 = 중심까지 거리
        Assert.Equal(10, NewCircle(d, before)!.Radius, 9);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-136")]
    [Trait("Plan", "N-T09")]
    public async Task S4_AC136_Circle_InvalidRadius_Rejected_StaysAtRadiusStage()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var before = d.Model.ModelSpace.Count;
        h.Vm.StartEditCommand.Execute("Circle");
        d.Edit.SubmitPoint(new Point2(0, 0));
        Assert.False(d.Edit.SubmitPoint(new Point2(0, 0))); // 반지름 점 = 중심
        Assert.Equal(Strings.Get("err.InvalidArgument.radius"), d.Edit.ErrorText);
        foreach (var text in new[] { "0", "-5", "abc", "NaN", "∞", "1000000001", "1e3", new string('9', 400) })
        {
            Assert.False(h.Vm.SubmitInput(text), text);
            Assert.Equal(Strings.Get("err.InvalidArgument.radius"), d.Edit.ErrorText);
            Assert.Equal(EditStage.CircleRadius, d.Edit.Stage);
        }

        Assert.Equal(before, d.Model.ModelSpace.Count);
        Assert.False(d.CanUndo);
        Assert.True(h.Vm.SubmitInput("1000000000")); // 상한 포함
        EditAsserts.Rearmed(d.Edit, EditTool.Circle);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-137")]
    [Trait("Plan", "N-T10")]
    public async Task S4_AC137_CircleAndArc_LockedCurrentLayer_Refused_HiddenCurrentLayer_DrawnWithNotice()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var before = d.Model.ModelSpace.Count;
        Assert.True(d.SetCurrentLayer(Sample.Locked));
        h.Vm.StartEditCommand.Execute("Circle");
        d.Edit.SubmitPoint(new Point2(0, 0));
        Assert.False(d.Edit.SubmitPoint(new Point2(5, 0)));
        Assert.Equal(Strings.Get("err.LayerLocked.draw"), d.Edit.ErrorText);
        Assert.Equal(EditStage.CircleRadius, d.Edit.Stage);
        Assert.Equal(before, d.Model.ModelSpace.Count);
        // 레이어를 바꾸면 이어서 확정할 수 있다.
        Assert.True(d.SetCurrentLayer(Sample.Outline));
        Assert.True(d.Edit.SubmitPoint(new Point2(5, 0)));
        Assert.Equal(before + 1, d.Model.ModelSpace.Count);
        d.Undo();

        Assert.True(d.SetCurrentLayer(Sample.Locked));
        h.Vm.StartEditCommand.Execute("Arc");
        d.Edit.SubmitPoint(new Point2(10, 0));
        d.Edit.SubmitPoint(new Point2(0, 10));
        Assert.False(d.Edit.SubmitPoint(new Point2(-10, 0)));
        Assert.Equal(Strings.Get("err.LayerLocked.draw"), d.Edit.ErrorText);
        Assert.Equal(EditStage.ArcEnd, d.Edit.Stage);
        d.Edit.Cancel();

        // 꺼짐·동결: 시작 때 경고, 그려지고 완료 뒤 상태 표시줄 안내.
        foreach (var layer in new[] { Sample.Off, Sample.Frozen })
        {
            Assert.True(d.SetCurrentLayer(layer));
            h.Vm.StartEditCommand.Execute("Circle");
            Assert.Equal(Strings.Get("prompt.warn.currentLayerHidden"), d.Edit.WarningText);
            d.Edit.SubmitPoint(new Point2(0, 0));
            Assert.True(d.Edit.SubmitPoint(new Point2(5, 0)));
            Assert.Equal(before + 1, d.Model.ModelSpace.Count);
            Assert.Equal(Strings.Format("status.drawnHidden", ("kind", Strings.Get("tool.circle"))), h.Vm.StatusMessage);
            d.Undo();
        }
    }

    [AvaloniaTheory]
    [InlineData("Circle", PhysicalKey.O, Key.O)]
    [InlineData("Arc", PhysicalKey.A, Key.A)]
    [Trait("AC", "AC-138")]
    [Trait("AC", "AC-146")]
    [Trait("Plan", "N-T11")]
    public async Task S4_AC138_DrawTools_BlockedWhenReadOnlySavingOrUnsavable(string tool, PhysicalKey physical, Key key)
    {
        using var ro = await OpenedAsync(ReadOnlyReason.HandleSeedInvalid);
        var before = ro.Vm.Drawing!.Model.ModelSpace.Count;
        HotKey(ro, physical, key);
        Assert.False(ro.Vm.Drawing.Edit.IsActive);
        Assert.Equal(Strings.Get("status.readOnlyBlocked"), ro.Vm.StatusMessage);
        ro.Vm.StartEditCommand.Execute(tool);
        Assert.False(ro.Vm.Drawing.Edit.IsActive);
        Assert.Equal(before, ro.Vm.Drawing.Model.ModelSpace.Count);

        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Vm.StartEditCommand.Execute(tool);
        d.Edit.SubmitPoint(new Point2(0, 0));
        d.IsSaving = true;
        d.Edit.SubmitPoint(new Point2(5, 0));
        d.Edit.SubmitPoint(new Point2(0, 5));
        Assert.False(d.Edit.IsActive);
        Assert.Equal(Strings.Get("status.saving"), h.Vm.StatusMessage);
        Assert.False(d.CanUndo);
        d.IsSaving = false;
        HotKey(h, physical, key);
        Assert.True(d.Edit.IsActive);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-139")]
    [Trait("AC", "AC-147")]
    [Trait("Plan", "N-T12")]
    public async Task S4_AC139_CircleAndArc_OneObject_ToolStays_UndoRedoKeepsHandleAndGeometry()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var before = d.Model.ModelSpace.Count;
        h.Vm.StartEditCommand.Execute("Circle");
        d.Edit.SubmitPoint(new Point2(0, 0));
        d.Edit.SubmitPoint(new Point2(7, 0));
        EditAsserts.Rearmed(d.Edit, EditTool.Circle);
        var circle = NewCircle(d, before)!;
        Assert.Equal(1, d.Session.Stack.UndoCount);
        d.Undo();
        Assert.Null(NewCircle(d, before));
        d.Redo();
        var again = NewCircle(d, before)!;
        Assert.Equal(circle, again); // 같은 핸들·좌표

        h.Vm.StartEditCommand.Execute("Arc");
        d.Edit.SubmitPoint(new Point2(10, 0));
        d.Edit.SubmitPoint(new Point2(0, 10));
        d.Edit.SubmitPoint(new Point2(-10, 0));
        EditAsserts.Rearmed(d.Edit, EditTool.Arc);
        var arc = d.Model.ModelSpace.OfType<ArcEntity>().First(a => a.Handle.IsTemporary);
        Assert.Equal(Strings.Format("status.arcDrawn", ("r", "10.000")), h.Vm.StatusMessage);
        Assert.Equal(2, d.Session.Stack.UndoCount);
        d.Undo();
        Assert.DoesNotContain(d.Model.ModelSpace.OfType<ArcEntity>(), a => a.Handle.IsTemporary);
        d.Redo();
        Assert.Equal(arc, d.Model.ModelSpace.OfType<ArcEntity>().First(a => a.Handle.IsTemporary));
    }

    // ---- 호 --------------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-140")]
    [Trait("AC", "AC-141")]
    [Trait("AC", "AC-142")]
    [Trait("AC", "AC-144")]
    [Trait("Plan", "N-T13")]
    public async Task S4_AC140_Arc_ThreePoints_StagePromptsPreviews_SemicircleClockwiseAnd270()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Vm.StartEditCommand.Execute("Arc");
        Assert.Equal(Strings.Get("prompt.arcStart"), d.Prompt);
        d.Edit.SubmitPoint(new Point2(10, 0));
        Assert.Equal(Strings.Get("prompt.arcMid"), d.Prompt);
        d.UpdateCursor(new Point2(5, 5));
        Assert.Equal(new Point2(10, 0), d.Edit.PreviewFrom); // 임시 직선(고무줄)
        Assert.Null(d.Edit.PreviewArc);
        Assert.True(h.Vm.SubmitInput("0,10")); // 좌표 입력도 같은 점으로
        Assert.Equal(Strings.Get("prompt.arcEnd"), d.Prompt);
        d.UpdateCursor(new Point2(-10, 0));
        var g = d.Edit.PreviewArc!.Value;
        Assert.Equal(10, g.Radius, 9);
        Assert.Equal(0, g.Center.X, 9);
        Assert.False(d.Edit.ArcImpossible);
        Assert.Null(d.Edit.PreviewLabel);
        Assert.DoesNotContain(d.Model.ModelSpace.OfType<ArcEntity>(), a => a.Handle.IsTemporary);
        Assert.True(d.Edit.SubmitPoint(new Point2(-10, 0)));
        var arc = d.Model.ModelSpace.OfType<ArcEntity>().Single(a => a.Handle.IsTemporary);
        Assert.Equal(10, arc.Radius, 9);
        Assert.Equal(0, arc.StartAngle, 9);
        Assert.Equal(Math.PI, arc.EndAngle, 9);

        // 시계 방향 입력도 같은 호(반시계로 저장).
        h.Vm.StartEditCommand.Execute("Arc");
        d.Edit.SubmitPoint(new Point2(-10, 0));
        d.Edit.SubmitPoint(new Point2(0, 10));
        d.Edit.SubmitPoint(new Point2(10, 0));
        var cw = d.Model.ModelSpace.OfType<ArcEntity>().Where(a => a.Handle.IsTemporary).OrderBy(a => a.Handle.Value).Last();
        Assert.Equal(0, cw.StartAngle, 9);
        Assert.Equal(Math.PI, cw.EndAngle, 9);

        // 270° 호: (10,0) → (-10,0) 경유 → (0,10)... 큰 호가 되도록 경유점이 반대편.
        h.Vm.StartEditCommand.Execute("Arc");
        d.Edit.SubmitPoint(new Point2(10, 0));
        d.Edit.SubmitPoint(new Point2(-10, 0));
        d.Edit.SubmitPoint(new Point2(0, 10));
        var big = d.Model.ModelSpace.OfType<ArcEntity>().Where(a => a.Handle.IsTemporary).OrderBy(a => a.Handle.Value).Last();
        var sweep = big.EndAngle - big.StartAngle;
        if (sweep < 0)
        {
            sweep += 2 * Math.PI;
        }

        Assert.Equal(1.5 * Math.PI, sweep, 9);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-143")]
    [Trait("AC", "AC-144")]
    [Trait("Plan", "N-T14")]
    public async Task S4_AC143_Arc_ImpossiblePositions_HidePreviewAndWarn_ConfirmRefused_StaysAtEnd()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var before = d.Model.ModelSpace.Count;
        h.Vm.StartEditCommand.Execute("Arc");
        d.Edit.SubmitPoint(new Point2(0, 0));
        Assert.False(d.Edit.SubmitPoint(new Point2(0, 0))); // 경유점 = 시작점은 UI가 거른다
        Assert.Equal(Strings.Get("err.arcMidSame"), d.Edit.ErrorText);
        Assert.Equal(EditStage.ArcMid, d.Edit.Stage);
        Assert.True(d.Edit.SubmitPoint(new Point2(10, 0)));

        foreach (var end in new[] { new Point2(20, 0), new Point2(0, 0), new Point2(10, 0), new Point2(1e10, 1) })
        {
            d.UpdateCursor(end);
            Assert.Null(d.Edit.PreviewArc);
            Assert.True(d.Edit.ArcImpossible);
            Assert.Equal(Strings.Get("prompt.warn.arcImpossible"), d.Edit.PreviewLabel);
            Assert.False(d.Edit.SubmitPoint(end));
            Assert.Equal(Strings.Get("err.DegenerateGeometry"), d.Edit.ErrorText);
            Assert.Equal(EditStage.ArcEnd, d.Edit.Stage);
            Assert.True(d.Edit.IsActive);
            Assert.Equal(before, d.Model.ModelSpace.Count);
            Assert.False(d.CanUndo);
        }

        // 가능한 위치를 지정하면 같은 명령이 이어서 끝난다.
        Assert.True(d.Edit.SubmitPoint(new Point2(5, 5)));
        EditAsserts.Rearmed(d.Edit, EditTool.Arc);
    }

    // ---- 단축키·시작 ------------------------------------------------------------------

    [AvaloniaTheory]
    [InlineData(PhysicalKey.R, Key.R, EditTool.Rotate)]
    [InlineData(PhysicalKey.O, Key.O, EditTool.Circle)]
    [InlineData(PhysicalKey.A, Key.A, EditTool.Arc)]
    [Trait("AC", "AC-121")]
    [Trait("Plan", "N-U07")]
    public async Task S4_AC121_HotKeys_UsePhysicalKey_IgnoreModifiers_ImeKoreanWorks(PhysicalKey physical, Key key, EditTool expected)
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        HotKey(h, physical, Key.None, RawInputModifiers.None, "ㅁ"); // 한글 입력 상태: 논리 키 없음, 물리 키만
        Assert.Equal(expected, d.Edit.Tool);
        d.Edit.Cancel();
        foreach (var mod in new[] { RawInputModifiers.Control, RawInputModifiers.Alt, RawInputModifiers.Meta })
        {
            HotKey(h, physical, key, mod);
            Assert.False(d.Edit.IsActive, mod.ToString());
        }

        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        Assert.Null(DrawingCanvas.DrawToolOfKey(new KeyEventArgs { Key = key, PhysicalKey = physical, Source = new Avalonia.Controls.TextBox() }));
        Assert.Equal(expected, DrawingCanvas.DrawToolOfKey(new KeyEventArgs { Key = key, PhysicalKey = physical, Source = canvas }));
        h.Vm.StartEditCommand.Execute(expected.ToString());
        Assert.Equal(expected, d.Edit.Tool);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-169")]
    public async Task S4_AC169_NewDrawTools_CancelActiveZoomTool_ThenStart()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        foreach (var tool in new[] { "Rotate", "Circle", "Arc" })
        {
            d.Session.Selection.Set([Sample.H(1)]);
            Assert.True(d.StartZoomWindow());
            h.Vm.StartEditCommand.Execute(tool);
            Assert.False(d.ZoomTool.IsActive);
            Assert.True(d.Edit.IsActive);
            d.Edit.Cancel();
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-121")]
    public async Task S4_AC121_Menu_HasRotateCircleArc_WithGestures_AndSameStartCommand()
    {
        using var h = await OpenedAsync();
        foreach (var (id, gesture, tool) in new[] { ("S4.Menu.Edit.Rotate", "R", EditTool.Rotate), ("S4.Menu.Edit.Circle", "O", EditTool.Circle), ("S4.Menu.Edit.Arc", "A", EditTool.Arc) })
        {
            var item = h.Find<Avalonia.Controls.MenuItem>(id);
            Assert.Equal(gesture, item.InputGesture?.ToString());
            Assert.Same(h.Vm.StartEditCommand, item.Command);
            Assert.Equal(tool.ToString(), item.CommandParameter);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-121")]
    [Trait("AC", "AC-148")]
    [Trait("Plan", "N-U08")]
    public void S11_AC121_ShortcutTable_Has37Rows_NewRowsAt10_20_23_NoGaps()
    {
        var rows = new HelpViewModel(1).Shortcuts;
        Assert.Equal(37, rows.Count);
        Assert.Equal("F8", rows[34].Keys);
        Assert.Equal(["보기", "구역 확대(두 모서리를 끌거나 두 번 클릭, Esc 취소)", "Z", "S-4, S-6"], [rows[9].Category, rows[9].Action, rows[9].Keys, rows[9].Area]);
        Assert.Equal(["편집", "회전 / 원 / 호 / 문자 추가", "R / O / A / T", "S-4"], [rows[19].Category, rows[19].Action, rows[19].Keys, rows[19].Area]);
        Assert.Equal(["편집", "색·선종류 (창)", "Ctrl+Shift+L", "S-4"], [rows[22].Category, rows[22].Action, rows[22].Keys, rows[22].Area]);
        Assert.Equal("F1", rows[30].Keys);
        Assert.Equal(["P / B", "Enter / C / U, Backspace", "O / A"], [rows[31].Keys, rows[32].Keys, rows[33].Keys]);
        for (var i = 1; i <= 37; i++)
        {
            Assert.Contains("|", Strings.Get("shortcut." + i.ToString("00", System.Globalization.CultureInfo.InvariantCulture)), StringComparison.Ordinal);
        }
    }
}
