using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.ViewModels;
using Serilog;

namespace IdpDrawingTool.Desktop.Services;

/// <summary>
/// 화면 언어(F-40, architecture 5.10). 한국어 사전은 항상 로드되어 있고 영어는 덧씌움 사전이다.
/// <see cref="Set"/>은 사전 교체, 조회표(캐시) 교체, 보는 쪽 갱신 통지(<c>PropertyChanged("")</c>), 창 제목 갱신을 모두 한다.
/// 문화권(<c>CurrentCulture</c>·<c>CurrentUICulture</c>)은 바꾸지 않는다: 숫자·날짜 서식은 두 언어가 같다(5.10.3).
/// </summary>
public sealed class LocalizationService
{
    private readonly ISettingsStore _store;
    private readonly ILogger? _log;
    private AppSettings _settings;
    /// <summary>앱 인스턴스마다 하나씩(리소스 사전은 부모를 하나만 가질 수 있다. Headless 시험은 앱을 다시 만들 수 있다).</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Application, Overlays> OverlaysByApp = new();

    /// <param name="store">설정 저장기(시험은 가짜·임시 폴더를 넣는다).</param>
    /// <param name="startup">시작할 때 읽은 설정.</param>
    /// <param name="uiCulture">OS 표시 언어(첫 실행 규칙). 시험은 ko-KR·en-US를 주입한다. 프로세스 문화권은 건드리지 않는다.</param>
    public LocalizationService(ISettingsStore store, StartupInfo startup, CultureInfo uiCulture, ILogger? log = null)
    {
        _store = store;
        _log = log;
        _settings = startup.Settings;
        Settings = () => _settings;
        SettingsApplied = s => _settings = s;
        Current = Resolve(startup.Settings, uiCulture);
        Apply(Current);
        _log?.Information("Language {Language}", Code(Current));
    }

    public AppLanguage Current { get; private set; }

    /// <summary>언어가 바뀔 때마다 1 증가한다(가상화 목록 행이 이 값을 함께 바인딩해 문구를 다시 만든다).</summary>
    public int Version { get; private set; }

    /// <summary>저장할 설정의 원본을 주는 쪽. 주 창 ViewModel이 하나의 메모리 인스턴스를 쥐고 있어 그 값을 읽어 고쳐 쓴다(다른 값을 옛 값으로 덮지 않는다).</summary>
    public Func<AppSettings> Settings { get; set; }

    /// <summary>저장한 새 설정을 원본 쪽에 돌려준다.</summary>
    public Action<AppSettings> SettingsApplied { get; set; }

    /// <summary>언어가 바뀐 직후(사전·조회표 교체 뒤, 저장 전).</summary>
    public event EventHandler? LanguageChanged;

    /// <summary>선택은 유지했지만 설정 저장이 실패했다(알림 띠 error.settingsSaveFailed).</summary>
    public event EventHandler? SaveFailed;

    public static string Code(AppLanguage language) => language == AppLanguage.En ? AppSettings.LanguageEn : AppSettings.LanguageKo;

    /// <summary>저장값("ko"/"en")이 있으면 그것, 없거나 인식 못 하면 OS 표시 언어(한국어면 Ko, 아니면 En).</summary>
    public static AppLanguage Resolve(AppSettings settings, CultureInfo uiCulture)
    {
        switch (AppSettings.NormalizeLanguage(settings?.Language))
        {
            case AppSettings.LanguageKo:
                return AppLanguage.Ko;
            case AppSettings.LanguageEn:
                return AppLanguage.En;
        }

        return string.Equals(uiCulture?.TwoLetterISOLanguageName, "ko", StringComparison.OrdinalIgnoreCase) ? AppLanguage.Ko : AppLanguage.En;
    }

    /// <summary>언어를 바꾼다. 같은 언어면 아무 일도 하지 않고 false(AC-198). UI 스레드에서 부른다.</summary>
    public bool Set(AppLanguage language)
    {
        if (language == Current)
        {
            return false;
        }

        Current = language;
        Version++;

        // (a) 사전 교체 + (b) 조회표(캐시) 교체 — 둘 다 해야 `=>` 속성식과 코드로 쥔 문구가 맞는다.
        Apply(language);

        // 가상화 목록 행(MultiBinding)이 새 조회표로 다시 문구를 만든다: 반드시 조회표 교체 뒤에 알린다.
        LanguageVersion.Instance.Bump();

        // (c) 보는 쪽에 PropertyChanged("") 통지, (d) 창 제목은 MainWindowViewModel.OnLanguageChanged가 UpdateTitle() 호출.
        LanguageNotifier.Raise();
        LanguageChanged?.Invoke(this, EventArgs.Empty);

        // 저장은 UI 갱신이 끝난 뒤에 한다(전환 시간에 파일 쓰기가 들어가지 않는다). 실패해도 이 실행의 선택은 유지된다.
        Save(language);
        _log?.Information("Language changed {Language}", Code(language));
        return true;
    }

    private void Save(AppLanguage language)
    {
        var next = Settings() with { Language = Code(language) };
        try
        {
            _store.Save(next);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log?.Warning("Settings save failed {ErrorType}", ex.GetType().Name);
            SaveFailed?.Invoke(this, EventArgs.Empty);
        }

        SettingsApplied(next);
    }

    /// <summary>조회표를 바꾸고 영어 덧씌움 사전을 같은 자리에 대입한다(목록 끝, 통지 1회).</summary>
    private void Apply(AppLanguage language)
    {
        StringTable.Install(language);
        if (Application.Current is not { } app || app.Resources is not ResourceDictionary resources)
        {
            return;
        }

        var merged = resources.MergedDictionaries;
        // 앱에 붙이는 영어 사전은 조회표용으로 읽은 것과 다른 객체다. 앱마다 한 번 만들어 계속 쓴다.
        var overlays = OverlaysByApp.GetValue(app, _ => new Overlays());
        var english = overlays.English;
        var empty = overlays.Empty;

        // 영어가 한국어를 이기려면 목록 끝에 있어야 한다. 처음 한 번만 끝에 자리를 만들고 이후는 같은 자리에 대입한다(통지 1회).
        var slot = merged.IndexOf(english);
        if (slot < 0)
        {
            slot = merged.IndexOf(empty);
        }

        if (slot < 0)
        {
            merged.Add(empty);
            slot = merged.Count - 1;
        }

        IResourceProvider overlay = language == AppLanguage.En ? english : empty;
        if (!ReferenceEquals(merged[slot], overlay))
        {
            merged[slot] = overlay;
        }
    }
}

internal sealed class Overlays
{
    public ResourceDictionary Empty { get; } = new();

    public ResourceInclude English { get; } = new(new Uri("avares://IdpDrawingTool/")) { Source = new Uri("avares://IdpDrawingTool/Resources/Strings.en.axaml") };
}

/// <summary>언어 변경을 약한 참조로 알린다(대화상자 ViewModel이 쌓여도 해제를 막지 않는다).</summary>
internal static class LanguageNotifier
{
    private static readonly List<WeakReference<ViewModelBase>> Targets = [];
    private static readonly object Gate = new();

    public static void Register(ViewModelBase target) => Register(new WeakReference<ViewModelBase>(target));

    internal static void Register(WeakReference<ViewModelBase> reference)
    {
        lock (Gate)
        {
            // 언어를 바꾸지 않는 긴 세션에서 죽은 참조가 쌓이지 않게 일정 건수마다 정리한다.
            if (++_sincePurge >= PurgeInterval)
            {
                PurgeDead();
            }

            Targets.Add(reference);
        }
    }

    internal const int PurgeInterval = 1024;
    private static int _sincePurge;

    /// <summary>시험용: 등록된 참조 수(죽은 것 포함).</summary>
    internal static int RegisteredCountForTests()
    {
        lock (Gate)
        {
            return Targets.Count;
        }
    }

    private static void PurgeDead()
    {
        _sincePurge = 0;
        Targets.RemoveAll(w => !w.TryGetTarget(out _));
    }

    public static void Raise()
    {
        List<ViewModelBase> live = [];
        lock (Gate)
        {
            Targets.RemoveAll(w =>
            {
                if (w.TryGetTarget(out var t))
                {
                    live.Add(t);
                    return false;
                }

                return true;
            });
        }

        foreach (var vm in live)
        {
            vm.OnLanguageChanged();
        }
    }

    internal static int Count
    {
        get
        {
            lock (Gate)
            {
                return Targets.Count(w => w.TryGetTarget(out _));
            }
        }
    }
}

/// <summary>번역하지 않는 고정 표기(문구 사전 키가 아니다, ui-guide 4.0.2). 각 언어를 그 언어로 쓴다.</summary>
public static class LanguageLabels
{
    public const string Ko = "한국어";
    public const string En = "English";
}

/// <summary>언어 컨트롤의 AutomationId(ui-guide 12절). 언어와 무관하게 고정이다.</summary>
public static class LanguageIds
{
    public const string Control = "Main.Language";
    public const string ControlKo = "Main.Language.Ko";
    public const string ControlEn = "Main.Language.En";
    public const string Settings = "S8.Language";
    public const string SettingsKo = "S8.Language.Ko";
    public const string SettingsEn = "S8.Language.En";
    public const string SettingsNote = "S8.Language.Note";
}

/// <summary>
/// 언어가 바뀔 때마다 1 증가하는 정수를 알리는 단일 객체(architecture 5.10.2 "긴 목록"). 가상화 목록 행(<c>DiffRow</c> 등)이 이 값을
/// 행 문구 변환기와 함께 <c>MultiBinding</c>으로 읽어, 행마다 구독하지 않고도 보이는 행만 새 언어로 다시 그려진다.
/// </summary>
public sealed class LanguageVersion : System.ComponentModel.INotifyPropertyChanged
{
    public static LanguageVersion Instance { get; } = new();

    private int _version;

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public int Version => _version;

    internal void Bump()
    {
        _version++;
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Version)));
    }
}
