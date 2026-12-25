using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Composition;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>시험용 시계: 시험이 직접 시간을 흘려 보낸다(진행 대화상자 300ms·최소 500ms, 상태 메시지 5초).</summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    private readonly List<ManualTimer> _timers = [];
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => _ticks;

    public override DateTimeOffset GetUtcNow() => new DateTimeOffset(2026, 12, 12, 9, 0, 0, TimeSpan.Zero).AddTicks(_ticks);

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var t = new ManualTimer(this, callback, state);
        t.Change(dueTime, period);
        lock (_timers)
        {
            _timers.Add(t);
        }

        return t;
    }

    public void Advance(TimeSpan by)
    {
        var target = _ticks + by.Ticks;
        while (true)
        {
            ManualTimer? next;
            lock (_timers)
            {
                next = _timers.Where(t => t.Due is not null && t.Due <= target).OrderBy(t => t.Due).FirstOrDefault();
            }

            if (next is null)
            {
                break;
            }

            _ticks = Math.Max(_ticks, next.Due!.Value);
            next.Fire();
        }

        _ticks = target;
    }

    private sealed class ManualTimer(ManualTimeProvider owner, TimerCallback callback, object? state) : ITimer
    {
        private long _period;

        public long? Due { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            Due = dueTime == Timeout.InfiniteTimeSpan ? null : owner._ticks + dueTime.Ticks;
            _period = period == Timeout.InfiniteTimeSpan ? 0 : period.Ticks;
            return true;
        }

        public void Fire()
        {
            Due = _period > 0 ? Due + _period : null;
            callback(state);
        }

        public void Dispose()
        {
            Due = null;
            lock (owner._timers)
            {
                owner._timers.Remove(this);
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}

internal sealed class FakeFileService : IDrawingFileService
{
    public Func<string, ProbeResult> OnProbe { get; set; } =
        _ => new ProbeResult(DwgVersion.AC1032, 1024 * 1024, true, null);

    public Func<string, OpenOptions, IProgress<ProgressInfo>, CancellationToken, Task<OpenResult>>? OnOpen { get; set; }

    public Dictionary<string, DrawingDocument> Documents { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<string> Opened { get; } = [];

    public OpenOptions? LastOptions { get; private set; }

    public IReadOnlyList<DwgVersion> WritableVersions => SaveVersionPolicy.WritableVersions.OrderByDescending(v => (int)v).ToList();

    public List<(string Path, SaveRequest Request)> SaveCalls { get; } = [];

    /// <summary>저장 결과를 정한다. 기본은 성공(원본 경로 덮어쓰기, .bak 없음)이고 문서 원본 정보를 갱신한다.</summary>
    public Func<DrawingDocument, SaveRequest, SaveResult>? OnSave { get; set; }

    public DwgVersion DefaultSaveVersion => DwgVersion.AC1032;

    /// <summary>확인을 지연시키는 시험 훅(S-5 "확인 중…").</summary>
    public Func<string, Task>? ProbeGate { get; set; }

    public async Task<ProbeResult> ProbeAsync(string path, CancellationToken ct)
    {
        if (ProbeGate is { } gate)
        {
            await gate(path);
        }

        return OnProbe(path);
    }

    public async Task<OpenResult> OpenAsync(string path, OpenOptions options, IProgress<ProgressInfo> progress, CancellationToken ct)
    {
        Opened.Add(path);
        LastOptions = options;
        if (OnOpen is { } handler)
        {
            return await handler(path, options, progress, ct);
        }

        progress.Report(new ProgressInfo(ProgressStage.Read, null));
        return Documents.TryGetValue(path, out var doc)
            ? new OpenResult.Success(doc, new LoadReport(doc.Source.Version, new Dictionary<string, int>(), [], 0, [], doc.Edit.ReadOnlyReason))
            : new OpenResult.Failure(ErrorCode.FileNotFound, Path.GetFileName(path));
    }

    /// <summary>저장 도중(파일 쓰는 중)을 흉내 내는 지연. 풀어 줄 때까지 SaveAsync 가 끝나지 않는다.</summary>
    public Func<Task>? SaveGate { get; set; }

    /// <summary>SaveAsync 가 호출된 스레드와 도면 상태를 바꾼 스레드(저장 반영이 호출 스레드에서 이뤄지는지 확인).</summary>
    public int? SaveThreadId { get; private set; }

    public async Task<SaveResult> SaveAsync(DrawingDocument doc, SaveRequest request, CancellationToken ct)
    {
        SaveThreadId = Environment.CurrentManagedThreadId;
        if (SaveGate is { } gate)
        {
            await gate();
        }

        return SaveNow(doc, request);
    }

    private SaveResult SaveNow(DrawingDocument doc, SaveRequest request)
    {
        SaveCalls.Add((request.TargetPath, request));
        var result = OnSave?.Invoke(doc, request) ?? new SaveResult.Success(request.TargetPath, request.Version, false, 0);
        if (result is SaveResult.Success s)
        {
            doc.Edit.MarkSaved();
            doc.Source = new SourceInfo(s.SavedPath, s.SavedVersion, DateTime.UtcNow);
        }

        return result;
    }
}

internal sealed class FakeDialogs : IDialogService
{
    public List<MessageDialogModel> Messages { get; } = [];

    public List<ProgressDialogModel> ProgressShown { get; } = [];

    public int ProgressClosed { get; private set; }

    public List<FontReportDialogModel> FontReports { get; } = [];

    /// <summary>답을 정하지 않으면 기본 버튼(Enter)을 누른 것으로 본다.</summary>
    public Func<MessageDialogModel, string>? Answer { get; set; }

    public Task<string> ShowMessageAsync(MessageDialogModel model)
    {
        Messages.Add(model);
        var id = Answer?.Invoke(model) ?? model.Buttons.First(b => b.IsDefault).Id;
        return Task.FromResult(id);
    }

    public IDisposable ShowProgress(ProgressDialogModel model)
    {
        ProgressShown.Add(model);
        return new Closer(this);
    }

    public Task ShowFontReportAsync(FontReportDialogModel model)
    {
        FontReports.Add(model);
        return Task.CompletedTask;
    }

    public List<CompareSetupViewModel> Setups { get; } = [];

    /// <summary>비교 설정 창 시험 동작: 모델을 채우고 true(= [비교])를 돌려준다. 기본은 취소.</summary>
    public Func<CompareSetupViewModel, Task<bool>>? OnCompareSetup { get; set; }

    public List<SaveVersionViewModel> SaveVersions { get; } = [];

    public Func<SaveVersionViewModel, SaveVersionAction> OnSaveVersion { get; set; } = m => m.IsOverwriteVariant ? SaveVersionAction.Overwrite : SaveVersionAction.Overwrite;

    public List<LayerPickerViewModel> LayerPickers { get; } = [];

    public Func<LayerPickerViewModel, string?> OnPickLayer { get; set; } = _ => null;

    public List<SettingsViewModel> SettingsShown { get; } = [];

    public Func<SettingsViewModel, bool> OnSettings { get; set; } = _ => false;

    public List<HelpViewModel> HelpShown { get; } = [];

    public async Task<bool> ShowCompareSetupAsync(CompareSetupViewModel model)
    {
        Setups.Add(model);
        if (OnCompareSetup is not { } handler)
        {
            return false;
        }

        var ok = await handler(model);
        model.Accepted = ok;
        return ok;
    }

    public Task<SaveVersionAction> ShowSaveVersionAsync(SaveVersionViewModel model)
    {
        SaveVersions.Add(model);
        var a = OnSaveVersion(model);
        model.Action = a;
        return Task.FromResult(a);
    }

    public Task<string?> PickLayerAsync(LayerPickerViewModel model)
    {
        LayerPickers.Add(model);
        return Task.FromResult(OnPickLayer(model));
    }

    public Task<bool> ShowSettingsAsync(SettingsViewModel model)
    {
        SettingsShown.Add(model);
        var ok = OnSettings(model);
        if (ok)
        {
            ok = model.Validate();
        }

        model.Accepted = ok;
        return Task.FromResult(ok);
    }

    public List<StyleDialogViewModel> Styles { get; } = [];

    /// <summary>색·선종류 창 시험 동작: 모델을 채우고 <c>TryApply()</c>를 부른다. 기본은 취소.</summary>
    public Func<StyleDialogViewModel, bool> OnStyle { get; set; } = _ => false;

    public Task<bool> ShowStyleAsync(StyleDialogViewModel model)
    {
        Styles.Add(model);
        return Task.FromResult(OnStyle(model));
    }

    public List<AddTextViewModel> AddTexts { get; } = [];

    /// <summary>문자 추가 입력 창 시험 동작: 모델을 채우고 <c>TryConfirm()</c>을 부른다. 기본은 취소.</summary>
    public Func<AddTextViewModel, bool> OnAddText { get; set; } = _ => false;

    public Task<bool> ShowAddTextAsync(AddTextViewModel model)
    {
        AddTexts.Add(model);
        return Task.FromResult(OnAddText(model));
    }

    public List<SymbolViewModel> Symbols { get; } = [];

    /// <summary>심볼 창 시험 동작: 모델을 채우고 <c>TryConfirm()</c>을 부른다. 기본은 취소.</summary>
    public Func<SymbolViewModel, bool> OnSymbol { get; set; } = _ => false;

    public Task<bool> ShowSymbolAsync(SymbolViewModel model)
    {
        Symbols.Add(model);
        return Task.FromResult(OnSymbol(model));
    }

    public List<CreateSymbolViewModel> Creates { get; } = [];

    /// <summary>내 심볼 만들기·이름 바꾸기 창 시험 동작: 모델을 채우고 <c>TryConfirm()</c>을 부른다. 기본은 취소.</summary>
    public Func<CreateSymbolViewModel, bool> OnCreateSymbol { get; set; } = _ => false;

    public Task<bool> ShowCreateSymbolAsync(CreateSymbolViewModel model)
    {
        Creates.Add(model);
        return Task.FromResult(OnCreateSymbol(model));
    }

    public List<SymbolWorkViewModel> Works { get; } = [];

    /// <summary>작업 도면 창 시험 동작: 모델로 그리고 저장하는 것까지. 기본은 아무것도 안 하고 닫기.</summary>
    public Func<SymbolWorkViewModel, Task>? OnSymbolWork { get; set; }

    public Task ShowSymbolWorkAsync(SymbolWorkViewModel model)
    {
        Works.Add(model);
        return OnSymbolWork?.Invoke(model) ?? Task.CompletedTask;
    }

    public Task ShowHelpAsync(HelpViewModel model)
    {
        HelpShown.Add(model);
        return Task.CompletedTask;
    }

    private sealed class Closer(FakeDialogs owner) : IDisposable
    {
        public void Dispose() => owner.ProgressClosed++;
    }
}

internal sealed class FakeFileDialog : IFileDialogService
{
    public string? Next { get; set; }

    public string? NextSave { get; set; }

    public string? NextCsv { get; set; }

    public int SavePicks { get; private set; }

    public Task<string?> PickDrawingAsync() => Task.FromResult(Next);

    public Task<string?> PickSaveDrawingAsync(string suggestedFileName, string? initialFolder)
    {
        SavePicks++;
        return Task.FromResult(NextSave);
    }

    public string? LastSuggestedCsv { get; private set; }

    public Task<string?> PickSaveCsvAsync(string suggestedFileName)
    {
        LastSuggestedCsv = suggestedFileName;
        return Task.FromResult(NextCsv);
    }
}

internal sealed class FakeFolderOpener : IFolderOpener
{
    public List<string> Opened { get; } = [];

    public void Open(string folder) => Opened.Add(folder);
}

internal sealed class FakeManualOpener : IManualOpener
{
    public List<string> Opened { get; } = [];

    public Exception? Failure { get; set; }

    public void Open(string file)
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        Opened.Add(file);
    }
}

internal sealed class FakeBudget : IMemoryBudget
{
    public bool Within { get; set; } = true;

    public List<(long A, long B)> Asked { get; } = [];

    public long EstimateBytes(long sizeA, long sizeB) => 0;

    public bool IsWithinBudget(long sizeA, long sizeB)
    {
        Asked.Add((sizeA, sizeB));
        return Within;
    }
}

/// <summary>주 창과 가짜 서비스를 묶은 시험 도구. 설정·로그는 임시 폴더에 둔다.</summary>
internal static class EditAsserts
{
    /// <summary>객체를 완성한 뒤 같은 그리기 도구가 첫 점 단계로 켜져 있다(AC-427).</summary>
    public static void Rearmed(IdpDrawingTool.Desktop.ViewModels.EditController edit, IdpDrawingTool.Desktop.ViewModels.EditTool tool)
    {
        Xunit.Assert.Equal(tool, edit.Tool);
        Xunit.Assert.True(edit.IsAwaitingFirstPoint, edit.Stage.ToString());
        Xunit.Assert.Null(edit.PendingPath);
    }
}

internal sealed class Harness : IDisposable
{
    private Harness(string root)
    {
        Root = root;
        Paths = AppPaths.Under(root);
    }

    public string Root { get; }

    public AppPaths Paths { get; }

    public FakeFileService Files { get; } = new();

    public FakeDialogs Dialogs { get; } = new();

    public FakeFileDialog FileDialog { get; } = new();

    public FakeFolderOpener Folders { get; } = new();

    public FakeManualOpener Manual { get; } = new();

    /// <summary>설명서 위치. 창을 만들기 전에 configure 로 바꾼다. 기본은 시험 출력 폴더의 설명서.</summary>
    public ManualLocation ManualFile { get; set; } = ManualLocation.Default;

    public ManualTimeProvider Time { get; } = new();

    /// <summary>메모리 예산 시험 값: 기본은 예산 이내(보기 도면 유지).</summary>
    public FakeBudget Budget { get; } = new();

    public ServiceProvider Services { get; private set; } = null!;

    public MainWindowViewModel Vm { get; private set; } = null!;

    public MainWindow Window { get; private set; } = null!;

    /// <summary>창을 만들기 전에 설정 폴더에 파일을 미리 둘 수 있다.</summary>
    /// <param name="language">시작 언어("ko"/"en"). null이면 설정 파일에 언어를 쓰지 않고 OS 표시 언어(<paramref name="uiCulture"/>) 규칙을 따른다.</param>
    /// <param name="uiCulture">주입할 OS 표시 언어. 기본은 한국어(ko-KR)라 기존 시험은 한국어 기본으로 돈다(프로세스 문화권은 건드리지 않는다).</param>
    public static Harness Create(Action<AppPaths>? beforeStart = null, Action<Harness>? configure = null, bool show = true, string? language = null, string uiCulture = "ko-KR")
    {
        var root = Path.Combine(Path.GetTempPath(), "idp-desktop-tests-" + Guid.NewGuid().ToString("N"));
        var h = new Harness(root) { UiCulture = new System.Globalization.CultureInfo(uiCulture) };
        Directory.CreateDirectory(h.Paths.SettingsDirectory);
        beforeStart?.Invoke(h.Paths);
        if (language is not null)
        {
            var store = new JsonSettingsStore(h.Paths.SettingsFile, Serilog.Core.Logger.None);
            store.Save(store.Load() with { Language = language });
        }

        configure?.Invoke(h);
        h.Start(show);
        return h;
    }

    public System.Globalization.CultureInfo UiCulture { get; private set; } = new("ko-KR");

    private LocalizationService? _localization;

    public LocalizationService Localization => _localization!;

    public void Start(bool show = true)
    {
        Services = AppComposition.Build(Paths, s =>
        {
            s.AddSingleton(new UiCulture(UiCulture));
            s.AddSingleton<IDrawingFileService>(Files);
            s.AddSingleton<IDialogService>(Dialogs);
            s.AddSingleton<IFileDialogService>(FileDialog);
            s.AddSingleton<IFolderOpener>(Folders);
            s.AddSingleton<IManualOpener>(Manual);
            s.AddSingleton(ManualFile);
            s.AddSingleton<TimeProvider>(Time);
            s.AddSingleton(new DrawModeMemory()); // 시험마다 새 방식 기억(test-plan 1.15.2)
            s.AddSingleton<IMemoryBudget>(Budget);
        });
        Vm = Services.GetRequiredService<MainWindowViewModel>();
        _localization = Services.GetRequiredService<LocalizationService>();
        Window = new MainWindow(Vm);
        Services.GetRequiredService<MainWindowAccessor>().Window = Window;
        if (show)
        {
            Window.Show();
            Pump();
        }
    }

    public static void Pump(int rounds = 3)
    {
        for (var i = 0; i < rounds; i++)
        {
            Dispatcher.UIThread.RunJobs();
        }
    }

    /// <summary>다른 작업(스레드 풀)이 끝나길 기다리며 UI 작업을 처리한다.</summary>
    public static async Task PumpUntil(Func<bool> condition, int timeoutMs = 5000)
    {
        var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition())
        {
            if (DateTime.UtcNow > until)
            {
                throw new TimeoutException("condition not met");
            }

            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }
    }

    public T Find<T>(string automationId)
        where T : Control
    {
        var found = FindOrNull<T>(automationId);
        return found ?? throw new InvalidOperationException("no control " + automationId);
    }

    public T? FindOrNull<T>(string automationId, Visual? root = null)
        where T : Control =>
        (root ?? Window).GetVisualDescendants().OfType<T>().FirstOrDefault(c => AutomationProperties.GetAutomationId(c) == automationId)
        ?? (root as ILogical ?? Window).GetLogicalDescendants().OfType<T>().FirstOrDefault(c => AutomationProperties.GetAutomationId(c) == automationId);

    public bool IsEffectivelyVisible(string automationId) => FindOrNull<Control>(automationId) is { IsEffectivelyVisible: true };

    public string OpenFake(string name, DrawingDocument doc)
    {
        var path = Path.Combine(Root, "도면", name);
        doc = new DrawingDocument(doc.Model, new SourceInfo(path, doc.Source.Version, DateTime.UtcNow), doc.Edit);
        Files.Documents[path] = doc;
        return path;
    }

    public void Dispose()
    {
        // 언어를 바꾼 시험이 다른 시험에 새지 않게 한국어로 되돌린다.
        _ = _localization?.Set(AppLanguage.Ko);

        Window.ForceClose();
        Services.Dispose();
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // 로그 파일이 아직 열려 있으면 임시 폴더는 OS가 정리한다.
        }
    }
}

/// <summary>가상 도면(코드로 구성). 회사 도면·실제 이름은 쓰지 않는다.</summary>
internal static class Sample
{
    public const string Outline = "LY_OUTLINE";
    public const string Locked = "LY_LOCKED";
    public const string Off = "LY_OFF";
    public const string Frozen = "LY_FROZEN";

    public static Handle H(ulong v) => new(v);

    private static Layer L(string name, int aci = 7, bool on = true, bool frozen = false, bool locked = false) =>
        new(name, CadColor.FromAci(aci), "Continuous", on, frozen, locked, H(0x10));

    public static DrawingModel Model(IEnumerable<Entity> entities, int decimals = 3, IEnumerable<BlockDefinition>? blocks = null, IEnumerable<TextStyle>? styles = null) =>
        new(
            new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", decimals, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
            [L("0"), L(Outline, 1), L("레이어 10", 3), L("레이어 2", 5), L(Locked, 6, locked: true), L(Off, 3, on: false), L(Frozen, 4, frozen: true)],
            entities, blocks, null, styles);

    public static Entity Line(ulong h, double x1, double y1, double x2, double y2, string layer = Outline) =>
        new LineEntity(H(h), layer, CadColor.ByLayer, "ByLayer", new Point2(x1, y1), new Point2(x2, y2));

    /// <summary>AC-8의 12종(12번째는 블록 안 내용) 각 1개.</summary>
    public static DrawingModel TwelveKinds()
    {
        var blk = new BlockDefinition("BLK", new Point2(0, 0), false, false, null, new EntityCollection(
            [
                new LineEntity(H(0x901), "0", CadColor.ByBlock, "ByLayer", new Point2(0, 0), new Point2(10, 0)),
                new CircleEntity(H(0x902), "0", CadColor.ByLayer, "ByLayer", new Point2(5, 5), 3),
            ]), H(0x900));
        var dimBlk = new BlockDefinition("*D1", new Point2(0, 0), true, false, null, new EntityCollection(
            [new LineEntity(H(0x911), "0", CadColor.ByLayer, "ByLayer", new Point2(60, 0), new Point2(80, 0))]), H(0x910));
        var entities = new Entity[]
        {
            Line(1, 0, 0, 30, 0),
            new CircleEntity(H(2), Outline, CadColor.FromAci(2), "ByLayer", new Point2(40, 10), 8),
            new ArcEntity(H(3), Outline, CadColor.FromAci(3), "ByLayer", new Point2(60, 10), 8, 0, Math.PI),
            new PolylineEntity(H(4), Outline, CadColor.FromAci(5), "ByLayer", [new PolylineVertex(new Point2(0, 20), 0.5), new PolylineVertex(new Point2(20, 20), 0), new PolylineVertex(new Point2(20, 30), 0)], true, PolylineSource.LightWeight, 0),
            new EllipseEntity(H(5), Outline, CadColor.FromAci(6), "ByLayer", new Point2(50, 30), new Vector2(10, 0), 0.5, 0, 2 * Math.PI),
            new SplineEntity(H(6), Outline, CadColor.FromAci(4), "ByLayer", 3, [new Point2(0, 40), new Point2(10, 50), new Point2(20, 30), new Point2(30, 45)], [0, 0, 0, 0, 1, 1, 1, 1], null, null, false),
            new TextEntity(H(7), Outline, CadColor.ByLayer, "ByLayer", "고정 구멍 4-%%c10", new Point2(0, 60), 4, 0, 1, 0, "Standard", 0, 0, null),
            new MTextEntity(H(8), Outline, CadColor.ByLayer, "ByLayer", "{\\fArial|b1;주의}\\P표면 처리", new Point2(40, 60), 3, 20, 0, 1, "Standard"),
            new InsertEntity(H(9), Outline, CadColor.FromAci(1), "ByLayer", "BLK", new Point2(70, 40), new Vector2(1, 1), 0.3, []),
            new HatchEntity(H(10), Outline, CadColor.FromAci(5), "ByLayer", "SOLID", true, [[new Point2(0, 70), new Point2(10, 70), new Point2(10, 80), new Point2(0, 80)]]),
            new DimensionEntity(H(11), Outline, CadColor.ByLayer, "ByLayer", "Linear", [new Point2(60, 0), new Point2(80, 0)], 20, null, "*D1", new Vector2(0, 0)),
        };
        return Model(entities, blocks: [blk, dimBlk], styles: [new TextStyle("Standard", "txt.shx", null, null, 1, 0)]);
    }

    public static DrawingDocument Doc(DrawingModel model, ReadOnlyReason? reason = null, DwgVersion version = DwgVersion.AC1032, string path = "sample.dwg") =>
        new(model, new SourceInfo(path, version, DateTime.UtcNow), new EditSession(model, reason));
}

internal static class Pixels
{
    /// <summary>캡처한 프레임에서 배경색이 아닌 픽셀 수.</summary>
    public static int CountNot(Avalonia.Media.Imaging.WriteableBitmap bmp, Avalonia.Media.Color bg)
    {
        using var fb = bmp.Lock();
        var count = 0;
        var bytes = new byte[fb.RowBytes * fb.Size.Height];
        System.Runtime.InteropServices.Marshal.Copy(fb.Address, bytes, 0, bytes.Length);
        for (var y = 0; y < fb.Size.Height; y++)
        {
            for (var x = 0; x < fb.Size.Width; x++)
            {
                var i = (y * fb.RowBytes) + (x * 4);
                if (Math.Abs(bytes[i] - bg.B) + Math.Abs(bytes[i + 1] - bg.G) + Math.Abs(bytes[i + 2] - bg.R) > 24)
                {
                    count++;
                }
            }
        }

        return count;
    }
}
