using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

public enum ProbeKind { Empty, Probing, Ok, Warning, Error }

/// <summary>S-5 입력란 하나(A 또는 B)의 선택 즉시 확인 상태. 문구와 별도로 <see cref="Kind"/>·<see cref="Code"/>를 노출한다(테스트용).</summary>
public sealed partial class ProbeState : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError), nameof(IsProbing), nameof(HasMessage))]
    private ProbeKind _kind;

    [ObservableProperty]
    private string _text = string.Empty;

    public ErrorCode? Code { get; set; }

    public long SizeBytes { get; set; }

    public bool HasError => Kind == ProbeKind.Error;

    public bool IsProbing => Kind == ProbeKind.Probing;

    public bool HasMessage => Kind != ProbeKind.Empty;

    public bool NeedsSizeAccept => Kind == ProbeKind.Warning;

    public void Set(ProbeKind kind, string text, ErrorCode? code = null, long size = 0)
    {
        Kind = kind;
        Text = text;
        Code = code;
        SizeBytes = size;
        OnPropertyChanged(nameof(NeedsSizeAccept));
    }
}

/// <summary>
/// 비교 설정(S-5). 경로가 정해지면(찾아보기·끌어다 놓기·A·B 바꾸기·초기값) 그 쪽만 즉시 <c>ProbeAsync</c>로 확인한다(진행 대화상자 없음).
/// 경로가 다시 바뀌면 이전 결과는 버리고 마지막 경로 결과만 남긴다. <c>[비교]</c>는 A·B 모두 확인이 끝나고(성공 또는 크기 경고),
/// 같은 파일이 아니며, 허용 오차·제외 레이어가 유효할 때만 활성이다.
/// </summary>
public sealed partial class CompareSetupViewModel : ObservableObject
{
    private static readonly char[] InvalidLayerChars = ['<', '>', '/', '\\', '"', ':', ';', '?', '*', '|', '=', '\''];

    private readonly IDrawingFileService _files;
    private readonly IFileDialogService _fileDialogs;
    private CancellationTokenSource? _ctsA;
    private CancellationTokenSource? _ctsB;
    private bool _swapping;

    public CompareSetupViewModel(
        IDrawingFileService files, IFileDialogService fileDialogs, string? initialA, string? initialB, CompareDefaults defaults,
        IReadOnlyCollection<string> excluded, bool viewHasUnsavedChanges, IReadOnlyList<string> knownLayers)
    {
        _files = files;
        _fileDialogs = fileDialogs;
        _tolerance = defaults.Tolerance.ToString("0.##########", CultureInfo.InvariantCulture);
        _geometryOnly = defaults.GeometryOnly;
        _excludedText = string.Join(", ", excluded);
        ShowUnsavedNote = viewHasUnsavedChanges;
        KnownLayers = knownLayers;
        StateA = new ProbeState();
        StateB = new ProbeState();
        if (!string.IsNullOrEmpty(initialA))
        {
            FileA = initialA;
        }

        if (!string.IsNullOrEmpty(initialB))
        {
            FileB = initialB;
        }

        Revalidate();
    }

    public ProbeState StateA { get; private set; }

    public ProbeState StateB { get; private set; }

    public IReadOnlyList<string> KnownLayers { get; }

    public bool ShowUnsavedNote { get; }

    public bool HasKnownLayers => KnownLayers.Count > 0;

    [ObservableProperty]
    private string _fileA = string.Empty;

    [ObservableProperty]
    private string _fileB = string.Empty;

    [ObservableProperty]
    private string _tolerance;

    [ObservableProperty]
    private string? _toleranceError;

    [ObservableProperty]
    private bool _geometryOnly;

    [ObservableProperty]
    private string _excludedText;

    [ObservableProperty]
    private string? _excludedError;

    [ObservableProperty]
    private string? _sameFileError;

    [ObservableProperty]
    private bool _canCompare;

    /// <summary>비교 실패(AC-51) 뒤 S-5로 돌아왔을 때 실패한 쪽 입력란에 오류 테두리.</summary>
    [ObservableProperty]
    private bool _failedA;

    [ObservableProperty]
    private bool _failedB;

    [ObservableProperty]
    private string? _failureText;

    public bool Accepted { get; set; }

    public string FileNameA => FileA.Length == 0 ? string.Empty : Path.GetFileName(FileA);

    public string FileNameB => FileB.Length == 0 ? string.Empty : Path.GetFileName(FileB);

    public Core.Compare.CompareOptions Options => new()
    {
        Tolerance = SettingsViewModel.ToleranceIsValid(Tolerance, out var t) ? t : AppSettings.DefaultTolerance,
        GeometryOnly = GeometryOnly,
        ExcludedLayers = new HashSet<string>(ParseLayers(ExcludedText, out _), StringComparer.OrdinalIgnoreCase),
    };

    public long SizeA => StateA.SizeBytes;

    public long SizeB => StateB.SizeBytes;

    partial void OnFileAChanged(string value)
    {
        if (_swapping)
        {
            return;
        }

        FailedA = false;
        _ = ProbeAsync(value, StateA, cts => _ctsA = cts, () => _ctsA);
    }

    partial void OnFileBChanged(string value)
    {
        if (_swapping)
        {
            return;
        }

        FailedB = false;
        _ = ProbeAsync(value, StateB, cts => _ctsB = cts, () => _ctsB);
    }

    partial void OnToleranceChanged(string value) => Revalidate();

    partial void OnExcludedTextChanged(string value) => Revalidate();

    private async Task ProbeAsync(string path, ProbeState state, Action<CancellationTokenSource> setCts, Func<CancellationTokenSource?> getCts)
    {
        getCts()?.Cancel();
        var cts = new CancellationTokenSource();
        setCts(cts);
        OnPropertyChanged(nameof(FileNameA));
        OnPropertyChanged(nameof(FileNameB));
        if (string.IsNullOrWhiteSpace(path))
        {
            state.Set(ProbeKind.Empty, string.Empty);
            Revalidate();
            return;
        }

        if (!string.Equals(Path.GetExtension(path), ".dwg", StringComparison.OrdinalIgnoreCase))
        {
            state.Set(ProbeKind.Error, Strings.Get("s5.notDwg"), ErrorCode.CorruptFile);
            Revalidate();
            return;
        }

        state.Set(ProbeKind.Probing, Strings.Get("label.probing"));
        Revalidate();
        ProbeResult result;
        try
        {
            result = await _files.ProbeAsync(path, cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
#pragma warning disable CA1031 // 확인 중 어떤 예외든 입력란 오류로만 보이고 내부 메시지는 노출하지 않는다.
        catch (Exception)
#pragma warning restore CA1031
        {
            if (!cts.IsCancellationRequested)
            {
                state.Set(ProbeKind.Error, Strings.Get("inline.Unexpected"), ErrorCode.Unexpected);
                Revalidate();
            }

            return;
        }

        if (cts.IsCancellationRequested)
        {
            return; // 경로가 그 사이에 바뀌었다: 이전 결과를 버린다.
        }

        Apply(state, path, result);
        Revalidate();
    }

    private static void Apply(ProbeState state, string path, ProbeResult r)
    {
        var mb = Strings.Count((long)Math.Round(r.SizeBytes / 1048576.0));
        if (r.Error is { } code && code != ErrorCode.FileTooLarge)
        {
            var text = code switch
            {
                ErrorCode.UnsupportedVersion when ErrorPresenter.LegacyVersionLabel(path) is { } v => Strings.Format("inline.UnsupportedVersion", ("version", v)),
                ErrorCode.UnsupportedVersion => Strings.Get("inline.UnsupportedVersion.unknown"),
                ErrorCode.CorruptFile => Strings.Get("inline.CorruptFile"),
                ErrorCode.FileNotFound => Strings.Get("inline.FileNotFound"),
                ErrorCode.FileLocked => Strings.Get("inline.FileLocked"),
                _ => Strings.Get("inline.Unexpected"),
            };
            state.Set(ProbeKind.Error, text, code);
        }
        else if (r.Error == ErrorCode.FileTooLarge || r.SizeBytes > DrawingOpener.SizeWarningBytes)
        {
            state.Set(ProbeKind.Warning, Strings.Format("inline.FileTooLarge", ("n", mb)), ErrorCode.FileTooLarge, r.SizeBytes);
        }
        else if (!r.IsReadable || r.Version is null)
        {
            state.Set(ProbeKind.Error, Strings.Get("inline.CorruptFile"), ErrorCode.CorruptFile);
        }
        else
        {
            state.Set(ProbeKind.Ok, Strings.Format("label.probeOk", ("version", Strings.Get("version." + r.Version)), ("n", (r.SizeBytes / 1048576.0).ToString("0.#", CultureInfo.InvariantCulture))), null, r.SizeBytes);
        }
    }

    [RelayCommand]
    private async Task BrowseAAsync()
    {
        if (await _fileDialogs.PickDrawingAsync() is { } p)
        {
            FileA = p;
        }
    }

    [RelayCommand]
    private async Task BrowseBAsync()
    {
        if (await _fileDialogs.PickDrawingAsync() is { } p)
        {
            FileB = p;
        }
    }

    /// <summary>A·B 바꾸기(AC-49): 경로와 확인 결과가 함께 바뀐다. 옵션은 그대로.</summary>
    [RelayCommand]
    private void Swap()
    {
        _ctsA?.Cancel();
        _ctsB?.Cancel();
        (StateA, StateB) = (StateB, StateA);
        _swapping = true;
        (FileA, FileB) = (FileB, FileA);
        _swapping = false;
        FailedA = false;
        FailedB = false;
        OnPropertyChanged(nameof(StateA));
        OnPropertyChanged(nameof(StateB));
        OnPropertyChanged(nameof(FileNameA));
        OnPropertyChanged(nameof(FileNameB));
        // 진행 중이던 확인은 바뀐 경로에 맞게 다시 시작한다.
        if (StateA.Kind == ProbeKind.Probing)
        {
            _ = ProbeAsync(FileA, StateA, c => _ctsA = c, () => _ctsA);
        }

        if (StateB.Kind == ProbeKind.Probing)
        {
            _ = ProbeAsync(FileB, StateB, c => _ctsB = c, () => _ctsB);
        }

        Revalidate();
    }

    /// <summary>비교 실패 뒤 S-5로 돌아왔을 때: 실패한 쪽에 오류 테두리와 코드 문구.</summary>
    public void MarkFailure(bool sideA, string text)
    {
        FailedA = sideA;
        FailedB = !sideA;
        FailureText = text;
    }

    public static bool SamePath(string a, string b)
    {
        if (a.Length == 0 || b.Length == 0)
        {
            return false;
        }

        try
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    /// <summary>쉼표 구분 이름 목록을 해석한다. 오류면 null 목록 대신 빈 목록과 오류 문구.</summary>
    public static List<string> ParseLayers(string? text, out string? error)
    {
        error = null;
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in (text ?? string.Empty).Split(','))
        {
            var name = raw.Trim();
            if (name.Length == 0)
            {
                continue;
            }

            if (name.Length > 255)
            {
                error = Strings.Get("s5.layerNameLength");
                return [];
            }

            var bad = name.IndexOfAny(InvalidLayerChars);
            if (bad >= 0)
            {
                error = Strings.Format("s5.layerNameChars", ("char", name[bad]));
                return [];
            }

            if (seen.Add(name))
            {
                result.Add(name);
            }
        }

        return result;
    }

    private void Revalidate()
    {
        ToleranceError = SettingsViewModel.ToleranceIsValid(Tolerance, out _) ? null : Strings.Get("s5.toleranceError");
        _ = ParseLayers(ExcludedText, out var layerError);
        ExcludedError = layerError;
        SameFileError = SamePath(FileA, FileB) ? Strings.Get("error.SameFile") : null;
        bool Ready(ProbeState s) => s.Kind is ProbeKind.Ok or ProbeKind.Warning;
        CanCompare = FileA.Length > 0 && FileB.Length > 0 && Ready(StateA) && Ready(StateB)
            && SameFileError is null && ToleranceError is null && ExcludedError is null;
    }
}
