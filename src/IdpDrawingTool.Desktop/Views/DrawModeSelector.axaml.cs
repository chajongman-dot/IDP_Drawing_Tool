using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

/// <summary>원·호 지정 방식 선택 패널. 마우스로 고르면 <see cref="Picked"/>로 캔버스에 포커스를 돌려 달라고 알린다.</summary>
public partial class DrawModeSelector : UserControl
{
    public DrawModeSelector()
    {
        InitializeComponent();
        foreach (var radio in CircleRadios.Concat(ArcRadios).Concat(OffsetRadios))
        {
            radio.AddHandler(PointerReleasedEvent, (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(() => Picked?.Invoke(this, EventArgs.Empty)), RoutingStrategies.Bubble, handledEventsToo: true);
        }

        MirrorPanel.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty && MirrorPanel.IsVisible)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() => MirrorKeep.Focus());
            }
        };
    }

    public event EventHandler? Picked;

    private void OnMirrorKeep(object? sender, RoutedEventArgs e) => Answer(erase: false);

    private void OnMirrorErase(object? sender, RoutedEventArgs e) => Answer(erase: true);

    private void Answer(bool erase)
    {
        if (DataContext is DrawingViewModel vm)
        {
            _ = vm.Edit.AnswerMirror(erase);
            Picked?.Invoke(this, EventArgs.Empty);
        }
    }

    private RadioButton[] CircleRadios => [CenterRadius, TwoPoint, ThreePoint];

    private RadioButton[] ArcRadios => [ArcThreePoint, CenterStartEnd];

    private RadioButton[] OffsetRadios => [OffsetDistance, OffsetThrough];

    /// <summary>AutomationId 앞부분(주 창 "S4", 작업 도면 창 "S14.Work").</summary>
    public string IdPrefix
    {
        set
        {
            AutomationProperties.SetAutomationId(Panel, value + ".DrawMode");
            AutomationProperties.SetAutomationId(OffsetDistance, value + ".DrawMode.Offset.Distance");
            AutomationProperties.SetAutomationId(OffsetThrough, value + ".DrawMode.Offset.ThroughPoint");
            AutomationProperties.SetAutomationId(MirrorPanel, value + ".Mirror.Question");
            AutomationProperties.SetAutomationId(MirrorKeep, value + ".Mirror.Keep");
            AutomationProperties.SetAutomationId(MirrorErase, value + ".Mirror.Erase");
            foreach (var radio in CircleRadios)
            {
                AutomationProperties.SetAutomationId(radio, value + ".DrawMode.Circle." + radio.Name);
            }

            AutomationProperties.SetAutomationId(ArcThreePoint, value + ".DrawMode.Arc.ThreePoint");
            AutomationProperties.SetAutomationId(CenterStartEnd, value + ".DrawMode.Arc.CenterStartEnd");
        }
    }

    /// <summary>패널에 포커스가 있을 때의 키: ←→ 이동 = 선택 변경, O(원)·A(호) = 다음 방식, Esc = 명령 취소.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || DataContext is not DrawingViewModel vm)
        {
            return;
        }

        if (vm.Edit.IsMirrorErase)
        {
            if (Controls.DrawingCanvas.YesNoOfKey(e) is { } erase)
            {
                Answer(erase);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                vm.Edit.Cancel();
                Picked?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
            }

            return;
        }

        var radios = vm.Edit.IsOffsetTool ? OffsetRadios : vm.Edit.IsArcTool ? ArcRadios : CircleRadios;
        var index = Array.FindIndex(radios, r => r.IsFocused);
        if (e.Key is Key.Left or Key.Right && index >= 0)
        {
            var next = radios[(index + (e.Key == Key.Right ? 1 : radios.Length - 1)) % radios.Length];
            next.IsChecked = true;
            next.Focus();
            e.Handled = true;
        }
        else if (vm.Edit.IsOffsetTool && (e.PhysicalKey == PhysicalKey.F || e.Key == Key.F))
        {
            vm.Edit.CycleOffsetMode();
            e.Handled = true;
        }
        else if (vm.Edit.IsCircleTool && (e.PhysicalKey == PhysicalKey.O || e.Key == Key.O))
        {
            vm.Edit.CycleCircleMode();
            e.Handled = true;
        }
        else if (vm.Edit.IsArcTool && (e.PhysicalKey == PhysicalKey.A || e.Key == Key.A))
        {
            vm.Edit.CycleArcMode();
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
