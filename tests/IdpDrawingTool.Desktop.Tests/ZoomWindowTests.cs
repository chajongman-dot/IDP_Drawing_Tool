using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.Tools;
using IdpDrawingTool.Desktop.ViewModels;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>F-39 구역 확대(AC-161~AC-172, test-plan 1.7 N-V01~N-V17)와 치수 회전 그리기. 가상 도면·숫자 입력만 쓴다.</summary>
public class ZoomWindowTests
{
    private static Viewport Vp(double w = 1000, double h = 700, double cx = 0, double cy = 0, double ppu = 1)
    {
        var vp = new Viewport();
        vp.SetSize(w, h);
        vp.SetView(new Point2(cx, cy), ppu);
        return vp;
    }

    private static async Task<Harness> OpenedAsync(ReadOnlyReason? readOnly = null, DrawingModel? model = null)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("줌.dwg", Sample.Doc(model ?? Sample.TwelveKinds(), readOnly)));
        Harness.Pump();
        return h;
    }

    private static Point CanvasPoint(Harness h, double x, double y)
    {
        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        var o = canvas.TranslatePoint(default, h.Window)!.Value;
        return new Point(o.X + x, o.Y + y);
    }

    private static void Drag(Harness h, Point from, Point to)
    {
        h.Window.MouseMove(from);
        h.Window.MouseDown(from, MouseButton.Left);
        h.Window.MouseMove(new Point((from.X + to.X) / 2, (from.Y + to.Y) / 2));
        h.Window.MouseMove(to);
        h.Window.MouseUp(to, MouseButton.Left);
        Harness.Pump();
    }

    // ---- 계산 (Viewport.ZoomToWindow) ----------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-162")]
    [Trait("Plan", "N-V01")]
    public void AC162_ZoomToWindow_FourCornerOrders_SameCenterAndScale_FitsTightSide()
    {
        var pairs = new[]
        {
            (new Point2(100, 300), new Point2(300, 200)), // 좌상→우하
            (new Point2(300, 200), new Point2(100, 300)), // 우하→좌상
            (new Point2(100, 200), new Point2(300, 300)), // 좌하→우상
            (new Point2(300, 300), new Point2(100, 200)), // 우상→좌하
        };
        foreach (var (a, b) in pairs)
        {
            var vp = Vp();
            Assert.Equal(ZoomWindowResult.Applied, vp.ZoomToWindow(a, b));
            Assert.Equal(new Point2(200, 250), vp.Center);
            Assert.Equal(5, vp.PixelsPerUnit, 9); // min(1000/200, 700/100) = 5
            var (x1, y1) = vp.ToScreen(new Point2(100, 300));
            var (x2, y2) = vp.ToScreen(new Point2(300, 200));
            Assert.InRange(x1, -1, 1); // 더 빡빡한 쪽(폭)이 캔버스에 맞닿는다
            Assert.InRange(x2, 999, 1001);
            Assert.InRange(y1, 0, 700); // 구역 전체가 캔버스 안, 종횡비 유지로 위아래 여백
            Assert.InRange(y2, 0, 700);
            Assert.Equal(200 * 5, x2 - x1, 6);
            Assert.Equal(100 * 5, y2 - y1, 6);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-166")]
    [Trait("Plan", "N-V02")]
    public void AC166_ZoomToWindow_Boundary3999And4px_SamePoint_ExtremeAspect_EmptyArea()
    {
        // 폭 3.999px → TooSmall(뷰 불변), 4.0px → Applied. 높이도 같다.
        var vp = Vp(ppu: 1);
        Assert.Equal(ZoomWindowResult.TooSmall, vp.ZoomToWindow(new Point2(0, 0), new Point2(3.999, 100)));
        Assert.Equal(ZoomWindowResult.TooSmall, vp.ZoomToWindow(new Point2(0, 0), new Point2(100, 3.999)));
        Assert.Equal(new Point2(0, 0), vp.Center);
        Assert.Equal(1, vp.PixelsPerUnit);
        Assert.Equal(ZoomWindowResult.Applied, Vp().ZoomToWindow(new Point2(0, 0), new Point2(4.0, 100)));
        Assert.Equal(ZoomWindowResult.Applied, Vp().ZoomToWindow(new Point2(0, 0), new Point2(100, 4.0)));

        // 같은 점은 TooSmall.
        var same = Vp(cx: 7, cy: 8);
        Assert.Equal(ZoomWindowResult.TooSmall, same.ZoomToWindow(new Point2(5, 5), new Point2(5, 5)));
        Assert.Equal(new Point2(7, 8), same.Center);

        // 극단 종횡비(1000:1): 오류 없이 구역 전체가 보인다.
        var wide = Vp();
        Assert.Equal(ZoomWindowResult.Applied, wide.ZoomToWindow(new Point2(0, 0), new Point2(4000, 4)));
        var (lx, _) = wide.ToScreen(new Point2(0, 0));
        var (rx, _) = wide.ToScreen(new Point2(4000, 4));
        Assert.True(lx >= -1 && rx <= 1001);

        // 객체 없는 구역·도면 범위 밖 구역도 지정한 대로 이동한다.
        var far = Vp();
        Assert.Equal(ZoomWindowResult.Applied, far.ZoomToWindow(new Point2(-9000, 5000), new Point2(-8800, 5100)));
        Assert.Equal(new Point2(-8900, 5050), far.Center);
    }

    [AvaloniaTheory]
    [InlineData(0, 700)]
    [InlineData(1000, 0)]
    [InlineData(-5, 700)]
    [InlineData(1000, -1)]
    [InlineData(double.NaN, 700)]
    [Trait("AC", "AC-166")]
    [Trait("Plan", "N-V03")]
    [Trait("Category", "Regression")]
    public void AC166_ZoomToWindow_Guard1_NoSize_TooSmall_ViewUnchanged(double w, double h)
    {
        var vp = new Viewport();
        vp.SetSize(w, h);
        vp.SetView(new Point2(5, 6), 3);
        Assert.Equal(ZoomWindowResult.TooSmall, vp.ZoomToWindow(new Point2(0, 0), new Point2(100, 100)));
        Assert.Equal(new Point2(5, 6), vp.Center);
        Assert.Equal(3, vp.PixelsPerUnit); // MinScale로 붕괴하지 않는다
        Assert.Equal(ZoomWindowResult.TooSmall, new Viewport().ZoomToWindow(new Point2(0, 0), new Point2(100, 100))); // 시작 직후(크기 0)
    }

    public static IEnumerable<object[]> NonFinite()
    {
        foreach (var bad in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            yield return [bad, 0.0, 100.0, 100.0];
            yield return [0.0, bad, 100.0, 100.0];
            yield return [0.0, 0.0, bad, 100.0];
            yield return [0.0, 0.0, 100.0, bad];
            yield return [bad, bad, bad, bad];
        }

        yield return [1e308, 0.0, -1e308, 100.0]; // 차이가 넘쳐 비유한
    }

    [AvaloniaTheory]
    [MemberData(nameof(NonFinite))]
    [Trait("AC", "AC-166")]
    [Trait("Plan", "N-V04")]
    [Trait("Category", "Regression")]
    public void AC166_ZoomToWindow_Guard2_NonFiniteCorner_TooSmall_NoNanInView(double ax, double ay, double bx, double by)
    {
        var vp = Vp(cx: 3, cy: 4, ppu: 2);
        Assert.Equal(ZoomWindowResult.TooSmall, vp.ZoomToWindow(new Point2(ax, ay), new Point2(bx, by)));
        Assert.Equal(new Point2(3, 4), vp.Center);
        Assert.Equal(2, vp.PixelsPerUnit);
        Assert.True(double.IsFinite(vp.Center.X) && double.IsFinite(vp.Center.Y) && double.IsFinite(vp.PixelsPerUnit));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-167")]
    [Trait("Plan", "N-V05")]
    public void AC167_ZoomToWindow_Guard3_TooBigArea_AppliesMinScaleAtLimit()
    {
        var vp = Vp();
        Assert.Equal(ZoomWindowResult.AppliedAtLimit, vp.ZoomToWindow(new Point2(0, 0), new Point2(2e9, 2e9)));
        Assert.Equal(Viewport.MinScale, vp.PixelsPerUnit);
        Assert.Equal(new Point2(1e9, 1e9), vp.Center);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-167")]
    [Trait("Plan", "N-V06")]
    public void AC167_ZoomToWindow_AboveMaxScale_KeepsAreaCenter_AppliedAtLimit_EvenWhenAlreadyThere()
    {
        var vp = Vp(ppu: 1e5);
        Assert.Equal(ZoomWindowResult.AppliedAtLimit, vp.ZoomToWindow(new Point2(0, 0), new Point2(0.0001, 0.0001)));
        Assert.Equal(Viewport.MaxScale, vp.PixelsPerUnit);
        Assert.Equal(5e-5, vp.Center.X, 12);
        Assert.Equal(5e-5, vp.Center.Y, 12);

        // 이미 한계 배율, 같은 중심: 변화 없음으로 무시되어도 결과는 돌려준다(Changed 없음).
        var changed = 0;
        vp.Changed += (_, _) => changed++;
        Assert.Equal(ZoomWindowResult.AppliedAtLimit, vp.ZoomToWindow(new Point2(5e-5 - 5e-6, 5e-5 - 5e-6), new Point2(5e-5 + 5e-6, 5e-5 + 5e-6)));
        Assert.Equal(Viewport.MaxScale, vp.PixelsPerUnit);

        // 휠 확대와 같은 Clamp: 한계에서 더 못 간다.
        Assert.Equal(ZoomOutcome.LimitIn, vp.ZoomAt(500, 350, 1.2));
        Assert.Equal(Viewport.MaxScale, vp.PixelsPerUnit);
        Assert.True(changed <= 1);
    }

    [AvaloniaTheory]
    [InlineData(1e6)]
    [InlineData(1e9)]
    [Trait("AC", "AC-162")]
    [Trait("AC", "AC-167")]
    [Trait("Plan", "N-V07")]
    public async Task AC162_ZoomToWindow_FarCoordinates_CornersLandWithinPointZeroOnePixel(double far)
    {
        // 두 모서리의 중점이 double로 정확히 표현되도록 2^-23 간격의 정수배로 잡는다(1e9의 ulp).
        var unit = Math.Pow(2, -23);
        var c1 = new Point2(far, far);
        var c2 = new Point2(far + (84 * unit), far + (84 * unit));
        var vp = Vp(ppu: 1e6);
        Assert.Equal(ZoomWindowResult.AppliedAtLimit, vp.ZoomToWindow(c1, c2)); // ≈1e-5 단위 폭(10px) → MaxScale 한계
        var (ax, ay) = vp.ToScreen(c1);
        var (bx, by) = vp.ToScreen(c2);
        var dpx = 84 * unit * vp.PixelsPerUnit;
        Assert.Equal(500 - (dpx / 2), ax, 2);
        Assert.Equal(500 + (dpx / 2), bx, 2);
        Assert.Equal(350 + (dpx / 2), ay, 2); // y는 아래로 늘어난다
        Assert.Equal(350 - (dpx / 2), by, 2);
        Assert.True(Math.Abs((ax + bx) - 1000) <= 0.01 && Math.Abs((ay + by) - 700) <= 0.01);

        // 프레임 간 떨림: 같은 점을 반복 변환해도 0.5픽셀 미만.
        var (rx, _) = vp.ToScreen(c1);
        Assert.True(Math.Abs(rx - ax) < 0.5);

        // 표시 목록의 LocalOrigin·로컬 좌표는 구역 줌이 건드리지 않는다.
        using var h = await OpenedAsync(model: Sample.Model([Sample.Line(1, far, far, far + 10, far + 4)]));
        var d = h.Vm.Drawing!;
        var display = d.Display;
        var origin = display.LocalOrigin;
        d.Viewport.SetSize(1000, 700);
        Assert.NotEqual(ZoomWindowResult.TooSmall, d.Viewport.ZoomToWindow(new Point2(far, far), new Point2(far + 10, far + 4)));
        Assert.Same(display, d.Display);
        Assert.Equal(origin, d.Display.LocalOrigin);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-162")]
    [Trait("AC", "AC-172")]
    [Trait("Plan", "N-V08")]
    public void AC162_ZoomToWindow_ChangesViewExactlyOnce_AndIsConstantTime()
    {
        var vp = Vp();
        var changed = 0;
        vp.Changed += (_, _) => changed++;
        Assert.Equal(ZoomWindowResult.Applied, vp.ZoomToWindow(new Point2(0, 0), new Point2(100, 80)));
        Assert.Equal(1, changed);
        Assert.Equal(ZoomWindowResult.TooSmall, vp.ZoomToWindow(new Point2(0, 0), new Point2(0, 0)));
        Assert.Equal(1, changed); // 거부된 줌은 다시 그리지 않는다

        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 1000; i++)
        {
            _ = vp.ZoomToWindow(new Point2(i, i), new Point2(i + 100, i + 80));
        }

        Assert.True(sw.Elapsed.TotalMilliseconds / 1000 < 1, "avg ms " + (sw.Elapsed.TotalMilliseconds / 1000));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-162")]
    public void AC162_ZoomToWindow_NegativeZero_CenterIsPlusZero()
    {
        var vp = Vp(cx: 9, cy: 9);
        Assert.Equal(ZoomWindowResult.Applied, vp.ZoomToWindow(new Point2(-50, -0.0 - 50), new Point2(50, 50)));
        Assert.Equal(0.0, vp.Center.X);
        Assert.False(double.IsNegative(vp.Center.X));
        Assert.False(double.IsNegative(vp.Center.Y));
        Assert.Equal(ZoomWindowResult.Applied, Vp().ZoomToWindow(new Point2(-0.0, -0.0), new Point2(100, 100)));
    }

    // ---- 상태 기계 (ZoomWindowTool) -------------------------------------------------------

    private static ZoomWindowTool NewTool(Viewport vp, Func<bool>? edit = null) => new(() => true, edit ?? (() => false), vp);

    [AvaloniaFact]
    [Trait("AC", "AC-164")]
    [Trait("Plan", "N-V09")]
    public void AC164_Tool_DragAndTwoClicks_BothWork_ReturnToIdle()
    {
        var vp = Vp();
        var tool = NewTool(vp);
        var finished = new List<ZoomWindowResult?>();
        tool.Finished += (_, r) => finished.Add(r);
        Assert.Equal(ZoomWindowState.Idle, tool.State);
        Assert.False(tool.PointerDown(new Point(10, 10))); // Idle이면 소비하지 않는다(선택 도구로)

        // 끌기
        Assert.True(tool.Start());
        Assert.Equal(ZoomWindowState.WaitFirstCorner, tool.State);
        Assert.Equal("zoom.first", tool.PromptKey);
        tool.PointerDown(new Point(200, 200));
        Assert.Equal(ZoomWindowState.WaitSecondCorner, tool.State);
        Assert.Equal("zoom.second", tool.PromptKey);
        tool.PointerMove(new Point(300, 260));
        Assert.NotNull(tool.Preview);
        tool.PointerUp(new Point(400, 300));
        Assert.Equal(ZoomWindowState.Idle, tool.State);
        Assert.Equal([ZoomWindowResult.Applied], finished);
        Assert.Null(tool.Preview);
        Assert.Equal(5, vp.PixelsPerUnit, 9);

        // 두 번 클릭
        vp = Vp();
        tool = NewTool(vp);
        finished.Clear();
        tool.Finished += (_, r) => finished.Add(r);
        tool.Start();
        tool.PointerDown(new Point(200, 200));
        tool.PointerUp(new Point(200, 200)); // 4px 미만 → 클릭이므로 둘째 모서리를 기다린다
        Assert.Equal(ZoomWindowState.WaitSecondCorner, tool.State);
        tool.PointerMove(new Point(350, 280));
        Assert.Equal(new Rect(new Point(200, 200), new Point(350, 280)), tool.Preview);
        tool.PointerDown(new Point(400, 300));
        Assert.Equal(ZoomWindowState.Idle, tool.State);
        Assert.Equal([ZoomWindowResult.Applied], finished);

        // 한계 도달도 Idle로 복귀(연속 줌 없음) + 상태 표시줄 안내
        vp = Vp(ppu: 1e6);
        tool = NewTool(vp);
        var msgs = new List<ZoomMessage>();
        tool.Message += (_, m) => msgs.Add(m);
        tool.Start();
        tool.PointerDown(new Point(100, 100));
        tool.PointerUp(new Point(100, 100));
        tool.PointerDown(new Point(110, 110));
        Assert.Equal(ZoomWindowState.Idle, tool.State);
        Assert.Contains(msgs, m => m.Key == "status.zoomLimitIn" && m.Text == Strings.Get("status.zoomLimitIn"));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-166")]
    [Trait("Plan", "N-V09")]
    public void AC166_Tool_TooSmall_ReturnsToFirstCorner_KeepsToolAndView_ShowsTooSmallThenFirst()
    {
        var vp = Vp(cx: 5, cy: 6);
        var tool = NewTool(vp);
        var msgs = new List<ZoomMessage>();
        tool.Message += (_, m) => msgs.Add(m);
        tool.Start();
        tool.PointerDown(new Point(100, 100));
        tool.PointerUp(new Point(100, 100));
        tool.PointerDown(new Point(102, 101)); // 폭 2, 높이 1 → 너무 작음
        Assert.Equal(ZoomWindowState.WaitFirstCorner, tool.State);
        Assert.Equal("zoom.first", tool.PromptKey);
        Assert.Equal(new Point2(5, 6), vp.Center);
        Assert.Equal(1, vp.PixelsPerUnit);
        var m = Assert.Single(msgs);
        Assert.Equal("zoom.tooSmall", m.Key);
        Assert.Equal(5, m.Seconds);
        Assert.Equal(Strings.Get("zoom.tooSmall"), m.Text);

        // 도구는 유지: 다시 지정하면 성공한다.
        tool.PointerDown(new Point(100, 100));
        tool.PointerUp(new Point(300, 200));
        Assert.Equal(ZoomWindowState.Idle, tool.State);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-164")]
    [Trait("Plan", "N-V10")]
    public async Task AC164_ZoomActive_ClickAndDrag_DoNotSelect_SelectionUnchanged_ThenDragSelectsAgain()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        canvas.Focus();
        d.Session.Selection.Set([Sample.H(2)]);
        var selection = d.Session.Selection.Handles.OrderBy(x => x.Value).ToList();
        var center = d.Viewport.ToScreen(new Point2(15, 0)); // 선 1 위

        Assert.True(d.StartZoomWindow());
        var before = (d.Viewport.Center, d.Viewport.PixelsPerUnit);
        // 클릭 한 번(첫 모서리) — 객체 위여도 선택하지 않는다.
        var p = CanvasPoint(h, center.X, center.Y);
        h.Window.MouseMove(p);
        h.Window.MouseDown(p, MouseButton.Left);
        h.Window.MouseUp(p, MouseButton.Left);
        Harness.Pump();
        Assert.Equal(ZoomWindowState.WaitSecondCorner, d.ZoomTool.State);
        Assert.Equal(selection, d.Session.Selection.Handles.OrderBy(x => x.Value).ToList());
        Assert.Equal(before, (d.Viewport.Center, d.Viewport.PixelsPerUnit));
        Assert.Equal(selection, d.Session.Selection.Handles.OrderBy(x => x.Value).ToList());

        // 둘째 클릭으로 확정 → 줌, 선택은 그대로.
        var q = CanvasPoint(h, center.X + 120, center.Y - 80);
        h.Window.MouseMove(q);
        h.Window.MouseDown(q, MouseButton.Left);
        h.Window.MouseUp(q, MouseButton.Left);
        Harness.Pump();
        Assert.Equal(ZoomWindowState.Idle, d.ZoomTool.State);
        Assert.NotEqual(before.PixelsPerUnit, d.Viewport.PixelsPerUnit);
        Assert.Equal(selection, d.Session.Selection.Handles.OrderBy(x => x.Value).ToList());

        // 줌이 끝난 뒤 끌기는 다시 창·교차 선택이다.
        d.Session.Selection.Clear();
        d.ZoomExtents();
        Harness.Pump();
        Drag(h, CanvasPoint(h, 2, 2), CanvasPoint(h, canvas.Bounds.Width - 2, canvas.Bounds.Height - 2));
        Assert.NotEmpty(d.Session.Selection.Handles);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-165")]
    [Trait("Plan", "N-V11")]
    public void AC165_Escape_AtAnyStep_GoesIdle_ViewAndSelectionUnchanged()
    {
        var vp = Vp(cx: 11, cy: 22, ppu: 2);
        var tool = NewTool(vp);
        // 첫 모서리 지정 전
        tool.Start();
        Assert.True(tool.Escape());
        Assert.Equal(ZoomWindowState.Idle, tool.State);
        // 끌기 중
        tool.Start();
        tool.PointerDown(new Point(100, 100));
        tool.PointerMove(new Point(200, 200));
        Assert.True(tool.Escape());
        Assert.Equal(ZoomWindowState.Idle, tool.State);
        Assert.Null(tool.Preview);
        tool.PointerUp(new Point(200, 200)); // 놓아도 아무 일 없다
        Assert.Equal(ZoomWindowState.Idle, tool.State);
        // 두 번 클릭의 첫 클릭 뒤
        tool.Start();
        tool.PointerDown(new Point(100, 100));
        tool.PointerUp(new Point(100, 100));
        Assert.True(tool.Escape());
        Assert.Equal(ZoomWindowState.Idle, tool.State);
        Assert.False(tool.Escape()); // 이미 Idle이면 소비하지 않는다
        Assert.Equal(new Point2(11, 22), vp.Center);
        Assert.Equal(2, vp.PixelsPerUnit);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-165")]
    [Trait("Plan", "N-V11")]
    public async Task AC165_EscapeInDrawing_CancelsZoomOnly_KeepsSelection()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1), Sample.H(2)]);
        d.StartZoomWindow();
        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        canvas.Focus();
        h.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Harness.Pump();
        Assert.False(d.ZoomTool.IsActive);
        Assert.Equal(2, d.Session.Selection.Count); // 구역 확대 중 Esc는 구역 확대만 취소
        d.Escape();
        Assert.Equal(0, d.Session.Selection.Count); // 평소 Esc는 선택 해제
    }

    [AvaloniaFact]
    [Trait("AC", "AC-162")]
    [Trait("AC", "AC-164")]
    [Trait("Plan", "N-V12")]
    public void AC164_FirstCornerIsKeptInWorldCoordinates_WheelAndPanWhileWaiting()
    {
        var vp = Vp(); // 도면(0..)에서 화면 (500,350)이 도면 (0,0)
        var tool = NewTool(vp);
        tool.Start();
        tool.PointerDown(new Point(500, 350)); // 첫 모서리 = 도면 (0,0)
        tool.PointerUp(new Point(500, 350));
        var rectBefore = tool.Preview; // 첫 모서리와 같은 점(0×0 사각형)
        vp.Pan(100, -40);
        _ = vp.ZoomAt(500, 350, 2);
        tool.PointerMove(new Point(700, 450));
        var (fx, fy) = vp.ToScreen(new Point2(0, 0)); // 사각형은 도면에 붙어 움직인다
        Assert.Equal(fx, tool.Preview!.Value.Left, 6);
        Assert.Equal(fy, tool.Preview!.Value.Top, 6);
        Assert.Equal(0, rectBefore!.Value.Width);
        var second = vp.ToWorld(800, 500);
        tool.PointerDown(new Point(800, 500)); // 둘째 모서리
        Assert.Equal(ZoomWindowState.Idle, tool.State);
        // 확정한 구역이 도면 기준 (0,0)~second와 일치: 새 뷰에서 두 모서리 중점이 화면 가운데
        var (cx, cy) = vp.ToScreen(new Point2(second.X / 2, second.Y / 2));
        Assert.Equal(500, cx, 6);
        Assert.Equal(350, cy, 6);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-161")]
    [Trait("AC", "AC-169")]
    [Trait("Plan", "N-V13")]
    public async Task AC169_CanStart_NoDocumentFalse_EditActiveFalse_BusyMessage_ZKeyIgnoredDuringEdit()
    {
        var none = new ZoomWindowTool(() => false, () => false);
        Assert.False(none.CanStart);
        Assert.False(none.Start());
        Assert.Equal(ZoomWindowState.Idle, none.State);

        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.True(d.ZoomTool.CanStart);
        var msgs = new List<ZoomMessage>();
        d.ZoomMessageRequested += (_, m) => msgs.Add(m);
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Move");
        Assert.True(d.Edit.IsActive);
        Assert.False(d.ZoomTool.CanStart);

        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        canvas.Focus();
        h.Window.KeyPress(Key.Z, RawInputModifiers.None, PhysicalKey.Z, "z");
        Harness.Pump();
        Assert.Equal(ZoomWindowState.Idle, d.ZoomTool.State);
        Assert.True(d.Edit.IsActive); // 진행 중인 편집은 그대로
        var busy = Assert.Single(msgs);
        Assert.Equal("zoom.busy", busy.Key);
        Assert.Equal(3, busy.Seconds);
        Assert.False(h.Vm.IsZoomWindowEnabled); // 단추 비활성(툴팁 이유 tip.editbar.zoomBusy)
        Assert.Contains(Strings.Get("tip.editbar.zoomBusy"), h.Vm.ZoomWindowTip, StringComparison.Ordinal);

        // 휠 확대는 편집 중에도 쓴다.
        var before = d.Viewport.PixelsPerUnit;
        _ = d.Viewport.ZoomAt(100, 100, 1.2);
        Assert.NotEqual(before, d.Viewport.PixelsPerUnit);
    }

    [AvaloniaTheory]
    [InlineData("Move", EditTool.Move)]
    [InlineData("Copy", EditTool.Copy)]
    [InlineData("Line", EditTool.Line)]
    [InlineData("ChangeLayer", EditTool.ChangeLayer)]
    [Trait("AC", "AC-169")]
    [Trait("Plan", "N-V13")]
    public async Task AC169_EditCommandWhileZooming_CancelsZoomThenStartsCommand(string command, EditTool expected)
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        var msgs = new List<ZoomMessage>();
        d.ZoomMessageRequested += (_, m) => msgs.Add(m);
        Assert.True(d.StartZoomWindow());
        Assert.Equal(ZoomWindowState.WaitFirstCorner, d.ZoomTool.State);
        h.Vm.StartEditCommand.Execute(command);
        Assert.False(d.ZoomTool.IsActive);
        if (expected != EditTool.ChangeLayer)
        {
            Assert.Equal(expected, d.Edit.Tool);
        }

        var cancelled = Assert.Single(msgs, m => m.Key == "zoom.cancelledByCommand");
        Assert.Equal(3, cancelled.Seconds);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-169")]
    [Trait("Plan", "N-V13")]
    public async Task AC169_ZKeyStartsFromKoreanInput_CtrlZDoesNot_TextBoxIsNotHijacked()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        canvas.Focus();
        // 한글 입력 상태: 논리 키는 Z가 아니지만 물리 키는 Z.
        h.Window.KeyPress(Key.None, RawInputModifiers.None, PhysicalKey.Z, "ㅋ");
        Harness.Pump();
        Assert.True(d.ZoomTool.IsActive);
        d.ZoomTool.Cancel();
        // Ctrl·Alt·Cmd가 눌리면 한 글자 단축키가 아니다(Ctrl+Z는 실행 취소).
        foreach (var mod in new[] { RawInputModifiers.Control, RawInputModifiers.Alt, RawInputModifiers.Meta })
        {
            h.Window.KeyPress(Key.Z, mod, PhysicalKey.Z, null);
            Harness.Pump();
            Assert.False(d.ZoomTool.IsActive, mod.ToString());
        }

        Assert.False(DrawingCanvas.IsZoomWindowKey(new KeyEventArgs { Key = Key.Z, PhysicalKey = PhysicalKey.Z, Source = new TextBox() }));
        Assert.True(DrawingCanvas.IsZoomWindowKey(new KeyEventArgs { Key = Key.Z, PhysicalKey = PhysicalKey.Z, Source = canvas }));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-161")]
    [Trait("Plan", "N-V13")]
    public async Task AC161_ViewMenuItem_HasZGesture_AndStartsTool()
    {
        using var h = await OpenedAsync();
        var item = h.Find<MenuItem>("S4.Menu.View.ZoomWindow");
        Assert.Equal(Strings.Get("menu.view.zoomWindow"), item.Header);
        Assert.Equal(new KeyGesture(Key.Z), item.InputGesture);
        Assert.True(item.IsEnabled);
        h.Vm.StartZoomWindowCommand.Execute(null);
        Assert.True(h.Vm.Drawing!.ZoomTool.IsActive);
        Assert.True(h.Vm.IsZoomWindowActive);
        Assert.Equal(Strings.Get("zoom.first"), h.Vm.StatusMessage);
        Assert.False(h.Vm.IsBarSelectActive); // 눌림은 하나뿐
    }

    // ---- 읽기 전용·저장 중 (N-V14) ---------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-168")]
    [Trait("Plan", "N-V14")]
    [Trait("Category", "Regression")]
    public async Task AC168_ReadOnlyDocument_ZoomWorks_NoDirty_NoUndoStep_ModelUntouched()
    {
        using var h = await OpenedAsync(ReadOnlyReason.HandleSeedInvalid);
        var d = h.Vm.Drawing!;
        Assert.False(d.IsEditAllowed);
        var snapshot = d.Model.ModelSpace.Select(e => (e.Handle, e)).ToList();
        Assert.True(d.StartZoomWindow());
        Assert.Equal(Strings.Get("zoom.first"), h.Vm.StatusMessage);
        d.Viewport.SetSize(1000, 700);
        var before = d.Viewport.PixelsPerUnit;
        d.ZoomTool.PointerDown(new Point(100, 100));
        d.ZoomTool.PointerUp(new Point(300, 200));
        Assert.False(d.ZoomTool.IsActive);
        Assert.NotEqual(before, d.Viewport.PixelsPerUnit);
        Assert.False(d.IsDirty);
        Assert.False(h.Vm.IsDrawingDirty);
        Assert.DoesNotContain("*", h.Window.Title!, StringComparison.Ordinal);
        Assert.Equal(0, d.Session.Stack.UndoCount);
        Assert.False(d.Session.Stack.CanUndo);
        Assert.Equal(snapshot, d.Model.ModelSpace.Select(e => (e.Handle, e)).ToList());
        Assert.Empty(h.Files.SaveCalls);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-168")]
    [Trait("Plan", "N-V14")]
    public async Task AC168_WhileSaving_ZoomStartsAndFinishes_DocumentAndStacksUnchanged()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.StartEditCommand.Execute("Move");
        d.Edit.SubmitPoint(new Point2(0, 0));
        d.Edit.SubmitPoint(new Point2(1, 1));
        var gate = new TaskCompletionSource();
        h.Files.SaveGate = () => gate.Task;
        var undo = d.Session.Stack.UndoCount;
        var save = h.Vm.SaveCommand.ExecuteAsync(null);
        Assert.True(d.IsSaving);
        Assert.False(d.IsEditAllowed);

        Assert.True(d.StartZoomWindow()); // IsEditAllowed 비적용
        d.Viewport.SetSize(1000, 700);
        var before = d.Viewport.PixelsPerUnit;
        d.ZoomTool.PointerDown(new Point(100, 100));
        d.ZoomTool.PointerUp(new Point(300, 200));
        Assert.NotEqual(before, d.Viewport.PixelsPerUnit);
        Assert.Equal(undo, d.Session.Stack.UndoCount);
        d.StartZoomWindow();
        d.Escape(); // 저장 중에도 Esc로 구역 확대는 취소된다
        Assert.False(d.ZoomTool.IsActive);

        gate.SetResult();
        await save;
        Assert.False(d.IsSaving);
        Assert.Single(h.Files.SaveCalls);
    }

    // ---- 비교 화면 (S-6, N-V15) ------------------------------------------------------------

    private static DrawingModel CompareModel(params Entity[] entities) =>
        new(new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
            [new Layer("0", CadColor.FromAci(7), "Continuous", true, false, false, Sample.H(0x10)), new Layer(Sample.Outline, CadColor.FromAci(1), "Continuous", true, false, false, Sample.H(0x10))],
            entities, null, null, null);

    private static async Task<(Harness H, CompareWorkspaceViewModel Ws)> CompareAsync()
    {
        var h = Harness.Create();
        var a = h.OpenFake("기준.dwg", Sample.Doc(CompareModel(Sample.Line(1, 0, 0, 10, 0), Sample.Line(2, 0, 5, 10, 5))));
        var b = h.OpenFake("대상.dwg", Sample.Doc(CompareModel(Sample.Line(1, 0, 0, 10, 0), Sample.Line(2, 0, 5, 12, 5))));
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        Harness.Pump(6);
        return (h, h.Vm.Compare!);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("AC", "AC-170")]
    [Trait("Plan", "N-V15")]
    public async Task S6_AC170_SameSize_StartFromEitherSide_BothViewsSameCenterScale_RectOnlyOnSpecifiedSide(bool fromB)
    {
        var (h, ws) = await CompareAsync();
        using var host = h;
        var specified = fromB ? ws.SideB : ws.SideA;
        var other = fromB ? ws.SideA : ws.SideB;
        Assert.Equal(ws.SideA.Viewport.Width, ws.SideB.Viewport.Width, 1);
        ws.Synced.SetCursor(new Point2(3, 3), onB: false);
        ws.SelectedRow = ws.Rows.FirstOrDefault();
        var selected = ws.SelectedRow;
        var messages = new List<string>();
        ws.StatusRequested += (_, m) => messages.Add(m);

        h.Vm.StartZoomWindowCommand.Execute(null);
        Assert.True(ws.ZoomTool.IsActive);
        Assert.True(h.Vm.IsZoomWindowActive);
        Assert.Equal(Strings.Get("zoom.first"), h.Vm.StatusMessage);
        Assert.True(ws.ZoomTool.PointerDown(new Point(200, 100), specified.Viewport));
        ws.ZoomTool.PointerMove(new Point(300, 150), specified.Viewport);
        Assert.Same(specified.Viewport, ws.ZoomTool.ActiveViewport); // 사각형은 지정하는 화면에만
        Assert.NotSame(other.Viewport, ws.ZoomTool.ActiveViewport);
        Assert.Equal(Strings.Get("zoom.second"), h.Vm.StatusMessage);
        ws.ZoomTool.PointerUp(new Point(400, 200), specified.Viewport);

        Assert.False(ws.ZoomTool.IsActive);
        Assert.Equal(specified.Viewport.PixelsPerUnit, other.Viewport.PixelsPerUnit, 9);
        Assert.Equal(specified.Viewport.Center, other.Viewport.Center);
        var (ax, ay) = ws.SideA.Viewport.ToScreen(new Point2(5, 5));
        var (bx, by) = ws.SideB.Viewport.ToScreen(new Point2(5, 5));
        Assert.True(Math.Abs(ax - bx) <= 1 && Math.Abs(ay - by) <= 1);
        Assert.DoesNotContain(Strings.Get("zoom.syncPartial"), messages);
        Assert.Equal(new Point2(3, 3), ws.Synced.Cursor); // 커서 동기 유지
        Assert.Same(selected, ws.SelectedRow);           // 차이 선택·강조 유지
        Assert.Equal(Strings.Get("status.ready"), h.Vm.StatusMessage);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-170")]
    [Trait("Plan", "N-V15")]
    public async Task S6_AC170_DifferentSizes_FitsSpecifiedView_SameScaleCenter_SmallerShowsPartial_SyncPartialMessage()
    {
        var (h, ws) = await CompareAsync();
        using var host = h;
        ws.SetSize(1000, 700, 600, 400);
        var messages = new List<string>();
        ws.StatusRequested += (_, m) => messages.Add(m);
        ws.ZoomTool.Start();
        ws.ZoomTool.PointerDown(new Point(100, 100), ws.SideA.Viewport);
        ws.ZoomTool.PointerUp(new Point(500, 300), ws.SideA.Viewport);
        Assert.False(ws.ZoomTool.IsActive);
        Assert.Equal(ws.SideA.Viewport.PixelsPerUnit, ws.SideB.Viewport.PixelsPerUnit, 9); // 지정한 화면 기준
        Assert.Equal(ws.SideA.Viewport.Center, ws.SideB.Viewport.Center);
        Assert.Contains(Strings.Get("zoom.syncPartial"), messages);
        // 지정 화면(A)에는 구역 전체가 보이고, 작은 쪽(B)은 일부만 보인다.
        var pa1 = ws.SideA.Viewport.ToWorld(100, 100);
        var pa2 = ws.SideA.Viewport.ToWorld(500, 300);
        // (구역은 위 호출 전 뷰 기준이므로 새 뷰에서 다시 계산하지 않고, 화면 폭 비교만 한다)
        var visibleA = 1000 / ws.SideA.Viewport.PixelsPerUnit;
        var visibleB = 600 / ws.SideB.Viewport.PixelsPerUnit;
        Assert.True(visibleB < visibleA);
        _ = (pa1, pa2);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-170")]
    [Trait("Plan", "N-V15")]
    public async Task S6_AC170_CanvasPointer_DoesNotPickDiff_ToolbarButtonAndZKeyStart()
    {
        var (h, ws) = await CompareAsync();
        using var host = h;
        var button = h.Find<ToggleButton>("S6.Toolbar.ZoomWindow");
        Assert.True(button.IsEffectivelyVisible);
        h.Vm.StartZoomWindowCommand.Execute(null);
        Assert.True(ws.IsZoomWindowActive);
        ws.ZoomTool.Cancel();

        var canvasB = h.Find<CompareCanvas>("Canvas.CompareB");
        canvasB.Focus();
        h.Window.KeyPress(Key.None, RawInputModifiers.None, PhysicalKey.Z, "ㅋ");
        Harness.Pump();
        Assert.True(ws.ZoomTool.IsActive);

        var selected = ws.SelectedRow;
        var o = canvasB.TranslatePoint(default, h.Window)!.Value;
        var from = new Point(o.X + 100, o.Y + 80);
        var to = new Point(o.X + 300, o.Y + 200);
        h.Window.MouseMove(from);
        h.Window.MouseDown(from, MouseButton.Left);
        h.Window.MouseMove(to);
        Assert.Same(ws.SideB.Viewport, ws.ZoomTool.ActiveViewport);
        h.Window.MouseUp(to, MouseButton.Left);
        Harness.Pump();
        Assert.False(ws.ZoomTool.IsActive);
        Assert.Same(selected, ws.SelectedRow);
        Assert.Equal(ws.SideA.Viewport.PixelsPerUnit, ws.SideB.Viewport.PixelsPerUnit, 9);

        h.Window.KeyPress(Key.None, RawInputModifiers.None, PhysicalKey.Z, "ㅋ");
        h.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Harness.Pump();
        Assert.False(ws.ZoomTool.IsActive);
    }

    // ---- 전체 보기·모양 (N-V16, N-V17) ---------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-171")]
    [Trait("Plan", "N-V16")]
    public async Task AC171_ZoomExtentsAfterZoom_FitsAllObjects_NoPreviousViewCommand()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Viewport.SetSize(1000, 700);
        d.ZoomExtents();
        Assert.Equal(ZoomWindowResult.Applied, d.Viewport.ZoomToWindow(new Point2(0, 0), new Point2(5, 5)));
        d.ZoomExtents();
        var ext = d.Display.Extents!.Value;
        foreach (var p in new[] { ext.Min, ext.Max, new Point2(ext.Min.X, ext.Max.Y), new Point2(ext.Max.X, ext.Min.Y) })
        {
            var (x, y) = d.Viewport.ToScreen(p);
            Assert.InRange(x, 0, 1000);
            Assert.InRange(y, 0, 700);
        }

        Assert.DoesNotContain(typeof(Viewport).GetMethods().Select(m => m.Name), n => n.Contains("Previous", StringComparison.OrdinalIgnoreCase));
    }

    [AvaloniaTheory]
    [InlineData(Background.Black)]
    [InlineData(Background.White)]
    [Trait("AC", "AC-163")]
    [Trait("Plan", "N-V17")]
    public async Task AC163_RectLook_Values2px_Dash8x4_NoFill_Handles6x6_ColorDiffersFromWindowAndCrossing(Background bg)
    {
        using var h = await OpenedAsync();
        var pal = CanvasPalette.For(bg);
        Assert.Equal(2f, pal.ZoomStrokeWidth);
        Assert.Equal(8f, pal.ZoomDash);
        Assert.Equal(4f, pal.ZoomGap);
        Assert.Equal(6f, pal.ZoomHandleSize);
        Assert.NotEqual(pal.CrossingStroke, pal.WindowStroke); // 창(파랑)·교차(초록)와 구분

        using var bmp = new SKBitmap(200, 200);
        using (var canvas = new SKCanvas(bmp))
        {
            canvas.Clear(SKColors.Transparent);
            Controls.OverlayLayer.DrawZoomRect(canvas, new Rect(50, 50, 100, 100), pal);
        }

        Assert.Equal(0, bmp.GetPixel(100, 100).Alpha); // 채우기 없음
        Assert.NotEqual(0, bmp.GetPixel(52, 52).Alpha); // 모서리 6×6 표식(선 폭 밖 영역까지 채워짐)
        Assert.NotEqual(0, bmp.GetPixel(147, 147).Alpha);
        Assert.NotEqual(0, bmp.GetPixel(147, 52).Alpha);
        Assert.NotEqual(0, bmp.GetPixel(52, 147).Alpha);
        Assert.Equal(0, bmp.GetPixel(56, 56).Alpha); // 표식 바깥 안쪽 영역
    }

    [AvaloniaFact]
    [Trait("AC", "AC-163")]
    [Trait("AC", "AC-18")]
    [Trait("Plan", "N-V17")]
    public async Task AC163_WhileSpecifying_PreviewRectIsExposed_CursorCoordinateKeepsUpdating()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var canvas = h.Find<DrawingCanvas>("Canvas.Main");
        d.StartZoomWindow();
        Assert.Null(d.ZoomTool.Preview); // 첫 모서리 전에는 사각형이 없다
        var p = CanvasPoint(h, 100, 100);
        h.Window.MouseMove(p);
        h.Window.MouseDown(p, MouseButton.Left);
        var q = CanvasPoint(h, 260, 190);
        h.Window.MouseMove(q);
        Assert.NotNull(d.ZoomTool.Preview);
        Assert.Equal(160, d.ZoomTool.Preview!.Value.Width, 3);
        Assert.Equal(90, d.ZoomTool.Preview!.Value.Height, 3);
        var expected = d.Viewport.ToWorld(260, 190);
        Assert.NotNull(d.CursorWorld);
        Assert.Equal(expected.X, d.CursorWorld!.Value.X, 3); // 커서 좌표 표시(AC-18)는 도구와 무관하게 갱신
        h.Window.MouseUp(q, MouseButton.Left);
        Assert.NotNull(canvas);
    }

    // ---- 치수 그리기 회전 반영 (단위 ① 이월) ------------------------------------------------------

    private static DrawingModel DimModel(Vector2 offset, double rotation)
    {
        var dimBlk = new BlockDefinition("*D1", new Point2(0, 0), true, false, null, new EntityCollection(
            [new LineEntity(Sample.H(0x911), "0", CadColor.ByLayer, "ByLayer", new Point2(60, 0), new Point2(80, 0))]), Sample.H(0x910));
        var dim = new DimensionEntity(Sample.H(11), Sample.Outline, CadColor.ByLayer, "ByLayer", "Linear", [new Point2(60, 0), new Point2(80, 0)], 20, null, "*D1", offset, rotation);
        return Sample.Model([dim], blocks: [dimBlk]);
    }

    [AvaloniaTheory]
    [InlineData(0, 0, 0, 60, 0, 80, 0)]
    [InlineData(5, 7, 0, 65, 7, 85, 7)]                        // 이동만: 기존과 같다
    [InlineData(10, 0, Math.PI / 2, 10, 60, 10, 80)]           // 90도 회전: (60,0)→(0,60)+(10,0)
    [InlineData(0, 0, Math.PI, -80, 0, -60, 0)]                // 180도
    public async Task AC8_Dimension_DrawnWithBlockRotationAndOffset(double ox, double oy, double rot, double x1, double y1, double x2, double y2)
    {
        using var h = await OpenedAsync(model: DimModel(new Vector2(ox, oy), rot));
        var d = h.Vm.Drawing!;
        var ext = d.Display.Extents!.Value.Normalize();
        Assert.Equal(Math.Min(x1, x2), ext.Min.X, 6);
        Assert.Equal(Math.Max(x1, x2), ext.Max.X, 6);
        Assert.Equal(Math.Min(y1, y2), ext.Min.Y, 6);
        Assert.Equal(Math.Max(y1, y2), ext.Max.Y, 6);

        // 같은 변환으로 선택(hit-test)도 그린 자리에서 된다.
        var mid = new Point2((x1 + x2) / 2, (y1 + y2) / 2);
        d.Click(mid, shift: false);
        Assert.Contains(Sample.H(11), d.Session.Selection.Handles);
    }
}
