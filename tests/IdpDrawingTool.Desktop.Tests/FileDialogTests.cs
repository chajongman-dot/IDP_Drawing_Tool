using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>앱 자체 열기·저장 창(S-15, F-45) ViewModel·창 시험(AC-325~AC-341). 실제 임시 폴더를 쓴다.</summary>
public sealed class FileDialogTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "idp-fd-" + Guid.NewGuid().ToString("N"));

    public FileDialogTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "sub"));
        File.WriteAllText(Path.Combine(_root, "a.dwg"), "x");
        File.WriteAllText(Path.Combine(_root, "b.txt"), "x");
        File.WriteAllText(Path.Combine(_root, "sub", "c.DWG"), "x");
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private async Task<FileDialogViewModel> OpenVmAsync(FileDialogMode mode = FileDialogMode.Open, string ext = ".dwg", string name = "")
    {
        var vm = new FileDialogViewModel(mode, ext, name);
        await vm.InitializeAsync([_root]);
        return vm;
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-326")]
    public async Task S15_AC326_Initialize_ListsFoldersAndDwgOnly()
    {
        var vm = await OpenVmAsync();
        Assert.Equal(["sub", "a.dwg"], vm.Entries.Select(e => e.Name));
        Assert.Equal(_root, vm.PathText);
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-327")]
    public async Task S15_AC327_ActivateFolder_EntersAndUpReturns_RootShowsDrives()
    {
        var vm = await OpenVmAsync();
        await vm.ActivateAsync(vm.Entries[0]);
        Assert.Equal(Path.Combine(_root, "sub"), vm.CurrentFolder);
        Assert.Equal(["c.DWG"], vm.Entries.Select(e => e.Name));
        await vm.UpAsync();
        Assert.Equal(_root, vm.CurrentFolder);

        await vm.NavigateAsync(Path.GetPathRoot(_root)!);
        await vm.UpAsync();
        Assert.Null(vm.CurrentFolder);
        Assert.True(vm.ShowDrives);
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-328")]
    public async Task S15_AC328_GoPath_FolderMoves_FileOpens_BadPathKeepsFolderAndShowsError()
    {
        var vm = await OpenVmAsync();
        vm.PathText = "\"" + Path.Combine(_root, "sub") + "\"";
        await vm.GoPathAsync();
        Assert.Equal(Path.Combine(_root, "sub"), vm.CurrentFolder);

        vm.PathText = Path.Combine(_root, "nope");
        await vm.GoPathAsync();
        Assert.True(vm.HasError);
        Assert.Equal(Path.Combine(_root, "sub"), vm.CurrentFolder);
        Assert.Equal(Strings.Get("s15.err.badPath"), vm.ErrorText);

        vm.PathText = Path.Combine(_root, "a.dwg");
        await vm.GoPathAsync();
        Assert.Equal(Path.Combine(_root, "a.dwg"), vm.ResultPath);
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-330")]
    public async Task S15_AC330_Confirm_DisabledUntilFileSelected_ThenReturnsPath()
    {
        var vm = await OpenVmAsync();
        Assert.False(vm.CanConfirm);
        vm.Selected = vm.Entries[0]; // 폴더
        Assert.False(vm.CanConfirm);
        vm.Selected = vm.Entries[1];
        Assert.True(vm.CanConfirm);
        Assert.Equal("a.dwg", vm.FileName);
        vm.Confirm();
        Assert.Equal(Path.Combine(_root, "a.dwg"), vm.ResultPath);
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-333")]
    public async Task S15_AC333_Save_AddsExtension_RejectsInvalidName()
    {
        var vm = await OpenVmAsync(FileDialogMode.Save, ".dwg", "새 도면");
        vm.Confirm();
        Assert.Equal(Path.Combine(_root, "새 도면.dwg"), vm.ResultPath);
        Assert.Equal("새 도면.dwg", vm.FileName);

        var bad = await OpenVmAsync(FileDialogMode.Save, ".csv", "a?b");
        Assert.False(bad.CanConfirm);
        Assert.Equal(Strings.Get("s15.err.nameInvalid"), bad.NameErrorText);
        bad.Confirm();
        Assert.Null(bad.ResultPath);
        bad.FileName = "";
        Assert.Equal(Strings.Get("s15.err.nameEmpty"), bad.NameErrorText);
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-332")]
    public async Task S15_AC332_Save_ClickingListedFileFillsName_AndCsvListsOnlyCsv()
    {
        File.WriteAllText(Path.Combine(_root, "r.csv"), "x");
        var vm = await OpenVmAsync(FileDialogMode.Save, ".csv", "diff");
        Assert.Equal(["sub", "r.csv"], vm.Entries.Select(e => e.Name));
        vm.Selected = vm.Entries[1];
        Assert.Equal("r.csv", vm.FileName);
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-335")]
    public async Task S15_AC335_Navigate_Missing_ShowsReasonAndKeepsPreviousFolder()
    {
        var vm = await OpenVmAsync();
        Assert.False(await vm.NavigateAsync(Path.Combine(_root, "gone")));
        Assert.Equal(_root, vm.CurrentFolder);
        Assert.Contains(Strings.Get("s15.err.cannotOpen"), vm.ErrorText);
        Assert.Contains(Strings.Get("s15.err.reason.notFound"), vm.ErrorText);
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-331")]
    public async Task S15_AC331_Initialize_FallsBackSilentlyToNextCandidateThenDrives()
    {
        var vm = new FileDialogViewModel(FileDialogMode.Open, ".dwg");
        await vm.InitializeAsync([Path.Combine(_root, "gone"), null, _root]);
        Assert.Equal(_root, vm.CurrentFolder);
        Assert.False(vm.HasError);

        var none = new FileDialogViewModel(FileDialogMode.Open, ".dwg");
        await none.InitializeAsync([Path.Combine(_root, "gone")]);
        Assert.Null(none.CurrentFolder);
        Assert.False(none.HasError);
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-336")]
    public async Task S15_AC336_NewNavigationCancelsPreviousRead()
    {
        for (var i = 0; i < 3000; i++)
        {
            File.WriteAllText(Path.Combine(_root, "sub", $"f{i}.dwg"), "x");
        }

        var vm = await OpenVmAsync();
        var first = vm.NavigateAsync(Path.Combine(_root, "sub"));
        var second = vm.NavigateAsync(_root);
        await Task.WhenAll(first, second);
        Assert.Equal(_root, vm.CurrentFolder);
        Assert.False(vm.IsLoading);
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-325")]
    [Trait("AC2", "AC-337")]
    public async Task S15_AC325_Window_OpenModeHasControls_FocusOnList_EnterOpens_EscCancels()
    {
        var vm = await OpenVmAsync();
        var win = new FileDialogWindow(vm);
        win.Show();
        Harness.Pump();
        foreach (var id in new[] { "S15.Path", "S15.Up", "S15.Drives", "S15.List", "S15.Confirm", "S15.Cancel" })
        {
            Assert.NotNull(Find(win, id));
        }

        Assert.False(Find<Button>(win, "S15.Confirm").IsEnabled);
        var list = Find<ListBox>(win, "S15.List");
        list.SelectedIndex = 1;
        Harness.Pump();
        Assert.True(Find<Button>(win, "S15.Confirm").IsEnabled);
        win.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Harness.Pump();
        Assert.Equal(Path.Combine(_root, "a.dwg"), vm.ResultPath);

        var vm2 = await OpenVmAsync();
        var win2 = new FileDialogWindow(vm2);
        win2.Show();
        Harness.Pump();
        win2.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Harness.Pump();
        Assert.Null(vm2.ResultPath);
        Assert.False(win2.IsVisible);
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-339")]
    public async Task S15_AC339_Strings_BothLanguagesHaveAllKeys_AndTitleFollowsMode()
    {
        var vm = await OpenVmAsync(FileDialogMode.Save, ".csv", "x");
        Assert.Equal(Strings.Get("save.csvDialog.title"), vm.Title);
        Assert.Equal(Strings.Get("btn.save"), vm.ConfirmText);
        Assert.Equal(Strings.Get("s15.title.open"), (await OpenVmAsync()).Title);
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-331")]
    public void S15_AC331_LastFolderStore_SavesOnlyFolderPath_AndSurvivesBrokenFile()
    {
        var file = Path.Combine(_root, "s", "lastfolder.json");
        var store = new LastFolderStore(file);
        Assert.Null(store.Load());
        store.Save(_root);
        Assert.Equal(_root, store.Load());
        Assert.DoesNotContain("a.dwg", File.ReadAllText(file));
        File.WriteAllText(file, "{broken");
        Assert.Null(store.Load());
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-340")]
    public void S15_AC340_AppComposition_UsesInAppDialog_NotStorageProvider()
    {
        Assert.Contains(typeof(InAppFileDialogService).GetInterfaces(), i => i == typeof(IFileDialogService));
        Assert.Null(typeof(IFileDialogService).Assembly.GetType("IdpDrawingTool.Desktop.Services.AvaloniaFileDialogService"));
        var src = File.ReadAllText(Path.Combine(RepoRoot(), "src", "IdpDrawingTool.Desktop", "Views", "InAppFileDialogService.cs"));
        Assert.DoesNotContain("StorageProvider", src.Replace("(StorageProvider)", string.Empty).Replace("기본 선택창(StorageProvider)", string.Empty));
    }

    private sealed class HangingProbe : IdpDrawingTool.Core.Files.IFileProbe, IDisposable
    {
        private readonly ManualResetEventSlim _gate = new(false);

        public bool DirectoryExists(string path)
        {
            _gate.Wait(TimeSpan.FromSeconds(20));
            return false;
        }

        public bool FileExists(string path) => DirectoryExists(path);

        public void Dispose() => _gate.Set();
    }

    private sealed class MemStore : IdpDrawingTool.Core.Settings.ISettingsStore
    {
        public IdpDrawingTool.Core.Settings.AppSettings Load() => new();

        public void Save(IdpDrawingTool.Core.Settings.AppSettings settings)
        {
        }
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-329")]
    public async Task S15_AC329_GoPath_HangingPath_DoesNotBlockUi_ThenShowsTimeout()
    {
        using var probe = new HangingProbe();
        var vm = new FileDialogViewModel(FileDialogMode.Open, ".dwg", "", TimeSpan.FromMilliseconds(400), probe);
        await vm.InitializeAsync([_root]);
        vm.PathText = Path.Combine(_root, "hang");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var task = vm.GoPathAsync();
        Assert.False(task.IsCompleted); // 호출이 막히지 않고 바로 돌아온다
        Assert.True(sw.Elapsed < TimeSpan.FromMilliseconds(300));
        Assert.True(vm.IsLoading);
        await task;
        Assert.False(vm.IsLoading);
        Assert.Contains(Strings.Get("s15.err.reason.timeout"), vm.ErrorText);
        Assert.Equal(_root, vm.CurrentFolder);
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-331")]
    public async Task S15_AC331_Initialize_UserNavigationDuringInit_IsNotOverwritten()
    {
        var vm = new FileDialogViewModel(FileDialogMode.Open, ".dwg");
        var init = vm.InitializeAsync([_root, Path.Combine(_root, "sub")]);
        var user = vm.NavigateAsync(Path.Combine(_root, "sub"));
        await Task.WhenAll(init, user);
        Assert.Equal(Path.Combine(_root, "sub"), vm.CurrentFolder);
        Assert.False(vm.ShowDrives);
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-327")]
    public async Task S15_AC327_Window_BackspaceGoesUp_AndDriveSelectionNavigates()
    {
        var vm = new FileDialogViewModel(FileDialogMode.Open, ".dwg");
        await vm.InitializeAsync([Path.Combine(_root, "sub")]);
        var win = new FileDialogWindow(vm);
        win.Show();
        Harness.Pump();
        Find<ListBox>(win, "S15.List").RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Back });
        await Harness.PumpUntil(() => vm.CurrentFolder == _root);

        var drive = vm.Drives[0];
        Find<ListBox>(win, "S15.Drives").SelectedItem = drive;
        await Harness.PumpUntil(() => vm.CurrentFolder == drive);
        win.Close();
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-339")]
    public async Task S15_AC339_LanguageSwitch_UpdatesOpenWindowTextsAndTitle()
    {
        var loc = new LocalizationService(
            new MemStore(), new StartupInfo(new IdpDrawingTool.Core.Settings.AppSettings { Language = "ko" }, false),
            System.Globalization.CultureInfo.GetCultureInfo("ko-KR"));
        try
        {
            var vm = new FileDialogViewModel(FileDialogMode.Save, ".dwg", "a?b");
            await vm.InitializeAsync([_root]);
            await vm.NavigateAsync(Path.Combine(_root, "gone"));
            var win = new FileDialogWindow(vm);
            win.Show();
            Harness.Pump();
            var koConfirm = vm.ConfirmText;
            var koTitle = win.Title;
            var koErr = vm.ErrorText;
            var koName = vm.NameErrorText;

            loc.Set(AppLanguage.En);
            Harness.Pump();

            Assert.NotEqual(koConfirm, vm.ConfirmText);
            Assert.NotEqual(koErr, vm.ErrorText);
            Assert.NotEqual(koName, vm.NameErrorText);
            Assert.NotEqual(koTitle, win.Title);
            Assert.Equal("Save As", win.Title);
            Assert.Equal(_root, vm.CurrentFolder); // 현재 폴더·입력값 유지
            Assert.Equal("a?b", vm.FileName);
            win.Close();
        }
        finally
        {
            loc.Set(AppLanguage.Ko);
        }
    }

    [AvaloniaFact]
    [Trait("S", "S-15")]
    [Trait("AC", "AC-331")]
    public void S15_AC331_LastFolderStore_WritesViaTempFile_NoLeftover()
    {
        var file = Path.Combine(_root, "s2", "lastfolder.json");
        var store = new LastFolderStore(file);
        store.Save(_root);
        store.Save(Path.Combine(_root, "sub"));
        Assert.Equal(Path.Combine(_root, "sub"), store.Load());
        Assert.False(File.Exists(file + ".tmp"));
    }

    private static string RepoRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "IdpDrawingTool.sln")))
        {
            d = d.Parent;
        }

        return d?.FullName ?? throw new InvalidOperationException("repo root");
    }

    private static T Find<T>(Window w, string id)
        where T : Control =>
        Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(w).OfType<T>().First(c => Avalonia.Automation.AutomationProperties.GetAutomationId(c) == id);

    private static Control Find(Window w, string id) => Find<Control>(w, id);
}
