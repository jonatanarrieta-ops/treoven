using Treoven.Application.Productos;
using Treoven.Domain.Productos;
using Microsoft.EntityFrameworkCore;

namespace Treoven.Infrastructure.Persistencia.Repositorios;

public sealed class ConsultaDeBodega(IDbContextFactory<TreovenDbContext> fabrica) : IConsultaDeBodega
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

    private static Task<Dictionary<Guid, Vendido>> LeerVentasAsync(
        TreovenDbContext contexto, DateOnly hoy, CancellationToken cancellationToken)
    {
        // Hoy cuenta como uno de los días, así que lo vendido hace DiasQuieto días ya quedó por fuera.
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
