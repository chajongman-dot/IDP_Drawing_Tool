using System.Text.RegularExpressions;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;
using Xunit;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>앱에 넣은 HTML 사용 설명서(F-59, AC-500~AC-503).</summary>
public sealed class ManualTests
{
    private static string Html => File.ReadAllText(ManualLocation.Default.File);

    [AvaloniaFact]
    [Trait("AC", "AC-500")]
    public async Task AC500_S11_help_menu_command_opens_bundled_manual_in_both_languages()
    {
        foreach (var language in new[] { "ko", "en" })
        {
            using var h = Harness.Create(language: language);

            await h.Vm.ShowManualCommand.ExecuteAsync(null);

            Assert.Equal([Path.Combine(AppContext.BaseDirectory, "Manual", "manual.html")], h.Manual.Opened);
            Assert.Empty(h.Dialogs.Messages);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-500")]
    public async Task AC500_S11_help_dialog_model_offers_manual()
    {
        using var h = Harness.Create();

        await h.Vm.ShowHelpCommand.ExecuteAsync(null);
        var help = h.Dialogs.HelpShown[^1];
        Assert.True(help.HasManual);
        help.OpenManual!();
        Harness.Pump();

        Assert.Single(h.Manual.Opened);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-500")]
    public async Task AC500_S11_help_dialog_manual_button_opens_manual()
    {
        using var h = Harness.Create();
        await h.Vm.ShowHelpCommand.ExecuteAsync(null);
        var dialog = new HelpDialog(h.Dialogs.HelpShown[^1], openLogFolder: null);
        dialog.Show();
        Harness.Pump();

        var button = Assert.Single(dialog.GetLogicalDescendants().OfType<Button>(), b => AutomationProperties.GetAutomationId(b) == "S11.Manual");
        Assert.True(button.IsVisible);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Harness.Pump();

        Assert.Single(h.Manual.Opened);
        dialog.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-500")]
    public void AC500_S4_help_menu_item_is_bound_to_show_manual_command()
    {
        using var h = Harness.Create();

        var item = Assert.Single(
            h.Window.GetLogicalDescendants().OfType<MenuItem>(),
            m => AutomationProperties.GetAutomationId(m) == "S4.Menu.Help.Manual");

        Assert.Same(h.Vm.ShowManualCommand, item.Command);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-501")]
    public async Task AC501_S11_missing_manual_shows_notice_instead_of_opening()
    {
        using var h = Harness.Create(configure: x => x.ManualFile = new ManualLocation(Path.Combine(x.Root, "none", "manual.html")));

        await h.Vm.ShowManualCommand.ExecuteAsync(null);

        Assert.Empty(h.Manual.Opened);
        var message = Assert.Single(h.Dialogs.Messages);
        Assert.Equal("S11.ManualError", message.AutomationId);
        Assert.Equal(Strings.Get("error.manualMissing"), Assert.Single(message.Lines));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-501")]
    public async Task AC501_S11_browser_start_failure_shows_notice()
    {
        using var h = Harness.Create();
        h.Manual.Failure = new System.ComponentModel.Win32Exception("no handler");

        await h.Vm.ShowManualCommand.ExecuteAsync(null);

        Assert.Equal(Strings.Get("error.manualOpen"), Assert.Single(Assert.Single(h.Dialogs.Messages).Lines));
    }

    [Fact]
    [Trait("AC", "AC-502")]
    public void AC502_S11_manual_is_in_output_folder_with_images_and_works_offline()
    {
        var html = Html;
        var folder = Path.GetDirectoryName(ManualLocation.Default.File)!;

        var images = Regex.Matches(html, "<img[^>]*\\ssrc=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToList();
        Assert.NotEmpty(images);
        Assert.All(images, src => Assert.True(File.Exists(Path.Combine(folder, src)), src));

        // 인터넷이 필요한 참조(외부 주소·스크립트·외부 스타일)가 없다.
        Assert.DoesNotMatch("(?i)(https?:)?//[a-z0-9.-]+\\.[a-z]{2,}|<script|<link|@import", html);

        // 목차의 링크는 모두 문서 안의 절을 가리킨다.
        var anchors = Regex.Matches(html, "href=\"#([^\"]+)\"").Select(m => m.Groups[1].Value).ToList();
        Assert.NotEmpty(anchors);
        Assert.All(anchors, id => Assert.Contains($"id=\"{id}\"", html, StringComparison.Ordinal));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-503")]
    public void AC503_S11_manual_shortcut_table_matches_app_shortcuts()
    {
        using var h = Harness.Create(language: "ko");

        var rows = Regex.Matches(Html, "<tr data-shortcut=\"(\\d+)\"><td>[^<]*</td><td data-col=\"action\">([^<]*)</td><td data-col=\"keys\">([^<]*)</td>")
            .Select(m => (System.Net.WebUtility.HtmlDecode(m.Groups[2].Value), System.Net.WebUtility.HtmlDecode(m.Groups[3].Value)))
            .ToList();

        Assert.Equal(new HelpViewModel().Shortcuts.Select(s => (s.Action, s.Keys)).ToList(), rows);
    }
}
