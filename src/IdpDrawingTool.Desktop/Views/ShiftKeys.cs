using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>
/// Shift를 누르는 동안의 직교 임시 반전(AC-442). 입력 상자에 커서가 있어도 받도록 창의 터널 단계에서 보고, 창이 비활성화되면 푼다.
/// 주 창과 작업 도면 창이 같이 쓴다.
/// </summary>
internal static class ShiftKeys
{
    public static void Attach(Window window, Func<DrawingViewModel?> drawing)
    {
        void Set(Key key, bool held)
        {
            if (key is Key.LeftShift or Key.RightShift && drawing() is { } d)
            {
                d.ShiftHeld = held;
            }
        }

        window.AddHandler(InputElement.KeyDownEvent, (_, e) => Set(e.Key, true), RoutingStrategies.Tunnel);
        window.AddHandler(InputElement.KeyUpEvent, (_, e) => Set(e.Key, false), RoutingStrategies.Tunnel);
        window.Deactivated += (_, _) =>
        {
            if (drawing() is { } d)
            {
                d.ShiftHeld = false;
            }
        };
    }
}
