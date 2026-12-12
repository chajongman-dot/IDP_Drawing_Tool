using System.Text.Json;
using System.Text.Json.Serialization;
using IdpDrawingTool.Core.Settings;
using Serilog;

namespace IdpDrawingTool.Desktop.Services;

/// <summary>설정 저장소(%APPDATA%\IdpDrawingTool\settings.json). 읽지 못하면 기본값으로 시작하고 원본을 .invalid로 보관한다(architecture 5.8).</summary>
public sealed class JsonSettingsStore(string path, ILogger log) : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>마지막 <see cref="Load"/>가 손상 때문에 기본값으로 시작했는가(알림 띠 notice.settingsReset).</summary>
    public bool ResetOccurred { get; private set; }

    public AppSettings Load()
    {
        ResetOccurred = false;
        if (!File.Exists(path))
        {
            return new AppSettings();
        }

        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Options);
            if (settings is null || !AppSettingsValidator.IsSupportedSchema(settings.SchemaVersion))
            {
                throw new JsonException("unsupported settings");
            }

            return settings;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            ResetOccurred = true;
            log.Warning("Settings file unreadable, starting with defaults: {ErrorType}", ex.GetType().Name);
            try
            {
                File.Move(path, path + ".invalid", overwrite: true);
            }
            catch (Exception moveEx) when (moveEx is IOException or UnauthorizedAccessException)
            {
                log.Warning("Could not keep settings.json.invalid: {ErrorType}", moveEx.GetType().Name);
            }

            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
        File.Move(temp, path, overwrite: true);
    }
}
