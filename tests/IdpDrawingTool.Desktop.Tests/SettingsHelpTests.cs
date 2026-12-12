using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

public class SettingsHelpTests
{
    private static SettingsViewModel NewModel(AppSettings? s = null, Func<Task>? clear = null) =>
        new(s ?? new AppSettings(), ["맑은 고딕", "Arial"], clear ?? (() => Task.CompletedTask));

    [AvaloniaFact]
    [Trait("AC", "AC-46")]
    public void S8_AC46_FontChoices_BundledFirstThenInstalled_NoPathInput()
    {
        var m = NewModel();
        Assert.Equal(AppSettings.DefaultFontName, m.FontChoices[0].Value);
        Assert.Equal(Strings.Get("font.bundled"), m.FontChoices[0].Label);
        Assert.Equal(["맑은 고딕", "Arial"], m.FontChoices.Skip(1).Select(f => f.Value));
        var dialog = new SettingsDialog(m, _ => Task.FromResult("cancel"));
        dialog.Show();
        Harness.Pump();
        m.AddMappingCommand.Execute(null);
        Harness.Pump();
        var targets = dialog.GetLogicalDescendants().OfType<ComboBox>().Where(c => Avalonia.Automation.AutomationProperties.GetAutomationId(c) == "S8.FontMap.Target").ToList();
        Assert.Single(targets); // 대체 글꼴은 드롭다운으로만 고른다(파일 경로 입력·찾아보기 없음).
        Assert.DoesNotContain(dialog.GetLogicalDescendants().OfType<Button>(), b => Equals(b.Content, Strings.Get("btn.browse")));
        dialog.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-46")]
    public void S8_AC46_FontMappingValidation_EmptyPathDuplicateTarget()
    {
        var m = NewModel();
        m.AddMappingCommand.Execute(null);
        Assert.False(m.Validate());
        Assert.Equal(Strings.Get("s8.fontErrEmpty"), m.Mappings[0].Error);
        m.Mappings[0].Source = @"C:\fonts\sample_kr.shx";
        Assert.False(m.Validate());
        Assert.Equal(Strings.Get("s8.fontErrPath"), m.Mappings[0].Error);
        m.Mappings[0].Source = "sample_kr.shx";
        m.AddMappingCommand.Execute(null);
        m.Mappings[1].Source = "SAMPLE_KR";
        Assert.False(m.Validate());
        Assert.Equal(Strings.Get("s8.fontErrDup"), m.Mappings[1].Error);
        m.Mappings[1].Source = "sample_txt.shx";
        m.Mappings[1].Target = "맑은 고딕";
        Assert.True(m.Validate());
        var built = m.Build(new AppSettings());
        Assert.Equal(2, built.FontMappings.Count);
        Assert.Equal("맑은 고딕", built.FontMappings[1].ReplacementFamily);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-73")]
    public void S8_AC73_DefaultTolerance_UsesSameValidationAsCompare()
    {
        var m = NewModel();
        m.Tolerance = "1000.5";
        Assert.False(m.Validate());
        Assert.Equal(Strings.Get("s5.toleranceError"), m.ToleranceError);
        m.Tolerance = "0.25";
        Assert.True(m.Validate());
        m.GeometryOnly = true;
        m.SnapEnabled = false;
        var built = m.Build(new AppSettings());
        Assert.Equal(0.25, built.Compare.Tolerance);
        Assert.True(built.Compare.GeometryOnly);
        Assert.False(built.Snap.Enabled);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-47")]
    public async Task S8_AC47_SettingsOk_WritesFileAndAppliesBackground_CancelDiscards()
    {
        using var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("설정.dwg", Sample.Doc(Sample.TwelveKinds())));
        var before = h.Vm.Settings;

        h.Dialogs.OnSettings = m =>
        {
            m.IsWhite = true;
            return false; // 취소
        };
        await h.Vm.ShowSettingsCommand.ExecuteAsync(null);
        Assert.Equal(before.Background, h.Vm.Settings.Background);
        Assert.Equal(before.Background, h.Vm.Drawing!.Background);

        h.Dialogs.OnSettings = m =>
        {
            m.IsWhite = true;
            m.Tolerance = "0.5";
            return true;
        };
        await h.Vm.ShowSettingsCommand.ExecuteAsync(null);
        Assert.Equal(Background.White, h.Vm.Settings.Background);
        Assert.Equal(Background.White, h.Vm.Drawing.Background);
        Assert.Equal(0.5, h.Vm.Settings.Compare.Tolerance);
        Assert.True(File.Exists(h.Paths.SettingsFile));
        Assert.Contains("0.5", await File.ReadAllTextAsync(h.Paths.SettingsFile), StringComparison.Ordinal);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-47")]
    public async Task S8_AC47_SettingsOk_WithInvalidInput_IsNotAccepted_SettingsUnchanged()
    {
        using var h = Harness.Create();
        h.Dialogs.OnSettings = m =>
        {
            m.Tolerance = "0";
            return true;
        };
        var before = h.Vm.Settings;
        await h.Vm.ShowSettingsCommand.ExecuteAsync(null);
        Assert.Equal(before, h.Vm.Settings);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-42")]
    public async Task S8_AC42_ClearRecent_FromSettings_AppliesImmediately_EvenIfSettingsCancelled()
    {
        using var h = Harness.Create();
        var path = h.OpenFake("최근.dwg", Sample.Doc(Sample.TwelveKinds()));
        await h.Vm.OpenPathAsync(path);
        Assert.NotEmpty(h.Vm.RecentFiles);
        h.Dialogs.OnSettings = m =>
        {
            m.ClearRecentAction().GetAwaiter().GetResult();
            return false;
        };
        await h.Vm.ShowSettingsCommand.ExecuteAsync(null);
        Assert.Empty(h.Vm.RecentFiles);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-46")]
    public async Task S8_AC46_PrefillFont_AddsRowWithOriginalName()
    {
        using var h = Harness.Create();
        h.Dialogs.OnSettings = m =>
        {
            Assert.Equal("sample_kr.shx", m.Mappings[^1].Source);
            Assert.Equal(0, m.SelectedCategory);
            return false;
        };
        await h.Vm.OpenSettingsAsync("sample_kr.shx");
        Assert.Single(h.Dialogs.SettingsShown);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-14")]
    public async Task S11_AC14_Help_Tabs_LineTypeNotice_Shortcuts_AboutHasVersionAndThirdPartyPlaceholder()
    {
        using var h = Harness.Create();
        await h.Vm.ShowHelpCommand.ExecuteAsync(null);
        await h.Vm.ShowShortcutsCommand.ExecuteAsync(null);
        await h.Vm.ShowAboutCommand.ExecuteAsync(null);
        Assert.Equal([0, 1, 2], h.Dialogs.HelpShown.Select(x => x.SelectedTab));
        var help = h.Dialogs.HelpShown[0];
        Assert.Equal(Strings.Get("s11.lineTypeNotice"), help.LineTypeNotice);
        Assert.Contains("실선", help.LineTypeNotice, StringComparison.Ordinal);
        Assert.Equal(Strings.Get("help.displayLimits"), help.DisplayLimits);
        Assert.NotEmpty(help.Version);
        Assert.Equal(Strings.Format("s11.appVersion", ("version", help.Version)), help.VersionText);
        Assert.NotEmpty(help.ThirdPartyBody);
        Assert.True(help.Shortcuts.Count >= 25);
        Assert.Contains(help.Shortcuts, s => s.Keys.Contains("F8", StringComparison.Ordinal));
        Assert.Contains(help.Shortcuts, s => s.Keys.Contains("Ctrl+S", StringComparison.Ordinal));
        Assert.All(help.Shortcuts, s => Assert.False(string.IsNullOrWhiteSpace(s.Action)));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-14")]
    public void S11_AC14_HelpDialog_ShowsThreeTabs_AndOpensRequestedTab()
    {
        var dialog = new HelpDialog(new HelpViewModel(1), null);
        dialog.Show();
        Harness.Pump();
        var tabs = dialog.GetLogicalDescendants().OfType<TabItem>().ToList();
        Assert.Equal(3, tabs.Count);
        Assert.Equal(1, dialog.GetLogicalDescendants().OfType<TabControl>().Single().SelectedIndex);
        dialog.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-78")]
    [Trait("AC", "AC-107")]
    public void S7_AC78_SaveVersionDialog_RendersOnlyWritableItems_AndVariantButtons()
    {
        var overwrite = new SaveVersionDialog(new SaveVersionViewModel(DwgVersion.AC1015, "구형.dwg", true, true, SaveVersionPolicy.WritableVersions, DwgVersion.AC1032));
        overwrite.Show();
        Harness.Pump();
        var radios = overwrite.GetLogicalDescendants().OfType<RadioButton>().ToList();
        Assert.Equal(4, radios.Count);
        var ids = radios.Select(r => Avalonia.Automation.AutomationProperties.GetAutomationId(r)).ToList();
        Assert.Equal(["S7.SaveVersion.Item.AC1032", "S7.SaveVersion.Item.AC1027", "S7.SaveVersion.Item.AC1024", "S7.SaveVersion.Item.AC1021"], ids);
        Assert.True(radios[0].IsChecked);
        Assert.True(overwrite.GetLogicalDescendants().OfType<Button>().Single(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "S7.SaveVersion.SaveAs").IsVisible);
        overwrite.Close();

        var saveAs = new SaveVersionDialog(new SaveVersionViewModel(DwgVersion.AC1018, "구형.dwg", false, false, SaveVersionPolicy.WritableVersions, DwgVersion.AC1032));
        saveAs.Show();
        Harness.Pump();
        Assert.False(saveAs.GetLogicalDescendants().OfType<Button>().Single(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "S7.SaveVersion.SaveAs").IsVisible);
        saveAs.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-97")]
    public void S10_AC97_TextEditDialog_EmptyDisablesOk_ShowsError_RawModeShowsWarning()
    {
        var model = Sample.TwelveKinds();
        var raw = new TextEditDialog(new TextEditViewModel(model.Find(Sample.H(8))!));
        raw.Show();
        Harness.Pump();
        Assert.True(raw.GetLogicalDescendants().OfType<TextBlock>().Single(t => Avalonia.Automation.AutomationProperties.GetAutomationId(t) == "S10.FormattedWarning").IsVisible);
        raw.Close();

        var vm = new TextEditViewModel(model.Find(Sample.H(7))!);
        var dialog = new TextEditDialog(vm);
        dialog.Show();
        Harness.Pump();
        var ok = dialog.GetLogicalDescendants().OfType<Button>().Single(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "S10.Ok");
        Assert.True(ok.IsEnabled);
        vm.Text = string.Empty;
        Harness.Pump();
        Assert.False(ok.IsEnabled);
        dialog.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-48")]
    public void S5_AC48_MemoryBudget_BoundaryEqualKeeps_OneByteOverCloses()
    {
        var budget = new MemoryBudget(() => 1000, multiplier: 2, limitBytes: 1100);
        Assert.Equal(1100, budget.EstimateBytes(20, 30));
        Assert.True(budget.IsWithinBudget(20, 30)); // 경계값 같음은 유지
        Assert.False(budget.IsWithinBudget(20, 31));
        Assert.True(budget.IsWithinBudget(0, 0));
        Assert.Equal(25, MemoryBudget.DefaultMultiplier);
        Assert.Equal(1_610_612_736, MemoryBudget.DefaultLimitBytes);
    }
}
