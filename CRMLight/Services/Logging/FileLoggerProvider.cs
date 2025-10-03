using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace CRMLight.Services.Logging;

public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string logFilePath;
    private readonly LogLevel minimumLevel;
    private readonly object sync = new();
    private StreamWriter? writer;
    private bool disposed;

    public FileLoggerProvider(string logFilePath, LogLevel minimumLevel = LogLevel.Information)
    {
        this.logFilePath = logFilePath;
        this.minimumLevel = minimumLevel;
        Directory.CreateDirectory(Path.GetDirectoryName(logFilePath)!);
        writer = new StreamWriter(new FileStream(logFilePath, FileMode.Append, FileAccess.Write, FileShare.Read))
        {
            AutoFlush = true
        };
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    internal void WriteLine(string message)
    {
        lock (sync)
        {
            writer?.WriteLine(message);
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        lock (sync)
        {
            writer?.Dispose();
            writer = null;
        }
    }

    private sealed class FileLogger : ILogger
    {
        private readonly FileLoggerProvider provider;
        private readonly string category;

        public FileLogger(FileLoggerProvider provider, string category)
        {
            this.provider = provider;
            this.category = category;
        }

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= provider.minimumLevel;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            var ts = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var msg = formatter(state, exception);
            if (exception != null)
            {
                msg = msg + " | " + exception.GetType().Name + ": " + exception.Message + (exception.StackTrace is not null ? "\n" + exception.StackTrace : string.Empty);
            }
            var line = $"{ts} [{logLevel}] {category} ({eventId.Id}): {msg}";
            provider.WriteLine(line);
        }
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();
        public void Dispose() { }
    }
}
