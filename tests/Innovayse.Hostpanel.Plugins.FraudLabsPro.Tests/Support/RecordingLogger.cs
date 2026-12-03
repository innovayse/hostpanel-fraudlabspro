using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Support;

/// <summary>A logger that keeps every rendered message and every structured value, so a test can check what is logged.</summary>
internal sealed class RecordingLogger : ILogger
{
    /// <summary>Gets the rendered messages.</summary>
    public List<string> Messages { get; } = [];

    /// <summary>Gets the structured values of every entry, rendered as text.</summary>
    public List<string> Values { get; } = [];

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        return null;
    }

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel)
    {
        return true;
    }

    /// <inheritdoc />
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        Messages.Add(formatter(state, exception));
        if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
        {
            Values.AddRange(pairs.Select(pair => pair.Value?.ToString() ?? string.Empty));
        }
    }
}
