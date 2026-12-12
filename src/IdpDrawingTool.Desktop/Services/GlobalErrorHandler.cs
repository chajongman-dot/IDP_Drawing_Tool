using Avalonia.Threading;
using IdpDrawingTool.Core.Files;
using Serilog;

namespace IdpDrawingTool.Desktop.Services;

/// <summary>처리하지 못한 오류 전역 처리(architecture 8절): Fatal 로그 + 일반 문구. 내부 정보는 화면에 보이지 않는다.</summary>
public sealed class GlobalErrorHandler(ILogger log, IDialogService dialogs)
{
    private int _showing;

    public void Install()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Handle(e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Handle(e.Exception);
            e.SetObserved();
        };
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            Handle(e.Exception);
            e.Handled = true;
        };
    }

    public void Handle(Exception? ex)
    {
        log.Fatal("Unhandled error {ErrorCode} {ExceptionType} {Message} {Stack}", ErrorCode.Unexpected, ex?.GetType().Name, ex?.Message, ex?.StackTrace);
        if (Interlocked.Exchange(ref _showing, 1) == 1)
        {
            return;
        }

        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                await dialogs.ShowMessageAsync(ErrorPresenter.Error(ErrorCode.Unexpected, null));
            }
            finally
            {
                Interlocked.Exchange(ref _showing, 0);
            }
        });
    }
}
