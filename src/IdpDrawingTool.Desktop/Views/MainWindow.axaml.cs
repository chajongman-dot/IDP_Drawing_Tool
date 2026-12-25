using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _vm;
    private WindowBounds? _normalBounds;

    public MainWindow()
        : this(null!)
    {
    }

    public MainWindow(MainWindowViewModel vm)
    {
        _vm = vm;
        InitializeComponent();
        if (vm is null)
        {
            return;
        }

        DataContext = vm;
        RestorePlacement();
        ApplyPanelWidths();
        vm.ExitRequested += (_, _) => Close();
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(MainWindowViewModel.IsLayerPanelVisible) or nameof(MainWindowViewModel.IsPropertyPanelVisible))
            {
                ApplyPanelWidths();
            }
        };
        vm.MeasureCopyRequested += async (_, text) =>
        {
            if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
            {
                await clipboard.SetTextAsync(text);
            }
        };
        EditBar.AddHandler(Button.ClickEvent, OnEditBarClick);
        EditBar.AddHandler(KeyDownEvent, OnEditBarKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        EditBar.AddHandler(GotFocusEvent, (_, e) => (e.Source as Control)?.BringIntoView());
        EditBar.AddHandler(PointerPressedEvent, OnEditBarPointerPressed, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        RecentMenu.SubmenuOpened += (_, _) => RebuildRecentMenu();
        vm.LanguageChangedForView += OnLanguageChangedForView;
        Closed += (_, _) => vm.LanguageChangedForView -= OnLanguageChangedForView;
        ConfigureLanguageControl();
        PointInputKeys.Attach(PointInput, () => _vm.Drawing);
        DrawModePanel.Picked += (_, _) => MainCanvas.Focus();
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);
        ConfigureDraftingStatus();
        ShiftKeys.Attach(this, () => vm.Drawing);
        SizeChanged += (_, e) =>
        {
            vm.SetWindowWidth(e.NewSize.Width);
            TrackBounds();
        };
        PositionChanged += (_, _) => TrackBounds();
        Closing += OnClosing;
    }

    private bool _closeApproved;

    /// <summary>언어 컨트롤: Alt+L은 포커스만 옮기고(선택 불변), ←→는 칸 이동 = 선택 변경(4.0.2).</summary>
    private void ConfigureLanguageControl()
    {
        KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.L, KeyModifiers.Alt), Command = new CommunityToolkit.Mvvm.Input.RelayCommand(FocusLanguageControl) });
        LanguageControl.AddHandler(KeyDownEvent, OnLanguageKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
    }

    private void FocusLanguageControl() => (LanguageKo.IsChecked == true ? LanguageKo : LanguageEn).Focus();

    private void OnLanguageKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || e.Key is not (Key.Left or Key.Right))
        {
            return;
        }

        e.Handled = true;
        var target = e.Key == Key.Left ? LanguageKo : LanguageEn;
        target.IsChecked = true;
        target.Focus();
    }

    /// <summary>언어가 바뀐 직후: 코드로 만든 문구를 다시 만들고 캔버스에 직접 그린 문구(스냅 라벨)를 다시 그린다(지점 표 5·8).</summary>
    private void OnLanguageChangedForView(object? sender, EventArgs e)
    {
        RebuildRecentMenu();
        MainCanvas.InvalidateVisual();
        foreach (var canvas in this.GetVisualDescendants().OfType<Controls.CompareCanvas>())
        {
            canvas.InvalidateVisual();
        }
    }

    /// <summary>선택 단추: 진행 중인 편집·측정 명령을 취소한다(Esc와 같지만 선택은 지우지 않는다). 대기 상태에서는 아무 일도 없다.</summary>
    private void OnEditBarSelect(object? sender, RoutedEventArgs e)
    {
        if (_vm.Drawing is { } d)
        {
            d.EndHand(); // 선택 단추: 손 도구를 끄고 선택 모드로(AC-263 (b)).
            if (d.Edit.IsActive)
            {
                d.Edit.Cancel();
            }
            else if (d.Measure.IsActive)
            {
                d.Measure.Cancel();
            }
        }
    }

    /// <summary>
    /// 막대 방향키(AC-434): ←→는 같은 줄의 옆 단추, ↑↓는 가장 가까운 위·아래 줄(같은 칸 우선, 없으면 옆 칸).
    /// 비활성 단추는 건너뛴다. 묶음 경계를 넘는다. 단추 배치에서 계산하므로 단추가 늘어도 그대로 동작한다.
    /// </summary>
    private void OnEditBarKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || e.Key is not (Key.Up or Key.Down or Key.Left or Key.Right)
            || e.Source is not Button current)
        {
            return;
        }

        e.Handled = true;
        Point At(Visual v) => v.TranslatePoint(default, EditBar) ?? default;
        var from = At(current);
        var others = EditBar.GetVisualDescendants().OfType<Button>()
            .Where(b => b != current && b.Classes.Contains("editbar") && b.IsEffectivelyEnabled && b.IsEffectivelyVisible)
            .Select(b => (Button: b, Dx: At(b).X - from.X, Dy: At(b).Y - from.Y));
        var next = e.Key switch
        {
            Key.Left => others.Where(o => Math.Abs(o.Dy) < 1 && o.Dx < 0).OrderByDescending(o => o.Dx),
            Key.Right => others.Where(o => Math.Abs(o.Dy) < 1 && o.Dx > 0).OrderBy(o => o.Dx),
            Key.Up => others.Where(o => o.Dy < -1).OrderByDescending(o => o.Dy).ThenBy(o => Math.Abs(o.Dx)),
            _ => others.Where(o => o.Dy > 1).OrderBy(o => o.Dy).ThenBy(o => Math.Abs(o.Dx)),
        };
        next.Select(o => o.Button).FirstOrDefault()?.Focus(NavigationMethod.Directional);
    }

    private Control? _focusBeforeStatusPress;
    private bool _statusPointerDown;

    /// <summary>
    /// 상태 표시줄의 직교·스냅 조작 뒤에도 명령·입력 글자를 이어 쓰게, 마우스로 누른 경우에만 포커스를 돌려놓는다.
    /// 스냅 종류 목록의 Esc는 목록만 닫고 진행 중 명령은 둔다.
    /// </summary>
    private void ConfigureDraftingStatus()
    {
        DraftingStatus.AddHandler(PointerPressedEvent, (_, _) =>
        {
            _statusPointerDown = true;
            _focusBeforeStatusPress = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        DraftingStatus.AddHandler(Button.ClickEvent, (_, e) =>
        {
            if (_statusPointerDown && e.Source is Button b && b != SnapKindsButton)
            {
                RestoreStatusFocus();
            }
        });
        var flyout = (Flyout)SnapKindsButton.Flyout!;
        flyout.Closed += (_, _) =>
        {
            if (_statusPointerDown)
            {
                RestoreStatusFocus();
            }
        };
        ((Control)flyout.Content!).KeyBindings.Add(new KeyBinding
        {
            Gesture = new KeyGesture(Key.Escape),
            Command = new CommunityToolkit.Mvvm.Input.RelayCommand(flyout.Hide),
        });
    }

    private void RestoreStatusFocus()
    {
        var previous = _focusBeforeStatusPress;
        _statusPointerDown = false;
        _focusBeforeStatusPress = null;
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            var target = previous is TextBox { IsEffectivelyVisible: true } ? previous : (Control)MainCanvas;
            target.Focus();
        });
    }

    private bool _editBarPointerDown;
    private Control? _focusBeforeEditBarPress;

    private void OnEditBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _editBarPointerDown = true;
        _focusBeforeEditBarPress = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;
    }

    /// <summary>
    /// 막대 단추를 마우스로 누른 뒤에만 포커스를 돌려 점 입력·한 글자 단축키를 이어서 쓰게 한다.
    /// 누르기 전 포커스가 텍스트 입력이었으면 그 입력으로, 아니면 캔버스로. 키보드(Space/Enter) 실행이면 막대에 둔다(AC-119).
    /// </summary>
    private void OnEditBarClick(object? sender, RoutedEventArgs e)
    {
        if (!_editBarPointerDown)
        {
            return;
        }

        var previous = _focusBeforeEditBarPress;
        _editBarPointerDown = false;
        _focusBeforeEditBarPress = null;
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (previous is TextBox { IsEffectivelyVisible: true, IsEnabled: true })
            {
                previous.Focus();
            }
            else
            {
                MainCanvas.Focus();
            }
        });
    }

    /// <summary>창 닫기(✕·Alt+F4·끝내기): 미저장 변경이 있으면 저장 확인을 먼저 한다(AC-77). 확인이 끝날 때까지 닫기를 미룬다.</summary>
    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_closeApproved || !_vm.NeedsExitConfirm)
        {
            SaveLayout();
            return;
        }

        e.Cancel = true;
        _ = ConfirmThenCloseAsync();
    }

    private async Task ConfirmThenCloseAsync()
    {
        if (await _vm.ConfirmExitAsync())
        {
            _closeApproved = true;
            Close();
        }
    }

    /// <summary>시험용: 확인 없이 창을 닫는다.</summary>
    internal void ForceClose()
    {
        _closeApproved = true;
        Close();
    }

    /// <summary>시험용: 속성·레이어 패널이 차지하는 열 너비.</summary>
    internal double LayerColumnWidth => Body.ColumnDefinitions[0].ActualWidth > 0 ? Body.ColumnDefinitions[0].ActualWidth : Body.ColumnDefinitions[0].Width.Value;

    internal double PropertyColumnWidth => Body.ColumnDefinitions[5].Width.Value;

    private void RestorePlacement()
    {
        var screens = Screens.All
            .Select(s => new WorkArea(s.WorkingArea.X / s.Scaling, s.WorkingArea.Y / s.Scaling, s.WorkingArea.Width / s.Scaling, s.WorkingArea.Height / s.Scaling))
            .ToList();
        var settings = _vm.SanitizeForScreens(screens);
        var b = WindowPlacement.Resolve(settings.Window, screens);
        WindowStartupLocation = WindowStartupLocation.Manual;
        Width = b.Width;
        Height = b.Height;
        var scale = Screens.Primary?.Scaling ?? 1.0;
        Position = new PixelPoint((int)Math.Round(b.X * scale), (int)Math.Round(b.Y * scale));
        _normalBounds = b;
        if (settings.Window.IsMaximized)
        {
            WindowState = WindowState.Maximized;
        }
    }

    private void ApplyPanelWidths()
    {
        var w = _vm.Settings.Window;
        Body.ColumnDefinitions[0].Width = new GridLength(_vm.IsLayerPanelVisible ? w.LayerPanel.Width : 0);
        Body.ColumnDefinitions[1].Width = new GridLength(_vm.IsLayerPanelVisible ? 4 : 0);
        Body.ColumnDefinitions[4].Width = new GridLength(_vm.IsPropertyPanelVisible ? 4 : 0);
        Body.ColumnDefinitions[5].Width = new GridLength(_vm.IsPropertyPanelVisible ? w.PropertyPanel.Width : 0);
    }

    private void TrackBounds()
    {
        if (WindowState == WindowState.Normal && IsVisible)
        {
            var scale = RenderScaling;
            _normalBounds = new WindowBounds(Position.X / scale, Position.Y / scale, Bounds.Width, Bounds.Height);
        }
    }

    private void SaveLayout()
    {
        var layerWidth = _vm.IsLayerPanelVisible ? Body.ColumnDefinitions[0].ActualWidth : 0;
        var propWidth = _vm.IsPropertyPanelVisible ? Body.ColumnDefinitions[5].ActualWidth : 0;
        _vm.SaveWindowLayout(_normalBounds, WindowState == WindowState.Maximized, layerWidth, propWidth);
    }

    private void RebuildRecentMenu()
    {
        RecentMenu.Items.Clear();
        foreach (var item in _vm.RecentFiles)
        {
            RecentMenu.Items.Add(new MenuItem { Header = item.FileName, Command = _vm.OpenRecentCommand, CommandParameter = item });
        }

        if (_vm.RecentFiles.Count > 0)
        {
            RecentMenu.Items.Add(new Separator());
            RecentMenu.Items.Add(new MenuItem
            {
                Header = Services.Strings.Get("btn.clearRecent"),
                Command = _vm.ClearRecentCommand,
            });
        }
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        var files = e.DataTransfer.TryGetFiles()?.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
        if (files is { Count: > 0 })
        {
            e.Handled = true;
            await _vm.HandleDropAsync(files);
        }
    }

    private void OnNoticeAction(object? sender, RoutedEventArgs e) => (sender as Control)?.DataContext.As<NoticeViewModel>()?.Invoke();

    private void OnNoticeClose(object? sender, RoutedEventArgs e) => (sender as Control)?.DataContext.As<NoticeViewModel>()?.Close();

    private void OnPointInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (sender is not TextBox box)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            _ = _vm.SubmitInput(box.Text);
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            _vm.Drawing?.Escape();
            MainCanvas.Focus();
        }
    }

    private void OnCopyMeasure(object? sender, RoutedEventArgs e) => _vm.CopyMeasureCommand.Execute(null);

    private async void OnRecentDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (RecentList.SelectedItem is RecentItemViewModel item)
        {
            await _vm.OpenRecentCommand.ExecuteAsync(item);
        }
    }

    /// <summary>레이어 검색 입력칸에서 아래 방향키 = 목록 첫 행으로(AC-385).</summary>
    private void OnLayerSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Down && e.KeyModifiers == KeyModifiers.None && LayerList.ItemCount > 0)
        {
            e.Handled = true;
            var first = LayerList.ContainerFromIndex(0);
            if (first is not null)
            {
                first.Focus();
            }
            else
            {
                LayerList.Focus();
            }
        }
    }

    private async void OnRecentKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && RecentList.SelectedItem is RecentItemViewModel item)
        {
            e.Handled = true;
            await _vm.OpenRecentCommand.ExecuteAsync(item);
        }
    }
}

internal static class ObjectExtensions
{
    public static T? As<T>(this object? o)
        where T : class => o as T;
}
