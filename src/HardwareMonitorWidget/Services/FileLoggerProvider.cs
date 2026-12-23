using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Services;

public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly object _gate = new();
    private readonly string _path;
    private readonly long _maxFileSizeBytes;
    private StreamWriter? _writer;

    public FileLoggerProvider(string path, long maxFileSizeBytes)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("A log file path is required.", nameof(path));
        }

        _path = Path.GetFullPath(path);
        _maxFileSizeBytes = Math.Max(1024, maxFileSizeBytes);
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    public void Dispose()
    {
        lock (_gate)
        {
            _writer?.Dispose();
            _writer = null;
        }
    }

    internal void WriteLine(string line)
    {
        lock (_gate)
        {
            try
            {
                EnsureWriter();
                long projectedSize = _writer!.BaseStream.Length + Encoding.UTF8.GetByteCount(line) + Environment.NewLine.Length;
                if (projectedSize > _maxFileSizeBytes)
                {
                    Rotate();
                    EnsureWriter();
                }

                _writer!.WriteLine(line);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Logging must never take the monitoring widget down.
            }
        }
    }

    private void EnsureWriter()
    {
        if (_writer is not null)
        {
            return;
        }

        string? directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var stream = new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        _writer = new StreamWriter(stream) { AutoFlush = true };
    }

    private void Rotate()
    {
        _writer?.Dispose();
        _writer = null;
        if (File.Exists(_path))
        {
            File.Move(_path, _path + ".old", overwrite: true);
        }
    }

    private sealed class FileLogger(FileLoggerProvider provider, string categoryName) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            string message = formatter(state, exception);
            var builder = new StringBuilder();
            builder.Append(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture));
            builder.Append(" [");
            builder.Append(logLevel);
            builder.Append("] ");
            builder.Append(categoryName);
            builder.Append(": ");
            builder.Append(message);
            if (exception is not null)
            {
                builder.AppendLine();
                builder.Append(exception);
            }

            provider.WriteLine(builder.ToString());
        }
    }
}
