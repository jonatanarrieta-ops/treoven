using Ledger.Application.Balance;
using Ledger.Domain.Balance;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Tests.Balance;

internal sealed class BalanceFalso : IServicioDeBalance
{
    private readonly List<BalanceResumen> _guardados = [];
    private readonly List<(TaskCompletionSource<BalanceDelPeriodo> Tarea, DateOnly Desde, DateOnly Hasta)> _pendientes = [];

    // Deja los cálculos sin responder hasta llamar a Responder, para cruzarlos.
    public bool Retener { get; set; }

    public void Responder(int calculo)
    {
        var (tarea, desde, hasta) = _pendientes[calculo];
        tarea.SetResult(Crear(desde, hasta));
    }

    public (DateOnly, DateOnly)? Calculado { get; private set; }

    public (DateOnly, DateOnly)? Guardado { get; private set; }

    public Guid? Eliminado { get; private set; }

    public bool AnteriorTieneDatos { get; set; } = true;

    public Task<BalanceDelPeriodo> CalcularAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default)
    {
        Calculado = (desde, hasta);
        if (!Retener)
        {
            return Task.FromResult(Crear(desde, hasta));
        }

        var pendiente = new TaskCompletionSource<BalanceDelPeriodo>();
        _pendientes.Add((pendiente, desde, hasta));
        return pendiente.Task;
    }

    private BalanceDelPeriodo Crear(DateOnly desde, DateOnly hasta)
    {
        var indicadores = new IndicadoresDeBalance(
            Money.De(1_000_000m), Money.De(50_000m), Money.De(300_000m), Money.De(400_000m), Money.De(30_000m),
            Money.De(900_000m), Money.De(800_000m), Money.De(200_000m), 40, Money.De(500_000m), Money.De(1_400_000m));
        var datos = new DatosDelPeriodo(
            indicadores,
            [new MontoPorEtiqueta("Efectivo", 800_000m)],
            [new VentasPorCanal("Tienda física", false, 750_000m), new VentasPorCanal("WhatsApp", true, 250_000m)],
            [new VentasDelDia(new DateOnly(2026, 12, 3), 1_000_000m)],
            [new MontoPorEtiqueta("Libretas", 1_000_000m)]);
        return new BalanceDelPeriodo(
            desde, hasta, datos, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 200_000m, AnteriorTieneDatos,
            _guardados.Any(g => g.Desde == desde && g.Hasta == hasta));
    }

    public Task<Resultado> GuardarAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default)
    {
        Guardado = (desde, hasta);
        _guardados.Add(new BalanceResumen(Guid.CreateVersion7(), desde, hasta, DateTime.Now, 1_000_000m, 220_000m));
        return Task.FromResult(Resultado.Exito());
    }

    public Task<IReadOnlyList<BalanceResumen>> ListarGuardadosAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BalanceResumen>>([.. _guardados]);

    public Task<Resultado> EliminarGuardadoAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Eliminado = id;
        return Task.FromResult(Resultado.Exito());
    }
}
