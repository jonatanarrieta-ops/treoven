using Ivranoq.Desktop.Tests.Ventas.Lista;

namespace Ivranoq.Desktop.Tests.Dobles;

// El cronómetro avanza a mano y las esperas se cumplen enseguida.
internal sealed class RelojConCronometro() : RelojFijo(new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5)))
{
    public TimeSpan Pasado { get; set; }

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => Pasado.Ticks;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        callback(state);
        return new Cumplida();
    }

    private sealed class Cumplida : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => false;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
