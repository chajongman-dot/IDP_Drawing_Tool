using System.Text;
using ACadSharp;
using ACadSharp.IO;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Dwg.Reading;
using IdpDrawingTool.Dwg.Writing;

namespace IdpDrawingTool.Dwg;

/// <summary>
/// DWG 파일 어댑터(architecture 3.2). 이 어셈블리에서 ACadSharp 를 드러내는 공개 형식은 없다.
/// 열 때 읽은 <see cref="CadDocument"/>를 세션에 보관하고, 저장 때 손댄 객체만 그 문서에 반영해 쓴다.
/// </summary>
public sealed class AcadDrawingFileService : IDrawingFileService
{
    private readonly AdapterOptions _options;

    public AcadDrawingFileService()
        : this(new AdapterOptions())
    {
    }

    internal AcadDrawingFileService(AdapterOptions options)
    {
        _options = options;
        // 코드 페이지(ANSI_949 등)로 인코딩된 구형 DWG 문자열을 읽기 위해 필요하다.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public IReadOnlyList<DwgVersion> WritableVersions => SaveVersionPolicy.WritableVersions;

    public DwgVersion DefaultSaveVersion => SaveVersionPolicy.DefaultSaveVersion;

    public Task<ProbeResult> ProbeAsync(string path, CancellationToken ct) =>
        Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            return FileProbe.Probe(path);
        }, ct);

    public async Task<OpenResult> OpenAsync(string path, OpenOptions options, IProgress<ProgressInfo> progress, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(options);
        var name = SafeName(path);
        if (ct.IsCancellationRequested)
        {
            return new OpenResult.Failure(ErrorCode.Cancelled, name);
        }

        progress?.Report(new ProgressInfo(ProgressStage.Probe, null));
        var probe = FileProbe.Probe(path);
        if (probe.Error is { } error)
        {
            return new OpenResult.Failure(error, name);
        }

        if (probe.SizeBytes > _options.SizeWarningBytes && !options.SizeWarningAccepted)
        {
            return new OpenResult.Failure(ErrorCode.FileTooLarge, name);
        }

        using var timeout = options.Timeout == Timeout.InfiniteTimeSpan ? new CancellationTokenSource() : new CancellationTokenSource(options.Timeout);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeout.Token);
        var work = Task.Run(() => OpenCore(path, options, progress, linked.Token), CancellationToken.None);
        _ = work.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);
        try
        {
            return await work.WaitAsync(linked.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // 읽기 중인 작업은 멈추지 못할 수 있어 결과를 버린다. 새 문서는 성공 때만 만들어지므로 이전 상태는 그대로다.
            return new OpenResult.Failure(ct.IsCancellationRequested ? ErrorCode.Cancelled : ErrorCode.OpenTimeout, name);
        }
    }

    public async Task<SaveResult> SaveAsync(DrawingDocument doc, SaveRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(doc);
        ArgumentNullException.ThrowIfNull(request);
        if (SavePreconditions.Check(doc, request) is { } early)
        {
            return early;
        }

        if (doc.FormatSession is not AcadSession session)
        {
            return new SaveResult.Failure(ErrorCode.Unexpected);
        }

        if (session.IsCorrupted)
        {
            return new SaveResult.Failure(ErrorCode.SessionCorrupted);
        }

        // 호출한 문맥(UI 스레드)에서 시작하고 끝난다: 도면 모델·Undo·선택은 그 스레드에서만 바꾼다(architecture 5.3).
        return await SaveCoreAsync(doc, session, request, ct).ConfigureAwait(true);
    }

    private static string SafeName(string? path) => string.IsNullOrEmpty(path) ? string.Empty : Path.GetFileName(path);

    private OpenResult OpenCore(string path, OpenOptions options, IProgress<ProgressInfo>? progress, CancellationToken ct)
    {
        var name = SafeName(path);
        try
        {
            progress?.Report(new ProgressInfo(ProgressStage.Read, null));
            CadDocument? cad;
            FileStream fs;
            try
            {
                fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new OpenResult.Failure(ex is FileNotFoundException or DirectoryNotFoundException ? ErrorCode.FileNotFound : ErrorCode.FileLocked, name);
            }

            using (fs)
            {
                // 읽는 도중 취소는 라이브러리가 지원하지 않는다. 취소·시간 초과는 호출 쪽이 결과를 버린다.
                cad = DwgReader.Read(fs, new DwgReaderConfiguration { Failsafe = true, KeepUnknownEntities = true }, null);
            }

            if (cad is null)
            {
                return new OpenResult.Failure(ErrorCode.CorruptFile, name);
            }

            _options.AfterRead?.Invoke(cad);
            ct.ThrowIfCancellationRequested();

            if (!DwgVersionExtensions.TryParseCode(cad.Header.Version.ToString(), out var version))
            {
                return new OpenResult.Failure(ErrorCode.UnsupportedVersion, name);
            }

            var mapped = ModelMapper.Map(cad, version, progress, ct);
            ReadOnlyReason? reason = null;
            if (options.RetainForSave)
            {
                reason = CheckHandleSeed(cad);
            }

            var info = new FileInfo(path);
            var edit = new EditSession(mapped.Model, reason);
            var session = options.RetainForSave ? new AcadSession(cad, mapped.UnreadInfoCount, reason is not null) : null;
            var document = new DrawingDocument(mapped.Model, new SourceInfo(info.FullName, version, info.LastWriteTimeUtc), edit, session);
            var report = new LoadReport(version, mapped.Skipped, mapped.ExternalReferences, mapped.UnreadInfoCount, mapped.Fonts, reason);
            return new OpenResult.Success(document, report);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (OutOfMemoryException)
        {
            return new OpenResult.Failure(ErrorCode.OutOfMemoryGuard, name);
        }
#pragma warning disable CA1031 // 손상·조작된 파일은 어떤 예외로도 나타날 수 있다. 모두 잡아 코드로 바꾼다(AC-32, 8절).
        catch (Exception)
#pragma warning restore CA1031
        {
            return new OpenResult.Failure(ErrorCode.CorruptFile, name);
        }
    }

    private ReadOnlyReason? CheckHandleSeed(CadDocument cad)
    {
        try
        {
            return HandleSeedCheck.Evaluate(new Handle(cad.Header.HandleSeed), new Handle(_options.MaxHandle(cad)));
        }
#pragma warning disable CA1031 // 점검 못 한 파일은 읽기 전용이 안전하다(architecture 3.4).
        catch (Exception)
#pragma warning restore CA1031
        {
            return ReadOnlyReason.HandleCheckFailed;
        }
    }

    private async Task<SaveResult> SaveCoreAsync(DrawingDocument doc, AcadSession session, SaveRequest request, CancellationToken ct)
    {
        try
        {
            ct.ThrowIfCancellationRequested();
            var target = Path.GetFullPath(request.TargetPath);
            if (File.Exists(target) && File.GetAttributes(target).HasFlag(FileAttributes.ReadOnly))
            {
                return new SaveResult.Failure(ErrorCode.SaveTargetReadOnly);
            }

            if (!request.IsSaveAs && session.UnreadInfoCount > 0 && !request.LossWarningAccepted)
            {
                return new SaveResult.NeedsConfirmation(session.UnreadInfoCount);
            }

            var remapped = ChangeApplier.Apply(session, doc, _options.Adder);

            var cad = session.Document;
            var previousVersion = cad.Header.Version;
            cad.Header.Version = ModelMapper.ToAcadVersion(request.Version);
            SafeSaveResult saved;
            try
            {
                var makeBackup = session.BackedUpPaths.Add(target);
                // 파일 쓰기·재읽기만 백그라운드. 이 동안 도면 모델·선택·Undo 는 건드리지 않는다(호출부가 입력을 막는다).
                var expectedCount = CountReadable(cad.ModelSpace.Entities);
                saved = await Task.Run(
                    () => SafeFileSaver.Save(target, p => _options.Writer.Write(cad, p), p => VerifyWritten(p, expectedCount), makeBackup, ct),
                    CancellationToken.None).ConfigureAwait(true);
            }
            catch
            {
                cad.Header.Version = previousVersion;
                session.BackedUpPaths.Remove(target);
                throw;
            }

            doc.Edit.MarkSaved();
            doc.Model.SetSourceVersion(request.Version);
            doc.Source = new SourceInfo(saved.FullPath, request.Version, new FileInfo(saved.FullPath).LastWriteTimeUtc);
            return new SaveResult.Success(saved.FullPath, request.Version, saved.BackupCreated, remapped);
        }
        catch (OperationCanceledException)
        {
            return new SaveResult.Failure(ErrorCode.Cancelled);
        }
        catch (SessionCorruptedException)
        {
            return new SaveResult.Failure(ErrorCode.SessionCorrupted);
        }
        catch (ApplyException ex)
        {
            return new SaveResult.Failure(ex.Code);
        }
        catch (UnauthorizedAccessException)
        {
            return new SaveResult.Failure(ErrorCode.SaveTargetReadOnly);
        }
#pragma warning disable CA1031 // 저장 중 어떤 예외든 원본은 보존되고 코드로 바뀐다(AC-79).
        catch (Exception)
#pragma warning restore CA1031
        {
            return new SaveResult.Failure(ErrorCode.SaveFailed);
        }
    }

    /// <summary>읽을 수 있는(미지원 UnknownEntity 가 아닌) 모델 공간 객체 수.</summary>
    private static int CountReadable(IEnumerable<ACadSharp.Entities.Entity> entities) =>
        entities.Count(e => e is not ACadSharp.Entities.UnknownEntity);

    /// <summary>임시 파일을 다시 읽어 형식 판별과 모델 공간 객체 수를 확인한다(5.3 순서 4). 읽지 못하는 객체는 양쪽에서 뺀다.</summary>
    private static bool VerifyWritten(string path, int expectedCount)
    {
        var probe = FileProbe.Probe(path);
        if (probe.Error is not null)
        {
            return false;
        }

        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var reread = DwgReader.Read(fs, new DwgReaderConfiguration { Failsafe = false, KeepUnknownEntities = true }, null);
        return reread is not null && CountReadable(reread.ModelSpace.Entities) == expectedCount;
    }
}
