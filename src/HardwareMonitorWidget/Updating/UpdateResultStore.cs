using System.Text.Json;
using HardwareMonitorWidget.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HardwareMonitorWidget.Updating;

public sealed class UpdateResultStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _resultPath;
    private readonly ILogger<UpdateResultStore> _logger;

    public UpdateResultStore(IOptions<StorageOptions> storageOptions, ILogger<UpdateResultStore> logger)
    {
        ArgumentNullException.ThrowIfNull(storageOptions);
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _resultPath = Path.GetFullPath(
            Environment.ExpandEnvironmentVariables(storageOptions.Value.UpdateResultFile));
    }

    public string ResultPath => _resultPath;

    public void Save(UpdateOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        try
        {
            string? directory = Path.GetDirectoryName(_resultPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(outcome, SerializerOptions);
            string temporaryPath = _resultPath + ".tmp";
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, _resultPath, overwrite: true);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _logger.LogError(exception, "Failed to save the update result to {Path}.", _resultPath);
        }
    }

    public UpdateOutcome? TakeResult()
    {
        try
        {
            if (!File.Exists(_resultPath))
            {
                return null;
            }

            string json = File.ReadAllText(_resultPath);
            UpdateOutcome? outcome = JsonSerializer.Deserialize<UpdateOutcome>(json, SerializerOptions);
            File.Delete(_resultPath);
            return outcome;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            _logger.LogWarning(exception, "Failed to read the update result from {Path}.", _resultPath);
            return null;
        }
    }
}
