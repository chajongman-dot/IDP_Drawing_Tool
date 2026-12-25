using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Controls;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>편집 도구 막대 15단추(S-4, AC-115·AC-173~AC-176): 신규 5단추(원·호·회전·색선종류·구역 확대)와 막대 스크롤. 가상 도면만 쓴다.</summary>
public class EditBarNewButtonsTests
{
    private static readonly string[] Order = ["Select", "Hand", "Line", "Polyline", "Rectangle", "Circle", "Arc", "Text", "Symbol", "Move", "Copy", "Rotate", "Delete", "Mirror", "Offset", "Trim", "Extend", "ChangeLayer", "Style", "Undo", "Redo", "ZoomWindow", "Snap"];

    private static async Task<Harness> OpenedAsync(ReadOnlyReason? readOnly = null, DwgVersion version = DwgVersion.AC1032)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("막대.dwg", Sample.Doc(Sample.TwelveKinds(), readOnly, version)));
        Harness.Pump();
        return h;
    }

    private static ContentControl Btn(Harness h, string name) => h.Find<ContentControl>("S4.EditBar." + name);

    private static string Tip(Control c) => (string)ToolTip.GetTip(c)!;

    private static void Notices(Harness h, int n)
    {
        for (var i = 0; i < n; i++)
        {
            h.Vm.Notices.Add(new NoticeViewModel(NoticeKind.Warning, "가상 알림 " + i, "S4.Notice.Test" + i));
        }

        Harness.Pump();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-115")]
    [Trait("AC", "AC-286")]
    [Trait("AC", "AC-432")]
    [Trait("Plan", "N-U01")]
    public async Task S4_AC432_Bar_HasTwentyThreeButtonsInFiveNamedGroups_TwoColumns()
    {
        using var h = await OpenedAsync();
        var bar = h.Find<Border>("S4.EditBar");
        var groups = bar.GetVisualDescendants().OfType<WrapPanel>().ToList();
        Assert.Equal([2, 7, 8, 2, 4], groups.Select(g => g.Children.Count));
        Assert.Equal(Order, groups.SelectMany(g => g.Children).Select(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b)!["S4.EditBar.".Length..]));
        string[] keys = ["select", "draw", "modify", "props", "history"];
        Assert.Equal(keys.Select(k => Strings.Get("editbar.group." + k)), groups.Select(g => Avalonia.Automation.AutomationProperties.GetName(g)));
        Assert.Equal(4, bar.GetVisualDescendants().OfType<Border>().Count(b => b.Classes.Contains("bargroupline")));
        Assert.All(Order, n => Assert.Equal(new Size(32, 32), Btn(h, n).Bounds.Size));
        Assert.All(groups, g => Assert.Equal(Btn(h, "Select").Bounds.X, g.Children[0].Bounds.X));
        Assert.All(groups, g => Assert.Equal(g.Children[0].Bounds.Y, g.Children[1].Bounds.Y)); // 첫 줄에 두 단추
    }

    [AvaloniaTheory]
    [InlineData(AppLanguage.Ko)]
    [InlineData(AppLanguage.En)]
    [Trait("AC", "AC-433")]
    public async Task S4_AC433_Bar_NoScrollAt680And800_GroupNamesNotClipped(AppLanguage language)
    {
        using var h = await OpenedAsync();
        try
        {
            _ = h.Localization.Set(language);
            h.Window.Width = 1024;
            h.Vm.Notices.Clear();
            var scroll = h.Find<ScrollViewer>("S4.EditBar.Scroll");
            foreach (var height in new[] { 680, 800 })
            {
                h.Window.Height = height;
                Harness.Pump(6);
                Assert.True(scroll.Extent.Height <= scroll.Viewport.Height + 0.5, $"{height}: {scroll.Extent.Height} vs {scroll.Viewport.Height}");
                Assert.All(Order, n => Assert.InRange(Btn(h, n).TranslatePoint(new Point(0, 32), scroll)!.Value.Y, 32, scroll.Viewport.Height + 0.5));
            }

            var labels = scroll.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Classes.Contains("bargroup")).ToList();
            Assert.Equal(5, labels.Count);
            var room = ((Control)labels[0].GetVisualParent()!).Bounds.Width;
            Assert.All(labels, t =>
            {
                var free = new TextBlock { Text = t.Text, FontSize = t.FontSize, FontFamily = t.FontFamily };
                free.Measure(Size.Infinity);
                Assert.True(free.DesiredSize.Width <= room, $"{t.Text}: {free.DesiredSize.Width} > {room}");
            });
        }
        finally
        {
            _ = h.Localization.Set(AppLanguage.Ko);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-115")]
    [Trait("AC", "AC-173")]
    [Trait("Plan", "N-U02")]
    public async Task S4_AC115_Bar_IsScrollViewer_NoScrollAt1024x680_ScrollsWithNotices()
    {
        using var h = await OpenedAsync();
        h.Window.Width = 1024;
        h.Window.Height = 680;
        h.Vm.Notices.Clear(); // 열기 알림(예: 표시 제한) 없이 알림 띠 0줄부터 시작
        Harness.Pump();
        var scroll = h.Find<ScrollViewer>("S4.EditBar.Scroll");
        Assert.Equal(ScrollBarVisibility.Auto, scroll.VerticalScrollBarVisibility);
        Assert.Equal(ScrollBarVisibility.Disabled, scroll.HorizontalScrollBarVisibility);
        Assert.Equal(76, h.Find<Border>("S4.EditBar").Bounds.Width);
        Assert.All(Order, n => Assert.Equal(32, Btn(h, n).Bounds.Height));

        // 두 칸 배치(AC-433): 알림 띠 0줄이면 1024×680 최소 창에서도 스크롤이 없다.
        Assert.True(scroll.Extent.Height <= scroll.Viewport.Height + 0.5, $"{scroll.Extent.Height} vs {scroll.Viewport.Height}");

        // 알림 6줄: 막대가 잘리지 않고 스크롤로 마지막(스냅)까지 도달한다.
        Notices(h, 6);
        Harness.Pump();
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height, "알림 띠 6줄에서는 스크롤이 생겨야 한다");
        scroll.ScrollToEnd();
        Harness.Pump();
        var snap = Btn(h, "Snap");
        var bottom = snap.TranslatePoint(new Point(0, snap.Bounds.Height), scroll)!.Value.Y;
        Assert.InRange(bottom, 0, scroll.Viewport.Height + 0.5);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-119")]
    [Trait("AC", "AC-173")]
    [Trait("Plan", "N-U02")]
    public async Task S4_AC119_Bar_FocusOnHiddenButton_ScrollsItIntoView()
    {
        using var h = await OpenedAsync();
        h.Window.Width = 1024;
        h.Window.Height = 680;
        h.Vm.Notices.Clear();
        Notices(h, 6);
        var scroll = h.Find<ScrollViewer>("S4.EditBar.Scroll");
        Assert.Equal(0, scroll.Offset.Y);
        Btn(h, "Snap").Focus();
        Harness.Pump();
        Harness.Pump();
        Assert.True(scroll.Offset.Y > 0);
        var snap = Btn(h, "Snap");
        var bottom = snap.TranslatePoint(new Point(0, snap.Bounds.Height), scroll)!.Value.Y;
        Assert.InRange(bottom, 0, scroll.Viewport.Height + 0.5);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-173")]
    [Trait("AC", "AC-121")]
    [Trait("AC", "AC-175")]
    [Trait("Plan", "N-U03")]
    public async Task S4_AC173_NewButtons_ShareCommands_WithMenu_AndStartRightCommand()
    {
        using var h = await OpenedAsync();
        Assert.Same(h.Vm.StartEditCommand, ((Button)Btn(h, "Rotate")).Command);
        Assert.Same(h.Vm.StartEditCommand, ((Button)Btn(h, "Circle")).Command);
        Assert.Same(h.Vm.StartEditCommand, ((Button)Btn(h, "Arc")).Command);
        Assert.Same(h.Vm.ShowStyleCommand, ((Button)Btn(h, "Style")).Command);
        Assert.Same(h.Vm.StartZoomWindowCommand, ((Button)Btn(h, "ZoomWindow")).Command);
        Assert.Equal("Rotate", ((Button)Btn(h, "Rotate")).CommandParameter);
        Assert.Equal("Circle", ((Button)Btn(h, "Circle")).CommandParameter);
        Assert.Equal("Arc", ((Button)Btn(h, "Arc")).CommandParameter);
        Assert.Same(((Button)Btn(h, "Rotate")).Command, h.Find<MenuItem>("S4.Menu.Edit.Rotate").Command);
        Assert.Same(((Button)Btn(h, "Circle")).Command, h.Find<MenuItem>("S4.Menu.Edit.Circle").Command);
        Assert.Same(((Button)Btn(h, "Arc")).Command, h.Find<MenuItem>("S4.Menu.Edit.Arc").Command);
        Assert.Same(((Button)Btn(h, "Style")).Command, h.Find<MenuItem>("S4.Menu.Edit.Style").Command);
        Assert.Same(((Button)Btn(h, "ZoomWindow")).Command, h.Find<MenuItem>("S4.Menu.View.ZoomWindow").Command);

        var d = h.Vm.Drawing!;
        ((Button)Btn(h, "Circle")).Command!.Execute("Circle");
        Assert.Equal(EditTool.Circle, d.Edit.Tool);
        d.Escape();
        ((Button)Btn(h, "Arc")).Command!.Execute("Arc");
        Assert.Equal(EditTool.Arc, d.Edit.Tool);
        d.Escape();
        ((Button)Btn(h, "Rotate")).Command!.Execute("Rotate"); // 선택 없이도 시작
        Assert.Equal(EditTool.Rotate, d.Edit.Tool);
        d.Escape();

        d.Session.Selection.Set([Sample.H(1)]);
        ((Button)Btn(h, "Style")).Command!.Execute(null);
        await Harness.PumpUntil(() => h.Dialogs.Styles.Count > 0);
        Assert.Single(h.Dialogs.Styles);

        ((Button)Btn(h, "ZoomWindow")).Command!.Execute(null);
        Harness.Pump();
        Assert.Equal("zoom.first", d.ZoomTool.PromptKey);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-158")]
    [Trait("Plan", "N-U18")]
    public async Task S4_AC158_ReadOnlyDocument_PropertyPanelHasNoEditableControls_ModelUntouched()
    {
        // 속성 패널은 표시 전용이다(AC-30). 읽기 전용 도면에서도 값을 고칠 입력 수단이 없고, 선택·패널 갱신이 도면·실행 취소 단계·변경 표시를 건드리지 않는다.
        using var h = await OpenedAsync(ReadOnlyReason.HandleSeedInvalid);
        var d = h.Vm.Drawing!;
        var before = d.Session.Model.ModelSpace.ToList();
        d.Session.Selection.Set([Sample.H(1)]);
        Harness.Pump();
        Assert.NotEmpty(d.Properties.Rows);
        var props = h.Find<Border>("S4.Props");
        Assert.Empty(props.GetVisualDescendants().OfType<TextBox>());
        Assert.Empty(props.GetVisualDescendants().OfType<ComboBox>());
        Assert.Empty(props.GetVisualDescendants().OfType<CheckBox>());
        Assert.Equal(before, d.Session.Model.ModelSpace.ToList());
        Assert.Equal(0, d.Session.Stack.UndoCount);
        Assert.False(d.Session.IsDirty);
        foreach (var n in new[] { "Style", "Rotate", "Circle", "Arc" })
        {
            Assert.False(Btn(h, n).IsEnabled, n);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-175")]
    [Trait("AC", "AC-176")]
    [Trait("Plan", "N-U04")]
    public async Task S4_AC175_NewButtons_Disabled_ReadOnly_WithReason_ZoomWindowStaysEnabled()
    {
        using var h = await OpenedAsync(ReadOnlyReason.HandleSeedInvalid);
        h.Vm.Drawing!.Session.Selection.Set([Sample.H(1)]);
        Harness.Pump();
        foreach (var n in new[] { "Circle", "Arc", "Rotate", "Style" })
        {
            Assert.False(Btn(h, n).IsEnabled, n);
            Assert.StartsWith(Strings.Get("tip.readOnly"), Tip(Btn(h, n)), StringComparison.Ordinal);
            Assert.True(ToolTip.GetShowOnDisabled(Btn(h, n)), n);
        }

        Assert.True(Btn(h, "ZoomWindow").IsEnabled);
        Assert.Equal(Strings.Format("tip.editbar.format", ("name", Strings.Get("tool.zoomWindow")), ("key", "Z")), Tip(Btn(h, "ZoomWindow")));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-175")]
    [Trait("AC", "AC-176")]
    [Trait("Plan", "N-U04")]
    public async Task S4_AC176_Saving_DisablesDrawingButtons_ZoomWindowStaysEnabled()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.Session.Selection.Set([Sample.H(1)]);
        d.IsSaving = true;
        Harness.Pump();
        foreach (var n in new[] { "Circle", "Arc", "Rotate", "Style" })
        {
            Assert.False(Btn(h, n).IsEnabled, n);
            Assert.StartsWith(Strings.Get("status.saving"), Tip(Btn(h, n)), StringComparison.Ordinal);
        }

        Assert.True(Btn(h, "ZoomWindow").IsEnabled);
        d.IsSaving = false;
        Harness.Pump();
        Assert.True(Btn(h, "Rotate").IsEnabled);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-175")]
    [Trait("Plan", "N-U04")]
    public async Task S4_AC175_Style_NeedsSelection_RotateDoesNot_ZoomBusyWhileEditing()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.False(Btn(h, "Style").IsEnabled);
        Assert.StartsWith(Strings.Get("tip.editbar.needSelection"), Tip(Btn(h, "Style")), StringComparison.Ordinal);
        Assert.True(Btn(h, "Rotate").IsEnabled);
        d.Session.Selection.Set([Sample.H(1)]);
        Harness.Pump();
        Assert.True(Btn(h, "Style").IsEnabled);

        h.Vm.StartEditCommand.Execute("Line");
        Harness.Pump();
        Assert.True(Btn(h, "ZoomWindow").IsEnabled); // 그리기 도구 중에는 구역 확대로 바꿀 수 있다(AC-429)
        h.Vm.StartEditCommand.Execute("Move");
        Harness.Pump();
        Assert.False(Btn(h, "ZoomWindow").IsEnabled);
        Assert.StartsWith(Strings.Get("tip.editbar.zoomBusy"), Tip(Btn(h, "ZoomWindow")), StringComparison.Ordinal);
        d.Escape();
        Harness.Pump();
        Assert.True(Btn(h, "ZoomWindow").IsEnabled);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-118")]
    [Trait("AC", "AC-175")]
    [Trait("Plan", "N-U05")]
    public async Task S4_AC118_Pressed_NewButtons_FollowCommand_ZoomWindowPressedDuringPick_StyleNeverPressed()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        List<string> Active() => Order.Where(n => n != "Snap" && Btn(h, n).Classes.Contains("active")).ToList();
        foreach (var n in new[] { "Circle", "Arc", "Rotate" })
        {
            h.Vm.StartEditCommand.Execute(n);
            Harness.Pump();
            Assert.Equal([n], Active());
            d.Escape();
            Harness.Pump();
            Assert.Equal(["Select"], Active());
        }

        h.Vm.StartZoomWindowCommand.Execute(null);
        Harness.Pump();
        Assert.Equal(["ZoomWindow"], Active());
        // 구역 확대 지정 중 선택 단추 클릭 → 취소
        d.ZoomTool.Cancel();
        Harness.Pump();
        Assert.Equal(["Select"], Active());
        d.Session.Selection.Set([Sample.H(1)]);
        h.Vm.ShowStyleCommand.Execute(null);
        await Harness.PumpUntil(() => h.Dialogs.Styles.Count > 0);
        Assert.DoesNotContain("Style", Active());
    }

    [AvaloniaFact]
    [Trait("AC", "AC-119")]
    [Trait("AC", "AC-175")]
    [Trait("AC", "AC-434")]
    [Trait("Plan", "N-U06")]
    public async Task S4_AC119_Keyboard_ArrowsWalkBar_SkippingDisabled_EnterStartsCommand()
    {
        using var h = await OpenedAsync();
        h.Vm.Drawing!.Session.Selection.Set([Sample.H(1)]);
        Harness.Pump();
        Assert.All(Order, n => Assert.True(Btn(h, n).Focusable, n));
        Btn(h, "Line").Focus();
        foreach (var (key, physical, expected) in new[]
        {
            (Key.Down, PhysicalKey.ArrowDown, "Rectangle"),
            (Key.Right, PhysicalKey.ArrowRight, "Circle"),
            (Key.Down, PhysicalKey.ArrowDown, "Arc"),  // 문자는 선(LINE) 선택에서 비활성이라 같은 줄의 옆 칸으로
            (Key.Down, PhysicalKey.ArrowDown, "Move"), // 심볼 줄 전체가 비활성이라 다음 줄로
            (Key.Right, PhysicalKey.ArrowRight, "Copy"),
        })
        {
            h.Window.KeyPress(key, RawInputModifiers.None, physical, null);
            Harness.Pump();
            Assert.True(Btn(h, expected).IsFocused, expected);
        }

        Btn(h, "Rotate").Focus();
        h.Window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        h.Window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Harness.Pump();
        Assert.Equal(EditTool.Rotate, h.Vm.Drawing!.Edit.Tool);
    }

    private static void Tap(Harness h, Key key, PhysicalKey physical, RawInputModifiers mods = RawInputModifiers.None)
    {
        h.Window.KeyPress(key, mods, physical, null);
        h.Window.KeyRelease(key, mods, physical, null);
        Harness.Pump();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-434")]
    public async Task S4_AC434_Arrows_StopAtEnds_And_SkipDisabled()
    {
        using var h = await OpenedAsync();
        h.Vm.Drawing!.Session.Selection.Set([Sample.H(1)]);
        Harness.Pump();
        foreach (var (name, key, physical) in new[]
        {
            ("Select", Key.Left, PhysicalKey.ArrowLeft),
            ("Select", Key.Up, PhysicalKey.ArrowUp),
            ("Hand", Key.Right, PhysicalKey.ArrowRight),
            ("Snap", Key.Down, PhysicalKey.ArrowDown),
            ("Snap", Key.Right, PhysicalKey.ArrowRight),
        })
        {
            Btn(h, name).Focus();
            Tap(h, key, physical);
            Assert.True(Btn(h, name).IsFocused, name + " " + key);
        }

        // 선(LINE) 선택에서 문자 단추는 비활성: 같은 줄의 오른쪽 이동은 그 자리에 머물고 비활성 단추에 가지 않는다.
        Assert.False(Btn(h, "Text").IsEffectivelyEnabled);
        Btn(h, "Arc").Focus();
        Tap(h, Key.Right, PhysicalKey.ArrowRight);
        Assert.True(Btn(h, "Arc").IsFocused);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-434")]
    [Trait("AC", "AC-119")]
    public async Task S4_AC434_Tab_EntersBarOnce_AndLeavesAtOnce_BothDirections()
    {
        using var h = await OpenedAsync();
        var bar = h.Find<Border>("S4.EditBar");
        bool InBar() => h.Window.FocusManager!.GetFocusedElement() is Visual v && bar.IsVisualAncestorOf(v);
        foreach (var mods in new[] { RawInputModifiers.None, RawInputModifiers.Shift })
        {
            h.Find<DrawingCanvas>("Canvas.Main").Focus();
            var tries = 0;
            while (!InBar() && tries++ < 100)
            {
                Tap(h, Key.Tab, PhysicalKey.Tab, mods);
            }

            Assert.True(InBar(), "Tab으로 막대에 들어간다 " + mods);
            Tap(h, Key.Tab, PhysicalKey.Tab, mods);
            Assert.False(InBar(), "Tab 한 번에 벗어난다 " + mods);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-161")]
    [Trait("Plan", "N-U19")]
    public async Task S4_AC161_ZoomWindow_PromptShownInCommandGuideLine()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        h.Vm.StartZoomWindowCommand.Execute(null);
        Harness.Pump();
        Assert.Equal(Strings.Get("zoom.first"), d.Prompt);
        Assert.Equal(Strings.Get("zoom.first"), h.Find<TextBlock>("S4.Prompt").Text);
        d.ZoomTool.Cancel();
        Harness.Pump();
        Assert.NotEqual(Strings.Get("zoom.first"), d.Prompt);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-170")]
    [Trait("Plan", "N-U20")]
    public async Task S6_AC170_ZoomWindowButton_Exists_EditBarHidden()
    {
        using var h = Harness.Create();
        var a = h.OpenFake("A.dwg", Sample.Doc(Sample.TwelveKinds()));
        var b = h.OpenFake("B.dwg", Sample.Doc(Sample.TwelveKinds()));
        h.Dialogs.OnCompareSetup = async m =>
        {
            m.FileA = a;
            m.FileB = b;
            await Harness.PumpUntil(() => m.CanCompare);
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        Harness.Pump();
        Assert.True(h.IsEffectivelyVisible("S6.Toolbar.ZoomWindow"));
        Assert.False(h.IsEffectivelyVisible("S4.EditBar"));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-115")]
    [Trait("AC", "AC-173")]
    [Trait("Plan", "N-U21")]
    public async Task S4_AC173_Bar_StaysBelow1280_VisibleAfterClose_HiddenOnStart()
    {
        using var h = Harness.Create();
        Assert.False(h.IsEffectivelyVisible("S4.EditBar"));
        await h.Vm.OpenPathAsync(h.OpenFake("막대.dwg", Sample.Doc(Sample.TwelveKinds())));
        h.Vm.SetWindowWidth(1100);
        Harness.Pump();
        Assert.False(h.Vm.IsPropertyPanelVisible);
        Assert.True(h.IsEffectivelyVisible("S4.EditBar"));
        Assert.Equal(76, h.Find<Border>("S4.EditBar").Bounds.Width);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-175")]
    public void S4_AC175_StringDictionary_HasNoMissingKeys_ForToolsTipsErrorCodesAndLiteralKeys()
    {
        string[] keys = ["tool.rotate", "tool.circle", "tool.arc", "tool.style", "tool.zoomWindow", "tip.editbar.needSelection", "tip.editbar.zoomBusy", "zoom.first", "zoom.second", "zoom.busy", "zoom.cancelledByCommand", "editbar.title"];
        Assert.All(keys, k => Assert.NotEqual(k, Strings.Get(k)));

        // 소스의 리터럴 키(Strings.Get("…")·DynamicResource 키)가 모두 사전에 있어야 한다.
        var root = AppContext.BaseDirectory;
        while (root is not null && !Directory.Exists(Path.Combine(root, "src", "IdpDrawingTool.Desktop")))
        {
            root = Path.GetDirectoryName(root);
        }

        Assert.NotNull(root);
        var src = Path.Combine(root!, "src", "IdpDrawingTool.Desktop");
        var missing = new List<string>();
        var literal = new System.Text.RegularExpressions.Regex(@"Strings\.(?:Get|Format)\(\s*""([A-Za-z][\w.]*)""");
        var dyn = new System.Text.RegularExpressions.Regex(@"DynamicResource ([A-Za-z][\w.]*)\}");
        foreach (var file in Directory.EnumerateFiles(src, "*.*", SearchOption.AllDirectories).Where(f => !f.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(seg => seg is "obj" or "bin") && (f.EndsWith(".cs") || f.EndsWith(".axaml"))))
        {
            var text = File.ReadAllText(file);
            foreach (System.Text.RegularExpressions.Match m in literal.Matches(text))
            {
                var k = m.Groups[1].Value;
                if (k.Contains('.') && !k.EndsWith('.') && Strings.Get(k) == k)
                {
                    missing.Add(Path.GetFileName(file) + ":" + k);
                }
            }

            if (file.EndsWith(".axaml") && !file.EndsWith("Strings.axaml"))
            {
                foreach (System.Text.RegularExpressions.Match m in dyn.Matches(text))
                {
                    var k = m.Groups[1].Value;
                    if ((k.StartsWith("tool.") || k.StartsWith("menu.") || k.StartsWith("tip.") || k.StartsWith("dlg.") || k.StartsWith("btn.")) && Strings.Get(k) == k)
                    {
                        missing.Add(Path.GetFileName(file) + ":" + k);
                    }
                }
            }
        }

        Assert.Empty(missing.Distinct());

        foreach (var code in new[] { "DegenerateGeometry", "LinetypeNotFound", "EmptyTarget", "NoChange", "InvalidArgument" })
        {
            Assert.Contains(Enum.GetNames<ErrorCode>(), n => n == code);
        }
    }
}
