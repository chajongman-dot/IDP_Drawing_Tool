using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>
/// 좌표 입력 상자의 점 되돌리기(AC-397): 빈 상자의 Backspace·Ctrl+Z는 진행 중인 마지막 점을 뺀다.
/// TextBox가 두 키를 먼저 처리하므로 터널 단계에서 받는다. 상자에 글자가 있으면 일반 글자 편집이다. 주 창과 작업 도면 창이 같이 쓴다.
/// </summary>
internal static class PointInputKeys
{
    public static void Attach(TextBox box, Func<DrawingViewModel?> drawing) =>
        box.AddHandler(
            InputElement.KeyDownEvent,
            (_, e) =>
            {
                var undoKey = (e.Key == Key.Back && e.KeyModifiers == KeyModifiers.None)
                    || (e.Key == Key.Z && e.KeyModifiers is KeyModifiers.Control or KeyModifiers.Meta);
                if (undoKey && string.IsNullOrEmpty(box.Text) && drawing() is { } d && d.Edit.HasPendingPoints)
                {
                    _ = d.Undo();
                    e.Handled = true;
                }
            },
            RoutingStrategies.Tunnel);
}
