namespace IdpDrawingTool.Core.Geometry;

/// <summary>
/// 문자 크기 계산 계약(architecture 5.6). Desktop 이 Skia 로 구현하고, Core 는 선택·경계 상자 계산에만 쓴다.
/// </summary>
public interface ITextMetrics
{
    /// <summary>한 줄 문자열의 폭(도면 단위). <paramref name="widthFactor"/>가 반영된 값.</summary>
    double MeasureWidth(string text, string style, double height, double widthFactor);
}

/// <summary>
/// 글꼴 없이 쓰는 근사 구현 [가정]: 한글·CJK 는 높이의 1.0배, 그 밖의 문자는 0.6배. 시험과 비교 경계 상자용.
/// </summary>
public sealed class ApproxTextMetrics : ITextMetrics
{
    public static ApproxTextMetrics Instance { get; } = new();

    public double MeasureWidth(string text, string style, double height, double widthFactor)
    {
        var w = 0.0;
        foreach (var ch in text)
        {
            w += ch >= 0x1100 ? 1.0 : 0.6;
        }

        return w * height * (widthFactor > 0 ? widthFactor : 1);
    }
}
