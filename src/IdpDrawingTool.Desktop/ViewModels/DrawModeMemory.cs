namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>원을 지정하는 방식(F-50, AC-405).</summary>
public enum CircleMode
{
    CenterRadius,
    TwoPoint,
    ThreePoint,
}

/// <summary>호를 지정하는 방식(F-51, AC-413).</summary>
public enum ArcMode
{
    ThreePoint,
    CenterStartEnd,
}

/// <summary>
/// 마지막으로 고른 그리기 방식. 앱이 실행되는 동안만 기억하고 저장하지 않는다(AC-405).
/// 주 창의 도면과 심볼 작업 도면이 한 인스턴스를 같이 쓴다. 시험은 새 인스턴스를 주입한다.
/// </summary>
public sealed class DrawModeMemory
{
    public static DrawModeMemory Shared { get; } = new();

    public CircleMode Circle { get; set; } = CircleMode.CenterRadius;

    public ArcMode Arc { get; set; } = ArcMode.ThreePoint;
}
