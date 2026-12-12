namespace IdpDrawingTool.Core.Files;

/// <summary>열기 지원 DWG 버전(AC1015~AC1032). 숫자 순서가 버전 순서다.</summary>
public enum DwgVersion
{
    AC1015 = 1015,
    AC1018 = 1018,
    AC1021 = 1021,
    AC1024 = 1024,
    AC1027 = 1027,
    AC1032 = 1032,
}

public static class DwgVersionExtensions
{
    public static string Code(this DwgVersion version) => version.ToString();

    public static bool TryParseCode(string? code, out DwgVersion version)
    {
        version = default;
        return code is { Length: 6 } && code.StartsWith("AC", StringComparison.Ordinal)
            && Enum.TryParse(code, out version) && Enum.IsDefined(version);
    }
}
