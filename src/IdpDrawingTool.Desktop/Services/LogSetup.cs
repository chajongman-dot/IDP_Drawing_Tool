using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace IdpDrawingTool.Desktop.Services;

/// <summary>Serilog Compact JSON 로그(architecture 8절): 하루 한 파일, 14일 보관, 파일당 10MB. 전체 경로·문자 내용·좌표는 남기지 않는다.</summary>
public static class LogSetup
{
    public static ILogger Create(AppPaths paths, LoggingLevelSwitch levelSwitch)
    {
        Directory.CreateDirectory(paths.LogDirectory);
        return new LoggerConfiguration()
            .MinimumLevel.ControlledBy(levelSwitch)
            .Enrich.WithProperty("AppVersion", typeof(LogSetup).Assembly.GetName().Version?.ToString(3) ?? "0")
            .WriteTo.File(
                new CompactJsonFormatter(),
                Path.Combine(paths.LogDirectory, "app-.json"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                fileSizeLimitBytes: 10 * 1024 * 1024,
                rollOnFileSizeLimit: true,
                shared: false)
            .CreateLogger();
    }
}

public static class LogLevels
{
    public static LogEventLevel From(string? level) =>
        string.Equals(level, "Debug", StringComparison.Ordinal) ? LogEventLevel.Debug : LogEventLevel.Information;
}
