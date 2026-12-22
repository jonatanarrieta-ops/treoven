using Ledger.Application.Balance;
using Ledger.Domain.Balance;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Tests.Balance;

internal sealed class BalanceFalso : IServicioDeBalance
{
    public static readonly IndicadoresDeBalance ConGanancia = new(
        Money.De(1_000_000m), Money.De(50_000m), Money.De(300_000m), Money.De(400_000m), Money.De(30_000m),
        Money.De(900_000m), Money.De(800_000m), Money.De(200_000m), 40, Money.De(500_000m), Money.De(1_400_000m));

    public static readonly IndicadoresDeBalance SinNada = new(
        Money.Cero, Money.Cero, Money.Cero, Money.Cero, Money.Cero, Money.Cero, Money.Cero, Money.Cero, 0, Money.Cero, Money.Cero);

    private readonly List<(TaskCompletionSource<BalanceDelPeriodo> Tarea, DateOnly Desde, DateOnly Hasta)> _pendientes = [];

    public List<BalanceResumen> Guardados { get; } = [];

    public IndicadoresDeBalance Indicadores { get; set; } = ConGanancia;

    public IReadOnlyList<MontoPorEtiqueta> Pagos { get; set; } = [new("Efectivo", 800_000m)];

    public IReadOnlyList<VentasPorCanal> Canales { get; set; } =
        [new("Tienda física", false, 750_000m), new("WhatsApp", true, 250_000m)];

    public IReadOnlyList<MontoPorEtiqueta> Categorias { get; set; } = [new("Libretas", 1_000_000m)];

    public IReadOnlyList<VentasDelDia> Dias { get; set; } = [new(new DateOnly(2026, 12, 3), 1_000_000m)];

    public decimal UtilidadAnterior { get; set; } = 200_000m;

    public bool AnteriorTieneDatos { get; set; } = true;

    // Deja los cálculos sin responder hasta llamar a Responder, para cruzarlos.
    public bool Retener { get; set; }

    public (DateOnly, DateOnly)? Calculado { get; private set; }

    public (DateOnly, DateOnly)? Guardado { get; private set; }

    public Guid? Eliminado { get; private set; }

    public static BalanceResumen Resumen(DateOnly desde, DateOnly hasta, decimal utilidad = 220_000m) =>
        new(Guid.CreateVersion7(), desde, hasta, new DateTime(2026, 12, 14, 9, 0, 0), 1_000_000m, utilidad);

    // Sin movimientos de ninguna clase.
    public void Vaciar()
    {
        (Indicadores, Pagos, Canales, Categorias, Dias) = (SinNada, [], [], [], []);
        AnteriorTieneDatos = false;
    }

    public void Responder(int calculo)
    {
        var (tarea, desde, hasta) = _pendientes[calculo];
        tarea.SetResult(Crear(desde, hasta));
    }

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

    public Task<Resultado> GuardarAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default)
    {
        Guardado = (desde, hasta);
        Guardados.Add(Resumen(desde, hasta));
        return Task.FromResult(Resultado.Exito());
    }

    public Task<IReadOnlyList<BalanceResumen>> ListarGuardadosAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BalanceResumen>>([.. Guardados]);

    public Task<Resultado> EliminarGuardadoAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Eliminado = id;
        return Task.FromResult(
            Guardados.RemoveAll(g => g.Id == id) > 0 ? Resultado.Exito() : Resultado.Fallo("Ese balance guardado ya no existe."));
    }

    private BalanceDelPeriodo Crear(DateOnly desde, DateOnly hasta)
    {
        var (desdeAnterior, hastaAnterior) = ServicioDeBalance.PeriodoAnterior(desde, hasta);
        return new BalanceDelPeriodo(
            desde, hasta, new DatosDelPeriodo(Indicadores, Pagos, Canales, Dias, Categorias), desdeAnterior, hastaAnterior,
            UtilidadAnterior, AnteriorTieneDatos, Guardados.Any(g => g.Desde == desde && g.Hasta == hasta));
    }
}
