using System.Globalization;

namespace IdpDrawingTool.Dwg.Writing;

internal sealed record SafeSaveResult(string FullPath, bool BackupCreated);

/// <summary>
/// 안전한 저장(architecture 5.3 순서 3~7). 같은 폴더의 임시 파일에 쓰고 → 다시 읽어 검증하고 → .bak → 교체한다.
/// 어느 단계가 실패해도 원본은 그대로이고 임시 파일은 지운다(AC-79).
/// </summary>
internal static class SafeFileSaver
{
    public const string BackupSuffix = ".bak";

    public static string BackupPath(string targetPath) => targetPath + BackupSuffix;

    /// <param name="targetPath">저장 대상.</param>
    /// <param name="write">임시 경로에 파일을 쓴다.</param>
    /// <param name="verify">임시 파일을 다시 읽어 맞는지 확인한다(false나 예외면 저장 실패).</param>
    /// <param name="makeBackup">대상이 이미 있을 때 .bak 으로 복사할지(세션에서 처음 한 번만).</param>
    /// <param name="ct">교체 직전에만 확인한다.</param>
    public static SafeSaveResult Save(
        string targetPath, Action<string> write, Func<string, bool> verify, bool makeBackup, CancellationToken ct)
    {
        var full = Path.GetFullPath(targetPath);
        var dir = Path.GetDirectoryName(full) ?? throw new IOException("no directory");
        var temp = Path.Combine(dir, $"~{Path.GetFileName(full)}.{Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)[..8]}.tmp");
        try
        {
            write(temp);
            FlushToDisk(temp);
            if (!verify(temp))
            {
                throw new IOException("verification of the temporary file failed");
            }

            ct.ThrowIfCancellationRequested();
            var targetExists = File.Exists(full);
            var backedUp = false;
            if (makeBackup && targetExists)
            {
                File.Copy(full, BackupPath(full), overwrite: true);
                backedUp = true;
            }

            if (targetExists)
            {
                File.Replace(temp, full, destinationBackupFileName: null);
            }
            else
            {
                File.Move(temp, full);
            }

            return new SafeSaveResult(full, backedUp);
        }
        finally
        {
            TryDelete(temp);
        }
    }

    private static void FlushToDisk(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        fs.Flush(flushToDisk: true);
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 임시 파일 정리 실패는 저장 결과를 바꾸지 않는다.
        }
    }
}
