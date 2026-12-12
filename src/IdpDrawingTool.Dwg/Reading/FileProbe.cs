using IdpDrawingTool.Core.Files;

namespace IdpDrawingTool.Dwg.Reading;

/// <summary>앞 6바이트로 형식 판별(AC-31), 크기, 읽기 공유 가능 여부(AC-6). 전체를 읽지 않는다.</summary>
internal static class FileProbe
{
    public static ProbeResult Probe(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return new ProbeResult(null, 0, false, ErrorCode.FileNotFound);
        }

        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var size = fs.Length;
            Span<byte> head = stackalloc byte[6];
            var read = 0;
            while (read < head.Length)
            {
                var n = fs.Read(head[read..]);
                if (n == 0)
                {
                    break;
                }

                read += n;
            }

            return Classify(head[..read], size);
        }
        catch (FileNotFoundException)
        {
            return new ProbeResult(null, 0, false, ErrorCode.FileNotFound);
        }
        catch (DirectoryNotFoundException)
        {
            return new ProbeResult(null, 0, false, ErrorCode.FileNotFound);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new ProbeResult(null, 0, false, ErrorCode.FileLocked);
        }
    }

    internal static ProbeResult Classify(ReadOnlySpan<byte> head, long size)
    {
        if (head.Length < 6 || head[0] != (byte)'A' || head[1] != (byte)'C')
        {
            return new ProbeResult(null, size, false, ErrorCode.CorruptFile);
        }

        for (var i = 2; i < 6; i++)
        {
            if (!char.IsAsciiDigit((char)head[i]) && head[i] != (byte)'.')
            {
                return new ProbeResult(null, size, false, ErrorCode.CorruptFile);
            }
        }

        var code = System.Text.Encoding.ASCII.GetString(head);
        return DwgVersionExtensions.TryParseCode(code, out var version)
            ? new ProbeResult(version, size, true, null)
            : new ProbeResult(null, size, false, ErrorCode.UnsupportedVersion);
    }
}
