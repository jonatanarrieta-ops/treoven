using Ledger.Application.Caja;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;

namespace Ledger.Application.Tests.Dobles;

internal sealed class CajasEnMemoria : ICajaRepository
{
    private readonly List<CajaDiaria> _cajas = [];

    public IReadOnlyList<CajaDiaria> Cajas => _cajas;

    // Las cajas se entregan por referencia: solo contando se sabe si el servicio guardó.
    public int Actualizaciones { get; private set; }

    public Task<CajaDiaria?> ObtenerAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_cajas.SingleOrDefault(c => c.Id == id));

    public Task<CajaDiaria?> DelDiaAsync(DateOnly dia, CancellationToken cancellationToken) =>
        Task.FromResult(_cajas.SingleOrDefault(c => c.Dia == dia));

    public Task<CajaDiaria?> SinCerrarAntesDeAsync(DateOnly dia, CancellationToken cancellationToken) =>
        Task.FromResult(_cajas.Where(c => c.Dia < dia && !c.EstaCerrada).MinBy(c => c.Dia));

    public Task<CajaDiaria?> UltimaAsync(CancellationToken cancellationToken) => Task.FromResult(_cajas.MaxBy(c => c.Dia));

    public Task<DateOnly?> PrimerDiaAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_cajas.Min(c => (DateOnly?)c.Dia));

    public Task<IReadOnlyList<CajaDiaria>> ListarAsync(DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CajaDiaria>>(
            [.. _cajas.Where(c => EnRango(c.Dia, desde, hasta)).OrderByDescending(c => c.Dia)]);

    public Task AgregarAsync(CajaDiaria caja, CancellationToken cancellationToken)
    {
        _cajas.Add(caja);
        return Task.CompletedTask;
    }

    public Task ActualizarAsync(CajaDiaria caja, CancellationToken cancellationToken)
    {
        Actualizaciones++;
        return Task.CompletedTask;
    }

    internal static bool EnRango(DateOnly dia, DateOnly? desde, DateOnly? hasta) =>
        (desde is null || dia >= desde) && (hasta is null || dia <= hasta);
}

internal sealed class HechosEnMemoria : IConsultaDeCaja
{
    public List<HechoDeCaja> Hechos { get; } = [];

    // Cuántas veces se leyó la plata, que es lo que tarda.
    public int Lecturas { get; private set; }

    public HechoDeCaja Agregar(DateTime momento, RubroDeCaja rubro, decimal valor, bool esAnulacion = false)
    {
        var hecho = new HechoDeCaja(momento, rubro, Money.De(valor), esAnulacion);
        Hechos.Add(hecho);
        return hecho;
    }

    public Task<IReadOnlyList<HechoDeCaja>> LeerHechosAsync(
        DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken)
    {
        Lecturas++;
        return Task.FromResult<IReadOnlyList<HechoDeCaja>>(
            [.. Hechos.Where(h => CajasEnMemoria.EnRango(DateOnly.FromDateTime(h.Momento), desde, hasta))]);
    }

    public Task<IReadOnlyList<OtroPago>> LeerOtrosPagosAsync(DateOnly dia, CancellationToken cancellationToken)
    {
        Lecturas++;
        return Task.FromResult<IReadOnlyList<OtroPago>>([]);
    }

    public Task<bool> HayVentasAsync(DateOnly dia, CancellationToken cancellationToken) =>
        Task.FromResult(Hechos.Any(h => h.Rubro == RubroDeCaja.Ventas && DateOnly.FromDateTime(h.Momento) == dia));
}
