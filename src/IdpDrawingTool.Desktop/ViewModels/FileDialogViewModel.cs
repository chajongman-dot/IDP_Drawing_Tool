using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

public enum FileDialogMode { Open, Save }

public enum NavigateResult { Ok, Failed, Superseded }

/// <summary>S-15 목록 한 줄. 날짜는 현재 문화권 형식으로 만든다.</summary>
public sealed record FileDialogRow(string Name, string FullPath, bool IsFolder, string ModifiedText, string SizeText, string AutomationId)
{
    public string Glyph => IsFolder ? "▸" : string.Empty;

    public static FileDialogRow From(BrowserEntry e, int index) => new(
        e.Name, e.FullPath, e.IsFolder, e.Modified.ToString("g", CultureInfo.CurrentCulture),
        e.IsFolder ? string.Empty : FormatSize(e.Size), "S15.Row." + index);

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => bytes + " B",
        < 1024 * 1024 => (bytes / 1024.0).ToString("0.#", CultureInfo.CurrentCulture) + " KB",
        _ => (bytes / 1024.0 / 1024.0).ToString("0.#", CultureInfo.CurrentCulture) + " MB",
    };
}

/// <summary>
/// 앱 자체 열기·저장 창(S-15, F-45). Windows 기본 선택창을 쓰지 않는다. 폴더 읽기는 UI 스레드 밖에서 하고
/// 새 이동이 시작되면 이전 읽기를 취소한다(AC-336). 오류는 키로 쥐어 언어가 바뀌어도 맞게 보인다(AC-339).
/// </summary>
public sealed partial class FileDialogViewModel : ViewModelBase
{
    private readonly string _extension;
    private readonly TimeSpan? _timeout;
    private readonly IFileProbe? _probe;
    private CancellationTokenSource? _loading;
    private int _generation;

    public FileDialogViewModel(FileDialogMode mode, string extension, string suggestedFileName = "", TimeSpan? timeout = null, IFileProbe? probe = null)
    {
        Mode = mode;
        _extension = extension;
        _timeout = timeout;
        _probe = probe;
        _fileName = suggestedFileName;
        Drives = FolderReader.Drives();
    }

    public FileDialogMode Mode { get; }

    public bool IsSave => Mode == FileDialogMode.Save;

    public IReadOnlyList<string> Drives { get; }

    public string Title => Strings.Get(IsSave ? (_extension == ".csv" ? "save.csvDialog.title" : "save.saveAsDialog.title") : "s15.title.open");

    public string ConfirmText => Strings.Get(IsSave ? "btn.save" : "btn.open");

    /// <summary>폴더 경로 또는 null(드라이브 목록 보기).</summary>
    public string? CurrentFolder { get; private set; }

    public string? ResultPath { get; private set; }

    public bool Accepted => ResultPath is not null;

    [ObservableProperty]
    private string _pathText = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<FileDialogRow> _entries = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanConfirm))]
    private FileDialogRow? _selected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanConfirm))]
    [NotifyPropertyChangedFor(nameof(NameErrorText))]
    private string _fileName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsListVisible))]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErrorText))]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorKey;

    [ObservableProperty]
    private string? _errorDetailKey;

    public bool IsListVisible => !IsLoading;

    public bool HasError => ErrorKey is not null;

    public string? ErrorText => ErrorKey is null ? null : ErrorDetailKey is null ? Strings.Get(ErrorKey) : Strings.Get(ErrorKey) + " " + Strings.Get(ErrorDetailKey);

    public bool ShowDrives => CurrentFolder is null;

    /// <summary>저장 모드의 이름 오류(빈 이름·금지 문자). 있으면 저장 단추가 꺼진다(AC-333).</summary>
    public string? NameErrorText => IsSave && Check(FileName) is { } key ? Strings.Get(key) : null;

    public bool CanConfirm => IsSave
        ? Check(FileName) is null && CurrentFolder is not null
        : Selected is { IsFolder: false };

    private static string? Check(string name) => SaveFileName.Check(name) switch
    {
        FileNameProblem.Empty => "s15.err.nameEmpty",
        FileNameProblem.InvalidChars => "s15.err.nameInvalid",
        _ => null,
    };

    /// <summary>후보 폴더를 차례로 시도해 처음 읽히는 곳에서 시작한다(마지막 폴더 → 문서 → 드라이브 목록). 후보 실패는 오류로 보이지 않는다(AC-331).</summary>
    public async Task InitializeAsync(IEnumerable<string?> candidates)
    {
        foreach (var c in candidates)
        {
            if (string.IsNullOrWhiteSpace(c))
            {
                continue;
            }

            // 사용자가 읽는 도중 직접 이동했으면(Superseded) 그 선택을 존중하고 초기화를 멈춘다.
            if (await NavigateCoreAsync(c, silent: true).ConfigureAwait(true) != NavigateResult.Failed)
            {
                return;
            }
        }

        ShowDriveList();
    }

    /// <summary>폴더로 이동. 실패하면 직전 폴더를 유지하고 오류를 보인다(silent면 보이지 않는다).</summary>
    public async Task<bool> NavigateAsync(string folder, bool silent = false) =>
        await NavigateCoreAsync(folder, silent).ConfigureAwait(true) == NavigateResult.Ok;

    private async Task<NavigateResult> NavigateCoreAsync(string folder, bool silent)
    {
        _loading?.Cancel();
        var cts = _loading = new CancellationTokenSource();
        var gen = ++_generation;
        IsLoading = true;
        if (!silent)
        {
            ErrorKey = null;
        }

        FolderReadResult result;
        try
        {
            result = await FolderReader.ReadAsync(folder, [_extension], cts.Token, _timeout).ConfigureAwait(true);
        }
        finally
        {
            if (gen == _generation)
            {
                IsLoading = false;
            }
        }

        if (gen != _generation)
        {
            return NavigateResult.Superseded; // 더 새로운 이동이 시작됨(취소)
        }

        if (result.Status != FolderReadStatus.Ok)
        {
            if (!silent)
            {
                ErrorKey = "s15.err.cannotOpen";
                ShowCannotOpen(result.Status);
            }

            return NavigateResult.Failed;
        }

        ErrorKey = null;
        ErrorDetailKey = null;
        CurrentFolder = folder;
        PathText = folder;
        Selected = null;
        Entries = result.Entries.Select(FileDialogRow.From).ToList();
        OnPropertyChanged(nameof(ShowDrives));
        OnPropertyChanged(nameof(CanConfirm));
        return NavigateResult.Ok;
    }

    private void ShowCannotOpen(FolderReadStatus status)
    {
        ErrorKey = "s15.err.cannotOpen";
        ErrorDetailKey = status switch
        {
            FolderReadStatus.Denied => "s15.err.reason.denied",
            FolderReadStatus.TimedOut => "s15.err.reason.timeout",
            _ => "s15.err.reason.notFound",
        };
    }

    public void ShowDriveList()
    {
        _loading?.Cancel();
        _generation++;
        IsLoading = false;
        CurrentFolder = null;
        PathText = string.Empty;
        Entries = [];
        Selected = null;
        ErrorKey = null;
        OnPropertyChanged(nameof(ShowDrives));
        OnPropertyChanged(nameof(CanConfirm));
    }

    /// <summary>상위 폴더. 루트에서는 드라이브 목록(AC-327).</summary>
    public Task UpAsync()
    {
        if (CurrentFolder is null)
        {
            return Task.CompletedTask;
        }

        var parent = Path.GetDirectoryName(CurrentFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (string.IsNullOrEmpty(parent))
        {
            ShowDriveList();
            return Task.CompletedTask;
        }

        return NavigateAsync(parent);
    }

    /// <summary>Enter·더블클릭: 폴더면 들어가고 파일이면 확인(열기)한다.</summary>
    public async Task ActivateAsync(FileDialogRow? row)
    {
        if (row is null)
        {
            return;
        }

        if (row.IsFolder)
        {
            await NavigateAsync(row.FullPath).ConfigureAwait(true);
        }
        else if (IsSave)
        {
            FileName = row.Name;
        }
        else
        {
            Selected = row;
            Confirm();
        }
    }

    partial void OnSelectedChanged(FileDialogRow? value)
    {
        if (value is { IsFolder: false })
        {
            FileName = value.Name; // 열기·저장 모두 이름 칸에 채운다(AC-330, AC-332)
        }
    }

    /// <summary>경로 입력칸 Enter(AC-328). 폴더면 이동, DWG 파일이면 열기 모드에서 바로 선택, 아니면 오류를 보이고 직전 폴더를 유지한다.</summary>
    public async Task GoPathAsync()
    {
        // 존재 확인은 스레드 풀에서 시간 제한·취소로 돈다. 응답 없는 UNC에서도 창은 멈추지 않는다(AC-329).
        _loading?.Cancel();
        var cts = _loading = new CancellationTokenSource();
        var gen = ++_generation;
        IsLoading = true;
        ErrorKey = null;
        ResolvedPath r;
        (string Parent, string Name)? split = null;
        try
        {
            r = await PathInput.ResolveAsync(PathText, _extension, cts.Token, _timeout, _probe).ConfigureAwait(true);
            if (gen == _generation && r.Kind == PathKind.Invalid && IsSave)
            {
                var (status, value) = await PathInput.SplitNewFileAsync(PathText, cts.Token, _timeout, _probe).ConfigureAwait(true);
                split = value;
                if (status == FolderReadStatus.TimedOut)
                {
                    r = new ResolvedPath(PathKind.TimedOut, r.FullPath);
                }
            }
        }
        finally
        {
            if (gen == _generation)
            {
                IsLoading = false;
            }
        }

        if (gen != _generation || r.Kind == PathKind.Cancelled)
        {
            return; // 더 새로운 이동이 시작됨
        }

        switch (r.Kind)
        {
            case PathKind.Folder:
                await NavigateAsync(r.FullPath).ConfigureAwait(true);
                break;
            case PathKind.File when !IsSave:
                ResultPath = r.FullPath;
                CloseRequested?.Invoke(this, EventArgs.Empty);
                break;
            case PathKind.File:
                if (await NavigateAsync(Path.GetDirectoryName(r.FullPath)!).ConfigureAwait(true))
                {
                    FileName = Path.GetFileName(r.FullPath);
                }

                break;
            case PathKind.TimedOut:
                ShowCannotOpen(FolderReadStatus.TimedOut);
                PathText = CurrentFolder ?? string.Empty;
                break;
            default:
                if (split is { } sp)
                {
                    if (await NavigateAsync(sp.Parent).ConfigureAwait(true))
                    {
                        FileName = sp.Name;
                    }

                    break;
                }

                ErrorKey = "s15.err.badPath";
                ErrorDetailKey = null;
                PathText = CurrentFolder ?? string.Empty;
                break;
        }
    }

    /// <summary>열기/저장 단추·Enter. 저장 모드는 확장자를 붙이고 이름을 입력칸에 보여 준 뒤 경로를 돌려준다(AC-333).</summary>
    public void Confirm()
    {
        if (IsSave)
        {
            if (!CanConfirm || CurrentFolder is null)
            {
                return;
            }

            var final = SaveFileName.WithExtension(FileName, _extension);
            FileName = final;
            ResultPath = Path.Combine(CurrentFolder, final);
        }
        else
        {
            if (Selected is not { IsFolder: false } file)
            {
                return;
            }

            ResultPath = file.FullPath;
        }

        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    public void Cancel()
    {
        _loading?.Cancel();
        ResultPath = null;
    }

    public event EventHandler? CloseRequested;

    protected override void OnLanguageChangedCore()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(ConfirmText));
        OnPropertyChanged(nameof(ErrorText));
        OnPropertyChanged(nameof(NameErrorText));
    }
}
