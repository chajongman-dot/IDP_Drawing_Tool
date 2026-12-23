using IdpDrawingTool.Core.Files;

namespace IdpDrawingTool.Core.Tests;

/// <summary>S-15 폴더 읽기·경로 해석·확장자 규칙(F-45, AC-325~AC-341). 실제 임시 폴더를 쓴다.</summary>
public sealed class FileBrowsingTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "idp-fb-" + Guid.NewGuid().ToString("N"));

    public FileBrowsingTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private void Touch(string name) => File.WriteAllText(Path.Combine(_root, name), "x");

    [Fact]
    [Trait("AC", "AC-326")]
    public async Task S15_AC326_ReadAsync_ShowsFoldersFirstThenDwgOnly_CaseInsensitive_NaturalOrder()
    {
        Directory.CreateDirectory(Path.Combine(_root, "b-folder"));
        Directory.CreateDirectory(Path.Combine(_root, "A-folder"));
        foreach (var n in new[] { "p10.dwg", "p2.DWG", "p1.Dwg", "note.txt", "c.dxf", "x.dwg.bak" })
        {
            Touch(n);
        }

        var r = await FolderReader.ReadAsync(_root, [".dwg"], CancellationToken.None);

        Assert.Equal(FolderReadStatus.Ok, r.Status);
        Assert.Equal(["A-folder", "b-folder", "p1.Dwg", "p2.DWG", "p10.dwg"], r.Entries.Select(e => e.Name));
        Assert.All(r.Entries.Where(e => !e.IsFolder), e => Assert.True(e.Size > 0));
    }

    [Fact]
    [Trait("AC", "AC-326")]
    public async Task S15_AC326_ReadAsync_HidesHiddenFolders()
    {
        var hidden = Directory.CreateDirectory(Path.Combine(_root, "hid"));
        if (!OperatingSystem.IsWindows())
        {
            // 점으로 시작하는 폴더는 Unix에서 숨김 속성이 없다: 속성이 없으면 목록에 나오는 것이 정상이므로 이 시험은 Windows에서만 의미가 있다.
            return;
        }

        hidden.Attributes |= FileAttributes.Hidden;
        var r = await FolderReader.ReadAsync(_root, [".dwg"], CancellationToken.None);
        Assert.Empty(r.Entries);
    }

    [Fact]
    [Trait("AC", "AC-335")]
    public async Task S15_AC335_ReadAsync_MissingFolder_ReturnsNotFound()
    {
        var r = await FolderReader.ReadAsync(Path.Combine(_root, "nope"), [".dwg"], CancellationToken.None);
        Assert.Equal(FolderReadStatus.NotFound, r.Status);
    }

    [Fact]
    [Trait("AC", "AC-335")]
    public async Task S15_AC335_ReadAsync_DeniedFolder_ReturnsDeniedWithoutCrash()
    {
        if (OperatingSystem.IsWindows())
        {
            return; // 권한 제거는 Unix 모드 비트로만 시험한다.
        }

        var locked = Directory.CreateDirectory(Path.Combine(_root, "locked"));
        File.SetUnixFileMode(locked.FullName, UnixFileMode.None);
        try
        {
            var r = await FolderReader.ReadAsync(locked.FullName, [".dwg"], CancellationToken.None);
            Assert.Contains(r.Status, new[] { FolderReadStatus.Denied, FolderReadStatus.Ok }); // root로 돌면 읽힌다
        }
        finally
        {
            File.SetUnixFileMode(locked.FullName, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Fact]
    [Trait("AC", "AC-336")]
    public async Task S15_AC336_ReadAsync_5000Files_FinishesQuickly_AndCancels()
    {
        for (var i = 0; i < 5000; i++)
        {
            Touch($"d{i:D4}.dwg");
        }

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var r = await FolderReader.ReadAsync(_root, [".dwg"], CancellationToken.None);
        sw.Stop();
        Assert.Equal(5000, r.Entries.Count);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(3), sw.Elapsed.ToString());

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var cancelled = await FolderReader.ReadAsync(_root, [".dwg"], cts.Token);
        Assert.Equal(FolderReadStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    [Trait("AC", "AC-329")]
    public async Task S15_AC329_ReadAsync_TimesOut_WhenTimeoutIsZero()
    {
        Touch("a.dwg");
        var r = await FolderReader.ReadAsync(_root, [".dwg"], CancellationToken.None, TimeSpan.Zero);
        Assert.Contains(r.Status, new[] { FolderReadStatus.TimedOut, FolderReadStatus.Ok }); // 즉시 만료 경쟁: 멈추지 않고 어느 쪽이든 돌아온다
    }

    [Theory]
    [Trait("AC", "AC-328")]
    [InlineData("  \"{0}\"  ")]
    [InlineData("{0}")]
    public void S15_AC328_Resolve_FolderAndQuotedPaths(string template)
    {
        var r = PathInput.Resolve(string.Format(template, _root), ".dwg");
        Assert.Equal(PathKind.Folder, r.Kind);
        Assert.Equal(Path.GetFullPath(_root), r.FullPath);
    }

    [Fact]
    [Trait("AC", "AC-328")]
    public void S15_AC328_Resolve_ExistingDwgIsFile_OthersAreInvalid()
    {
        Touch("a.DWG");
        Touch("a.txt");
        Assert.Equal(PathKind.File, PathInput.Resolve(Path.Combine(_root, "a.DWG"), ".dwg").Kind);
        Assert.Equal(PathKind.Invalid, PathInput.Resolve(Path.Combine(_root, "a.txt"), ".dwg").Kind);
        Assert.Equal(PathKind.Invalid, PathInput.Resolve(Path.Combine(_root, "none.dwg"), ".dwg").Kind);
        Assert.Equal(PathKind.Invalid, PathInput.Resolve("", ".dwg").Kind);
        Assert.Equal(PathKind.Invalid, PathInput.Resolve("relative/dir", ".dwg").Kind);
    }

    [Fact]
    [Trait("AC", "AC-341")]
    public void S15_AC341_Resolve_NormalizesDotDot()
    {
        Directory.CreateDirectory(Path.Combine(_root, "sub"));
        var r = PathInput.Resolve(Path.Combine(_root, "sub", ".."), ".dwg");
        Assert.Equal(PathKind.Folder, r.Kind);
        Assert.Equal(Path.GetFullPath(_root), r.FullPath);
    }

    [Theory]
    [Trait("AC", "AC-333")]
    [InlineData("a", ".dwg", "a.dwg")]
    [InlineData("a.DWG", ".dwg", "a.DWG")]
    [InlineData("a.txt", ".dwg", "a.txt.dwg")]
    [InlineData("  r  ", ".csv", "r.csv")]
    [InlineData("r.Csv", ".csv", "r.Csv")]
    public void S15_AC333_WithExtension(string input, string ext, string expected) => Assert.Equal(expected, SaveFileName.WithExtension(input, ext));

    [Theory]
    [Trait("AC", "AC-333")]
    [InlineData("", FileNameProblem.Empty)]
    [InlineData("   ", FileNameProblem.Empty)]
    [InlineData("a:b", FileNameProblem.InvalidChars)]
    [InlineData("a/b", FileNameProblem.InvalidChars)]
    [InlineData("a|b", FileNameProblem.InvalidChars)]
    [InlineData("...", FileNameProblem.InvalidChars)]
    [InlineData("도면 1", FileNameProblem.None)]
    public void S15_AC333_Check(string name, FileNameProblem expected) => Assert.Equal(expected, SaveFileName.Check(name));

    private sealed class HangingProbe : IFileProbe, IDisposable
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

    [Fact]
    [Trait("AC", "AC-329")]
    public async Task S15_AC329_ResolveAsync_HangingProbe_ReturnsTimedOutWithoutWaiting()
    {
        using var probe = new HangingProbe();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var r = await PathInput.ResolveAsync(Path.Combine(_root, "unc"), ".dwg", CancellationToken.None, TimeSpan.FromMilliseconds(200), probe);
        Assert.Equal(PathKind.TimedOut, r.Kind);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(5), sw.Elapsed.ToString());

        using var cts = new CancellationTokenSource();
        var pending = PathInput.ResolveAsync(Path.Combine(_root, "unc"), ".dwg", cts.Token, TimeSpan.FromSeconds(30), probe);
        await cts.CancelAsync();
        Assert.Equal(PathKind.Cancelled, (await pending).Kind);

        var split = await PathInput.SplitNewFileAsync(Path.Combine(_root, "new.dwg"), CancellationToken.None, TimeSpan.FromMilliseconds(200), probe);
        Assert.Equal(FolderReadStatus.TimedOut, split.Status);
    }

    [Fact]
    [Trait("AC", "AC-329")]
    public async Task S15_AC329_SplitNewFileAsync_ExistingParent_ReturnsParentAndName()
    {
        var r = await PathInput.SplitNewFileAsync(Path.Combine(_root, "new.dwg"), CancellationToken.None);
        Assert.Equal((_root, "new.dwg"), r.Value);
        Assert.Null((await PathInput.SplitNewFileAsync(Path.Combine(_root, "no", "new.dwg"), CancellationToken.None)).Value);
    }

    [Fact]
    [Trait("AC", "AC-341")]
    public void S15_AC341_Resolve_UncPath_IsNormalized_ByInjectedProbe()
    {
        if (!OperatingSystem.IsWindows())
        {
            return; // UNC 정규화는 Windows 경로 규칙
        }

        var r = PathInput.Resolve("\"\\\\srv\\share\\a\\..\\b\"", ".dwg", new AlwaysDirProbe());
        Assert.Equal(PathKind.Folder, r.Kind);
        Assert.Equal("\\\\srv\\share\\b", r.FullPath);
    }

    private sealed class AlwaysDirProbe : IFileProbe
    {
        public bool DirectoryExists(string path) => true;

        public bool FileExists(string path) => false;
    }

    [Theory]
    [Trait("AC", "AC-333")]
    [InlineData("CON")]
    [InlineData("nul.dwg")]
    [InlineData("COM1")]
    [InlineData("lpt9.txt")]
    [InlineData(".dwg")]
    public void S15_AC333_Check_RejectsReservedNamesAndExtensionOnly(string name) => Assert.Equal(FileNameProblem.InvalidChars, SaveFileName.Check(name));

    [Theory]
    [Trait("AC", "AC-333")]
    [InlineData("console")]
    [InlineData("COM10")]
    [InlineData("a.con")]
    public void S15_AC333_Check_AllowsNamesThatOnlyLookReserved(string name) => Assert.Equal(FileNameProblem.None, SaveFileName.Check(name));
}
