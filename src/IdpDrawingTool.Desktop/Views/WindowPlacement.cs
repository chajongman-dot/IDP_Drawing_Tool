using IdpDrawingTool.Core.Settings;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>창 위치·크기 복원 규칙(ui-guide 9절). 저장된 값이 없거나 어느 화면과도 겹치지 않으면(설정 검증이 null로 만든다) 작업 영역의 90%, 가운데.</summary>
public static class WindowPlacement
{
    public static readonly WorkArea FallbackScreen = new(0, 0, 1920, 1080);

    public static WindowBounds Resolve(WindowLayout layout, IReadOnlyList<WorkArea> screens)
    {
        if (layout.Bounds is { } b)
        {
            return b;
        }

        var area = screens.Count > 0 ? screens[0] : FallbackScreen;
        var w = Math.Max(AppSettingsValidator.MinWindowWidth, area.Width * 0.9);
        var h = Math.Max(AppSettingsValidator.MinWindowHeight, area.Height * 0.9);
        return new WindowBounds(area.X + ((area.Width - w) / 2), area.Y + ((area.Height - h) / 2), w, h);
    }
}
