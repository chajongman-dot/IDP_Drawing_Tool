using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>
/// 앱 안 사용 설명서(Desktop/Manual/manual.html)에 넣는 그림을 만든다. <c>./scripts/manual.sh</c>가 부른다.
/// 환경 변수 <c>IDP_CAPTURE_DIR</c>이 없으면 바로 끝난다. 화면은 모두 이 파일에서 만든 가상 도면이다.
/// 번호는 그림에 직접 그리며, manual.html의 같은 번호 설명과 맞춰야 한다.
/// </summary>
public class ManualCaptureTests
{
    private const int Scale = 2;

    /// <summary>시험이 아니라 설명서 그림 생성 도구다(scripts/manual.sh). 인수 조건 확인은 ManualTests가 한다.</summary>
    [AvaloniaFact]
    public async Task ManualImages_Generate()
    {
        var dir = Environment.GetEnvironmentVariable("IDP_CAPTURE_DIR");
        if (string.IsNullOrEmpty(dir))
        {
            return;
        }

        Directory.CreateDirectory(dir);
        await CaptureViewAsync(dir);
        await CaptureDrawAsync(dir);
        await CaptureModifyAsync(dir);
        await CaptureDialogsAsync(dir);
        await CaptureCompareAsync(dir);
    }

    // ---- 화면별 --------------------------------------------------------------------

    private static async Task CaptureViewAsync(string dir)
    {
        using var h = NewHarness();
        await ShootAsync(dir, "start", h.Window, null, Mark(h, "S1.Open", Side.Left), Mark(h, "S1.Compare", Side.Left),
            Mark(h, "S1.DropZone", Side.TopInside), Mark(h, "S1.ClearRecent", Side.Left), Mark(h, "Main.Language", Side.Left));

        var d = await OpenAsync(h);
        var window = h.Window;
        await ShootAsync(dir, "main", window, null,
            Mark(h, "S4.Menu.File", Side.Right, Span(h, "S4.Menu.File", "S4.Menu.Help")),
            Mark(h, "S4.Toolbar", Side.RightInside),
            Mark(h, "S4.Layers", Side.BottomInside),
            Mark(h, "Canvas.Main", Side.TopInside),
            Mark(h, "S4.EditBar", Side.BottomInside),
            Mark(h, "S4.Props", Side.BottomInside),
            Mark(h, "S4.Prompt", Side.RightInside),
            new Target(new Rect(0, window.Bounds.Height - 24, 690, 24), Side.RightInside),
            Mark(h, "Main.Language", Side.Left));

        // 편집 도구 막대: 단추마다 번호
        var bar = h.Find<Control>("S4.EditBar");
        var buttons = bar.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("editbar"))
            .Select(b => Box(window, b)).OrderBy(r => Math.Round(r.Y)).ThenBy(r => r.X).ToList();
        var barBox = Box(window, bar);
        var left = buttons.Min(r => r.X);
        var barMarks = buttons.Select(r => new Target(r, r.X < left + 5 ? Side.Left : Side.Right, Outline: false)).ToArray();
        await ShootAsync(dir, "editbar", window, new Rect(barBox.X - 30, barBox.Y, barBox.Width + 40, buttons.Max(r => r.Bottom) - barBox.Y + 10), barMarks);

        var layers = Box(window, h.Find<Control>("S4.Layers"));
        var check = h.Find<ListBox>("S4.Layers.List").GetVisualDescendants().OfType<CheckBox>().First();
        await ShootAsync(dir, "layers", window, new Rect(layers.X, layers.Y, layers.Width + 40, 340),
            Mark(h, "S4.Layers.Search", Side.Right), Mark(h, "S4.Layers.ShowAll", Side.Right, Span(h, "S4.Layers.ShowAll", "S4.Layers.HideAll")),
            Mark(h, "S4.Layers.KeepPicked", Side.Right),
            new Target(new Rect(Box(window, check).TopLeft, new Point(layers.Right - 12, Box(window, check).Bottom)), Side.RightInside));

        // 선택과 속성
        d.Click(new Point2(100, 82), shift: false);
        var canvas = CanvasBox(h);
        var props = Box(window, h.Find<Control>("S4.Props"));
        await ShootAsync(dir, "select", window, new Rect(canvas.X, canvas.Y, props.Right - canvas.X, canvas.Height),
            new Target(World(h, 78, 38, 122, 82), Side.TopInside), new Target(new Rect(props.X, props.Y, props.Width, 250), Side.TopInside));
        d.Session.Selection.Clear();

        // 끌어서 선택
        d.SelectRectangle(new Point2(10, 10), new Point2(50, 110), shift: false);
        await ShootAsync(dir, "select-window", window, canvas, new Target(World(h, 10, 10, 50, 110), Side.Top));
        d.Session.Selection.Clear();

        // 측정
        h.Vm.StartMeasureCommand.Execute("Distance");
        d.Click(new Point2(30, 30), shift: false);
        d.Click(new Point2(170, 30), shift: false);
        Harness.Pump(); // 측정 결과 패널이 배치된 뒤의 위치를 잰다.
        await ShootAsync(dir, "measure", window, null,
            Mark(h, "S4.Toolbar.Measure", Side.Bottom), new Target(World(h, 30, 28, 170, 32), Side.Top), Mark(h, "S4.Props.Measure", Side.BottomInside));
        d.Escape();

        // 상태 표시줄
        d.UpdateCursor(new Point2(100, 60));
        Harness.Pump(); // 커서 좌표 글자 폭이 바뀐 뒤의 위치를 잰다.
        await ShootAsync(dir, "status", window, new Rect(0, window.Bounds.Height - 26, 760, 26), bottomPad: 34,
            Mark(h, "S4.Status.Cursor", Side.Bottom), Mark(h, "S4.Status.Ortho", Side.Bottom), Mark(h, "S4.Status.Snap", Side.Bottom),
            Mark(h, "S4.Status.SnapKinds", Side.Bottom), Mark(h, "S4.Status.Version", Side.Bottom), Mark(h, "S4.Status.DisplayLimits", Side.Bottom));

        // 스냅 표식
        h.Vm.StartEditCommand.Execute("Line");
        d.Edit.SubmitPoint(new Point2(100, 10));
        d.UpdateCursor(new Point2(170.3, 30.3));
        await ShootAsync(dir, "snap", window, World(h, 90, 0, 205, 55), new Target(World(h, 165, 25, 175, 35), Side.Top));
        d.Escape();
    }

    private static async Task CaptureDrawAsync(string dir)
    {
        using var h = NewHarness(1100, 720);
        var d = await OpenAsync(h);
        var window = h.Window;
        d.SetSnapEnabled(false);

        async Task Draw(string name, Rect world, params Target[] extra)
        {
            Harness.Pump();
            var prompt = Box(window, h.Find<Control>("S4.Prompt"));
            var input = Box(window, h.Find<Control>("S4.Prompt.Input"));
            await ShootAsync(dir, name, window, CanvasBox(h).Union(prompt.Inflate(new Thickness(0, 14))),
                [new Target(world, Side.Top), .. extra, new Target(prompt, Side.Top), new Target(input, Side.Top)]);
        }

        Target ModePanel() => new(Box(window, window.GetVisualDescendants().OfType<DrawModeSelector>().First().FindControl<Border>("Panel")!), Side.Right);

        h.Vm.StartEditCommand.Execute("Line");
        d.Edit.SubmitPoint(new Point2(20, -25));
        d.Edit.SubmitPoint(new Point2(90, -25));
        d.UpdateCursor(new Point2(150, -10));
        await Draw("line", World(h, 20, -25, 150, -10));
        d.Escape();

        h.Vm.StartEditCommand.Execute("Polyline");
        foreach (var (x, y) in new[] { (215.0, 0.0), (240.0, 25.0), (265.0, 0.0), (290.0, 25.0) })
        {
            d.Edit.SubmitPoint(new Point2(x, y));
        }

        d.UpdateCursor(new Point2(305, 0));
        await Draw("polyline", World(h, 215, 0, 305, 25));
        d.Escape();

        h.Vm.StartEditCommand.Execute("Rectangle");
        d.Edit.SubmitPoint(new Point2(215, -30));
        d.UpdateCursor(new Point2(290, 0));
        await Draw("rectangle", World(h, 215, -30, 290, 0));
        d.Escape();

        d.Edit.SetCircleMode(CircleMode.ThreePoint);
        h.Vm.StartEditCommand.Execute("Circle");
        d.Edit.SubmitPoint(new Point2(235, 10));
        d.Edit.SubmitPoint(new Point2(260, 45));
        d.UpdateCursor(new Point2(285, 10));
        Harness.Pump();
        await Draw("circle", World(h, 235, -8, 285, 45), ModePanel());
        d.Escape();
        d.Edit.SetCircleMode(CircleMode.CenterRadius);

        h.Vm.StartEditCommand.Execute("Arc");
        d.Edit.SubmitPoint(new Point2(225, -20));
        d.Edit.SubmitPoint(new Point2(255, 5));
        d.UpdateCursor(new Point2(290, -20));
        Harness.Pump();
        await Draw("arc", World(h, 225, -20, 290, 5), ModePanel());
        d.Escape();
    }

    private static async Task CaptureModifyAsync(string dir)
    {
        using var h = NewHarness(1100, 720);
        var d = await OpenAsync(h);
        var window = h.Window;
        d.SetSnapEnabled(false);

        async Task Modify(string name, params Target[] marks)
        {
            Harness.Pump();
            var prompt = Box(window, h.Find<Control>("S4.Prompt"));
            await ShootAsync(dir, name, window, CanvasBox(h).Union(prompt.Inflate(new Thickness(0, 14))), [.. marks, new Target(prompt, Side.Top)]);
        }

        Border Panel(string name)
        {
            Harness.Pump();
            return window.GetVisualDescendants().OfType<DrawModeSelector>().First().FindControl<Border>(name)!;
        }

        d.Session.Selection.Set([Sample.H(10)]);
        h.Vm.StartEditCommand.Execute("Move");
        d.Edit.SubmitPoint(new Point2(100, 60));
        d.UpdateCursor(new Point2(130, 10));
        await Modify("move", new Target(World(h, 97, 57, 103, 63), Side.Left), new Target(World(h, 108, -12, 152, 32), Side.Right));
        d.Escape();
        d.Session.Selection.Clear();

        d.Session.Selection.Set([Sample.H(30), Sample.H(31)]);
        h.Vm.StartEditCommand.Execute("Rotate");
        d.Edit.SubmitPoint(new Point2(30, 90));
        d.Edit.InputText = "-30";
        d.UpdateCursor(new Point2(50, 75));
        Harness.Pump();
        await Modify("rotate", new Target(World(h, 26, 86, 34, 94), Side.Left), new Target(Box(window, h.Find<Control>("S4.Prompt.Input")), Side.Top));
        d.Escape();
        d.Session.Selection.Clear();

        d.Session.Selection.Set([Sample.H(20), Sample.H(21)]);
        h.Vm.StartEditCommand.Execute("Mirror");
        d.Edit.SubmitPoint(new Point2(100, -15));
        d.Edit.SubmitPoint(new Point2(100, 135));
        var mirror = Panel("MirrorPanel");
        await Modify("mirror", new Target(World(h, 97, -15, 103, 135), Side.Right), new Target(Box(window, mirror), Side.Right));
        d.Escape();
        d.Session.Selection.Clear();

        h.Vm.StartEditCommand.Execute("Offset");
        Assert.True(d.Edit.SubmitText("10"));
        d.Click(new Point2(100, 82), shift: false);
        d.UpdateCursor(new Point2(100, 90));
        var mode = Panel("Panel");
        await Modify("offset", new Target(Box(window, mode), Side.Right), new Target(World(h, 78, 38, 122, 82), Side.TopInside), new Target(World(h, 68, 28, 132, 92), Side.Right));
        d.Escape();

        h.Vm.StartEditCommand.Execute("Trim");
        d.UpdateCursor(new Point2(260, 80));
        await Modify("trim", new Target(World(h, 240, 76, 280, 84), Side.Top));
        d.Escape();

        h.Vm.StartEditCommand.Execute("Extend");
        d.UpdateCursor(new Point2(252, 30));
        await Modify("extend", new Target(World(h, 220, 26, 255, 34), Side.Top), new Target(World(h, 255, 26, 280, 34), Side.Top));
        d.Escape();
    }

    private static async Task CaptureDialogsAsync(string dir)
    {
        using var h = NewHarness();
        var d = await OpenAsync(h);

        h.Vm.EditTextCommand.Execute(null);
        Harness.Pump();
        await DialogAsync(dir, "text", new AddTextDialog(h.Dialogs.AddTexts[^1]));
        d.Escape();

        h.Vm.StartEditCommand.Execute("Symbol");
        Harness.Pump();
        await DialogAsync(dir, "symbol", new SymbolDialog(h.Dialogs.Symbols[^1]));
        d.Escape();

        d.Session.Selection.Set([Sample.H(20), Sample.H(21)]);
        h.Vm.CreateSymbolCommand.Execute(null);
        Harness.Pump();
        await DialogAsync(dir, "symbol-create", new CreateSymbolDialog(h.Dialogs.Creates[^1]));

        h.Vm.ShowStyleCommand.Execute(null);
        Harness.Pump();
        await DialogAsync(dir, "style", new StyleDialog(h.Dialogs.Styles[^1]));
        d.Session.Selection.Clear();

        h.Vm.ShowSettingsCommand.Execute(null);
        Harness.Pump();
        var settings = new SettingsDialog(h.Dialogs.SettingsShown[^1], h.Dialogs.ShowMessageAsync);
        settings.Show();
        Harness.Pump();
        var categories = settings.GetVisualDescendants().OfType<ListBox>().First();
        categories.SelectedIndex = 3;
        await ShootAsync(dir, "settings", settings, null);
        settings.Close();

        using var old = NewHarness();
        await old.Vm.OpenPathAsync(old.OpenFake("브래킷-구버전.dwg", Sample.Doc(DemoModel(), version: DwgVersion.AC1018)));
        Harness.Pump();
        old.Vm.Drawing!.Session.Selection.Set([Sample.H(10)]);
        old.Vm.DeleteSelectedCommand.Execute(null);
        await old.Vm.SaveCommand.ExecuteAsync(null);
        await DialogAsync(dir, "save-version", new SaveVersionDialog(old.Dialogs.SaveVersions[^1]));
    }

    private static async Task CaptureCompareAsync(string dir)
    {
        using var h = NewHarness();
        const string a = @"C:\도면\브래킷-A.dwg";
        const string b = @"C:\도면\브래킷-B.dwg";
        var edited = Entities().Where(e => e.Handle != Sample.H(23))
            .Select(e => e.Handle == Sample.H(10) ? new CircleEntity(e.Handle, e.Layer, e.Color, "ByLayer", new Point2(100, 60), 28) : e)
            .Append(Sample.Line(90, 60, 110, 140, 110, "외형")).ToList();
        h.Files.Documents[a] = Sample.Doc(DemoModel(), path: a);
        h.Files.Documents[b] = Sample.Doc(DemoModel(edited), path: b);
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            await DialogAsync(dir, "compare-setup", new CompareSetupDialog(m));
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        Harness.Pump(10);
        h.Vm.Compare!.SelectedRow = h.Vm.Compare.Rows[0];
        h.Vm.ZoomExtentsCommand.Execute(null);
        Harness.Pump();
        await ShootAsync(dir, "compare", h.Window, null,
            Mark(h, "S6.Toolbar.PrevDiff", Side.TopRight, Span(h, "S6.Toolbar.PrevDiff", "S6.Toolbar.NextDiff")),
            Mark(h, "S6.Toggle.Deleted", Side.Bottom, Span(h, "S6.Toggle.Deleted", "S6.Toggle.Unchanged")),
            Mark(h, "S6.HeaderA", Side.RightInside), Mark(h, "S6.HeaderB", Side.RightInside),
            Mark(h, "S6.DiffList", Side.LeftInside), Mark(h, "S6.Toolbar.Export", Side.Top), Mark(h, "S6.Toolbar.Close", Side.Top));
    }

    // ---- 가상 도면 ------------------------------------------------------------------

    private static DrawingModel DemoModel(IEnumerable<Entity>? entities = null)
    {
        static Layer L(string name, int aci, bool locked = false) => new(name, CadColor.FromAci(aci), "Continuous", true, false, locked, Sample.H(0x10));
        return new DrawingModel(
            new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 2, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
            [L("0", 7), L("외형", 7), L("구멍", 4), L("중심선", 1), L("문자", 3), L("보조", 2), L("기준(잠금)", 8, locked: true)],
            entities ?? Entities(), null, null, [new TextStyle("Standard", "txt.shx", null, null, 1, 0)]);
    }

    private static List<Entity> Entities()
    {
        static Entity Circle(ulong h, double x, double y, double r) =>
            new CircleEntity(Sample.H(h), "구멍", CadColor.ByLayer, "ByLayer", new Point2(x, y), r);
        static Entity Line(ulong h, double x1, double y1, double x2, double y2, string layer = "외형") => Sample.Line(h, x1, y1, x2, y2, layer);
        static Entity Text(ulong h, string text, double x, double y) =>
            new TextEntity(Sample.H(h), "문자", CadColor.ByLayer, "ByLayer", text, new Point2(x, y), 6, 0, 1, 0, "Standard", 0, 0, null);
        return
        [
            Line(1, 0, 0, 200, 0), Line(2, 200, 0, 200, 120), Line(3, 200, 120, 0, 120), Line(4, 0, 120, 0, 0),
            Circle(10, 100, 60, 22),
            Line(20, 45, 45, 65, 60), Line(21, 65, 60, 45, 75),
            Circle(30, 30, 90, 8), Line(31, 30, 90, 48, 90, "중심선"),
            Circle(22, 30, 30, 8), Circle(23, 170, 30, 8), Circle(24, 170, 90, 8),
            new ArcEntity(Sample.H(25), "외형", CadColor.ByLayer, "ByLayer", new Point2(150, 60), 14, -Math.PI / 2, Math.PI / 2),
            Line(40, 220, 80, 300, 80, "보조"), Line(41, 240, 45, 240, 110, "보조"), Line(42, 280, 10, 280, 110, "보조"), Line(43, 220, 30, 255, 30, "보조"),
            Text(50, "브래킷 A-1", 70, 100),
        ];
    }

    private static Harness NewHarness(double width = 1280, double height = 820)
    {
        var h = Harness.Create();
        h.Window.Width = width;
        h.Window.Height = height;
        Harness.Pump();
        return h;
    }

    private static async Task<DrawingViewModel> OpenAsync(Harness h)
    {
        await h.Vm.OpenPathAsync(h.OpenFake("브래킷.dwg", Sample.Doc(DemoModel())));
        Harness.Pump(10);
        var d = h.Vm.Drawing!;
        d.Viewport.ZoomExtents(new Extents2(new Point2(-10, -40), new Point2(315, 145)));
        return d;
    }

    // ---- 위치 계산과 그리기 ---------------------------------------------------------

    private enum Side
    {
        Left,
        Right,
        Top,
        Bottom,
        LeftInside,
        RightInside,
        TopInside,
        BottomInside,
        TopRight,
    }

    private sealed record Target(Rect Box, Side Side, bool Outline = true);

    private static Rect Box(Window window, Visual v) =>
        new(v.TranslatePoint(new Point(0, 0), window) ?? throw new InvalidOperationException("not in window"), v.Bounds.Size);

    private static Target Mark(Harness h, string id, Side side, Rect? box = null) => new(box ?? Box(h.Window, h.Find<Control>(id)), side);

    private static Rect Span(Harness h, string first, string last) => Box(h.Window, h.Find<Control>(first)).Union(Box(h.Window, h.Find<Control>(last)));

    private static Rect CanvasBox(Harness h) => Box(h.Window, h.Find<DrawingCanvas>("Canvas.Main"));

    private static Rect World(Harness h, double x1, double y1, double x2, double y2)
    {
        var origin = CanvasBox(h).TopLeft;
        var view = h.Vm.Drawing!.Viewport;
        var (ax, ay) = view.ToScreen(new Point2(x1, y1));
        var (bx, by) = view.ToScreen(new Point2(x2, y2));
        return new Rect(origin + new Point(ax, ay), origin + new Point(bx, by)).Normalize();
    }

    private static async Task DialogAsync(string dir, string name, Window dialog)
    {
        dialog.Show();
        await ShootAsync(dir, name, dialog, null);
        dialog.Close();
    }

    private static Task ShootAsync(string dir, string name, Window window, Rect? crop, params Target[] targets) =>
        ShootAsync(dir, name, window, crop, bottomPad: 0, targets);

    /// <param name="bottomPad">화면 맨 아래 요소의 번호를 화면 밖에 두기 위한 흰 여백(논리 px).</param>
    private static async Task ShootAsync(string dir, string name, Window window, Rect? crop, int bottomPad, params Target[] targets)
    {
        for (var i = 0; i < 6; i++)
        {
            Harness.Pump();
            await Task.Delay(30);
        }

        var size = window.Bounds.Size;
        using var target = new RenderTargetBitmap(new PixelSize((int)size.Width * Scale, (int)size.Height * Scale), new Vector(96 * Scale, 96 * Scale));
        target.Render(window);
        using var stream = new MemoryStream();
        target.Save(stream);
        using var full = SKBitmap.Decode(stream.ToArray());
        var area = (crop ?? new Rect(size)).Intersect(new Rect(size));
        var pixels = new SKRectI((int)(area.X * Scale), (int)(area.Y * Scale), (int)(area.Right * Scale), (int)(area.Bottom * Scale));
        using var cut = new SKBitmap(pixels.Width, pixels.Height + (bottomPad * Scale));
        using (var canvas = new SKCanvas(cut))
        {
            canvas.Clear(SKColors.White);
            canvas.DrawBitmap(full, pixels, new SKRect(0, 0, pixels.Width, pixels.Height));
            Annotate(canvas, cut.Width, cut.Height, area, targets);
        }

        using var data = cut.Encode(SKEncodedImageFormat.Png, 100);
        await using var file = File.Create(Path.Combine(dir, name + ".png"));
        data.SaveTo(file);
    }

    private static void Annotate(SKCanvas canvas, int width, int height, Rect area, IReadOnlyList<Target> targets)
    {
        const float Radius = 11 * Scale;
        var accent = new SKColor(0xE8, 0x59, 0x0C);
        using var outline = new SKPaint { Style = SKPaintStyle.Stroke, Color = accent, StrokeWidth = 2 * Scale, IsAntialias = true };
        using var fill = new SKPaint { Style = SKPaintStyle.Fill, Color = accent, IsAntialias = true };
        using var ring = new SKPaint { Style = SKPaintStyle.Stroke, Color = SKColors.White, StrokeWidth = 1.5f * Scale, IsAntialias = true };
        using var text = new SKPaint { Color = SKColors.White, IsAntialias = true, TextSize = 13 * Scale, TextAlign = SKTextAlign.Center, FakeBoldText = true };
        for (var i = 0; i < targets.Count; i++)
        {
            var (box, side, boxed) = targets[i];
            var r = new SKRect(
                (float)((box.X - area.X) * Scale), (float)((box.Y - area.Y) * Scale),
                (float)((box.Right - area.X) * Scale), (float)((box.Bottom - area.Y) * Scale));
            if (boxed)
            {
                canvas.DrawRoundRect(SKRect.Create(r.Left - 3, r.Top - 3, r.Width + 6, r.Height + 6), 6, 6, outline);
            }

            var gap = Radius + 6;
            var (x, y) = side switch
            {
                Side.Left => (r.Left - gap, r.MidY),
                Side.Right => (r.Right + gap, r.MidY),
                Side.Top => (r.MidX, r.Top - gap),
                Side.TopRight => (r.Right, r.Top - gap),
                Side.Bottom => (r.MidX, r.Bottom + gap),
                Side.LeftInside => (r.Left + gap, r.MidY),
                Side.RightInside => (r.Right - gap, r.MidY),
                Side.TopInside => (r.MidX, r.Top + gap),
                _ => (r.MidX, r.Bottom - gap),
            };
            x = Math.Clamp(x, Radius + 2, width - Radius - 2);
            y = Math.Clamp(y, Radius + 2, height - Radius - 2);
            canvas.DrawCircle(x, y, Radius, fill);
            canvas.DrawCircle(x, y, Radius, ring);
            canvas.DrawText((i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), x, y + (4.5f * Scale), text);
        }
    }
}
