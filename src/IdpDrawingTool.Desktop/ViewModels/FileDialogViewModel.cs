using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

public enum FileDialogMode { Open, Save }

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
    private CancellationTokenSource? _loading;
    private int _generation;

    public FileDialogViewModel(FileDialogMode mode, string extension, string suggestedFileName = "", TimeSpan? timeout = null)
    {
        Mode = mode;
        _extension = extension;
        _timeout = timeout;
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
            if (!string.IsNullOrWhiteSpace(c) && await NavigateAsync(c, silent: true).ConfigureAwait(true))
            {
                return;
            }
        }

        ShowDriveList();
    }

    /// <summary>폴더로 이동. 실패하면 직전 폴더를 유지하고 오류를 보인다(silent면 보이지 않는다).</summary>
    public async Task<bool> NavigateAsync(string folder, bool silent = false)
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
            return false; // 더 새로운 이동이 시작됨(취소)
        }

        if (result.Status != FolderReadStatus.Ok)
        {
            if (!silent)
            {
                ErrorKey = "s15.err.cannotOpen";
                ErrorDetailKey = result.Status switch
                {
                    FolderReadStatus.Denied => "s15.err.reason.denied",
                    FolderReadStatus.TimedOut => "s15.err.reason.timeout",
                    _ => "s15.err.reason.notFound",
                };
            }

            return false;
        }

        ErrorKey = null;
        ErrorDetailKey = null;
        CurrentFolder = folder;
        PathText = folder;
        Selected = null;
        Entries = result.Entries.Select(FileDialogRow.From).ToList();
        OnPropertyChanged(nameof(ShowDrives));
        OnPropertyChanged(nameof(CanConfirm));
        return true;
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
        var r = PathInput.Resolve(PathText, _extension);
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
                await NavigateAsync(Path.GetDirectoryName(r.FullPath)!).ConfigureAwait(true);
                FileName = Path.GetFileName(r.FullPath);
                break;
            default:
                if (IsSave && TrySplitNewFile(r.FullPath, out var parent, out var name))
                {
                    if (await NavigateAsync(parent).ConfigureAwait(true))
                    {
                        FileName = name;
                    }

                    break;
                }

                ErrorKey = "s15.err.badPath";
                ErrorDetailKey = null;
                PathText = CurrentFolder ?? string.Empty;
                break;
        }
    }

    private static bool TrySplitNewFile(string text, out string parent, out string name)
    {
        parent = name = string.Empty;
        try
        {
            if (!Path.IsPathRooted(text))
            {
                return false;
            }

            var full = Path.GetFullPath(text);
            parent = Path.GetDirectoryName(full) ?? string.Empty;
            name = Path.GetFileName(full);
            return parent.Length > 0 && name.Length > 0 && Directory.Exists(parent);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or IOException)
        {
            return false;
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

    protected override void OnLanguageChangedCore() => OnPropertyChanged(nameof(Title));
}
