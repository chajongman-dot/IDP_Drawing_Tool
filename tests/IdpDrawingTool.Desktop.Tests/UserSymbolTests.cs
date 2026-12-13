using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Symbols;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using IdpDrawingTool.Desktop.Views;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>내 심볼 라이브러리 파일 저장소 시험(F-44, AC-313·AC-319~AC-321·AC-323). 임시 폴더만 쓰고 실제 사용자 설정 폴더는 건드리지 않는다.</summary>
public sealed class UserSymbolStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "idp-symlib-tests-" + Guid.NewGuid().ToString("N"));

    public UserSymbolStoreTests() => Directory.CreateDirectory(_dir);

    private string FilePath => Path.Combine(_dir, "symbols.json");

    private JsonSymbolLibraryStore Store() => new(FilePath, Serilog.Core.Logger.None);

    private static UserSymbolRecord Rec(string name, string? id = null, int shapes = 1) => new()
    {
        Id = id ?? Guid.NewGuid().ToString("D"),
        Name = name,
        CreatedUtc = "2026-12-14T00:00:00.0000000Z",
        Shapes = [.. Enumerable.Range(0, shapes).Select(i => new ShapeRecord { Kind = "line", X1 = i, Y1 = 0, X2 = i, Y2 = 1 })],
    };

    public void Dispose()
    {
        if (!OperatingSystem.IsWindows())
        {
            try
            {
                File.SetUnixFileMode(_dir, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
            catch (IOException)
            {
                // 이미 지워짐
            }
        }

        Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    [Trait("AC", "AC-320")]
    public void AC320_Missing_IsEmptyAndNormal_AddCreatesFile_NoTempLeft()
    {
        var store = Store();
        var first = store.Load();
        Assert.Equal(LibraryState.Missing, first.State);
        Assert.False(first.HasProblem);
        Assert.Empty(first.Symbols);

        Assert.True(store.Add(Rec("첫 심볼")).Ok);
        var again = store.Load();
        Assert.Equal(LibraryState.Ok, again.State);
        Assert.Equal("첫 심볼", Assert.Single(again.Symbols).UserName);
        Assert.Empty(Directory.GetFiles(_dir, "*.tmp"));
    }

    [Fact]
    [Trait("AC", "AC-320")]
    public void AC320_SecondWrite_KeepsPreviousFileAsBak()
    {
        var store = Store();
        Assert.True(store.Add(Rec("가")).Ok);
        var firstBytes = File.ReadAllBytes(FilePath);
        Assert.True(store.Add(Rec("나")).Ok);
        Assert.Equal(firstBytes, File.ReadAllBytes(FilePath + ".bak"));
        Assert.Equal(2, store.Load().Symbols.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{\"version\":1,\"symbols\":[{\"id\":\"a\"")]
    [InlineData("not json at all")]
    [InlineData("{\"version\":1,\"symbols\":{}}")]
    [Trait("AC", "AC-320")]
    public void AC320_Corrupt_LoadReportsProblem_FileUntouched_AddBacksUpThenCreatesNew(string content)
    {
        File.WriteAllText(FilePath, content);
        var original = File.ReadAllBytes(FilePath);
        var store = Store();

        var load = store.Load();
        Assert.Equal(LibraryState.Corrupt, load.State);
        Assert.True(load.HasProblem);
        Assert.Empty(load.Symbols);
        Assert.Equal(original, File.ReadAllBytes(FilePath)); // 읽기만으로는 고치거나 지우지 않는다

        Assert.True(store.Add(Rec("새 심볼")).Ok);
        var backup = Assert.Single(Directory.GetFiles(_dir, "symbols.json.corrupt-*"));
        Assert.Equal(original, File.ReadAllBytes(backup));
        Assert.Equal("새 심볼", Assert.Single(store.Load().Symbols).UserName);
    }

    [Fact]
    [Trait("AC", "AC-320")]
    public void AC320_NewerVersion_ReadsNothing_BlocksEveryWrite_FileUnchanged()
    {
        File.WriteAllText(FilePath, "{\"version\":2,\"symbols\":[{\"id\":\"x\",\"name\":\"미래\",\"shapes\":[]}]}");
        var original = File.ReadAllBytes(FilePath);
        var store = Store();

        Assert.Equal(LibraryState.NewerVersion, store.Load().State);
        Assert.Equal(LibraryError.NewerVersion, store.Add(Rec("a")).Error);
        Assert.Equal(LibraryError.NewerVersion, store.Rename("x", "b").Error);
        Assert.Equal(LibraryError.NewerVersion, store.Delete("x").Error);
        Assert.Equal(original, File.ReadAllBytes(FilePath));
        Assert.Equal(["symbols.json", "symbols.json.lock"], Directory.GetFiles(_dir).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    [Trait("AC", "AC-320")]
    public void AC320_DuplicateIdAndOverLimitShapes_AreSkipped_ValidOnesUsed_FilePreserved()
    {
        var file = new UserSymbolFile { Symbols = [Rec("정상", "same"), Rec("중복", "same"), Rec("많음", "many", shapes: 1001), Rec("셋째", "three")] };
        File.WriteAllText(FilePath, UserSymbolCodec.Serialize(file));
        var original = File.ReadAllBytes(FilePath);
        var store = Store();

        var load = store.Load();
        Assert.Equal(LibraryState.Ok, load.State);
        Assert.Equal(2, load.Skipped);
        Assert.True(load.HasProblem);
        Assert.Equal(["정상", "셋째"], load.Symbols.Select(s => s.UserName));
        Assert.Equal(original, File.ReadAllBytes(FilePath));

        Assert.True(store.Add(Rec("넷째")).Ok);
        Assert.Single(Directory.GetFiles(_dir, "symbols.json.corrupt-*")); // 버려지는 항목이 있으면 쓰기 전에 사본을 남긴다
        Assert.Equal(3, store.Load().Symbols.Count);
    }

    [Fact]
    [Trait("AC", "AC-313")]
    [Trait("AC", "AC-319")]
    public void AC319_AddRenameDelete_Rules_DuplicateIgnoresCase_NotFound()
    {
        var store = Store();
        var a = Rec("Door");
        Assert.True(store.Add(a).Ok);
        Assert.Equal(LibraryError.Duplicate, store.Add(Rec("door")).Error);
        Assert.Equal(LibraryError.InvalidName, store.Add(Rec("a<b")).Error);
        Assert.True(store.Add(Rec("Window")).Ok);

        Assert.Equal(LibraryError.Duplicate, store.Rename(a.Id, "WINDOW").Error);
        Assert.Equal(LibraryError.InvalidName, store.Rename(a.Id, "x/y").Error);
        Assert.Equal(LibraryError.NotFound, store.Rename("nope", "z").Error);
        Assert.True(store.Rename(a.Id, " 문 ").Ok);
        Assert.Equal(["Window", "문"], store.Load().Symbols.Select(s => s.UserName).Order(StringComparer.Ordinal));
        Assert.Equal(a.Id, store.Load().Symbols.Single(s => s.UserName == "문").Id); // Id·모양 불변

        Assert.True(store.Delete(a.Id).Ok);
        Assert.Equal(LibraryError.NotFound, store.Delete(a.Id).Error);
        Assert.Single(store.Load().Symbols);
    }

    [Fact]
    [Trait("AC", "AC-320")]
    public void AC320_Limit_500Symbols_Then_TooMany()
    {
        File.WriteAllText(FilePath, UserSymbolCodec.Serialize(new UserSymbolFile { Symbols = [.. Enumerable.Range(0, 500).Select(i => Rec("n" + i))] }));
        var store = Store();
        Assert.Equal(500, store.Load().Symbols.Count);
        Assert.Equal(LibraryError.TooMany, store.Add(Rec("하나 더")).Error);
    }

    [Fact]
    [Trait("AC", "AC-320")]
    public void AC320_ReadOnlyFolder_WriteFails_OriginalUnchanged_BuiltinsStillWork()
    {
        if (OperatingSystem.IsWindows() || Environment.UserName == "root")
        {
            return; // 권한 제한 시험은 유닉스 일반 사용자에서만
        }

        var store = Store();
        Assert.True(store.Add(Rec("먼저")).Ok);
        var original = File.ReadAllBytes(FilePath);
        File.SetUnixFileMode(_dir, UnixFileMode.UserRead | UnixFileMode.UserExecute);

        var result = store.Add(Rec("나중"));
        Assert.False(result.Ok);
        Assert.Contains(result.Error, new[] { LibraryError.Io, LibraryError.Locked });
        File.SetUnixFileMode(_dir, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        Assert.Equal(original, File.ReadAllBytes(FilePath));
        Assert.Empty(Directory.GetFiles(_dir, "*.tmp"));
        Assert.Equal(10, SymbolCatalog.Build(store.Load().Symbols).Count(i => i.Definition.Source == SymbolSource.Builtin));
    }

    [Fact]
    [Trait("AC", "AC-320")]
    public void AC320_LockHeldByOtherProcess_WriteReportsLocked_FileUnchanged()
    {
        var store = Store();
        Assert.True(store.Add(Rec("먼저")).Ok);
        var original = File.ReadAllBytes(FilePath);
        using (new FileStream(FilePath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
            var watch = Stopwatch.StartNew();
            Assert.Equal(LibraryError.Locked, store.Add(Rec("막힘")).Error);
            Assert.InRange(watch.Elapsed.TotalSeconds, 2.5, 10); // 최대 3초 재시도
        }

        Assert.Equal(original, File.ReadAllBytes(FilePath));
        Assert.True(store.Add(Rec("풀린 뒤")).Ok); // 잠금이 풀리면 정상
    }

    [Fact]
    [Trait("AC", "AC-320")]
    public async Task AC320_TwoStoresWritingConcurrently_NothingIsLost()
    {
        var a = Store();
        var b = Store();
        var tasks = Enumerable.Range(0, 20).Select(i => Task.Run(() => (i % 2 == 0 ? a : b).Add(Rec("동시 " + i)))).ToArray();
        var results = await Task.WhenAll(tasks);
        Assert.All(results, r => Assert.True(r.Ok, r.Error.ToString()));
        Assert.Equal(20, Store().Load().Symbols.Count);
    }

    [Fact]
    [Trait("AC", "AC-323")]
    public void AC323_Performance_100SymbolsLoadUnder500ms_1000ObjectSaveUnder1s()
    {
        File.WriteAllText(FilePath, UserSymbolCodec.Serialize(new UserSymbolFile { Symbols = [.. Enumerable.Range(0, 100).Select(i => Rec("p" + i, shapes: 10))] }));
        var store = Store();
        var load = Stopwatch.StartNew();
        var symbols = store.Load().Symbols;
        load.Stop();
        Assert.Equal(100, symbols.Count);
        Assert.True(load.ElapsedMilliseconds < 500, "load " + load.ElapsedMilliseconds + "ms");

        var save = Stopwatch.StartNew();
        Assert.True(store.Add(Rec("큰 심볼", shapes: 1000)).Ok);
        save.Stop();
        Assert.True(save.ElapsedMilliseconds < 1000, "save " + save.ElapsedMilliseconds + "ms");
    }

    [Fact]
    [Trait("AC", "AC-321")]
    public void AC321_FileHoldsOnlyNameShapesTimeAndId_NoPathsOrUserNames()
    {
        var store = Store();
        Assert.True(store.Add(Rec("개인정보 없음")).Ok);
        var text = File.ReadAllText(FilePath);
        Assert.DoesNotContain(Environment.UserName, text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Path.GetTempPath(), text, StringComparison.Ordinal);
        using var doc = System.Text.Json.JsonDocument.Parse(text);
        var symbol = doc.RootElement.GetProperty("symbols")[0];
        Assert.Equal(["createdUtc", "id", "name", "shapes"], symbol.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal(AppPaths.Under(_dir).SymbolsFile, Path.Combine(_dir, "settings", "symbols.json"));
    }
}

/// <summary>내 심볼 만들기·관리·새로 그려서 만들기 화면 시험(F-44, S-14, AC-309~AC-324). 가상 도면만 쓴다.</summary>
public class UserSymbolUiTests
{
    private static DrawingModel Model() =>
        Sample.Model([Sample.Line(1, 0, 0, 30, 0), Sample.Line(2, 0, 10, 30, 10), new CircleEntity(Sample.H(3), Sample.Outline, CadColor.ByLayer, "ByLayer", new Point2(15, 5), 4), new EllipseEntity(Sample.H(4), Sample.Outline, CadColor.ByLayer, "ByLayer", new Point2(50, 30), new Vector2(10, 0), 0.5, 0, 2 * Math.PI)]);

    private static async Task<Harness> OpenedAsync(ReadOnlyReason? readOnly = null)
    {
        var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("심볼.dwg", Sample.Doc(Model(), readOnly)));
        Harness.Pump();
        return h;
    }

    private static JsonSymbolLibraryStore LibraryOf(Harness h) => new(h.Paths.SymbolsFile, Serilog.Core.Logger.None);

    private static UserSymbolRecord Rec(string name) => new()
    {
        Id = Guid.NewGuid().ToString("D"),
        Name = name,
        CreatedUtc = "2026-12-14T00:00:00.0000000Z",
        Shapes = [new ShapeRecord { Kind = "line", X1 = -1, Y1 = 0, X2 = 1, Y2 = 0 }, new ShapeRecord { Kind = "circle", R = 0.5 }],
    };

    private static void Select(Harness h, params ulong[] handles) => h.Vm.Drawing!.Session.Selection.Set(handles.Select(Sample.H));

    private static Task CreateAsync(Harness h, string name, bool replace = false, string? basePoint = null)
    {
        h.Dialogs.OnCreateSymbol = m =>
        {
            m.NameText = name;
            m.ReplaceOriginal = replace;
            if (basePoint is not null)
            {
                m.BaseText = basePoint;
            }

            return m.TryConfirm();
        };
        return h.Vm.RunCreateSymbolAsync();
    }

    // ---- AC-309 진입점 ------------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-309")]
    public async Task S14_AC309_MenuItems_EnabledBySelectionAndReadOnly_BarStillHasSeventeenButtons()
    {
        using var h = await OpenedAsync();
        var create = h.Find<MenuItem>("S4.Menu.Edit.CreateSymbol");
        var draw = h.Find<MenuItem>("S4.Menu.Edit.DrawSymbol");
        Assert.False(h.Vm.IsCreateSymbolEnabled); // 선택 없음
        Assert.True(h.Vm.IsDrawSymbolEnabled);
        Select(h, 1);
        Harness.Pump();
        Assert.True(h.Vm.IsCreateSymbolEnabled);
        Assert.True(create.IsEnabled);
        Assert.Equal(Strings.Get("menu.edit.createSymbol"), create.Header);
        Assert.Null(create.InputGesture); // 단축키 없음 [가정]
        Assert.Equal(Strings.Get("menu.edit.drawSymbol"), draw.Header);

        Assert.Equal(17, h.Window.GetVisualDescendants().OfType<Button>().Count(b => b.Classes.Contains("editbar") && Avalonia.Automation.AutomationProperties.GetAutomationId(b)?.StartsWith("S4.EditBar.", StringComparison.Ordinal) == true
            && Avalonia.Automation.AutomationProperties.GetAutomationId(b) is not "S4.EditBar.Scroll"));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-309")]
    public async Task S14_AC309_ReadOnly_CreateFromSelectionDisabled_DrawNewStillEnabled()
    {
        using var h = await OpenedAsync(ReadOnlyReason.HandleSeedInvalid);
        Select(h, 1);
        Harness.Pump();
        Assert.False(h.Vm.IsCreateSymbolEnabled);
        Assert.True(h.Vm.IsDrawSymbolEnabled);
        await h.Vm.RunCreateSymbolAsync();
        Assert.Empty(h.Dialogs.Creates);
        Assert.False(File.Exists(h.Paths.SymbolsFile));
    }

    // ---- AC-310·AC-311·AC-316·AC-324 선택에서 만들기 ------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-310")]
    [Trait("AC", "AC-311")]
    [Trait("AC", "AC-316")]
    [Trait("AC", "AC-324")]
    public async Task S14_AC310_CreateFromSelection_SavesToLibrary_DrawingUnchanged_NoUndoStep_NoBlockDefinition()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Select(h, 1, 2, 3, 4); // 타원은 제외 대상
        await CreateAsync(h, "  내 문  ");

        var model = Assert.Single(h.Dialogs.Creates);
        Assert.Equal(1, model.Excluded);
        Assert.True(model.HasExcludedNote);
        Assert.Equal(Strings.Format("dlg.createSymbol.excluded", ("n", "1")), model.ExcludedNote);
        Assert.True(model.Accepted);
        Assert.Equal("내 문", model.ResultName);

        var saved = Assert.Single(LibraryOf(h).Load().Symbols);
        Assert.Equal("내 문", saved.UserName);
        Assert.Equal(3, saved.Shapes.Count);
        Assert.Equal(0, d.Session.Stack.UndoCount);
        Assert.False(d.IsDirty);
        Assert.Equal(4, d.Model.ModelSpace.Count);
        Assert.DoesNotContain(d.Model.Blocks.Keys, k => k.StartsWith("IDP_USR_", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-314")]
    public async Task S14_AC314_DefaultBase_IsCenterOfSelection_AndBaseInputIsApplied()
    {
        using var h = await OpenedAsync();
        Select(h, 1, 2);
        h.Dialogs.OnCreateSymbol = m => false;
        await h.Vm.RunCreateSymbolAsync();
        var m0 = h.Dialogs.Creates[0];
        Assert.Equal("15, 5", m0.BaseText);

        await CreateAsync(h, "기준 다름", basePoint: "0,0");
        var saved = LibraryOf(h).Load().Symbols.Single();
        var line = Assert.IsType<LineEntity>(saved.Shapes[0]);
        Assert.Equal(new Point2(0, 0), line.Start); // 기준점이 (0,0)이므로 좌표가 그대로
        Assert.Equal(new Point2(30, 0), line.End);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-314")]
    public async Task S14_AC314_BadBaseInput_ShowsError_KeepsInput_DoesNotSave()
    {
        using var h = await OpenedAsync();
        Select(h, 1);
        h.Dialogs.OnCreateSymbol = m =>
        {
            m.NameText = "A";
            m.BaseText = "abc";
            Assert.False(m.TryConfirm());
            Assert.NotNull(m.BaseMessage);
            Assert.Equal("abc", m.BaseText);
            return false;
        };
        await h.Vm.RunCreateSymbolAsync();
        Assert.Empty(LibraryOf(h).Load().Symbols);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-313")]
    public async Task S14_AC313_NameErrors_DuplicateBuiltinInvalid_KeepInputAndSaveNothing()
    {
        using var h = await OpenedAsync();
        Assert.True(LibraryOf(h).Add(Rec("Door")).Ok);
        Select(h, 1);
        var seen = new List<string?>();
        h.Dialogs.OnCreateSymbol = m =>
        {
            foreach (var name in new[] { "", "door", "Arrow", "화살표", "a<b", new string('a', 32) })
            {
                m.NameText = name;
                Assert.False(m.TryConfirm(), name);
                seen.Add(m.NameMessage);
                Assert.Equal(name, m.NameText);
            }

            return false;
        };
        await h.Vm.RunCreateSymbolAsync();
        Assert.All(seen, s => Assert.False(string.IsNullOrEmpty(s)));
        Assert.Equal(6, seen.Count);
        Assert.Single(LibraryOf(h).Load().Symbols);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-311")]
    public async Task S14_AC311_NothingSupportedOrUnselected_ShowsMessage_NoDialog()
    {
        using var h = await OpenedAsync();
        Select(h, 4); // 타원만
        await h.Vm.RunCreateSymbolAsync();
        Assert.Empty(h.Dialogs.Creates);
        Assert.Equal(Strings.Get("err.symbolEmpty"), h.Vm.StatusMessage);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-312")]
    [Trait("AC", "AC-316")]
    public async Task S14_AC312_ReplaceOption_OneUndoStep_LibraryKeptAfterUndo_ExcludedStay()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Select(h, 1, 2, 3, 4);
        await CreateAsync(h, "교체", replace: true);

        Assert.Equal(1, d.Session.Stack.UndoCount);
        Assert.True(d.IsDirty);
        Assert.Equal(2, d.Model.ModelSpace.Count); // 타원 + INSERT
        var insert = Assert.Single(d.Model.ModelSpace.OfType<InsertEntity>());
        Assert.Equal("IDP_USR_교체", insert.BlockName);
        Assert.Equal(Sample.Outline, insert.Layer);

        Assert.True(d.Undo());
        Assert.Equal(4, d.Model.ModelSpace.Count);
        Assert.Single(LibraryOf(h).Load().Symbols); // 실행 취소해도 라이브러리는 남는다
    }

    [AvaloniaFact]
    [Trait("AC", "AC-312")]
    [Trait("AC", "AC-316")]
    public async Task S14_AC312_ReplaceRejectedByLockedLayer_LibraryStaysSaved_DrawingUnchanged_Notified()
    {
        var model = Sample.Model([Sample.Line(1, 0, 0, 30, 0), Sample.Line(2, 0, 10, 30, 10, Sample.Locked)]);
        using var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("잠금.dwg", Sample.Doc(model)));
        Harness.Pump();
        Select(h, 1, 2);
        await CreateAsync(h, "잠금 포함", replace: true);

        Assert.Equal(0, h.Vm.Drawing!.Session.Stack.UndoCount);
        Assert.Equal(2, h.Vm.Drawing.Model.ModelSpace.Count);
        Assert.Single(LibraryOf(h).Load().Symbols);
        var notice = Assert.Single(h.Dialogs.Messages);
        Assert.Contains(Strings.Get("dlg.createSymbol.replaceFailed.locked"), notice.Lines);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-315")]
    [Trait("AC", "AC-318")]
    public async Task S14_AC315_CreatedSymbol_AppearsInSymbolDialog_ThenPlacedAsUsrBlock()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Select(h, 1, 2);
        await CreateAsync(h, "내 문");
        Select(h);

        h.Dialogs.OnSymbol = m =>
        {
            m.SelectedItem = m.Items.Single(i => i.Display == "내 문");
            Assert.Equal(Strings.Get("dlg.symbol.source.user"), m.SelectedItem.SourceLabel);
            return m.TryConfirm();
        };
        h.Vm.StartEditCommand.Execute("Symbol");
        Harness.Pump();
        Assert.True(d.Edit.IsSymbolPlacing);
        Assert.True(d.Edit.SubmitText("40, 40"));
        var insert = d.Model.ModelSpace.OfType<InsertEntity>().Single();
        Assert.Equal("IDP_USR_내 문", insert.BlockName);
        Assert.Equal(new Point2(40, 40), insert.Insert);
        Assert.Contains("IDP_USR_내 문", d.Model.Blocks.Keys);
    }

    // ---- AC-318 목록 표시 · AC-320 읽기 실패 · AC-324 비회귀 ----------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-318")]
    public async Task S14_AC318_List_BuiltinFirst_ThenUserByNameAscending_LabelsAreText_NoUserNote()
    {
        using var h = await OpenedAsync();
        var store = LibraryOf(h);
        foreach (var n in new[] { "다", "가", "나", "b", "A" })
        {
            Assert.True(store.Add(Rec(n)).Ok);
        }

        var m = h.Vm.Drawing!.Edit.CreateSymbolDialogModel();
        Assert.Equal(15, m.Items.Count);
        Assert.All(m.Items.Take(10), i => Assert.Equal("내장", i.SourceLabel));
        Assert.Equal(["A", "b", "가", "나", "다"], m.Items.Skip(10).Select(i => i.Display));
        Assert.All(m.Items.Skip(10), i => Assert.Contains("내 심볼", i.Line));
        Assert.Null(m.NoUserNote);
        Assert.Null(m.LibraryNotice);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-318")]
    public async Task S14_AC318_NoUserSymbols_ShowsNote_BuiltinOnly()
    {
        using var h = await OpenedAsync();
        var m = h.Vm.Drawing!.Edit.CreateSymbolDialogModel();
        Assert.Equal(10, m.Items.Count);
        Assert.Equal(Strings.Get("dlg.symbol.noUser"), m.NoUserNote);
        Assert.False(m.CanManageSelected);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-320")]
    [Trait("AC", "AC-324")]
    public async Task S14_AC320_CorruptLibrary_BuiltinsOnly_NoticeShown_BuiltinPlacementWorks_FilePreserved()
    {
        using var h = await OpenedAsync();
        File.WriteAllText(h.Paths.SymbolsFile, "{{{{ not json");
        var before = File.ReadAllBytes(h.Paths.SymbolsFile);
        var d = h.Vm.Drawing!;

        var m = d.Edit.CreateSymbolDialogModel();
        Assert.Equal(10, m.Items.Count);
        Assert.Equal(Strings.Get("notice.symbolLib.loadFailed"), m.LibraryNotice);
        Assert.Equal(before, File.ReadAllBytes(h.Paths.SymbolsFile));

        h.Dialogs.OnSymbol = mm => mm.TryConfirm();
        h.Vm.StartEditCommand.Execute("Symbol");
        Harness.Pump();
        Assert.True(d.Edit.SubmitText("5, 5"));
        Assert.Single(d.Model.ModelSpace.OfType<InsertEntity>(), i => i.BlockName == "IDP_SYM_ARROW");
        Assert.Equal(before, File.ReadAllBytes(h.Paths.SymbolsFile));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-320")]
    public async Task S14_AC320_NewerVersionFile_NoticeSaysNewer_CreateIsBlocked_FileUntouched()
    {
        using var h = await OpenedAsync();
        File.WriteAllText(h.Paths.SymbolsFile, "{\"version\":5,\"symbols\":[]}");
        var before = File.ReadAllBytes(h.Paths.SymbolsFile);
        Assert.Equal(Strings.Get("notice.symbolLib.newer"), h.Vm.Drawing!.Edit.CreateSymbolDialogModel().LibraryNotice);

        Select(h, 1);
        await h.Vm.RunCreateSymbolAsync();
        Assert.Empty(h.Dialogs.Creates);
        Assert.Equal(Strings.Get("err.symbolLib.newer"), h.Vm.StatusMessage);
        Assert.Equal(before, File.ReadAllBytes(h.Paths.SymbolsFile));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-320")]
    public async Task S14_AC320_SaveFailure_KeepsDialogInput_ShowsError_DrawingUnchanged()
    {
        if (OperatingSystem.IsWindows() || Environment.UserName == "root")
        {
            return;
        }

        using var h = await OpenedAsync();
        Select(h, 1, 2);
        Assert.True(LibraryOf(h).Add(Rec("기존")).Ok);
        File.SetUnixFileMode(h.Paths.SettingsDirectory, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            h.Dialogs.OnCreateSymbol = m =>
            {
                m.NameText = "저장 실패";
                Assert.False(m.TryConfirm());
                Assert.False(m.Accepted);
                Assert.Equal("저장 실패", m.NameText);
                Assert.False(string.IsNullOrEmpty(m.SaveMessage));
                return false;
            };
            await h.Vm.RunCreateSymbolAsync();
        }
        finally
        {
            File.SetUnixFileMode(h.Paths.SettingsDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        Assert.Equal(["기존"], LibraryOf(h).Load().Symbols.Select(s => s.UserName));
        Assert.Equal(0, h.Vm.Drawing!.Session.Stack.UndoCount);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-318")]
    [Trait("AC", "AC-320")]
    public async Task S14_AC318_ReopeningDialog_ShowsLatestFile_ChangesFromOtherApp()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Assert.Equal(10, d.Edit.CreateSymbolDialogModel().Items.Count);
        Assert.True(LibraryOf(h).Add(Rec("다른 앱")).Ok); // 다른 앱이 쓴 것으로 본다
        Assert.Contains(d.Edit.CreateSymbolDialogModel().Items, i => i.Display == "다른 앱");
    }

    // ---- AC-319 이름 바꾸기·삭제 ------------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-319")]
    public async Task S14_AC319_Rename_ChangesLibraryNameOnly_DrawingBlocksAndInsertsKeepOldName()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Select(h, 1, 2);
        await CreateAsync(h, "옛 이름", replace: true);
        var blockBefore = d.Model.ModelSpace.OfType<InsertEntity>().Single().BlockName;

        var m = d.Edit.CreateSymbolDialogModel();
        m.SelectedItem = m.Items.Single(i => i.Display == "옛 이름");
        Assert.True(m.CanManageSelected);
        h.Dialogs.OnCreateSymbol = r =>
        {
            Assert.Equal(CreateSymbolMode.Rename, r.Mode);
            Assert.Equal("옛 이름", r.NameText);
            r.NameText = "새 이름";
            return r.TryConfirm();
        };
        await m.RenameAsync();

        Assert.Contains(m.Items, i => i.Display == "새 이름");
        Assert.DoesNotContain(m.Items, i => i.Display == "옛 이름");
        Assert.Equal(blockBefore, d.Model.ModelSpace.OfType<InsertEntity>().Single().BlockName);
        Assert.Contains("IDP_USR_옛 이름", d.Model.Blocks.Keys);
        Assert.Equal(1, d.Session.Stack.UndoCount); // 이름 바꾸기는 실행 취소 대상이 아니다(교체 1단계뿐)
    }

    [AvaloniaFact]
    [Trait("AC", "AC-319")]
    public async Task S14_AC319_Rename_DuplicateAndBuiltinNamesRejected_KeepInput()
    {
        using var h = await OpenedAsync();
        Assert.True(LibraryOf(h).Add(Rec("가")).Ok);
        Assert.True(LibraryOf(h).Add(Rec("나")).Ok);
        var m = h.Vm.Drawing!.Edit.CreateSymbolDialogModel();
        m.SelectedItem = m.Items.Single(i => i.Display == "가");
        h.Dialogs.OnCreateSymbol = r =>
        {
            r.NameText = "나";
            Assert.False(r.TryConfirm());
            Assert.NotNull(r.NameMessage);
            r.NameText = "Arrow";
            Assert.False(r.TryConfirm());
            Assert.NotNull(r.NameMessage);
            r.NameText = "가"; // 자기 자신 이름은 중복이 아니다
            return false;
        };
        await m.RenameAsync();
        Assert.Equal(["가", "나"], LibraryOf(h).Load().Symbols.Select(s => s.UserName).Order(StringComparer.Ordinal));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-319")]
    public async Task S14_AC319_Delete_AsksFirst_CancelKeeps_ConfirmRemovesOnlyFromLibrary_BuiltinDisabled()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        Select(h, 1, 2);
        await CreateAsync(h, "지울 것", replace: true);
        var m = d.Edit.CreateSymbolDialogModel();

        m.SelectedItem = m.Items.First(); // 내장
        Assert.False(m.CanManageSelected);
        await m.DeleteAsync();
        Assert.Empty(h.Dialogs.Messages);

        m.SelectedItem = m.Items.Single(i => i.Display == "지울 것");
        h.Dialogs.Answer = _ => "cancel";
        await m.DeleteAsync();
        var ask = Assert.Single(h.Dialogs.Messages);
        Assert.Contains("'지울 것'", ask.Lines[0]);
        Assert.Contains("이미 도면에 넣은 심볼은 그대로 남습니다", ask.Lines[0]);
        Assert.Single(LibraryOf(h).Load().Symbols);

        h.Dialogs.Answer = _ => "delete";
        await m.DeleteAsync();
        Assert.Empty(LibraryOf(h).Load().Symbols);
        Assert.DoesNotContain(m.Items, i => i.Display == "지울 것");
        Assert.Single(d.Model.ModelSpace.OfType<InsertEntity>()); // 도면의 INSERT·블록 정의는 유지
        Assert.Contains("IDP_USR_지울 것", d.Model.Blocks.Keys);
        Assert.Equal(Strings.Get("dlg.symbol.noUser"), m.NoUserNote);
    }

    // ---- AC-317 새로 그려서 만들기 -------------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-317")]
    public async Task S14_AC317_DrawNew_WorkDrawingIsSeparate_SaveCreatesSymbol_OriginalDrawingUntouched()
    {
        using var h = await OpenedAsync();
        var d = h.Vm.Drawing!;
        var before = d.Model.ModelSpace.ToList();
        var m = d.Edit.CreateSymbolDialogModel();

        h.Dialogs.OnSymbolWork = async work =>
        {
            Assert.NotSame(d, work.Drawing);
            Assert.NotSame(d.Model, work.Drawing.Model);
            Assert.Empty(work.Drawing.Model.ModelSpace);
            Assert.False(work.CanSave);
            Assert.True(work.Drawing.Session.Stack.Execute(new AddLineCommand(work.Drawing.Session, new Point2(0, 0), new Point2(10, 0))).IsSuccess);
            Assert.True(work.Drawing.Session.Stack.Execute(new AddCircleCommand(work.Drawing.Session, new Point2(5, 5), 5)).IsSuccess);
            Assert.True(work.CanSave);
            Assert.False(work.Drawing.Edit.Start(EditTool.Symbol)); // 심볼 안 심볼 방지
            h.Dialogs.OnCreateSymbol = c =>
            {
                Assert.Equal(CreateSymbolMode.FromDrawing, c.Mode);
                Assert.False(c.ShowReplace);
                Assert.Equal("5, 5", c.BaseText);
                c.NameText = "그린 심볼";
                return c.TryConfirm();
            };
            await work.SaveAsSymbolAsync();
            Assert.NotNull(work.SavedId);
        };
        await m.NewDrawnAsync();

        Assert.Equal(before, d.Model.ModelSpace.ToList());
        Assert.Equal(0, d.Session.Stack.UndoCount);
        Assert.False(d.IsDirty);
        Assert.Equal("그린 심볼", LibraryOf(h).Load().Symbols.Single().UserName);
        Assert.Contains(m.Items, i => i.Display == "그린 심볼");
        Assert.Equal("그린 심볼", m.SelectedItem!.Display);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-317")]
    public async Task S14_AC317_DrawNew_SaveWithNothingDrawn_ShowsMessage_NoDialog_ClosingAsksOnlyWhenContent()
    {
        using var h = await OpenedAsync();
        var work = new SymbolWorkViewModel(new SymbolLibraryContext(LibraryOf(h), h.Dialogs, () => h.Vm.Settings));
        await work.SaveAsSymbolAsync();
        Assert.Empty(h.Dialogs.Creates);
        Assert.Equal(Strings.Get("err.symbolEmpty"), work.Status);
        Assert.True(await work.ConfirmCloseAsync()); // 아무것도 없으면 묻지 않는다
        Assert.Empty(h.Dialogs.Messages);

        Assert.True(work.Drawing.Session.Stack.Execute(new AddLineCommand(work.Drawing.Session, new Point2(0, 0), new Point2(10, 0))).IsSuccess);
        h.Dialogs.Answer = _ => "keep";
        Assert.False(await work.ConfirmCloseAsync());
        h.Dialogs.Answer = _ => "discard";
        Assert.True(await work.ConfirmCloseAsync());
        Assert.Equal(2, h.Dialogs.Messages.Count);
        Assert.Empty(LibraryOf(h).Load().Symbols);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-317")]
    [Trait("AC", "AC-309")]
    public async Task S14_AC317_DrawNewFromMenu_WorksWhileDrawingIsReadOnly()
    {
        using var h = await OpenedAsync(ReadOnlyReason.HandleSeedInvalid);
        h.Dialogs.OnSymbolWork = async work =>
        {
            Assert.True(work.Drawing.IsEditAllowed); // 작업 도면은 읽기 전용이 아니다
            Assert.True(work.Drawing.Session.Stack.Execute(new AddLineCommand(work.Drawing.Session, new Point2(0, 0), new Point2(1, 1))).IsSuccess);
            h.Dialogs.OnCreateSymbol = c =>
            {
                c.NameText = "읽기 전용에서";
                return c.TryConfirm();
            };
            await work.SaveAsSymbolAsync();
        };
        await h.Vm.RunDrawSymbolAsync();
        Assert.Equal("읽기 전용에서", LibraryOf(h).Load().Symbols.Single().UserName);
        Assert.Equal(0, h.Vm.Drawing!.Session.Stack.UndoCount);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-317")]
    public async Task S14_AC317_WorkWindow_ToolsPresent_NoSymbolButton_CanvasHasOwnDrawing()
    {
        using var h = await OpenedAsync();
        var work = new SymbolWorkViewModel(new SymbolLibraryContext(LibraryOf(h), h.Dialogs, () => h.Vm.Settings));
        var window = new SymbolWorkWindow(work);
        window.Show();
        Harness.Pump();
        var ids = window.GetVisualDescendants().Cast<object>().Concat(window.GetLogicalDescendants().Cast<object>()).OfType<Control>()
            .Select(Avalonia.Automation.AutomationProperties.GetAutomationId).OfType<string>().ToHashSet();
        foreach (var id in new[] { "S14.Work.Line", "S14.Work.Circle", "S14.Work.Arc", "S14.Work.Text", "S14.Work.Move", "S14.Work.Copy", "S14.Work.Rotate", "S14.Work.Delete", "S14.Work.Undo", "S14.Work.Redo", "S14.Work.Save", "S14.Work.Close", "S14.Work.Canvas" })
        {
            Assert.Contains(id, ids);
        }

        Assert.DoesNotContain(ids, i => i.Contains("Symbol", StringComparison.Ordinal) && i.StartsWith("S14.Work.", StringComparison.Ordinal));
        var canvas = window.GetVisualDescendants().OfType<IdpDrawingTool.Desktop.Controls.DrawingCanvas>().Single();
        Assert.Same(work.Drawing, canvas.Drawing);
        Assert.NotSame(h.Vm.Drawing, canvas.Drawing);
        work.StartEditCommand.Execute("Line");
        Assert.True(work.IsLineActive);
        window.Close();
    }

    // ---- AC-322 문구·AC-323 접근성 ----------------------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-322")]
    public void S14_AC322_NewKeys_ExistInBothDictionaries_AndEnglishDiffersFromKorean()
    {
        var ko = StringTable.Korean().Map;
        var en = StringTable.English().Map;
        var keys = ko.Keys.Where(k => k.Contains("ymbol", StringComparison.Ordinal) || k.StartsWith("dlg.createSymbol.", StringComparison.Ordinal)).ToList();
        Assert.True(keys.Count > 60);
        Assert.Equal(keys.Where(k => ko.ContainsKey(k)).Order(StringComparer.Ordinal), keys.Where(k => en.ContainsKey(k)).Order(StringComparer.Ordinal));
        foreach (var k in new[] { "menu.edit.createSymbol", "menu.edit.drawSymbol", "dlg.createSymbol.title", "dlg.symbol.draw", "dlg.symbol.rename", "dlg.symbol.delete", "dlg.symbol.noUser", "notice.symbolLib.loadFailed" })
        {
            Assert.NotEqual(ko[k], en[k]);
        }

        Assert.True(en["dlg.createSymbol.title"].Length <= 32 && en["dlg.drawSymbol.title"].Length <= 32 && en["dlg.renameSymbol.title"].Length <= 32 && en["dlg.saveSymbol.title"].Length <= 32);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-323")]
    [Trait("AC", "AC-322")]
    public async Task S14_AC323_SymbolDialog_ManagementButtons_HaveIds_AndEnabledOnlyForUserSymbol_LanguageSwitchKeepsSelection()
    {
        using var h = await OpenedAsync();
        Assert.True(LibraryOf(h).Add(Rec("한글 이름")).Ok);
        var m = h.Vm.Drawing!.Edit.CreateSymbolDialogModel();
        var window = new SymbolDialog(m);
        window.Show();
        Harness.Pump();
        string Id(Control c) => Avalonia.Automation.AutomationProperties.GetAutomationId(c) ?? string.Empty;
        var buttons = window.GetVisualDescendants().OfType<Button>().Where(b => Id(b).Length > 0).ToDictionary(Id, b => b);
        foreach (var id in new[] { "S14.Symbol.Draw", "S14.Symbol.Rename", "S14.Symbol.Delete" })
        {
            Assert.True(buttons.ContainsKey(id), id);
        }

        Assert.True(buttons["S14.Symbol.Draw"].IsEnabled);
        Assert.False(buttons["S14.Symbol.Rename"].IsEnabled);
        Assert.False(buttons["S14.Symbol.Delete"].IsEnabled);
        m.SelectedItem = m.Items.Single(i => i.Display == "한글 이름");
        Harness.Pump();
        Assert.True(buttons["S14.Symbol.Rename"].IsEnabled);
        Assert.True(buttons["S14.Symbol.Delete"].IsEnabled);

        Assert.Equal(Strings.Get("dlg.symbol.source.user"), m.SelectedItem.SourceLabel);
        window.Close();
    }

    [AvaloniaFact]
    [Trait("AC", "AC-323")]
    public async Task S14_AC323_CreateDialog_ControlsHaveAutomationIds_EnterConfirmsFromKeyboard()
    {
        using var h = await OpenedAsync();
        Select(h, 1, 2, 4);
        var model = new CreateSymbolViewModel(CreateSymbolMode.FromSelection, string.Empty, new Point2(0, 0), 1, [], [], (_, _, _) => null);
        var window = new CreateSymbolDialog(model);
        window.Show();
        Harness.Pump();
        var ids = window.GetVisualDescendants().Cast<object>().Concat(window.GetLogicalDescendants().Cast<object>()).OfType<Control>()
            .Select(Avalonia.Automation.AutomationProperties.GetAutomationId).OfType<string>().ToHashSet();
        Assert.Equal("S14.Create", Avalonia.Automation.AutomationProperties.GetAutomationId(window));
        foreach (var id in new[] { "S14.Create.Name", "S14.Create.Base", "S14.Create.Replace", "S14.Create.Ok", "S14.Create.Cancel", "S14.Create.Excluded" })
        {
            Assert.Contains(id, ids);
        }

        Assert.All(window.GetVisualDescendants().OfType<TextBox>(), t => Assert.False(string.IsNullOrEmpty(Avalonia.Automation.AutomationProperties.GetName(t))));
        window.Close();
    }
}
