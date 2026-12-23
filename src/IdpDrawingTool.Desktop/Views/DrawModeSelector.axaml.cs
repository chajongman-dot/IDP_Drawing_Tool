using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>원 지정 방식 선택 패널. 마우스로 고르면 <see cref="Picked"/>로 캔버스에 포커스를 돌려 달라고 알린다.</summary>
public partial class DrawModeSelector : UserControl
{
    public DrawModeSelector()
    {
        InitializeComponent();
        foreach (var radio in Radios)
        {
            radio.AddHandler(PointerReleasedEvent, (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(() => Picked?.Invoke(this, EventArgs.Empty)), RoutingStrategies.Bubble, handledEventsToo: true);
        }
    }

    public event EventHandler? Picked;

    private RadioButton[] Radios => [CenterRadius, TwoPoint, ThreePoint];

    /// <summary>AutomationId 앞부분(주 창 "S4", 작업 도면 창 "S14.Work").</summary>
    public string IdPrefix
    {
        set
        {
            AutomationProperties.SetAutomationId(Panel, value + ".DrawMode");
            foreach (var radio in Radios)
            {
                AutomationProperties.SetAutomationId(radio, value + ".DrawMode.Circle." + radio.Name);
            }
        }
    }

    /// <summary>패널에 포커스가 있을 때의 키: ←→ 이동 = 선택 변경, O = 다음 방식, Esc = 명령 취소.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || DataContext is not DrawingViewModel vm)
        {
            return;
        }

        var index = Array.FindIndex(Radios, r => r.IsFocused);
        if (e.Key is Key.Left or Key.Right && index >= 0)
        {
            var next = Radios[(index + (e.Key == Key.Right ? 1 : Radios.Length - 1)) % Radios.Length];
            next.IsChecked = true;
            next.Focus();
            e.Handled = true;
        }
        else if (e.PhysicalKey == PhysicalKey.O || e.Key == Key.O)
        {
            vm.Edit.CycleCircleMode();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            vm.Edit.Cancel();
            Picked?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
    }
}
