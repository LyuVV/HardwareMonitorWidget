using System.Text.Json;
using System.Text.Json.Serialization;
using HardwareMonitorWidget.Domain;
using HardwareMonitorWidget.Models;
using HardwareMonitorWidget.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HardwareMonitorWidget.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly MonitoringOptions _defaults;
    private readonly WindowOptions _windowDefaults;
    private readonly string _settingsPath;
    private readonly ILogger<SettingsService> _logger;

    public SettingsService(
        IOptions<MonitoringOptions> monitoringOptions,
        IOptions<WindowOptions> windowOptions,
        IOptions<StorageOptions> storageOptions,
        ILogger<SettingsService> logger)
    {
        ArgumentNullException.ThrowIfNull(monitoringOptions);
        ArgumentNullException.ThrowIfNull(windowOptions);
        ArgumentNullException.ThrowIfNull(storageOptions);

        _defaults = monitoringOptions.Value;
        _windowDefaults = windowOptions.Value;
        _settingsPath = Path.GetFullPath(Environment.ExpandEnvironmentVariables(storageOptions.Value.SettingsFile));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public string SettingsPath => _settingsPath;

    public AppSettings LoadSettings()
    {
        AppSettings defaults = AppSettings.FromOptions(_defaults, _windowDefaults);
        try
        {
            if (!File.Exists(_settingsPath))
            {
                return defaults;
            }

            string json = File.ReadAllText(_settingsPath);
            AppSettings? loaded = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
            return SettingsNormalizer.Normalize(loaded, defaults);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            _logger.LogWarning(exception, "Failed to load settings from {Path}; using defaults.", _settingsPath);
            return defaults;
        }
    }

    public void SaveSettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        try
        {
            string? directory = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(settings, SerializerOptions);
            string temporaryPath = _settingsPath + ".tmp";
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, _settingsPath, overwrite: true);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _logger.LogError(exception, "Failed to save settings to {Path}.", _settingsPath);
        }
    }
}
