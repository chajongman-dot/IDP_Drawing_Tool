using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>
/// 화면 언어 선택(F-40) 구현 단위 ① 시험(test-plan 1.8.2 단위 9 + 1.8.3 Headless 15). 언어를 바꾸는 시험은 한 컬렉션으로 직렬화하고
/// 끝나면 한국어로 되돌린다(<see cref="Harness.Dispose"/>·<see cref="Restore"/>). 영어 사전은 골격이라
/// "영어에 있는 키만 영어, 없으면 한국어"를 전제로 한다(전체 영어 시험은 구현 단위 ②).
/// </summary>
[Collection("Language")]
public class LanguageTests
{
    // ---- 공통 도구 --------------------------------------------------------------------

    private sealed class MemoryStore(AppSettings? initial = null, bool failSave = false) : ISettingsStore
    {
        public int SaveCount { get; private set; }

        public AppSettings Last { get; private set; } = initial ?? new AppSettings();

        public AppSettings Load() => Last;

        public void Save(AppSettings settings)
        {
            SaveCount++;
            if (failSave)
            {
                throw new IOException("읽기 전용");
            }

            Last = settings;
        }
    }

    private sealed class ListSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }

    private static void Restore() => StringTable.Install(AppLanguage.Ko);

    private static LocalizationService NewService(ISettingsStore store, AppSettings? settings = null, string culture = "ko-KR", Serilog.ILogger? log = null) =>
        new(store, new StartupInfo(settings ?? new AppSettings(), false), new CultureInfo(culture), log);

    private static void Key(Harness h, Key key, PhysicalKey physical, RawInputModifiers mods = RawInputModifiers.None)
    {
        h.Window.KeyPress(key, mods, physical, null);
        h.Window.KeyRelease(key, mods, physical, null);
        Harness.Pump();
    }

    private static async Task<Harness> OpenedAsync(string? language = null, ReadOnlyReason? readOnly = null)
    {
        var h = Harness.Create(language: language);
        await h.Vm.OpenPathAsync(h.OpenFake("언어.dwg", Sample.Doc(Sample.TwelveKinds(), readOnly)));
        Harness.Pump();
        return h;
    }

    private static DrawingModel TwoLines(double endX) => new(
        new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
        [new Layer("0", CadColor.FromAci(7), "Continuous", true, false, false, Sample.H(0x10))],
        [Sample.Line(1, 0, 0, 10, 0), Sample.Line(2, 0, 5, endX, 5)], null, null, null);

    private static async Task<Harness> CompareReadyAsync()
    {
        var h = Harness.Create();
        var a = h.OpenFake("기준.dwg", Sample.Doc(TwoLines(12)));
        var b = h.OpenFake("대상.dwg", Sample.Doc(TwoLines(15)));
        h.Dialogs.OnCompareSetup = async s =>
        {
            s.FileA = a;
            s.FileB = b;
            await Harness.PumpUntil(() => s.CanCompare);
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        Harness.Pump(6);
        Assert.NotNull(h.Vm.Compare);
        return h;
    }

    private static T FindIn<T>(Harness h, string id, Visual root)
        where T : Control => h.FindOrNull<T>(id, root) ?? throw new InvalidOperationException("no control " + id);

    private static HashSet<string> AutomationIds(Window window) =>
        window.GetVisualDescendants().Cast<object>().Concat(window.GetLogicalDescendants().Cast<object>())
            .OfType<Control>().Select(AutomationProperties.GetAutomationId).OfType<string>().Where(id => id.Length > 0).ToHashSet(StringComparer.Ordinal);

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IdpDrawingTool.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }

    // ---- 단위 시험 (L-U) --------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-187")]
    [Trait("Plan", "L-U09")]
    [Trait("Category", "I18n")]
    public void S0_AC187_MissingEnglishKey_FallsBackToKorean_AndMissingEverywhereReturnsKeyName()
    {
        try
        {
            var ko = new Dictionary<string, string> { ["a"] = "가", ["b"] = "나" };
            var en = new Dictionary<string, string> { ["a"] = "A" };
            StringTable.InstallForTests(AppLanguage.En, ko, en);
            Assert.Equal("A", Strings.Get("a"));
            Assert.Equal("나", Strings.Get("b")); // 영어에 없으면 한국어(예외 없음)
            Assert.Equal("없는.키", Strings.Get("없는.키")); // 양쪽에 없으면 키 이름이 그대로 보인다
            StringTable.InstallForTests(AppLanguage.Ko, ko, en);
            Assert.Equal("가", Strings.Get("a"));
        }
        finally
        {
            Restore();
        }
    }

    [Theory]
    [Trait("AC", "AC-182")]
    [Trait("Plan", "L-U11")]
    [Trait("Category", "I18n")]
    [InlineData(null, "ko", AppLanguage.Ko)]
    [InlineData(null, "ko-KR", AppLanguage.Ko)]
    [InlineData(null, "en-US", AppLanguage.En)]
    [InlineData(null, "ja-JP", AppLanguage.En)]
    [InlineData(null, "de-DE", AppLanguage.En)]
    [InlineData(null, "", AppLanguage.En)]
    [InlineData("ko", "en-US", AppLanguage.Ko)]
    [InlineData("en", "ko-KR", AppLanguage.En)]
    [InlineData("fr", "ko-KR", AppLanguage.Ko)]
    [InlineData("KO", "en-US", AppLanguage.En)]
    public void S0_AC182_Resolve_SavedValueWinsOtherwiseOsUiLanguage(string? saved, string culture, AppLanguage expected)
    {
        var settings = new AppSettings { Language = saved };
        Assert.Equal(expected, LocalizationService.Resolve(settings, new CultureInfo(culture)));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-181")]
    [Trait("AC", "AC-182")]
    [Trait("Plan", "L-U12")]
    [Trait("Category", "I18n")]
    public void S0_AC181_Settings_SaveRestore_InvalidValues_PreserveOthers_NoSaveBeforeChoosing_SaveFailureKeepsChoice()
    {
        var dir = Path.Combine(Path.GetTempPath(), "idp-lang-" + Guid.NewGuid().ToString("N"));
        try
        {
            var file = Path.Combine(dir, "settings.json");
            var store = new JsonSettingsStore(file, Serilog.Core.Logger.None);
            var start = new AppSettings { Background = Background.White, Compare = new CompareDefaults { Tolerance = 0.5 } };

            // 고르기 전에는 저장하지 않는다.
            var svc = NewService(store, start, "en-US");
            Assert.Equal(AppLanguage.En, svc.Current);
            Assert.False(File.Exists(file));

            // 고르면 즉시 저장, 다른 필드는 보존, SchemaVersion 1 유지.
            Assert.True(svc.Set(AppLanguage.Ko));
            var loaded = store.Load();
            Assert.Equal("ko", loaded.Language);
            Assert.Equal(Background.White, loaded.Background);
            Assert.Equal(0.5, loaded.Compare.Tolerance);
            Assert.Equal(1, loaded.SchemaVersion);
            Assert.Equal(AppLanguage.Ko, LocalizationService.Resolve(loaded, new CultureInfo("en-US"))); // OS 문화권과 무관하게 저장값 우선

            // 인식 못 하는 값·없는 필드는 오류 없이 OS 규칙.
            foreach (var json in new[] { "{}", "{\"Language\":null}", "{\"Language\":\"fr\"}", "{\"Language\":\"\"}", "{\"Language\":\"KO\"}" })
            {
                File.WriteAllText(file, json);
                var s = store.Load();
                Assert.Equal(AppLanguage.En, LocalizationService.Resolve(s, new CultureInfo("en-US")));
                Assert.Equal(AppLanguage.Ko, LocalizationService.Resolve(s, new CultureInfo("ko-KR")));
                Assert.Null(AppSettingsValidator.Sanitize(s, []).Language);
            }

            // 저장 실패: 선택은 유지되고 SaveFailed가 한 번 올라온다.
            var failing = new MemoryStore(failSave: true);
            var svc2 = NewService(failing, culture: "ko-KR");
            var failures = 0;
            svc2.SaveFailed += (_, _) => failures++;
            Assert.True(svc2.Set(AppLanguage.En));
            Assert.Equal(AppLanguage.En, svc2.Current);
            Assert.Equal(1, failures);
        }
        finally
        {
            Restore();
            Directory.Delete(dir, recursive: true);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-198")]
    [Trait("Plan", "L-U13")]
    [Trait("Category", "I18n")]
    public void S0_AC198_SetSameLanguage_NoEventNoSaveNoDictionaryChange()
    {
        try
        {
            var store = new MemoryStore();
            var svc = NewService(store);
            var changes = 0;
            svc.LanguageChanged += (_, _) => changes++;
            var version = svc.Version;
            var mergedCount = Application.Current!.Resources.MergedDictionaries.Count;

            Assert.False(svc.Set(AppLanguage.Ko));
            Assert.Equal(0, changes);
            Assert.Equal(0, store.SaveCount);
            Assert.Equal(version, svc.Version);
            Assert.Equal(mergedCount, Application.Current.Resources.MergedDictionaries.Count);

            Assert.True(svc.Set(AppLanguage.En));
            Assert.False(svc.Set(AppLanguage.En));
            Assert.Equal(1, changes);
            Assert.Equal(1, store.SaveCount);
            Assert.Equal(version + 1, svc.Version);
            Assert.Equal(mergedCount, Application.Current.Resources.MergedDictionaries.Count); // 같은 자리 대입: 사전 목록이 자라지 않는다
        }
        finally
        {
            Restore();
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-193")]
    [Trait("Plan", "L-U14")]
    [Trait("Category", "I18n")]
    public void S0_AC193_Formats_AreFixed_InBothLanguages_AndSetDoesNotChangeCulture()
    {
        var thread = Thread.CurrentThread;
        var before = (thread.CurrentCulture, thread.CurrentUICulture);
        try
        {
            var svc = NewService(new MemoryStore());
            foreach (var culture in new[] { "de-DE", "tr-TR", "ar-SA", "ko-KR" })
            {
                thread.CurrentCulture = new CultureInfo(culture);
                thread.CurrentUICulture = new CultureInfo(culture);
                foreach (var lang in new[] { AppLanguage.Ko, AppLanguage.En })
                {
                    svc.Set(lang);
                    Assert.Equal("1,234,567", Strings.Count(1234567));
                    Assert.Equal(Strings.Get("status.scale").Replace("{value}", "1.5", StringComparison.Ordinal), Strings.Format("status.scale", ("value", 1.5)));
                    Assert.Equal("2026-12-13 09:05", new DateTime(2026, 12, 13, 9, 5, 0).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                    Assert.True(SettingsViewModel.ToleranceIsValid("0.5", out _)); // 소수점은 .
                    Assert.False(SettingsViewModel.ToleranceIsValid("0,5", out _));
                    Assert.Equal(culture, thread.CurrentCulture.Name); // 언어 전환은 문화권을 바꾸지 않는다
                    Assert.Equal(culture, thread.CurrentUICulture.Name);
                }
            }
        }
        finally
        {
            thread.CurrentCulture = before.CurrentCulture;
            thread.CurrentUICulture = before.CurrentUICulture;
            Restore();
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-180")]
    [Trait("AC", "AC-183")]
    [Trait("Plan", "L-U20")]
    [Trait("Category", "I18n")]
    public async Task S0_AC180_LocalizedText_FollowsCurrentLanguage_ArgumentsAreNotTranslated_NoticeAndStatusHoldIt()
    {
        using var h = Harness.Create();
        var text = LocalizedText.Of("status.snapOn");
        var literal = LocalizedText.Literal("레이어 10");
        var withArg = LocalizedText.Of("status.selectionCount", ("n", "레이어 10"));
        Assert.Equal(Strings.Get("status.snapOn"), text.ToString());
        Assert.Equal("레이어 10", literal.ToString());

        await h.Vm.HandleDropAsync(["/tmp/not-a-drawing.txt"]);
        var notice = Assert.Single(h.Vm.Notices);
        h.Vm.SetStatus(LocalizedText.Of("status.snapOn"));
        var koNotice = notice.Text;
        var koStatus = h.Vm.StatusMessage;

        h.Localization.Set(AppLanguage.En);
        Assert.Equal("Snap on (endpoint, midpoint)", text.ToString()); // 같은 객체가 새 언어를 돌려준다
        Assert.Equal("레이어 10", literal.ToString());
        Assert.Contains("레이어 10", withArg.ToString(), StringComparison.Ordinal); // 도면 값은 번역하지 않는다
        Assert.NotEqual(koNotice, notice.Text);
        Assert.Equal("Only DWG files can be opened.", notice.Text);
        Assert.NotEqual(koStatus, h.Vm.StatusMessage);
        Assert.Equal("Snap on (endpoint, midpoint)", h.Vm.StatusMessage);

        h.Localization.Set(AppLanguage.Ko);
        Assert.Equal(koNotice, notice.Text);
        Assert.Equal(koStatus, h.Vm.StatusMessage);
    }

    [Fact]
    [Trait("AC", "AC-196")]
    [Trait("Plan", "L-U21")]
    [Trait("Category", "Security")]
    public void S0_AC196_CoreAndDwg_DoNotReferenceDesktop_AndLanguagePathHasNoNetworkOrFileCreation()
    {
        foreach (var asm in new[] { typeof(ErrorCode).Assembly, System.Reflection.Assembly.Load("IdpDrawingTool.Dwg") })
        {
            Assert.DoesNotContain(asm.GetReferencedAssemblies(), a => a.Name == typeof(Strings).Assembly.GetName().Name); // Strings·LocalizationService를 못 본다
            Assert.DoesNotContain(asm.GetTypes(), t => t.Name is "Strings" or "LocalizationService");
        }

        var source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "IdpDrawingTool.Desktop", "Services", "LocalizationService.cs"));
        foreach (var banned in new[] { "HttpClient", "Socket", "File.Create", "File.Write", "FileStream", "WebClient" })
        {
            Assert.DoesNotContain(banned, source, StringComparison.Ordinal);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-195")]
    [Trait("Plan", "L-U22")]
    [Trait("Category", "I18n")]
    public void S0_AC195_Log_HasOnlyLanguageCodeField_ErrorCodeNamesAreLanguageNeutral()
    {
        try
        {
            var sink = new ListSink();
            var log = new Serilog.LoggerConfiguration().WriteTo.Sink(sink).CreateLogger();
            var svc = NewService(new MemoryStore(), culture: "en-US", log: log);
            svc.Set(AppLanguage.Ko);

            Assert.Equal(2, sink.Events.Count);
            Assert.Equal(["en", "ko"], sink.Events.Select(e => ((ScalarValue)e.Properties["Language"]).Value as string));
            Assert.All(sink.Events, e =>
            {
                Assert.Single(e.Properties); // 언어 코드 한 필드뿐, 문구·도면 내용 없음
                Assert.DoesNotContain(e.MessageTemplate.Text, s => s is >= '가' and <= '힣');
            });

            foreach (var lang in new[] { AppLanguage.Ko, AppLanguage.En })
            {
                svc.Set(lang);
                Assert.Equal("CorruptFile", ErrorCode.CorruptFile.ToString());
                Assert.Equal("LogLevel", nameof(AppSettings.LogLevel));
            }
        }
        finally
        {
            Restore();
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-189")]
    [Trait("Plan", "L-U23")]
    [Trait("Category", "I18n")]
    public void S0_AC189_LanguageLabels_AreConstantsNotKeys_NewKeysExist_IdConstantsMatchControls()
    {
        Assert.Equal("한국어", LanguageLabels.Ko);
        Assert.Equal("English", LanguageLabels.En);
        foreach (var lang in new[] { AppLanguage.Ko, AppLanguage.En })
        {
            var table = StringTable.InstallForTests(lang, StringTable.Korean().Map, StringTable.English().Map);
            Assert.DoesNotContain(table.Keys, k => table.TryGet(k, out var v) && (v == LanguageLabels.Ko || k.StartsWith("lang.ko", StringComparison.Ordinal)));
            foreach (var key in new[] { "lang.control", "lang.tip", "dlg.settings.language", "dlg.settings.languageNote", "compare.csvPrefix" })
            {
                Assert.True(table.TryGet(key, out var v) && v.Length > 0, key);
            }
        }

        Restore();
        using var h = Harness.Create();
        var ids = AutomationIds(h.Window);
        Assert.Contains(LanguageIds.Control, ids);
        Assert.Contains(LanguageIds.ControlKo, ids);
        Assert.Contains(LanguageIds.ControlEn, ids);
        var model = new SettingsViewModel(h.Vm.Settings, [], () => Task.CompletedTask, null, h.Localization);
        var dialog = new SettingsDialog(model, _ => Task.FromResult("cancel"));
        dialog.Show();
        Harness.Pump();
        model.SelectedCategory = 1;
        Harness.Pump();
        var dialogIds = AutomationIds(dialog);
        foreach (var id in new[] { LanguageIds.Settings, LanguageIds.SettingsKo, LanguageIds.SettingsEn, LanguageIds.SettingsNote })
        {
            Assert.Contains(id, dialogIds);
        }

        dialog.Close();
    }

    // ---- Headless 시험 (L-H) ----------------------------------------------------------

    [AvaloniaFact]
    [Trait("S", "S-1")]
    [Trait("AC", "AC-177")]
    [Trait("Plan", "L-H01")]
    [Trait("Category", "I18n")]
    public async Task S4_AC177_LanguageControl_AtMenuRowRightEnd_SamePositionOnEveryScreen_1024x680()
    {
        using var start = Harness.Create();
        var rects = new List<Rect>();
        foreach (var scenario in new[] { "S-1", "S-4", "S-6" })
        {
            var h = scenario switch
            {
                "S-1" => start,
                "S-4" => await OpenedAsync(),
                _ => await CompareReadyAsync(),
            };
            try
            {
                h.Window.Width = 1024;
                h.Window.Height = 680;
                Harness.Pump();
                var box = h.Find<Border>(LanguageIds.Control);
                Assert.True(box.Bounds.Width >= 160 - 0.5 && box.Bounds.Height >= 28 - 0.5, scenario + " size " + box.Bounds.Size); // 내용 맞춤(2026-12-23: 고정 132x24는 Windows 글꼴에서 글자가 잘림)
                var origin = box.TranslatePoint(new Point(0, 0), h.Window)!.Value;
                Assert.True(origin.Y >= 0 && origin.Y + box.Bounds.Height <= 40, scenario + " menu row");
                Assert.InRange(h.Window.Bounds.Width - (origin.X + box.Bounds.Width), 7.9, 8.1); // 오른쪽 여백 8
                var menu = h.Window.GetVisualDescendants().OfType<Menu>().First();
                Assert.True(menu.Bounds.Right <= origin.X, scenario + " no overlap with menu");
                rects.Add(new Rect(origin, box.Bounds.Size));
                Assert.True(box.IsEffectivelyVisible);
            }
            finally
            {
                if (!ReferenceEquals(h, start))
                {
                    h.Dispose();
                }
            }
        }

        Assert.All(rects, r => Assert.Equal(rects[0], r)); // 화면이 바뀌어도 같은 위치·크기
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-189")]
    [Trait("Plan", "L-H02")]
    [Trait("Category", "I18n")]
    public void S4_AC189_LanguageControl_Accessibility_Keyboard_AltLMovesFocusOnly()
    {
        using var h = Harness.Create();
        var box = h.Find<Border>(LanguageIds.Control);
        var ko = h.Find<RadioButton>(LanguageIds.ControlKo);
        var en = h.Find<RadioButton>(LanguageIds.ControlEn);
        Assert.Equal(Strings.Get("lang.control"), AutomationProperties.GetName(box));
        Assert.Equal(Strings.Get("lang.tip"), ToolTip.GetTip(box));
        Assert.Equal("한국어", AutomationProperties.GetName(ko));
        Assert.Equal("English", AutomationProperties.GetName(en));
        Assert.True(ko.IsChecked);
        Assert.False(en.IsChecked);
        Assert.True(ko.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == "●").IsVisible); // 선택은 색에만 의존하지 않는다
        Assert.False(en.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == "●").IsVisible);

        // Alt+L: 포커스만 옮기고 선택은 바꾸지 않는다.
        Key(h, Avalonia.Input.Key.L, PhysicalKey.L, RawInputModifiers.Alt);
        Assert.Same(ko, TopLevel.GetTopLevel(h.Window)!.FocusManager!.GetFocusedElement());
        Assert.Equal(AppLanguage.Ko, h.Localization.Current);

        // 방향키: 칸 이동 = 선택 변경, 포커스 유지.
        Key(h, Avalonia.Input.Key.Right, PhysicalKey.ArrowRight);
        Assert.Equal(AppLanguage.En, h.Localization.Current);
        Assert.True(en.IsChecked);
        Assert.False(ko.IsChecked);
        Assert.Same(en, TopLevel.GetTopLevel(h.Window)!.FocusManager!.GetFocusedElement());
        Assert.Equal(Strings.Get("lang.control"), AutomationProperties.GetName(box));
        Assert.Equal("Language", AutomationProperties.GetName(box));
        Assert.Equal("한국어", AutomationProperties.GetName(ko)); // 고정 표기는 번역하지 않는다

        Key(h, Avalonia.Input.Key.Left, PhysicalKey.ArrowLeft);
        Assert.Equal(AppLanguage.Ko, h.Localization.Current);
        Assert.Same(ko, TopLevel.GetTopLevel(h.Window)!.FocusManager!.GetFocusedElement());
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-178")]
    [Trait("AC", "AC-180")]
    [Trait("Plan", "L-H05")]
    [Trait("Category", "I18n")]
    public void S4_AC178_OpenMenuAndTooltip_AreUpdatedWhileOpen_NoRestartNeeded()
    {
        using var h = Harness.Create();
        var file = h.Find<MenuItem>("S4.Menu.File");
        var box = h.Find<Border>(LanguageIds.Control);
        Assert.Equal(Strings.Get("menu.file"), file.Header);
        file.Open();
        ToolTip.SetIsOpen(box, true);
        Harness.Pump();
        Assert.True(file.IsSubMenuOpen);

        h.Localization.Set(AppLanguage.En);
        Harness.Pump();

        Assert.True(file.IsSubMenuOpen); // 열린 채 유지되고
        Assert.Equal("_File", file.Header); // 제목이 새 언어로 바뀐다
        Assert.Equal("Display language (Alt+L)", ToolTip.GetTip(box));
        Assert.Equal("_Edit", h.Find<MenuItem>("S4.Menu.Edit").Header);

        file.Close();
        ToolTip.SetIsOpen(box, false);
        h.Localization.Set(AppLanguage.Ko);
        Harness.Pump();
        Assert.Equal(Strings.Get("menu.file"), file.Header);
        Assert.Equal("파일(_F)", file.Header);
    }

    [AvaloniaFact]
    [Trait("S", "S-8")]
    [Trait("AC", "AC-179")]
    [Trait("AC", "AC-198")]
    [Trait("Plan", "L-H06")]
    [Trait("Category", "I18n")]
    public void S8_AC198_SettingsOpenWhileSwitching_TextTitleComboLabelsUpdate_CancelDoesNotRevert_SavedImmediately()
    {
        using var h = Harness.Create();
        var model = new SettingsViewModel(h.Vm.Settings, ["Arial"], () => Task.CompletedTask, null, h.Localization);
        var dialog = new SettingsDialog(model, _ => Task.FromResult("cancel"));
        dialog.Show();
        model.SelectedCategory = 1;
        Harness.Pump();
        Assert.Equal(Strings.Get("s8.title"), dialog.Title);
        Assert.Equal("설정", dialog.Title);

        FindIn<RadioButton>(h, LanguageIds.SettingsEn, dialog).IsChecked = true;
        Harness.Pump();

        Assert.Equal(AppLanguage.En, h.Localization.Current);
        Assert.Equal("Settings", dialog.Title); // 값으로 쥔 제목도 다시 설정된다(지점 표 4)
        Assert.Equal("OK", FindIn<Button>(h, "S8.Ok", dialog).Content);
        Assert.Equal("Bundled Korean font", model.FontChoices[0].Label); // 콤보 라벨(지점 표 3)
        Assert.Equal("Display language", dialog.GetVisualDescendants().OfType<TextBlock>().First(t => t.Classes.Contains("section")).Text);

        FindIn<Button>(h, "S8.Cancel", dialog).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Harness.Pump();
        Assert.Equal(AppLanguage.En, h.Localization.Current); // [취소]는 언어를 되돌리지 않는다
        Assert.Equal("en", new JsonSettingsStore(h.Paths.SettingsFile, Serilog.Core.Logger.None).Load().Language); // 즉시 저장
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-180")]
    [Trait("Plan", "L-H08")]
    [Trait("Category", "I18n")]
    public async Task S4_AC180_ShownNoticeAndStatus_AreRedrawnInNewLanguage_TransientEndsInNewLanguage()
    {
        using var h = Harness.Create();
        await h.Vm.HandleDropAsync(["/tmp/x.txt"]);
        h.Vm.SetStatus(LocalizedText.Of("status.snapOn"));
        Harness.Pump();
        var shown = h.Find<TextBlock>("S4.Status.Message");
        Assert.Equal(Strings.Get("status.snapOn"), shown.Text);
        var noticeBlock = h.Window.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == Strings.Get("notice.nonDwgDrop"));

        h.Localization.Set(AppLanguage.En);
        Harness.Pump();
        Assert.Equal("Snap on (endpoint, midpoint)", shown.Text);
        Assert.Equal("Only DWG files can be opened.", noticeBlock.Text);

        // 일시 안내가 끝나면 새 언어의 기본 상태.
        h.Time.Advance(TimeSpan.FromSeconds(6));
        await Harness.PumpUntil(() => h.Vm.StatusMessage == "Ready");
        Assert.Equal("Ready", shown.Text);
        // 이미 만들어진 문자열 안내(도면 이벤트에서 온 것)는 "다음 표시부터 새 언어"(허용 목록)다. 한 화면에 영구히 섞이지는 않는다.
        h.Vm.SetStatus("이미 만든 문구");
        Assert.Equal("이미 만든 문구", h.Vm.StatusMessage);
        h.Time.Advance(TimeSpan.FromSeconds(6));
        await Harness.PumpUntil(() => h.Vm.StatusMessage == "Ready");
    }

    [AvaloniaFact]
    [Trait("S", "S-12")]
    [Trait("AC", "AC-180")]
    [Trait("Category", "I18n")]
    public async Task S12_AC180_StyleAppliedStatus_WithSkippedParts_IsRedrawnInNewLanguage()
    {
        using var h = Harness.Create();
        try
        {
            await h.Vm.OpenPathAsync(h.OpenFake("스타일.dwg", Sample.Doc(TwoLines(10))));
            Harness.Pump();
            var d = h.Vm.Drawing!;
            d.Session.Selection.Set([Sample.H(1)]);
            h.Dialogs.OnStyle = m =>
            {
                m.AciText = "3";
                return m.TryApply();
            };
            await h.Vm.ShowStyleCommand.ExecuteAsync(null);
            Assert.Equal(Strings.Format("status.styleChanged.color", ("n", 1)), h.Vm.StatusMessage);
            var ko = h.Vm.StatusMessage;

            h.Localization.Set(AppLanguage.En);
            Harness.Pump();
            Assert.NotEqual(ko, h.Vm.StatusMessage);
            Assert.Equal(Strings.Format("status.styleChanged.color", ("n", 1)), h.Vm.StatusMessage);
            Assert.Equal(StringTable.English().Map["status.styleChanged.color"].Replace("{n}", "1", StringComparison.Ordinal), h.Vm.StatusMessage);
        }
        finally
        {
            Restore();
        }
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-197")]
    [Trait("Category", "I18n")]
    public async Task S4_AC197_SaveBlocked_SwitchKeepsTitleSuffixInNewLanguage()
    {
        using var h = await OpenedAsync();
        try
        {
            var d = h.Vm.Drawing!;
            d.IsSaveBlocked = true;
            Harness.Pump();
            var koSuffix = Strings.Get("title.saveBlockedSuffix");
            Assert.Contains(koSuffix, h.Window.Title, StringComparison.Ordinal);

            h.Find<RadioButton>(LanguageIds.ControlEn).IsChecked = true;
            Harness.Pump();
            var enSuffix = Strings.Get("title.saveBlockedSuffix");
            Assert.NotEqual(koSuffix, enSuffix);
            Assert.True(d.IsSaveBlocked);
            Assert.Contains(enSuffix, h.Window.Title, StringComparison.Ordinal);
            Assert.DoesNotContain(koSuffix, h.Window.Title, StringComparison.Ordinal);
        }
        finally
        {
            Restore();
        }
    }

    [AvaloniaTheory]
    [InlineData(Avalonia.Input.Key.Space, PhysicalKey.Space)]
    [InlineData(Avalonia.Input.Key.Enter, PhysicalKey.Enter)]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-189")]
    [Trait("Category", "I18n")]
    public void S4_AC189_LanguageControl_SpaceOrEnter_SelectsFocusedOption(Key key, PhysicalKey physical)
    {
        using var h = Harness.Create();
        try
        {
            var en = h.Find<RadioButton>(LanguageIds.ControlEn);
            Assert.Equal(AppLanguage.Ko, h.Localization.Current);
            en.Focus();
            Harness.Pump();
            Key(h, key, physical);
            Assert.Equal(AppLanguage.En, h.Localization.Current);
            Assert.True(en.IsChecked);
        }
        finally
        {
            Restore();
        }
    }

    [Fact]
    [Trait("AC", "AC-198")]
    [Trait("Category", "I18n")]
    public void LanguageNotifier_Register_PurgesDeadReferencesEveryInterval()
    {
        // 대상이 null인 WeakReference는 이미 죽은 참조와 같다(GC에 기대지 않는다).
        var alive = new NoticeViewModel(NoticeKind.Info, LocalizedText.Of("status.ready"), "x");
        LanguageNotifier.Register(alive);
        var baseline = LanguageNotifier.RegisteredCountForTests();
        for (var i = 0; i < LanguageNotifier.PurgeInterval * 3; i++)
        {
            LanguageNotifier.Register(new WeakReference<ViewModelBase>(null!));
        }

        // 3 * 간격만큼 죽은 참조를 넣어도 정리되어 한없이 쌓이지 않는다.
        Assert.True(LanguageNotifier.RegisteredCountForTests() < baseline + LanguageNotifier.PurgeInterval + 1);
        GC.KeepAlive(alive);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-190")]
    [Trait("Plan", "L-H09")]
    [Trait("Category", "I18n")]
    public async Task S4_AC190_AutomationIdSet_IsSameInBothLanguages_AndContainsSnapshotAndLanguageIds()
    {
        using var h = await OpenedAsync();
        var ko = AutomationIds(h.Window);
        h.Localization.Set(AppLanguage.En);
        Harness.Pump();
        var en = AutomationIds(h.Window);
        Assert.Equal(ko.OrderBy(s => s), en.OrderBy(s => s));
        Assert.Contains(LanguageIds.Control, en);
        Assert.Contains(LanguageIds.ControlKo, en);
        Assert.Contains(LanguageIds.ControlEn, en);

        var snapshot = Path.Combine(RepoRoot(), "tests", "IdpDrawingTool.Desktop.Tests", "AutomationIds.snapshot.txt");
        if (Environment.GetEnvironmentVariable("UPDATE_ID_SNAPSHOT") == "1")
        {
            File.WriteAllLines(snapshot, (File.Exists(snapshot) ? File.ReadAllLines(snapshot) : []).Concat(ko).Distinct().OrderBy(s => s, StringComparer.Ordinal));
        }

        var expected = File.ReadAllLines(snapshot).Where(l => l.Length > 0).ToList();
        Assert.True(expected.Count >= 60, "snapshot has " + expected.Count);
        Assert.Empty(expected.Except(en)); // 스냅샷은 늘어나는 방향만 허용: 기존 ID가 사라지면 실패
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-186")]
    [Trait("Plan", "L-H11")]
    [Trait("Category", "I18n")]
    public async Task S4_AC186_StateIsUnchanged_KoEnKo_SelectionUndoViewportEditStepWindowAndOpenFile()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.SelectAll();
        Assert.True(d.DeleteSelection());
        Assert.True(d.Undo());
        d.SelectAll();
        h.Vm.StartEditCommand.Execute("Move");
        var window = h.Window;
        var bounds = window.Bounds;
        (object?, object?, object?, object?, object?, object?, object?, object?, object?) Snap() =>
        (
            string.Join(',', d.Session.Selection.Handles.OrderBy(x => x.Value)),
            d.Session.Stack.UndoCount,
            d.Session.Stack.RedoCount,
            d.IsDirty,
            (d.Viewport.Center, d.Viewport.PixelsPerUnit),
            (d.Edit.Tool, d.Edit.Stage, d.Edit.IsActive),
            h.Files.Opened.Count,
            window.Bounds,
            ReferenceEquals(h.Vm.Drawing, d));
        var before = Snap();
        Assert.True(d.Edit.IsActive);

        h.Localization.Set(AppLanguage.En);
        Harness.Pump();
        Assert.Equal(before, Snap());
        h.Localization.Set(AppLanguage.Ko);
        Harness.Pump();
        Assert.Equal(before, Snap());
        Assert.Same(window, h.Window);
        Assert.Equal(bounds, h.Window.Bounds);

        d.Edit.Cancel(); // 진행 중이던 편집 명령이 그대로 이어져 취소된다
        Assert.False(d.Edit.IsActive);
    }

    [AvaloniaFact]
    [Trait("S", "S-7")]
    [Trait("AC", "AC-185")]
    [Trait("Plan", "L-H12")]
    [Trait("Category", "I18n")]
    public async Task S4_AC185_SwitchWhileSaving_ResultMessageIsInCurrentLanguage_StateUnaffected()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        d.SelectAll();
        d.DeleteSelection();
        var gate = new TaskCompletionSource();
        h.Files.SaveGate = () => gate.Task;
        var save = h.Vm.SaveCommand.ExecuteAsync(null);
        Assert.True(d.IsSaving);
        var undo = d.Session.Stack.UndoCount;

        Assert.True(h.Find<RadioButton>(LanguageIds.ControlEn).IsEnabled); // 저장 중에도 컨트롤은 활성
        h.Find<RadioButton>(LanguageIds.ControlEn).IsChecked = true;
        Harness.Pump();
        Assert.Equal(AppLanguage.En, h.Localization.Current);
        Assert.True(d.IsSaving);
        Assert.Equal("Saving…", h.Vm.StatusMessage); // 이미 표시 중이던 "저장하는 중…"도 새 언어로

        gate.SetResult();
        await save;
        Harness.Pump();
        Assert.False(d.IsSaving);
        Assert.False(d.IsDirty);
        Assert.Equal(undo, d.Session.Stack.UndoCount);
        Assert.Equal("Saved.", h.Vm.StatusMessage); // 작업이 끝난 뒤 현재 언어로 만든 문구(시작 때 쥐지 않는다)
        Assert.Single(h.Files.SaveCalls);
    }

    [AvaloniaFact]
    [Trait("S", "S-3")]
    [Trait("AC", "AC-185")]
    public async Task S3_AC185_DialogClosedBelowTop_IsRemovedFromStack_NextDialogOwnedByMainWindow()
    {
        using var h = Harness.Create();
        var service = new DialogService(() => h.Window, h.Folders, h.Paths);
        MessageDialogModel Model(string id) => new(
            "제목", MessageIcon.Info, ["본문"], [new DialogButton("ok", Strings.Get("btn.ok"), true, true, id + ".Ok")], id);
        var first = service.ShowMessageAsync(Model("S3.A"));
        Harness.Pump();
        var a = h.Window.OwnedWindows.OfType<MessageDialog>().Single();
        var second = service.ShowMessageAsync(Model("S3.B"));
        Harness.Pump();
        var b = a.OwnedWindows.OfType<MessageDialog>().Single();

        a.Close("ok"); // 맨 위(b)가 아닌 창이 먼저 닫힘
        b.Close("ok");
        await first;
        await second;
        Harness.Pump();

        var third = service.ShowMessageAsync(Model("S3.C"));
        Harness.Pump();
        var c = h.Window.OwnedWindows.OfType<MessageDialog>().Single();
        Assert.Same(h.Window, c.Owner); // 닫힌 창이 소유자로 남지 않는다
        c.Close("ok");
        await third;
    }

    [AvaloniaFact]
    [Trait("S", "S-3")]
    [Trait("AC", "AC-185")]
    [Trait("Plan", "L-H13")]
    [Trait("Category", "I18n")]
    public async Task S3_AC185_WhileModalDialogIsOpen_MainWindowIsBlocked_AfterClose_NextMessageUsesChosenLanguage()
    {
        using var h = Harness.Create();
        var service = new DialogService(() => h.Window, h.Folders, h.Paths);
        var model = new MessageDialogModel(
            "제목", MessageIcon.Info, ["본문"], [new DialogButton("ok", Strings.Get("btn.ok"), true, true, "S3.Test.Ok")], "S3.Test");
        var shown = service.ShowMessageAsync(model);
        Harness.Pump();
        var dialog = h.Window.OwnedWindows.OfType<MessageDialog>().Single();
        // 모달이 주 창의 소유 창으로 떠 있다(주 창 입력 차단은 플랫폼 계약이라 Headless에서는 소유 관계까지만 확인한다. 실제 차단은 사람 확인).
        Assert.Same(h.Window, dialog.Owner);
        Assert.False(shown.IsCompleted);
        Assert.Equal(AppLanguage.Ko, h.Localization.Current); // 모달 중에는 바뀌지 않았다

        dialog.Close("ok");
        Assert.Equal("ok", await shown);
        Harness.Pump();
        Assert.True(h.Window.IsEffectivelyEnabled);
        await h.Vm.HandleDropAsync(["/tmp/x.txt"]);
        Assert.Equal(Strings.Get("notice.nonDwgDrop"), h.Vm.Notices.Last().Text);
        h.Find<RadioButton>(LanguageIds.ControlEn).IsChecked = true; // 닫은 뒤에는 바꿀 수 있다
        await h.Vm.HandleDropAsync(["/tmp/y.txt"]);
        Assert.Equal("Only DWG files can be opened.", h.Vm.Notices.Last().Text);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-197")]
    [Trait("Plan", "L-H14")]
    [Trait("Category", "I18n")]
    public async Task S4_AC197_ReadOnlyDrawingAndCompare_CanSwitch_ReasonTextsFollow_ReadOnlyStateUnchanged()
    {
        using (var h = await OpenedAsync(readOnly: ReadOnlyReason.HandleSeedInvalid))
        {
            var d = h.Vm.Drawing!;
            Assert.True(d.IsReadOnly);
            var notice = h.Vm.Notices.Single(n => n.AutomationId == "S4.Notice.ReadOnly");
            var title = h.Vm.WindowTitle;
            Assert.Contains("[읽기 전용]", title, StringComparison.Ordinal);

            h.Find<RadioButton>(LanguageIds.ControlEn).IsChecked = true;
            Harness.Pump();
            Assert.True(d.IsReadOnly);
            Assert.StartsWith("Handle management data", notice.Text, StringComparison.Ordinal);
            Assert.Contains("[Read-only]", h.Vm.WindowTitle, StringComparison.Ordinal);
            Assert.Contains("Drawing Tool", h.Vm.WindowTitle, StringComparison.Ordinal); // 창 제목(UpdateTitle)도 새 언어
            Assert.Equal("언어.dwg", d.FileName);
            Assert.Equal(h.Vm.WindowTitle, h.Window.Title);
            Assert.Equal("Read-only", h.Window.GetVisualDescendants().OfType<TextBlock>().First(t => t.Classes.Contains("badge") && t.Text != "🔒").Text);
        }

        using var c = await CompareReadyAsync();
        var compare = c.Vm.Compare;
        var rows = compare!.Rows.Count;
        c.Find<RadioButton>(LanguageIds.ControlEn).IsChecked = true;
        Harness.Pump();
        Assert.Same(compare, c.Vm.Compare);
        Assert.Equal(rows, compare.Rows.Count);
        Assert.Equal(AppLanguage.En, c.Localization.Current);
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-196")]
    [Trait("Plan", "L-H17")]
    [Trait("Category", "I18n")]
    public async Task S4_AC196_Switching_DoesNotTouchDrawingFiles_AndCreatesNoFileOtherThanSettings()
    {
        using var h = await OpenedAsync();
        var drawingFile = Path.Combine(h.Root, "원본.dwg");
        File.WriteAllBytes(drawingFile, [1, 2, 3, 4, 5, 6, 7, 8]);
        var backup = drawingFile + ".bak";
        File.WriteAllBytes(backup, [9, 9, 9]);
        string Hash(string p) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p)));
        HashSet<string> Files() => Directory.GetFiles(h.Root, "*", SearchOption.AllDirectories).Where(f => !f.StartsWith(h.Paths.LogDirectory, StringComparison.Ordinal)).ToHashSet();
        var (hash, hashBak, files) = (Hash(drawingFile), Hash(backup), Files());

        for (var i = 0; i < 3; i++)
        {
            h.Localization.Set(AppLanguage.En);
            h.Localization.Set(AppLanguage.Ko);
        }

        Assert.Equal(hash, Hash(drawingFile));
        Assert.Equal(hashBak, Hash(backup));
        var created = Files().Except(files).Select(Path.GetFileName).ToList();
        Assert.All(created, n => Assert.Equal("settings.json", n)); // 설정 파일 외 새 파일 없음
        Assert.Empty(h.Files.SaveCalls);
    }

    [AvaloniaFact]
    [Trait("S", "S-8")]
    [Trait("AC", "AC-198")]
    [Trait("Plan", "L-H18")]
    [Trait("Category", "I18n")]
    public void S8_AC198_ControlAndSettingsItem_SyncBothWays_SameValueReselectIsNoOp_NoteShown_SavedWhileOpen()
    {
        using var h = Harness.Create();
        var model = new SettingsViewModel(h.Vm.Settings, [], () => Task.CompletedTask, null, h.Localization);
        var dialog = new SettingsDialog(model, _ => Task.FromResult("cancel"));
        dialog.Show();
        model.SelectedCategory = 1;
        Harness.Pump();
        var topKo = h.Find<RadioButton>(LanguageIds.ControlKo);
        var topEn = h.Find<RadioButton>(LanguageIds.ControlEn);
        var s8Ko = FindIn<RadioButton>(h, LanguageIds.SettingsKo, dialog);
        var s8En = FindIn<RadioButton>(h, LanguageIds.SettingsEn, dialog);
        Assert.True(s8Ko.IsChecked);

        // 상단 → S-8
        topEn.IsChecked = true;
        Harness.Pump();
        Assert.True(s8En.IsChecked);
        Assert.False(s8Ko.IsChecked);
        // S-8 → 상단
        s8Ko.IsChecked = true;
        Harness.Pump();
        Assert.True(topKo.IsChecked);
        Assert.False(topEn.IsChecked);

        // 같은 값 재선택: 변경 이벤트·저장 없음
        var changes = 0;
        h.Localization.LanguageChanged += (_, _) => changes++;
        var before = File.ReadAllText(h.Paths.SettingsFile);
        s8Ko.IsChecked = true;
        Assert.False(h.Localization.Set(AppLanguage.Ko));
        Assert.Equal(0, changes);
        Assert.Equal(before, File.ReadAllText(h.Paths.SettingsFile));

        // S-8가 열린 동안 바꾼 언어는 즉시 파일에 저장된다.
        s8En.IsChecked = true;
        Harness.Pump();
        using (var json = JsonDocument.Parse(File.ReadAllText(h.Paths.SettingsFile)))
        {
            Assert.Equal("en", json.RootElement.GetProperty("Language").GetString());
        }

        var note = FindIn<TextBlock>(h, LanguageIds.SettingsNote, dialog);
        Assert.True(note.IsEffectivelyVisible);
        Assert.Equal("The language applies immediately and is not undone by Cancel.", note.Text);
        dialog.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-181")]
    [Trait("AC", "AC-182")]
    [Trait("Plan", "L-H19")]
    [Trait("Category", "I18n")]
    public async Task S1_AC181_RestartKeepsChoice_FirstRunFollowsOsLanguage_NothingSavedBeforeChoosing_SaveFailureIsNoticed()
    {
        // (가) 영어 선택 → 같은 설정으로 다시 시작 → English
        string saved;
        using (var first = Harness.Create())
        {
            first.Localization.Set(AppLanguage.En);
            saved = File.ReadAllText(first.Paths.SettingsFile);
        }

        using (var second = Harness.Create(beforeStart: p => File.WriteAllText(p.SettingsFile, saved)))
        {
            Assert.Equal(AppLanguage.En, second.Localization.Current);
            Assert.Equal("_File", second.Find<MenuItem>("S4.Menu.File").Header);
            Assert.True(second.Find<RadioButton>(LanguageIds.ControlEn).IsChecked);
        }

        // (다) 고른 뒤에는 OS 언어가 한국어여도 선택 유지(기본 ui 문화권 ko-KR)
        // (나) 설정 없음 + OS 언어: 고르기 전에는 설정 파일에 언어가 쓰이지 않는다
        foreach (var (culture, expected) in new[] { ("ko-KR", AppLanguage.Ko), ("en-US", AppLanguage.En) })
        {
            using var h = Harness.Create(uiCulture: culture);
            Assert.Equal(expected, h.Localization.Current);
            Assert.True(!File.Exists(h.Paths.SettingsFile) || new JsonSettingsStore(h.Paths.SettingsFile, Serilog.Core.Logger.None).Load().Language is null);
        }

        // (라) 설정 폴더 쓰기 불가: 선택은 유지되고 알림 띠(error.settingsSaveFailed)
        using var h2 = Harness.Create();
        Directory.CreateDirectory(h2.Paths.SettingsFile); // 파일 자리를 폴더로 막아 저장이 실패하게 한다
        h2.Find<RadioButton>(LanguageIds.ControlEn).IsChecked = true;
        Harness.Pump();
        Assert.Equal(AppLanguage.En, h2.Localization.Current);
        var notice = Assert.Single(h2.Vm.Notices, n => n.AutomationId == "S1.Notice.SettingsSaveFailed");
        Assert.Equal(Strings.Get("error.settingsSaveFailed"), notice.Text);
        await Task.CompletedTask;
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-193")]
    [Trait("Plan", "L-H20")]
    [Trait("Category", "I18n")]
    public async Task S4_AC193_ScreenFormats_UseDotDecimal_InBothLanguages_EvenWithGermanProcessCulture()
    {
        var thread = Thread.CurrentThread;
        var before = (thread.CurrentCulture, thread.CurrentUICulture);
        try
        {
            using var h = await OpenedAsync();
            var d = h.Vm.Drawing!;
            var texts = new List<string>();
            d.Viewport.ZoomCenter(1.2);
            foreach (var culture in new[] { "ko-KR", "de-DE" })
            {
                thread.CurrentCulture = new CultureInfo(culture);
                thread.CurrentUICulture = new CultureInfo(culture);
                foreach (var lang in new[] { AppLanguage.Ko, AppLanguage.En })
                {
                    h.Localization.Set(lang);
                    Harness.Pump();
                    var scale = d.ScaleText.Replace(Strings.Get("status.scale").Replace("{value}", string.Empty, StringComparison.Ordinal), string.Empty, StringComparison.Ordinal);
                    Assert.DoesNotContain(',', scale);
                    Assert.Matches(@"^\d+(\.\d+)?$", scale);
                    texts.Add(scale);
                    Assert.Equal("1,500", Strings.Count(1500));
                }
            }

            Assert.Single(texts.Distinct()); // 언어·프로세스 문화권과 무관하게 같은 값
            Assert.Equal(AppLanguage.En, h.Localization.Current);
        }
        finally
        {
            thread.CurrentCulture = before.CurrentCulture;
            thread.CurrentUICulture = before.CurrentUICulture;
        }
    }

    [AvaloniaFact]
    [Trait("S", "S-4")]
    [Trait("AC", "AC-191")]
    [Trait("Plan", "L-H23")]
    [Trait("Category", "I18n")]
    public void S4_AC191_LineHeight_DoesNotJump_BetweenEnglishOnlyAndHangulText_FontUiIsApplied()
    {
        Assert.True(Application.Current!.TryGetResource("FontUi", null, out var font));
        var family = Assert.IsType<Avalonia.Media.FontFamily>(font);
        Assert.Equal(["Segoe UI", "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans KR"], family.FamilyNames.Select(n => n.ToString()));

        using var h = Harness.Create();
        var status = h.Find<TextBlock>("S4.Status.Message");
        var file = h.Find<MenuItem>("S4.Menu.File");
        Harness.Pump();
        Assert.Equal(family, status.FontFamily); // 앱 전역 스타일로 창에 적용되어 상속된다
        var statusKo = status.Bounds.Height;
        var menuKo = file.Bounds.Height;
        var koText = status.Text;

        h.Localization.Set(AppLanguage.En);
        Harness.Pump();
        Assert.NotEqual(koText, status.Text);
        Assert.Equal(statusKo, status.Bounds.Height); // 한글 포함 "준비" ↔ 영어만 "Ready": 줄 높이 같음
        Assert.Equal(menuKo, file.Bounds.Height);
        Assert.Equal(family, status.FontFamily);

        var dialog = new SettingsDialog(new SettingsViewModel(h.Vm.Settings, [], () => Task.CompletedTask, null, h.Localization), _ => Task.FromResult("cancel"));
        dialog.Show();
        Harness.Pump();
        Assert.Equal(family, dialog.FontFamily); // 대화상자도 같은 글꼴(창마다 지정할 필요 없음)
        dialog.Close();
    }
}
