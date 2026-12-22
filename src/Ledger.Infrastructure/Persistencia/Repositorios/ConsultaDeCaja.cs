using Ledger.Application.Caja;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

// Lo que movió el cajón, por el momento en que se registró o se anuló y no por la fecha del documento (RF-CAJ-03).
public sealed class ConsultaDeCaja(IDbContextFactory<LedgerDbContext> fabrica) : IConsultaDeCaja
{
    public async Task<IReadOnlyList<HechoDeCaja>> LeerHechosAsync(
        DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var inicio = desde is DateOnly primero ? Inicio(primero) : DateTime.MinValue;
        var fin = hasta is DateOnly ultimo ? Inicio(ultimo.AddDays(1)) : DateTime.MaxValue;

        var enEfectivo = Pagos(contexto).Where(p => p.EnEfectivo);
        var registrados = await enEfectivo
            .Where(p => p.Registrado >= inicio && p.Registrado < fin)
            .ToListAsync(cancellationToken);
        var anulados = await enEfectivo
            .Where(p => p.Anulacion >= inicio && p.Anulacion < fin)
            .ToListAsync(cancellationToken);
        var gastos = await contexto.Gastos.AsNoTracking()
            .Where(g => g.DeCaja && g.Registrado >= inicio && g.Registrado < fin)
            .Select(g => new { g.Registrado, g.Valor, g.Concepto })
            .ToListAsync(cancellationToken);

        return
        [
            .. registrados.Select(ComoCobro),
            .. anulados.Select(p => ComoAnulacion(p, p.Anulacion!.Value)),
            .. gastos.Select(g => new HechoDeCaja(g.Registrado, RubroDeCaja.Gastos, -g.Valor, Detalle: g.Concepto)),
        ];
    }

    public async Task<IReadOnlyList<OtroPago>> LeerOtrosPagosAsync(DateOnly dia, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var inicio = Inicio(dia);
        var fin = Inicio(dia.AddDays(1));

        var pagos = await Pagos(contexto)
            .Where(p => !p.EnEfectivo && p.Registrado >= inicio && p.Registrado < fin)
            .Where(p => p.Anulacion == null || p.Anulacion >= fin)
            .ToListAsync(cancellationToken);
        var metodos = await contexto.MetodosPago.AsNoTracking().ToDictionaryAsync(m => m.Id, m => m.Nombre, cancellationToken);

        return
        [
            .. pagos
                .GroupBy(p => p.MetodoPagoId)
                .Select(g => new OtroPago(metodos[g.Key], g.Sum(p => p.Monto.Valor)))
                .OrderByDescending(o => o.Valor)
                .ThenBy(o => o.Metodo, StringComparer.CurrentCulture),
        ];
    }

    public async Task<bool> HayVentasAsync(DateOnly dia, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var inicio = Inicio(dia);
        var fin = Inicio(dia.AddDays(1));
        return await contexto.Ventas.AnyAsync(v => v.Fecha >= inicio && v.Fecha < fin, cancellationToken);
    }

    private static DateTime Inicio(DateOnly dia) => dia.ToDateTime(TimeOnly.MinValue);

    // Un abono anulado antes que su venta se devolvió cuando se anuló el abono: su fecha manda.
    private static IQueryable<PagoLeido> Pagos(LedgerDbContext contexto) =>
        contexto.Ventas.AsNoTracking().SelectMany(v => v.Pagos, (v, p) => new PagoLeido
        {
            Registrado = p.Registrado,
            Anulacion = p.FechaAnulacion ?? v.FechaAnulacion,
            EnEfectivo = p.EnEfectivo,
            MetodoPagoId = p.MetodoPagoId,
            Monto = p.Monto,
            FechaDeVenta = v.Fecha,
            NumeroDeVenta = v.Numero,
            Cliente = v.Cliente == null ? null : v.Cliente.Nombre,
        });

    private static HechoDeCaja ComoCobro(PagoLeido pago) =>
        new(pago.Registrado, Rubro(pago), pago.Monto, NumeroDeVenta: pago.NumeroDeVenta, Detalle: pago.Cliente);

    // El mismo día resta de su propio rubro; otro día es una devolución de ese día (ADR-0013).
    private static HechoDeCaja ComoAnulacion(PagoLeido pago, DateTime momento) => new(
        momento,
        momento.Date == pago.Registrado.Date ? Rubro(pago) : RubroDeCaja.Devoluciones,
        -pago.Monto,
        EsAnulacion: true,
        pago.NumeroDeVenta,
        pago.Cliente);

    // El pago hecho al vender tiene el mismo momento que la venta.
    private static RubroDeCaja Rubro(PagoLeido pago) =>
        pago.Registrado == pago.FechaDeVenta ? RubroDeCaja.Ventas : RubroDeCaja.Abonos;

    private sealed record PagoLeido
    {
        public required DateTime Registrado { get; init; }

        public required DateTime? Anulacion { get; init; }

        public required bool EnEfectivo { get; init; }

        public required Guid MetodoPagoId { get; init; }

        public required Money Monto { get; init; }

        public required DateTime FechaDeVenta { get; init; }

        public required int NumeroDeVenta { get; init; }

        public required string? Cliente { get; init; }
    }
}
