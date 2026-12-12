using System.Diagnostics;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Desktop.ViewModels;
using Serilog;

namespace IdpDrawingTool.Desktop.Services;

public enum OpenStatus { Opened, Cancelled, Failed, Declined }

public sealed record OpenOutcome(OpenStatus Status, DrawingViewModel? Drawing, LoadReport? Report, ErrorCode? Error = null);

/// <summary>
/// 열기 흐름(S-2·S-3): <c>ProbeAsync</c> → (200MB 초과면 확인) → <c>OpenAsync</c>(백그라운드) → 표시 준비.
/// 진행 대화상자는 300ms가 지나도 끝나지 않을 때만 보이고 나타난 뒤 최소 500ms 유지한다(ui-guide S-2).
/// 시계·대화상자·파일 서비스는 모두 바꿔 끼울 수 있다(시험).
/// </summary>
public sealed class DrawingOpener(
    IDrawingFileService files,
    IDialogService dialogs,
    IRecentFilesStore recent,
    TimeProvider time,
    ILogger log,
    Func<DrawingDocument, LoadReport, DrawingViewModel> createDrawing)
{
    public const long SizeWarningBytes = 200L * 1024 * 1024;
    public static readonly TimeSpan ProgressDelay = TimeSpan.FromMilliseconds(300);
    public static readonly TimeSpan ProgressMinimum = TimeSpan.FromMilliseconds(500);

    public TimeSpan OpenTimeout { get; set; } = TimeSpan.FromSeconds(120);

    public async Task<OpenOutcome> OpenAsync(string path, bool fromRecent = false)
    {
        var name = SafeLog.FileName(path);
        var started = time.GetTimestamp();
        log.Information("Open started {FileName}", name);
        ProbeResult probe;
        try
        {
            probe = await files.ProbeAsync(path, CancellationToken.None);
        }
        catch (Exception ex)
        {
            return await FailAsync(ex, path, name);
        }

        if (probe.Error is { } perr && perr != ErrorCode.FileTooLarge)
        {
            return await ShowErrorAsync(perr, path, name, fromRecent);
        }

        var accepted = false;
        if (probe.Error == ErrorCode.FileTooLarge || probe.SizeBytes > SizeWarningBytes)
        {
            var answer = await dialogs.ShowMessageAsync(ErrorPresenter.LargeFile(probe.SizeBytes));
            if (answer != "continue")
            {
                log.Information("Open declined {FileName} {ErrorCode}", name, ErrorCode.FileTooLarge);
                return new OpenOutcome(OpenStatus.Declined, null, null);
            }

            accepted = true;
        }

        using var cts = new CancellationTokenSource();
        var model = new ProgressDialogModel(name, () => cts.Cancel());
        var progress = new Progress<ProgressInfo>(model.Update);
        var work = RunAsync(path, accepted, model, progress, cts.Token);
        var delay = Task.Delay(ProgressDelay, time);
        IDisposable? dialog = null;
        long shownAt = 0;
        using var tick = StartElapsed(model, started);
        if (await Task.WhenAny(work, delay) != work)
        {
            dialog = dialogs.ShowProgress(model);
            shownAt = time.GetTimestamp();
        }

        OpenOutcome outcome;
        try
        {
            outcome = await work;
        }
        finally
        {
            if (dialog is not null)
            {
                var remain = ProgressMinimum - time.GetElapsedTime(shownAt);
                if (remain > TimeSpan.Zero)
                {
                    await Task.Delay(remain, time);
                }

                dialog.Dispose();
            }
        }

        if (outcome.Status == OpenStatus.Opened)
        {
            recent.Add(path);
            log.Information(
                "Open finished {FileName} {DwgVersion} {ElapsedMs} {EntityCount}",
                name, outcome.Report!.Version, (long)time.GetElapsedTime(started).TotalMilliseconds, outcome.Drawing!.Model.ModelSpace.Count);
        }

        if (outcome.Status == OpenStatus.Failed && outcome.Error is { } code)
        {
            return await ShowErrorAsync(code, path, name, fromRecent);
        }

        return outcome;
    }

    private async Task<OpenOutcome> RunAsync(string path, bool accepted, ProgressDialogModel model, IProgress<ProgressInfo> progress, CancellationToken ct)
    {
        var name = SafeLog.FileName(path);
        try
        {
            var options = new OpenOptions { SizeWarningAccepted = accepted, Timeout = OpenTimeout };
            var result = await files.OpenAsync(path, options, progress, ct);
            switch (result)
            {
                case OpenResult.Failure { Code: ErrorCode.Cancelled }:
                    return Cancelled(name);
                case OpenResult.Failure f:
                    log.Warning("Open failed {FileName} {ErrorCode}", name, f.Code);
                    return new OpenOutcome(OpenStatus.Failed, null, null, f.Code);
                case OpenResult.Success s:
                    if (ct.IsCancellationRequested)
                    {
                        return Cancelled(name);
                    }

                    progress.Report(new ProgressInfo(ProgressStage.PrepareDisplay, null));
                    var drawing = await Task.Run(() => createDrawing(s.Document, s.Report), CancellationToken.None);
                    return ct.IsCancellationRequested ? Cancelled(name) : new OpenOutcome(OpenStatus.Opened, drawing, s.Report);
                default:
                    return new OpenOutcome(OpenStatus.Failed, null, null, ErrorCode.Unexpected);
            }
        }
        catch (OperationCanceledException)
        {
            return Cancelled(name);
        }
        catch (Exception ex)
        {
            LogException(ex, path, name);
            return new OpenOutcome(OpenStatus.Failed, null, null, ErrorCode.Unexpected);
        }
    }

    private OpenOutcome Cancelled(string name)
    {
        log.Information("Open cancelled {FileName} {ErrorCode}", name, ErrorCode.Cancelled);
        return new OpenOutcome(OpenStatus.Cancelled, null, null, ErrorCode.Cancelled);
    }

    private ITimerHandle StartElapsed(ProgressDialogModel model, long started)
    {
        void Tick()
        {
            var t = time.GetElapsedTime(started);
            var text = Strings.Format("label.progress.elapsed", ("time", $"{(int)t.TotalMinutes}:{t.Seconds:00}")) + " · " + Strings.Get("label.progress.timeLimit");
            Avalonia.Threading.Dispatcher.UIThread.Post(() => model.ElapsedText = text);
        }

        Tick();
        var timer = time.CreateTimer(_ => Tick(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
        return new TimerHandle(timer);
    }

    private interface ITimerHandle : IDisposable
    {
    }

    private sealed class TimerHandle(ITimer timer) : ITimerHandle
    {
        public void Dispose() => timer.Dispose();
    }

    private async Task<OpenOutcome> ShowErrorAsync(ErrorCode code, string path, string name, bool fromRecent)
    {
        log.Warning("Open failed {FileName} {ErrorCode}", name, code);
        if (code == ErrorCode.FileNotFound && fromRecent)
        {
            recent.Remove(path);
        }

        var version = code == ErrorCode.UnsupportedVersion ? ErrorPresenter.LegacyVersionLabel(path) : null;
        await dialogs.ShowMessageAsync(ErrorPresenter.Error(code, name, version, fromRecent));
        return new OpenOutcome(OpenStatus.Failed, null, null, code);
    }

    private async Task<OpenOutcome> FailAsync(Exception ex, string path, string name)
    {
        LogException(ex, path, name);
        await dialogs.ShowMessageAsync(ErrorPresenter.Error(ErrorCode.Unexpected, name));
        return new OpenOutcome(OpenStatus.Failed, null, null, ErrorCode.Unexpected);
    }

    /// <summary>예외는 형식·메시지·스택을 남기되 경로는 파일 이름으로 바꾼다(architecture 8절).</summary>
    private void LogException(Exception ex, string path, string name) =>
        log.Error(
            "Open crashed {FileName} {ErrorCode} {ExceptionType} {Message} {Stack}",
            name, ErrorCode.Unexpected, ex.GetType().Name,
            ex.Message.Replace(path, name, StringComparison.OrdinalIgnoreCase),
            ex.StackTrace?.Replace(path, name, StringComparison.OrdinalIgnoreCase));
}
