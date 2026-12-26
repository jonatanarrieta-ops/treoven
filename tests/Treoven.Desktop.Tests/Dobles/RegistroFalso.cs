using Microsoft.Extensions.Logging;

namespace Treoven.Desktop.Tests.Dobles;

internal sealed class RegistroFalso<T> : ILogger<T>
{
    public List<Exception?> Errores { get; } = [];

    public List<string> Mensajes { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (logLevel == LogLevel.Error)
        {
            Errores.Add(exception);
            Mensajes.Add(formatter(state, exception));
        }
    }
}
