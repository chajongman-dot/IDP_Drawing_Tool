namespace IdpDrawingTool.Core.Files;

/// <summary>S-15 목록의 한 항목(이름·수정 일시·크기만 읽는다. 파일 내용은 읽지 않는다, AC-341).</summary>
public sealed record BrowserEntry(string Name, string FullPath, bool IsFolder, DateTime Modified, long Size);

public enum FolderReadStatus
{
    Ok,
    NotFound,
    Denied,
    TimedOut,
    Cancelled,
}

public sealed record FolderReadResult(FolderReadStatus Status, IReadOnlyList<BrowserEntry> Entries, int SkippedCount = 0)
{
    public static FolderReadResult Failed(FolderReadStatus status) => new(status, []);
}

/// <summary>폴더 목록 읽기(architecture 5.15). UI 스레드 밖에서 돌고, 취소·시간 초과를 지원한다. 읽을 수 없는 항목만 건너뛴다(AC-335).</summary>
public static class FolderReader
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

    /// <param name="extensions">보일 파일 확장자(점 포함, 대소문자 무시). 비어 있으면 파일은 보이지 않는다.</param>
    public static async Task<FolderReadResult> ReadAsync(string folder, IReadOnlyCollection<string> extensions, CancellationToken ct, TimeSpan? timeout = null)
    {
        using var timeoutCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);
        timeoutCts.CancelAfter(timeout ?? DefaultTimeout);
        var work = Task.Run(() => Read(folder, extensions, linked.Token), CancellationToken.None);
        var gate = Task.Delay(Timeout.Infinite, linked.Token);
        try
        {
            await Task.WhenAny(work, gate).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // 아래에서 상태로 바꾼다.
        }

        if (work.IsCompletedSuccessfully)
        {
            return work.Result;
        }

        // 응답 없는 경로(끊긴 네트워크)는 읽기 작업을 버려 두고 돌아온다. 작업이 나중에 끝나도 결과는 쓰이지 않는다.
        _ = work.ContinueWith(static t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
        return FolderReadResult.Failed(ct.IsCancellationRequested ? FolderReadStatus.Cancelled : FolderReadStatus.TimedOut);
    }

    private static FolderReadResult Read(string folder, IReadOnlyCollection<string> extensions, CancellationToken ct)
    {
        try
        {
            var dir = new DirectoryInfo(folder);
            if (!dir.Exists)
            {
                return FolderReadResult.Failed(FolderReadStatus.NotFound);
            }

            var list = new List<BrowserEntry>();
            var skipped = 0;
            foreach (var info in dir.EnumerateFileSystemInfos())
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var attrs = info.Attributes;
                    if ((attrs & (FileAttributes.Hidden | FileAttributes.System)) != 0)
                    {
                        continue;
                    }

                    if ((attrs & FileAttributes.Directory) != 0)
                    {
                        list.Add(new BrowserEntry(info.Name, info.FullName, true, info.LastWriteTime, 0));
                    }
                    else if (extensions.Any(e => info.Name.EndsWith(e, StringComparison.OrdinalIgnoreCase)))
                    {
                        list.Add(new BrowserEntry(info.Name, info.FullName, false, info.LastWriteTime, ((FileInfo)info).Length));
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    skipped++;
                }
            }

            list.Sort(EntryComparer.Instance);
            return new FolderReadResult(FolderReadStatus.Ok, list, skipped);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException)
        {
            return FolderReadResult.Failed(FolderReadStatus.Denied);
        }
        catch (Exception ex) when (ex is DirectoryNotFoundException or FileNotFoundException or IOException or ArgumentException or NotSupportedException or PathTooLongException)
        {
            return FolderReadResult.Failed(FolderReadStatus.NotFound);
        }
    }

    /// <summary>드라이브(루트) 목록. 준비되지 않은 드라이브(빈 이동식 등)도 이름은 보여 주고 들어갈 때 오류 안내를 한다.</summary>
    public static IReadOnlyList<string> Drives()
    {
        try
        {
            return DriveInfo.GetDrives().Select(d => d.Name).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}

/// <summary>폴더 먼저, 이름은 대소문자 무시·숫자 덩어리는 수 크기순(자연 정렬, AC-326).</summary>
public sealed class EntryComparer : IComparer<BrowserEntry>
{
    public static readonly EntryComparer Instance = new();

    public int Compare(BrowserEntry? x, BrowserEntry? y)
    {
        if (x is null || y is null)
        {
            return (x is null ? 0 : 1) - (y is null ? 0 : 1);
        }

        if (x.IsFolder != y.IsFolder)
        {
            return x.IsFolder ? -1 : 1;
        }

        return NaturalCompare(x.Name, y.Name);
    }

    public static int NaturalCompare(string a, string b)
    {
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            if (char.IsAsciiDigit(a[i]) && char.IsAsciiDigit(b[j]))
            {
                var si = i;
                var sj = j;
                while (i < a.Length && char.IsAsciiDigit(a[i]))
                {
                    i++;
                }

                while (j < b.Length && char.IsAsciiDigit(b[j]))
                {
                    j++;
                }

                var na = a.AsSpan(si, i - si).TrimStart('0');
                var nb = b.AsSpan(sj, j - sj).TrimStart('0');
                var c = na.Length != nb.Length ? na.Length.CompareTo(nb.Length) : na.CompareTo(nb, StringComparison.Ordinal);
                if (c != 0)
                {
                    return c;
                }
            }
            else
            {
                var c = char.ToUpperInvariant(a[i]).CompareTo(char.ToUpperInvariant(b[j]));
                if (c != 0)
                {
                    return c;
                }

                i++;
                j++;
            }
        }

        var tail = (a.Length - i).CompareTo(b.Length - j);
        return tail != 0 ? tail : string.CompareOrdinal(a, b);
    }
}

public enum PathKind
{
    Folder,
    File,
    Invalid,
}

public sealed record ResolvedPath(PathKind Kind, string FullPath);

/// <summary>경로 입력칸 해석(AC-328, AC-341). 따옴표·앞뒤 공백을 정리하고 .. 를 정규화한다. 존재 확인은 호출자가 한다.</summary>
public static class PathInput
{
    public static string Clean(string? text)
    {
        var t = (text ?? string.Empty).Trim();
        if (t.Length >= 2 && t[0] == '"' && t[^1] == '"')
        {
            t = t[1..^1].Trim();
        }

        return t;
    }

    /// <summary>절대 경로(드라이브·UNC)만 받는다. 상대 경로·빈 값·잘못된 문자는 Invalid.</summary>
    public static ResolvedPath Resolve(string? text, string extension)
    {
        var t = Clean(text);
        if (t.Length == 0 || t.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !Path.IsPathRooted(t))
        {
            return new ResolvedPath(PathKind.Invalid, t);
        }

        try
        {
            var full = Path.GetFullPath(t);
            if (Directory.Exists(full))
            {
                return new ResolvedPath(PathKind.Folder, full);
            }

            if (full.EndsWith(extension, StringComparison.OrdinalIgnoreCase) && File.Exists(full))
            {
                return new ResolvedPath(PathKind.File, full);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or IOException or UnauthorizedAccessException)
        {
            // 아래 Invalid
        }

        return new ResolvedPath(PathKind.Invalid, t);
    }
}

public enum FileNameProblem
{
    None,
    Empty,
    InvalidChars,
}

/// <summary>저장 모드 파일 이름 규칙(AC-333).</summary>
public static class SaveFileName
{
    private static readonly char[] Forbidden = ['\\', '/', ':', '*', '?', '"', '<', '>', '|'];

    public static FileNameProblem Check(string? name)
    {
        var t = (name ?? string.Empty).Trim();
        if (t.Length == 0)
        {
            return FileNameProblem.Empty;
        }

        return t.IndexOfAny(Forbidden) >= 0 || t.Any(char.IsControl) || t.TrimEnd('.', ' ').Length == 0 ? FileNameProblem.InvalidChars : FileNameProblem.None;
    }

    /// <summary>형식 확장자(예: ".dwg")로 끝나지 않으면 뒤에 붙인다(대소문자 무시). a.txt → a.txt.dwg.</summary>
    public static string WithExtension(string name, string extension)
    {
        var t = name.Trim();
        return t.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? t : t + extension;
    }
}
