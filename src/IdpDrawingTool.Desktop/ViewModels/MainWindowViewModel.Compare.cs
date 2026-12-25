using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Desktop.Rendering;
using IdpDrawingTool.Desktop.Services;
using CompareOptions = IdpDrawingTool.Core.Compare.CompareOptions;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>비교 설정(S-5)·진행(S-2)·결과(S-6) 흐름과 보기 도면 메모리 정책(architecture 9.1).</summary>
public sealed partial class MainWindowViewModel
{
    private CompareSetupViewModel? _lastSetup;
    private bool _comparing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCompareOpen), nameof(IsViewVisible), nameof(IsStartScreen), nameof(CanExportDiff))]
    private CompareWorkspaceViewModel? _compare;

    public bool IsCompareOpen => Compare is not null;

    public bool CanExportDiff => Compare is { Result.Diffs.Count: > 0 };

    /// <summary>마지막 비교 설정 입력(같은 세션 안에서만 기억, 설정 파일에 저장하지 않는다).</summary>
    public CompareSetupViewModel? LastCompareSetup => _lastSetup;

    partial void OnCompareChanged(CompareWorkspaceViewModel? value)
    {
        NotifyEditBar();
        UpdateTitle();
        OnPropertyChanged(nameof(IsPropertyPanelVisible));
        OnPropertyChanged(nameof(IsLayerPanelVisible));
    }

    /// <summary>비교 시작(도구 모음·메뉴·시작 화면). 비교 화면에서 부르면 설정 화면만 다시 연다(재비교).</summary>
    [RelayCommand]
    private Task StartCompareAsync() => RunCompareAsync(reuse: false);

    [RelayCommand]
    private void NextDiff()
    {
        // F8은 비교 화면에서는 '다음 차이', 그 밖에서는 직교 전환이다(F-52). 메뉴·도구 모음의 '다음 차이'는 비교 화면에서만 켜진다.
        if (Compare is { } compare)
        {
            compare.NextDiffCommand.Execute(null);
        }
        else
        {
            ToggleOrtho();
        }
    }

    [RelayCommand]
    private void PrevDiff() => Compare?.PrevDiffCommand.Execute(null);

    [RelayCommand]
    private void ToggleDiffKind(string? kind) => Compare?.ToggleKindCommand.Execute(kind);

    [RelayCommand]
    private Task RecompareAsync() => IsCompareOpen ? RunCompareAsync(reuse: true) : Task.CompletedTask;

    [RelayCommand]
    private async Task CloseCompareAsync()
    {
        if (Compare is not { } c)
        {
            return;
        }

        var returnToView = c.ReturnsToView && Drawing is not null;
        Compare = null;
        if (returnToView && Drawing is { } d)
        {
            // 풀어 두었던 표시 목록·공간 인덱스를 백그라운드로 다시 만든다("표시 준비 중…").
            await d.RebuildCachesAsync();
        }

        UpdateTitle();
        SetStatus(LocalizedText.Of("status.ready"));
        OnPropertyChanged(nameof(IsPropertyPanelVisible));
        OnPropertyChanged(nameof(IsLayerPanelVisible));
    }

    /// <summary>비교 흐름: S-5 → (예산 확인) → 두 도면 열기 → 비교 → S-6. 취소·실패면 S-5로 돌아온다(AC-51).</summary>
    public async Task RunCompareAsync(bool reuse)
    {
        if (_comparing || IsOpening || Drawing is { IsSaving: true })
        {
            return;
        }

        _comparing = true;
        try
        {
            var oldWorkspace = Compare;
            var setup = reuse && _lastSetup is not null ? _lastSetup : NewSetup();
            while (true)
            {
                if (!await _dialogs.ShowCompareSetupAsync(setup) || !setup.Accepted || !setup.CanCompare)
                {
                    return;
                }

                _lastSetup = setup;
                var keepView = true;
                if (Drawing is { } view && oldWorkspace is null)
                {
                    switch (await DecideViewPolicyAsync(view, setup))
                    {
                        case ViewPolicy.Back:
                            continue;
                        case ViewPolicy.Close:
                            keepView = false;
                            break;
                    }
                }

                var outcome = await ExecuteCompareAsync(setup);
                if (outcome is null)
                {
                    // 취소·실패: 보기 도면은 닫지 않은 채 S-5로.
                    if (!keepView)
                    {
                        // 예산 때문에 닫기로 한 도면은 이미 닫는 데 동의했다. 다시 열지 않는다.
                        DiscardDrawing();
                        keepView = true;
                    }

                    continue;
                }

                if (!keepView)
                {
                    DiscardDrawing();
                }
                else if (Drawing is { } held)
                {
                    held.ReleaseCaches();
                }

                outcome.ReturnsToView = Drawing is not null;
                Compare = outcome;
                outcome.StatusRequested += (_, m) => SetStatus(m);
                SetStatus(LocalizedText.Of("status.compareDone", ("n", Strings.Count(outcome.Result.Diffs.Count))));
                return;
            }
        }
        finally
        {
            _comparing = false;
        }
    }

    private CompareSetupViewModel NewSetup() => new(
        _files, _fileDialogs, Drawing?.Document.Source.FullPath, null, Settings.Compare, [],
        Drawing is { IsDirty: true, IsReadOnly: false }, Drawing?.Layers.Select(l => l.Name).ToList() ?? []);

    private enum ViewPolicy { Keep, Close, Back }

    /// <summary>예상 메모리가 예산 이하면 보기 도면 유지, 넘으면 닫기 확인(미저장이면 저장 선택 포함, S-7 f 대체 포함).</summary>
    private async Task<ViewPolicy> DecideViewPolicyAsync(DrawingViewModel view, CompareSetupViewModel setup)
    {
        if (_budget.IsWithinBudget(setup.SizeA, setup.SizeB))
        {
            return ViewPolicy.Keep;
        }

        var name = view.FileName;
        if (view.IsDirty && !view.IsReadOnly)
        {
            if (view.IsSaveBlocked)
            {
                return await _dialogs.ShowMessageAsync(ErrorPresenter.ConfirmDiscardCorrupted(name)) == "discard" ? ViewPolicy.Close : ViewPolicy.Back;
            }

            var answer = await _dialogs.ShowMessageAsync(ErrorPresenter.CloseViewForCompare(name, unsaved: true));
            switch (answer)
            {
                case "saveThenCompare":
                    return await SaveDrawingAsync(saveAs: false) ? ViewPolicy.Close : ViewPolicy.Back;
                case "compareWithoutSave":
                    return ViewPolicy.Close;
                default:
                    return ViewPolicy.Back;
            }
        }

        return await _dialogs.ShowMessageAsync(ErrorPresenter.CloseViewForCompare(name, unsaved: false)) == "start" ? ViewPolicy.Close : ViewPolicy.Back;
    }

    /// <summary>두 도면 열기와 비교 실행. 성공하면 작업 공간, 취소·실패면 null(실패는 대화상자 표시와 입력란 표시 포함).</summary>
    private async Task<CompareWorkspaceViewModel?> ExecuteCompareAsync(CompareSetupViewModel setup)
    {
        using var cts = new CancellationTokenSource();
        var model = new ProgressDialogModel(Path.GetFileName(setup.FileA) + " · " + Path.GetFileName(setup.FileB), () => cts.Cancel(), ProgressMode.Compare);
        var started = _time.GetTimestamp();
        var work = RunCompareWorkAsync(setup, model, cts.Token);
        IDisposable? dialog = null;
        long shownAt = 0;
        if (await Task.WhenAny(work, Task.Delay(DrawingOpener.ProgressDelay, _time)) != work)
        {
            dialog = _dialogs.ShowProgress(model);
            shownAt = _time.GetTimestamp();
        }

        CompareOutcome outcome;
        try
        {
            outcome = await work;
        }
        finally
        {
            if (dialog is not null)
            {
                var remain = DrawingOpener.ProgressMinimum - _time.GetElapsedTime(shownAt);
                if (remain > TimeSpan.Zero)
                {
                    await Task.Delay(remain, _time);
                }

                dialog.Dispose();
            }
        }

        if (outcome.Workspace is { } ws)
        {
            _log.Information("Compare finished {Diffs} {ElapsedMs}", ws.Result.Diffs.Count, (long)_time.GetElapsedTime(started).TotalMilliseconds);
            return ws;
        }

        if (outcome.Cancelled)
        {
            SetStatus(LocalizedText.Of("status.Cancelled.compare"));
            return null;
        }

        _log.Warning("Compare failed {ErrorCode}", outcome.Code);
        var side = outcome.FailedSideA ? "A" : "B";
        var path = outcome.FailedSideA ? setup.FileA : setup.FileB;
        var version = outcome.Code == ErrorCode.UnsupportedVersion ? ErrorPresenter.LegacyVersionLabel(path) : null;
        var err = ErrorPresenter.Error(outcome.Code, Path.GetFileName(path), version);
        await _dialogs.ShowMessageAsync(err with
        {
            Title = Strings.Get("error.compare.title"),
            Lines = [Strings.Get(outcome.FailedSideA ? "error.compare.targetA" : "error.compare.targetB"), .. err.Lines],
        });
        setup.MarkFailure(outcome.FailedSideA, side);
        return null;
    }

    private sealed record CompareOutcome(CompareWorkspaceViewModel? Workspace, bool Cancelled, ErrorCode Code, bool FailedSideA);

    private async Task<CompareOutcome> RunCompareWorkAsync(CompareSetupViewModel setup, ProgressDialogModel model, CancellationToken ct)
    {
        DrawingDocument? a = null;
        DrawingDocument? b = null;
        try
        {
            var started = _time.GetTimestamp();
            (var docA, var errA) = await OpenSideAsync(setup.FileA, setup.StateA.Kind == ProbeKind.Warning, 0, model, ct);
            if (docA is null)
            {
                return errA == ErrorCode.Cancelled ? new CompareOutcome(null, true, errA, true) : new CompareOutcome(null, false, errA, true);
            }

            a = docA;
            (var docB, var errB) = await OpenSideAsync(setup.FileB, setup.StateB.Kind == ProbeKind.Warning, 3, model, ct);
            if (docB is null)
            {
                return errB == ErrorCode.Cancelled ? new CompareOutcome(null, true, errB, false) : new CompareOutcome(null, false, errB, false);
            }

            b = docB;
            model.SetCompareStep(6, null);
            var progress = new Progress<ProgressInfo>(p => model.SetCompareStep(6, p.Fraction));
            var options = setup.Options;
            var fonts = new FontResolver(Settings);
            var engine = new CompareEngine(new SkiaTextMetrics(a.Model, fonts));
            var result = await engine.CompareAsync(a.Model, b.Model, options, progress, ct);
            ct.ThrowIfCancellationRequested();
            var ws = await CompareWorkspaceViewModel.CreateAsync(result, options, setup.FileA, setup.FileB, a, b, Settings, _time.GetElapsedTime(started), ct);
            return new CompareOutcome(ws, false, ErrorCode.Cancelled, false);
        }
        catch (OperationCanceledException)
        {
            return new CompareOutcome(null, true, ErrorCode.Cancelled, false);
        }
        catch (Exception ex)
        {
            _log.Error("Compare crashed {ExceptionType}", ex.GetType().Name);
            return new CompareOutcome(null, false, ErrorCode.Unexpected, false);
        }
    }

    private async Task<(DrawingDocument? Doc, ErrorCode Error)> OpenSideAsync(string path, bool sizeAccepted, int firstStep, ProgressDialogModel model, CancellationToken ct)
    {
        model.SetCompareStep(firstStep, null);
        var progress = new Progress<ProgressInfo>(p =>
        {
            var step = p.Stage switch
            {
                ProgressStage.Probe => firstStep,
                ProgressStage.Read => firstStep + 1,
                _ => firstStep + 2,
            };
            model.SetCompareStep(step, p.Fraction);
        });
        var result = await _files.OpenAsync(path, new OpenOptions { RetainForSave = false, SizeWarningAccepted = sizeAccepted }, progress, ct);
        return result switch
        {
            OpenResult.Success s => (s.Document, ErrorCode.Cancelled),
            OpenResult.Failure f => (null, f.Code),
            _ => (null, ErrorCode.Unexpected),
        };
    }

    // ---- CSV 내보내기 (AC-72) ------------------------------------------------------

    [RelayCommand]
    private async Task ExportDiffAsync()
    {
        if (Compare is not { } c || !CanExportDiff)
        {
            return;
        }

        // 기본 이름 `<접두어>_<A>_<B>_<yyyyMMdd-HHmm>.csv`(ui-guide S-6). 접두어만 선택 언어를 따르고 파일 이름 부분은 번역하지 않는다.
        var suggested = Strings.Get("compare.csvPrefix") + "_" + Path.GetFileNameWithoutExtension(c.SideA.FileName) + "_" + Path.GetFileNameWithoutExtension(c.SideB.FileName)
            + "_" + DateTime.Now.ToString("yyyyMMdd-HHmm", System.Globalization.CultureInfo.InvariantCulture) + ".csv";
        var path = await _fileDialogs.PickSaveCsvAsync(suggested);
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        if (string.IsNullOrEmpty(Path.GetExtension(path)))
        {
            path += ".csv";
        }

        try
        {
            await using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
            DiffCsvWriter.Write(c.Result, stream, LocalizedDiffTextFormatter.Instance);
            SetStatus(LocalizedText.Of("status.exported"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Warning("Export failed {ExceptionType}", ex.GetType().Name);
            var code = ex is UnauthorizedAccessException ? ErrorCode.SaveTargetReadOnly : ErrorCode.SaveFailed;
            _ = await _dialogs.ShowMessageAsync(ErrorPresenter.SaveError(code, Path.GetFileName(path), export: true));
        }
    }
}
