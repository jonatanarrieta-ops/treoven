using Ledger.Application.Caja;
using Ledger.Desktop.Caja;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Tests.Dobles;

internal sealed class CajaFalsa : IServicioDeCaja
{
    public required EstadoDeCaja Estado { get; set; }

    public bool HayVentasHoy { get; set; }

    public HistorialDeCaja Historial { get; set; } = new([], []);

    // Para responder distinto según las fechas, o cuando la prueba lo diga. Nulo: siempre Historial.
    public Func<DateOnly?, DateOnly?, Task<HistorialDeCaja>>? AlListar { get; set; }

    public string? Error { get; set; }

    // Lo que falla sin que nadie lo espere, como una base dañada.
    public Exception? Excepcion { get; set; }

    // La caja no se puede ni leer.
    public Exception? ErrorAlLeer { get; set; }

    // Con una tarea pendiente, abrir, mover, cerrar y reabrir tardan hasta que la prueba la termine.
    public Task Espera { get; set; } = Task.CompletedTask;

    // Cómo queda la caja después de una operación que sí se hizo.
    public Func<EstadoDeCaja, EstadoDeCaja> AlHacer { get; set; } = estado => estado;

    public int Lecturas { get; private set; }

    public List<(DateOnly? Desde, DateOnly? Hasta)> Historiales { get; } = [];

    public List<decimal> Abiertas { get; } = [];

    public List<(TipoDeMovimientoDeCaja Tipo, decimal Valor, string? Motivo)> Movimientos { get; } = [];

    public List<(Guid Id, decimal Esperado, decimal Contado, string? Nota)> Cierres { get; } = [];

    public int Reabiertas { get; private set; }

    public Task<EstadoDeCaja> ObtenerAsync(CancellationToken cancellationToken = default)
    {
        Lecturas++;
        return ErrorAlLeer is null ? Task.FromResult(Estado) : Task.FromException<EstadoDeCaja>(ErrorAlLeer);
    }

    public Task<bool> EsPrimeraVentaSinCajaAsync(CancellationToken cancellationToken = default) => ErrorAlLeer is null
        ? Task.FromResult(!HayVentasHoy && Estado is { DeHoy: null, SinCerrar: null })
        : Task.FromException<bool>(ErrorAlLeer);

    public Task<HistorialDeCaja> ListarAsync(DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken = default)
    {
        Historiales.Add((desde, hasta));
        return AlListar is null ? Task.FromResult(Historial) : AlListar(desde, hasta);
    }

    public Task<Resultado> AbrirAsync(decimal baseInicial, CancellationToken cancellationToken = default)
    {
        Abiertas.Add(baseInicial);
        return HacerAsync();
    }

    public Task<Resultado> MoverAsync(
        TipoDeMovimientoDeCaja tipo, decimal valor, string? motivo, CancellationToken cancellationToken = default)
    {
        Movimientos.Add((tipo, valor, motivo));
        return HacerAsync();
    }

    public Task<Resultado> CerrarAsync(
        Guid id, decimal esperadoMostrado, decimal contado, string? nota, CancellationToken cancellationToken = default)
    {
        Cierres.Add((id, esperadoMostrado, contado, nota));
        return HacerAsync();
    }

    public Task<Resultado> ReabrirAsync(CancellationToken cancellationToken = default)
    {
        Reabiertas++;
        return HacerAsync();
    }

    private async Task<Resultado> HacerAsync()
    {
        await Espera;
        if (Excepcion is not null)
        {
            throw Excepcion;
        }

        if (Error is not null)
        {
            return Resultado.Fallo(Error);
        }

        Estado = AlHacer(Estado);
        return Resultado.Exito();
    }
}

internal sealed class VentanasDeCajaFalsas : IVentanasDeCaja
{
    // Lo que se vio como esperado cada vez que se abrió la ventana.
    public List<decimal> Movidas { get; } = [];

    public List<(DiaDeCaja Caja, EstadoDeCaja Estado)> Cerradas { get; } = [];

    // La ventana sigue abierta hasta que la prueba la termine.
    public Task<bool> Ventana { get; set; } = Task.FromResult(true);

    public Task<bool> MoverPlataAsync(decimal esperado)
    {
        Movidas.Add(esperado);
        return Ventana;
    }

    public Task<bool> CerrarAsync(DiaDeCaja caja, EstadoDeCaja estado)
    {
        Cerradas.Add((caja, estado));
        return Ventana;
    }

    // Lo que pasa al preguntar por la caja antes de cobrar. Recibe cómo se revisa la venta.
    public Func<Func<Task<bool>>, Task<AntesDeCobrar>> AlPreguntar { get; set; } = _ => Task.FromResult(AntesDeCobrar.Cobrar);

    public int Preguntas { get; private set; }

    public Task<AntesDeCobrar> PreguntarPorLaCajaAsync(Func<Task<bool>> revisar)
    {
        Preguntas++;
        return AlPreguntar(revisar);
    }
}
