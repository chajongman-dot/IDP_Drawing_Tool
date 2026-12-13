using System.Globalization;
using IdpDrawingTool.Core.Symbols;
using Serilog;

namespace IdpDrawingTool.Desktop.Services;

/// <summary>
/// 내 심볼 라이브러리 파일(symbols.json, version 1) 저장소(architecture 5.14.4). 읽기는 파일을 고치거나 지우지 않는다.
/// 쓰기는 <c>.lock</c> 파일 잠금 안에서 최신 파일을 다시 읽고 변경해 임시 파일→교체(.bak 한 벌)로 쓴다.
/// 손상·일부 항목 버림 상태에서 쓰면 쓰기 직전에 <c>symbols.json.corrupt-시각</c>으로 사본을 남긴다. 더 높은 버전이면 쓰지 않는다.
/// 로그에는 이름·좌표를 남기지 않는다(개수·오류 종류만).
/// </summary>
public sealed class JsonSymbolLibraryStore(string path, ILogger log, TimeProvider? time = null) : ISymbolLibraryStore
{
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(3);
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public LibraryLoadResult Load()
    {
        try
        {
            if (!File.Exists(path))
            {
                return LibraryLoadResult.Empty;
            }

            if (new FileInfo(path).Length > UserSymbolCodec.MaxFileBytes)
            {
                return new LibraryLoadResult([], LibraryState.Corrupt);
            }

            var parsed = UserSymbolCodec.Parse(File.ReadAllText(path));
            if (parsed.State != LibraryState.Ok)
            {
                log.Warning("Symbol library not usable: {State}", parsed.State);
                return new LibraryLoadResult([], parsed.State);
            }

            if (parsed.Skipped > 0)
            {
                log.Warning("Symbol library skipped {Count} invalid symbols", parsed.Skipped);
            }

            return new LibraryLoadResult([.. parsed.Records.Select(UserSymbolCodec.ToDefinition)], LibraryState.Ok, parsed.Skipped);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            log.Warning("Symbol library unreadable: {ErrorType}", ex.GetType().Name);
            return new LibraryLoadResult([], LibraryState.IoError);
        }
    }

    public LibrarySaveResult Add(UserSymbolRecord record) => Mutate(records =>
    {
        if (!UserSymbolCodec.IsValid(record))
        {
            return LibraryError.InvalidName;
        }

        if (records.Count >= UserSymbolCodec.MaxSymbols)
        {
            return LibraryError.TooMany;
        }

        if (records.Any(r => string.Equals(r.Id, record.Id, StringComparison.Ordinal)
            || string.Equals(SymbolNameRules.Normalize(r.Name), SymbolNameRules.Normalize(record.Name), StringComparison.OrdinalIgnoreCase)))
        {
            return LibraryError.Duplicate;
        }

        records.Add(record);
        return LibraryError.None;
    });

    public LibrarySaveResult Rename(string id, string newName) => Mutate(records =>
    {
        var index = records.FindIndex(r => string.Equals(r.Id, id, StringComparison.Ordinal));
        if (index < 0)
        {
            return LibraryError.NotFound;
        }

        var name = SymbolNameRules.Normalize(newName);
        var others = records.Where((_, i) => i != index).Select(r => r.Name);
        switch (SymbolNameRules.Validate(name, others))
        {
            case NameError.Duplicate:
                return LibraryError.Duplicate;
            case not null:
                return LibraryError.InvalidName;
        }

        records[index] = records[index] with { Name = name };
        return LibraryError.None;
    });

    public LibrarySaveResult Delete(string id) => Mutate(records =>
        records.RemoveAll(r => string.Equals(r.Id, id, StringComparison.Ordinal)) > 0 ? LibraryError.None : LibraryError.NotFound);

    private LibrarySaveResult Mutate(Func<List<UserSymbolRecord>, LibraryError> change)
    {
        FileStream? gate = null;
        string? temp = null;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            gate = AcquireLock();
            if (gate is null)
            {
                log.Warning("Symbol library lock not acquired");
                return new LibrarySaveResult(LibraryError.Locked);
            }

            var records = new List<UserSymbolRecord>();
            var needsBackup = false;
            if (File.Exists(path))
            {
                var parsed = File.ReadAllText(path) is { } text && new FileInfo(path).Length <= UserSymbolCodec.MaxFileBytes
                    ? UserSymbolCodec.Parse(text)
                    : new UserSymbolCodec.Parsed(LibraryState.Corrupt, [], 0);
                switch (parsed.State)
                {
                    case LibraryState.NewerVersion:
                        return new LibrarySaveResult(LibraryError.NewerVersion);
                    case LibraryState.Corrupt:
                        needsBackup = true;
                        break;
                    default:
                        records = parsed.Records;
                        needsBackup = parsed.Skipped > 0;
                        break;
                }
            }

            var error = change(records);
            if (error != LibraryError.None)
            {
                return new LibrarySaveResult(error);
            }

            if (needsBackup)
            {
                BackupCorrupt();
            }

            temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            var json = UserSymbolCodec.Serialize(new UserSymbolFile { Version = 1, Symbols = records });
            using (var fs = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var w = new StreamWriter(fs, new System.Text.UTF8Encoding(false)))
            {
                w.Write(json);
                w.Flush();
                fs.Flush(true);
            }

            if (File.Exists(path))
            {
                File.Replace(temp, path, path + ".bak");
            }
            else
            {
                File.Move(temp, path);
            }

            temp = null;
            return LibrarySaveResult.Success;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            log.Warning("Symbol library write failed: {ErrorType}", ex.GetType().Name);
            return new LibrarySaveResult(LibraryError.Io);
        }
        finally
        {
            gate?.Dispose();
            if (temp is not null)
            {
                try
                {
                    File.Delete(temp);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // 임시 파일 정리 실패는 무시한다.
                }
            }
        }
    }

    private FileStream? AcquireLock()
    {
        var lockPath = path + ".lock";
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException)
            {
                if (watch.Elapsed > LockWait)
                {
                    return null;
                }

                Thread.Sleep(30);
            }
        }
    }

    private void BackupCorrupt()
    {
        var stamp = _time.GetUtcNow().ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var target = path + ".corrupt-" + stamp;
        for (var n = 2; File.Exists(target); n++)
        {
            target = path + ".corrupt-" + stamp + "-" + n.ToString(CultureInfo.InvariantCulture);
        }

        File.Copy(path, target);
    }
}
