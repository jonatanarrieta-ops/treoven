using Ledger.Application.Productos;
using Ledger.Domain.Productos;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

// Lecturas de "Productos": cada producto con su última venta y lo vendido, sin contar ventas anuladas.
public sealed class ConsultaDeBodega(IDbContextFactory<LedgerDbContext> fabrica) : IConsultaDeBodega
{
    public async Task<IReadOnlyList<ProductoEnBodega>> ListarAsync(DateOnly hoy, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var productos = await ProductoRepository.LeerAsync(contexto, contexto.Productos, cancellationToken);
        var ventas = await LeerVentasAsync(contexto, hoy, cancellationToken);
        return
        [
            .. productos.Select(p =>
            {
                var vendido = ventas.GetValueOrDefault(p.PresentacionId);
                var desde = DateOnly.FromDateTime(vendido?.Ultima ?? p.Creado);
                bool quieto = p.Resumen.Activo && Rotacion.EstaQuieto(desde, p.Resumen.StockActual, hoy);
                return new ProductoEnBodega(p.Resumen, p.Creado, vendido?.Ultima, vendido?.Unidades ?? 0, quieto);
            }),
        ];
    }

    // Por presentación, que es lo que guarda cada línea de venta.
    private static Task<Dictionary<Guid, Vendido>> LeerVentasAsync(
        LedgerDbContext contexto, DateOnly hoy, CancellationToken cancellationToken)
    {
        // Hoy cuenta como uno de los días: lo que se vendió hace DiasQuieto días ya quedó por fuera.
        var inicio = hoy.AddDays(1 - Rotacion.DiasQuieto).ToDateTime(TimeOnly.MinValue);
        return contexto.Ventas.AsNoTracking()
            .Where(v => !v.Anulada)
            .SelectMany(v => v.Lineas, (v, l) => new { l.PresentacionId, v.Fecha, l.Cantidad })
            .GroupBy(l => l.PresentacionId)
            .Select(g => new { g.Key, Ultima = g.Max(l => l.Fecha), Unidades = g.Sum(l => l.Fecha >= inicio ? l.Cantidad : 0) })
            .ToDictionaryAsync(g => g.Key, g => new Vendido(g.Ultima, g.Unidades), cancellationToken);
    }

    private sealed record Vendido(DateTime Ultima, int Unidades);
}
