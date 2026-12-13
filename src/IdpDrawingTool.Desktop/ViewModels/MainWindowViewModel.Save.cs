using CommunityToolkit.Mvvm.Input;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>저장 흐름(S-7)과 미저장 확인(S-7 a·f).</summary>
public sealed partial class MainWindowViewModel
{
    private bool _saving;

    [RelayCommand]
    private Task SaveAsync() => SaveDrawingAsync(saveAs: false);

    [RelayCommand]
    private Task SaveAsAsync() => SaveDrawingAsync(saveAs: true);

    /// <summary>
    /// 저장(Ctrl+S) / 다른 이름으로 저장. 순서: (a 저장 불가·읽기 전용 차단) → 형식 결정(<see cref="SaveVersionPolicy.Resolve"/>) →
    /// (b 형식 선택, AC1015·AC1018 원본만) → 저장 → (c 정보 손실 경고, 덮어쓰기만) → 결과 처리. 저장하면 true.
    /// </summary>
    public async Task<bool> SaveDrawingAsync(bool saveAs)
    {
        if (Drawing is not { } d || _saving)
        {
            return false;
        }

        if (!d.IsEditAllowed)
        {
            if (d.IsSaveBlocked)
            {
                await ShowSessionCorruptedAsync(d, force: false);
            }
            else
            {
                d.NotifyEditBlocked();
            }

            return false;
        }

        _saving = true;
        try
        {
            return await SaveCoreAsync(d, saveAs);
        }
        finally
        {
            _saving = false;
        }
    }

    private async Task<bool> SaveCoreAsync(DrawingViewModel d, bool saveAs)
    {
        var source = d.Document.Source;
        var originalVersion = source.Version;
        var decision = SaveVersionPolicy.Resolve(originalVersion, saveAs);
        var version = decision.InitialVersion;
        var target = source.FullPath;

        if (!saveAs && decision.NeedsVersionChoice)
        {
            // (b-1) 덮어쓰기 변형. [다른 이름으로 저장…]이면 경로를 고른 뒤 같은 형식으로 저장하고 창은 다시 나오지 않는다.
            var model = new SaveVersionViewModel(
                originalVersion, d.FileName, isOverwriteVariant: true, showBackupNote: !d.BackedUpPaths.Contains(source.FullPath),
                _files.WritableVersions, _files.DefaultSaveVersion);
            var action = await _dialogs.ShowSaveVersionAsync(model);
            if (action == SaveVersionAction.Cancel)
            {
                return false;
            }

            version = model.Selected;
            if (action == SaveVersionAction.SaveAs)
            {
                saveAs = true;
                var picked = await PickSavePathAsync(d);
                if (picked is null)
                {
                    return false;
                }

                target = picked;
            }
        }
        else if (saveAs)
        {
            var picked = await PickSavePathAsync(d);
            if (picked is null)
            {
                return false;
            }

            target = picked;
            if (SameFile(target, source.FullPath))
            {
                saveAs = false; // 원본과 같은 경로면 일반 저장과 같게 처리한다.
            }
            else if (decision.NeedsVersionChoice)
            {
                // (b-2) 경로를 고른 뒤 형식 선택. 취소하면 경로 선택도 버린다.
                var model = new SaveVersionViewModel(
                    originalVersion, d.FileName, isOverwriteVariant: false, showBackupNote: false, _files.WritableVersions, _files.DefaultSaveVersion);
                if (await _dialogs.ShowSaveVersionAsync(model) == SaveVersionAction.Cancel)
                {
                    return false;
                }

                version = model.Selected;
            }
        }

        var accepted = d.LossAcceptedCount >= 0 && d.Report.UnreadInfoCount <= d.LossAcceptedCount;
        while (true)
        {
            SetStatus(LocalizedText.Of("status.saving"));
            SaveResult result;
            // 저장 중에는 편집·Undo·선택 입력을 막는다. 결과 반영(OnSaved)은 IsSaving 이 풀리기 전, UI 스레드에서 한다.
            d.Edit.Cancel();
            d.IsSaving = true;
            try
            {
                result = await _files.SaveAsync(d.Document, new SaveRequest(target, version, saveAs, accepted), CancellationToken.None);
                if (result is SaveResult.Success ok)
                {
                    OnSaved(d, ok, target, originalVersion);
                }
            }
            catch (Exception ex)
            {
                _log.Error("Save crashed {ExceptionType}", ex.GetType().Name);
                result = new SaveResult.Failure(ErrorCode.Unexpected);
            }
            finally
            {
                d.IsSaving = false;
                NotifyEditState();
            }

            switch (result)
            {
                case SaveResult.NeedsConfirmation n:
                    var kinds = string.Join(", ", d.Report.SkippedEntities.Where(kv => kv.Value > 0).Select(kv => kv.Key));
                    var answer = await _dialogs.ShowMessageAsync(ErrorPresenter.LossWarning(n.UnreadInfoCount, kinds));
                    if (answer == "saveAnyway")
                    {
                        d.LossAcceptedCount = n.UnreadInfoCount;
                        accepted = true;
                        continue;
                    }

                    if (answer == "saveAs")
                    {
                        return await SaveCoreAsync(d, saveAs: true);
                    }

                    SetStatus(LocalizedText.Of("status.ready"));
                    return false;
                case SaveResult.Success:
                    return true;
                case SaveResult.Failure f:
                    return await OnSaveFailureAsync(d, f.Code);
                default:
                    return false;
            }
        }
    }

    private async Task<string?> PickSavePathAsync(DrawingViewModel d)
    {
        var path = await _fileDialogs.PickSaveDrawingAsync(d.FileName, Path.GetDirectoryName(d.Document.Source.FullPath));
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        return string.IsNullOrEmpty(Path.GetExtension(path)) ? path + ".dwg" : path;
    }

    private static bool SameFile(string a, string b) => CompareSetupViewModel.SamePath(a, b);

    private void OnSaved(DrawingViewModel d, SaveResult.Success s, string target, DwgVersion originalVersion)
    {
        if (s.BackupCreated)
        {
            _ = d.BackedUpPaths.Add(s.SavedPath);
        }

        d.RefreshAfterSave();
        UpdateTitle();
        _recent.Add(s.SavedPath);
        var name = Path.GetFileName(s.SavedPath);
        SetStatus(
            s.BackupCreated ? LocalizedText.Of("status.savedWithBackup", ("fileName", name))
            : s.SavedVersion != originalVersion ? LocalizedText.Of("status.savedUpgraded", ("version", LocalizedText.Of("version." + s.SavedVersion)))
            : LocalizedText.Of("status.saved"));
        _log.Information("Save finished {FileName} {DwgVersion} {Backup}", SafeLog.FileName(target), s.SavedVersion, s.BackupCreated);
        NotifyEditState();
    }

    private async Task<bool> OnSaveFailureAsync(DrawingViewModel d, ErrorCode code)
    {
        _log.Warning("Save failed {FileName} {ErrorCode}", SafeLog.FileName(d.Document.Source.FullPath), code);
        SetStatus(LocalizedText.Of("status.ready"));
        if (code == ErrorCode.SessionCorrupted)
        {
            d.IsSaveBlocked = true;
            NotifyEditState();
            UpdateTitle();
            await ShowSessionCorruptedAsync(d, force: true);
            return false;
        }

        var answer = await _dialogs.ShowMessageAsync(ErrorPresenter.SaveError(code, d.FileName));
        if (answer == "saveAs")
        {
            return await SaveCoreAsync(d, saveAs: true);
        }

        return false;
    }

    /// <summary>저장 불가 안내(S-7 e). 첫 한 번과 배지 클릭 때만 연다. [닫고 다시 열기]는 추가 확인 없이 닫고 같은 경로를 다시 연다.</summary>
    private async Task ShowSessionCorruptedAsync(DrawingViewModel d, bool force)
    {
        if (!force && d.SessionCorruptedShown)
        {
            d.NotifyEditBlocked();
            return;
        }

        d.SessionCorruptedShown = true;
        var answer = await _dialogs.ShowMessageAsync(ErrorPresenter.SessionCorrupted());
        if (answer == "reopen")
        {
            var path = d.Document.Source.FullPath;
            DiscardDrawing();
            await OpenPathAsync(path);
        }
    }

    [RelayCommand]
    private Task ShowSaveBlockedAsync() => Drawing is { IsSaveBlocked: true } d ? ShowSessionCorruptedAsync(d, force: true) : Task.CompletedTask;

    /// <summary>닫기·열기·비교 시작 전 미저장 확인. 계속해도 되면 true. 읽기 전용은 확인 없음(AC-113), 저장 불가는 (f).</summary>
    public async Task<bool> ConfirmDiscardAsync(DrawingViewModel? d)
    {
        if (_saving && d is not null && d.IsSaving)
        {
            return false; // 파일을 쓰는 중에는 닫기·열기·비교를 시작하지 않는다.
        }

        if (d is null || d.IsReadOnly || !d.IsDirty)
        {
            return true;
        }

        if (d.IsSaveBlocked)
        {
            return await _dialogs.ShowMessageAsync(ErrorPresenter.ConfirmDiscardCorrupted(d.FileName)) == "discard";
        }

        var answer = await _dialogs.ShowMessageAsync(ErrorPresenter.ConfirmUnsaved(d.FileName));
        return answer switch
        {
            "save" => await SaveDrawingAsync(saveAs: false), // 저장이 실패·취소되면 원래 동작도 멈춘다.
            "discard" => true,
            _ => false,
        };
    }

    public bool NeedsExitConfirm => _saving || Drawing is { IsReadOnly: false, IsDirty: true };

    /// <summary>창 닫기(✕·Alt+F4) 때 View가 부른다.</summary>
    public Task<bool> ConfirmExitAsync() => _saving ? Task.FromResult(false) : ConfirmDiscardAsync(Drawing);
}
