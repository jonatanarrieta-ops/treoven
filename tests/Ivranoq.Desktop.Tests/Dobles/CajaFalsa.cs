using Ivranoq.Application.Caja;
using Ivranoq.Desktop.Caja;
using Ivranoq.Domain.Caja;
using Ivranoq.Domain.Common;

namespace Ivranoq.Desktop.Tests.Dobles;

internal sealed class CajaFalsa : IServicioDeCaja
{
    public required EstadoDeCaja Estado { get; set; }

    public bool HayVentasHoy { get; set; }

    public HistorialDeCaja Historial { get; set; } = new([], []);

    public Func<DateOnly?, DateOnly?, Task<HistorialDeCaja>>? AlListar { get; set; }

    public string? Error { get; set; }

    public Exception? Excepcion { get; set; }

    public Exception? ErrorAlLeer { get; set; }

    public Task Espera { get; set; } = Task.CompletedTask;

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
    public List<decimal> EsperadosAlMoverPlata { get; } = [];

    public List<(DiaDeCaja Caja, EstadoDeCaja Estado)> Cerradas { get; } = [];

    public Task<bool> Ventana { get; set; } = Task.FromResult(true);

    public Task<bool> MoverPlataAsync(decimal esperado)
    {
        EsperadosAlMoverPlata.Add(esperado);
        return Ventana;
    }

    public Task<bool> CerrarAsync(DiaDeCaja caja, EstadoDeCaja estado)
    {
        Cerradas.Add((caja, estado));
        return Ventana;
    }

    public Func<Func<Task<bool>>, Task<AntesDeCobrar>> AlPreguntar { get; set; } = _ => Task.FromResult(AntesDeCobrar.Cobrar);

    public int Preguntas { get; private set; }

    public Task<AntesDeCobrar> PreguntarPorLaCajaAsync(Func<Task<bool>> sePuedeVender)
    {
        Preguntas++;
        return AlPreguntar(sePuedeVender);
    }
}
