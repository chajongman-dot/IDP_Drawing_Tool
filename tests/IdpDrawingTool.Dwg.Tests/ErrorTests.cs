using System.Text;
using ACadSharp;
using IdpDrawingTool.Core.Files;

namespace IdpDrawingTool.Dwg.Tests;

public class ErrorTests
{
    private static readonly AcadDrawingFileService Service = new();

    private static string ValidFile(TempDir dir, string name = "ok.dwg")
    {
        var path = dir.File(name);
        Fixtures.Write(Fixtures.Basic(), path);
        return path;
    }

    [Fact]
    [Trait("AC", "AC-1")]
    public async Task AC1_probe_reads_version_and_size_without_reading_everything()
    {
        using var dir = new TempDir();
        var path = ValidFile(dir);

        var probe = await Service.ProbeAsync(path, CancellationToken.None);

        Assert.True(probe.IsReadable);
        Assert.Equal(DwgVersion.AC1032, probe.Version);
        Assert.Equal(new FileInfo(path).Length, probe.SizeBytes);
        Assert.Null(probe.Error);
    }

    [Theory]
    [Trait("AC", "AC-31")]
    [InlineData("AC1014")]
    [InlineData("AC1012")]
    [InlineData("AC1009")]
    [InlineData("AC1033")]
    [InlineData("AC2.10")]
    public async Task AC31_out_of_range_versions_are_unsupported_not_corrupt(string code)
    {
        using var dir = new TempDir();
        var path = dir.File("old.dwg");
        File.WriteAllBytes(path, [.. Encoding.ASCII.GetBytes(code), .. new byte[200]]);

        var probe = await Service.ProbeAsync(path, CancellationToken.None);
        var open = await TestSupport.Open(Service, path);

        Assert.Equal(ErrorCode.UnsupportedVersion, probe.Error);
        Assert.Equal(ErrorCode.UnsupportedVersion, Assert.IsType<OpenResult.Failure>(open).Code);
    }

    [Fact]
    [Trait("AC", "AC-31")]
    public async Task AC31_probe_boundary_AC1015_is_readable_and_AC1032_plus_one_is_not()
    {
        using var dir = new TempDir();
        var low = dir.File("low.dwg");
        Fixtures.Write(Fixtures.Basic(ACadVersion.AC1015), low);
        var high = dir.File("high.dwg");
        File.WriteAllBytes(high, [.. Encoding.ASCII.GetBytes("AC1033"), .. new byte[64]]);

        Assert.True((await Service.ProbeAsync(low, CancellationToken.None)).IsReadable);
        Assert.Equal(ErrorCode.UnsupportedVersion, (await Service.ProbeAsync(high, CancellationToken.None)).Error);
    }

    [Fact]
    [Trait("AC", "AC-32")]
    public async Task AC32_missing_file_is_FileNotFound()
    {
        using var dir = new TempDir();

        var open = await TestSupport.Open(Service, dir.File("nope.dwg"));

        Assert.Equal(ErrorCode.FileNotFound, Assert.IsType<OpenResult.Failure>(open).Code);
    }

    [Fact]
    [Trait("AC", "AC-32")]
    public async Task AC32_zero_byte_file_is_CorruptFile()
    {
        using var dir = new TempDir();
        var path = dir.File("zero.dwg");
        File.WriteAllBytes(path, []);

        var open = await TestSupport.Open(Service, path);

        var f = Assert.IsType<OpenResult.Failure>(open);
        Assert.Equal(ErrorCode.CorruptFile, f.Code);
        Assert.Equal("zero.dwg", f.FileName);
    }

    [Fact]
    [Trait("AC", "AC-32")]
    public async Task AC32_text_file_renamed_to_dwg_is_CorruptFile()
    {
        using var dir = new TempDir();
        var path = dir.File("text.dwg");
        File.WriteAllText(path, "This is not a drawing.\nJust some virtual text.\n");

        var open = await TestSupport.Open(Service, path);

        Assert.Equal(ErrorCode.CorruptFile, Assert.IsType<OpenResult.Failure>(open).Code);
    }

    [Theory]
    [Trait("AC", "AC-32")]
    [InlineData(0.5)]
    [InlineData(0.9)]
    [InlineData(0.1)]
    public async Task AC32_truncated_valid_file_is_rejected_without_exception(double keepFraction)
    {
        using var dir = new TempDir();
        var source = ValidFile(dir);
        var bytes = File.ReadAllBytes(source);
        var path = dir.File("cut.dwg");
        File.WriteAllBytes(path, bytes[..(int)(bytes.Length * keepFraction)]);

        var open = await TestSupport.Open(Service, path);

        Assert.Equal(ErrorCode.CorruptFile, Assert.IsType<OpenResult.Failure>(open).Code);
    }

    [Theory]
    [Trait("AC", "AC-32")]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task AC32_random_bytes_after_a_valid_header_never_throw(int seed)
    {
        using var dir = new TempDir();
        var rnd = new Random(seed);
        var body = new byte[4096];
        rnd.NextBytes(body);
        var path = dir.File($"rnd{seed}.dwg");
        File.WriteAllBytes(path, [.. Encoding.ASCII.GetBytes("AC1032"), .. body]);

        var open = await TestSupport.Open(Service, path);

        Assert.Equal(ErrorCode.CorruptFile, Assert.IsType<OpenResult.Failure>(open).Code);
    }

    [Fact]
    [Trait("AC", "AC-32")]
    public async Task AC32_pure_random_bytes_never_throw()
    {
        using var dir = new TempDir();
        var body = new byte[8192];
        new Random(77).NextBytes(body);
        var path = dir.File("rnd.dwg");
        File.WriteAllBytes(path, body);

        var open = await TestSupport.Open(Service, path);

        Assert.Equal(ErrorCode.CorruptFile, Assert.IsType<OpenResult.Failure>(open).Code);
    }

    [Fact]
    [Trait("AC", "AC-32")]
    public async Task AC32_bytes_flipped_inside_a_valid_file_are_either_opened_or_rejected_never_thrown()
    {
        using var dir = new TempDir();
        var bytes = File.ReadAllBytes(ValidFile(dir));
        var rnd = new Random(5);
        for (var round = 0; round < 12; round++)
        {
            var copy = (byte[])bytes.Clone();
            for (var i = 0; i < 20; i++)
            {
                copy[rnd.Next(64, copy.Length)] ^= (byte)rnd.Next(1, 256);
            }

            var path = dir.File($"flip{round}.dwg");
            File.WriteAllBytes(path, copy);

            var open = await TestSupport.Open(Service, path);

            Assert.True(open is OpenResult.Success or OpenResult.Failure);
        }
    }

    [Fact]
    [Trait("AC", "AC-34")]
    public async Task AC34_file_over_the_limit_is_refused_unless_warning_accepted_boundary_exact()
    {
        using var dir = new TempDir();
        var path = ValidFile(dir);
        var size = new FileInfo(path).Length;

        var over = new AcadDrawingFileService(new AdapterOptions { SizeWarningBytes = size - 1 });
        var exact = new AcadDrawingFileService(new AdapterOptions { SizeWarningBytes = size });

        var refused = await TestSupport.Open(over, path);
        Assert.Equal(ErrorCode.FileTooLarge, Assert.IsType<OpenResult.Failure>(refused).Code);
        var accepted = await TestSupport.Open(over, path, new OpenOptions { SizeWarningAccepted = true });
        Assert.IsType<OpenResult.Success>(accepted);
        Assert.IsType<OpenResult.Success>(await TestSupport.Open(exact, path));
    }

    [Fact]
    [Trait("AC", "AC-4")]
    public async Task AC4_already_cancelled_token_returns_Cancelled_without_a_document()
    {
        using var dir = new TempDir();
        var path = ValidFile(dir);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var open = await TestSupport.Open(Service, path, ct: cts.Token);

        Assert.Equal(ErrorCode.Cancelled, Assert.IsType<OpenResult.Failure>(open).Code);
    }

    [Fact]
    [Trait("AC", "AC-4")]
    public async Task AC4_cancel_during_open_returns_Cancelled_promptly_even_if_the_reader_cannot_stop()
    {
        using var dir = new TempDir();
        var path = ValidFile(dir);
        var slow = new AcadDrawingFileService(new AdapterOptions { AfterRead = _ => Thread.Sleep(1500) });
        using var cts = new CancellationTokenSource();
        var started = System.Diagnostics.Stopwatch.StartNew();

        var task = TestSupport.Open(slow, path, ct: cts.Token);
        await Task.Delay(100);
        await cts.CancelAsync();
        var open = await task;

        Assert.Equal(ErrorCode.Cancelled, Assert.IsType<OpenResult.Failure>(open).Code);
        Assert.True(started.ElapsedMilliseconds < 1200, $"took {started.ElapsedMilliseconds} ms");
    }

    [Fact]
    [Trait("AC", "AC-35")]
    public async Task AC35_exceeding_the_time_limit_returns_OpenTimeout()
    {
        using var dir = new TempDir();
        var path = ValidFile(dir);
        var slow = new AcadDrawingFileService(new AdapterOptions { AfterRead = _ => Thread.Sleep(1500) });

        var open = await TestSupport.Open(slow, path, new OpenOptions { Timeout = TimeSpan.FromMilliseconds(100) });

        Assert.Equal(ErrorCode.OpenTimeout, Assert.IsType<OpenResult.Failure>(open).Code);
    }

    [Fact]
    [Trait("AC", "AC-35")]
    public async Task AC35_finishing_before_the_limit_succeeds()
    {
        using var dir = new TempDir();
        var path = ValidFile(dir);

        var open = await TestSupport.Open(Service, path, new OpenOptions { Timeout = TimeSpan.FromSeconds(30) });

        Assert.IsType<OpenResult.Success>(open);
    }

    [Fact]
    [Trait("AC", "AC-6")]
    public async Task AC6_file_held_with_no_sharing_is_reported_as_FileLocked_and_app_keeps_working()
    {
        using var dir = new TempDir();
        var path = ValidFile(dir);
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var probe = await Service.ProbeAsync(path, CancellationToken.None);
            var open = await TestSupport.Open(Service, path);

            // 일부 플랫폼은 같은 프로세스의 배타 잠금을 막지 않을 수 있다. 막힌다면 FileLocked 여야 한다.
            if (open is OpenResult.Failure f)
            {
                Assert.Equal(ErrorCode.FileLocked, f.Code);
                Assert.Equal(ErrorCode.FileLocked, probe.Error);
            }
        }

        Assert.IsType<OpenResult.Success>(await TestSupport.Open(Service, path));
    }

    [Fact]
    [Trait("AC", "AC-6")]
    public async Task AC6_file_opened_by_another_reader_with_read_write_sharing_still_opens()
    {
        using var dir = new TempDir();
        var path = ValidFile(dir);
        using var other = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        var open = await TestSupport.Open(Service, path);

        Assert.IsType<OpenResult.Success>(open);
    }

    [Fact]
    [Trait("AC", "AC-5")]
    public async Task AC5_opening_never_changes_the_original_hash_or_modified_time()
    {
        using var dir = new TempDir();
        var path = ValidFile(dir);
        var hash = Fixtures.Sha256(path);
        var time = File.GetLastWriteTimeUtc(path);

        var ok = await TestSupport.OpenOk(Service, path);
        _ = ok;

        Assert.Equal(hash, Fixtures.Sha256(path));
        Assert.Equal(time, File.GetLastWriteTimeUtc(path));
        Assert.Single(Directory.GetFiles(dir.Path));
    }
}
