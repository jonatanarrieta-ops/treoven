using Ledger.Domain.Productos;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

// Las líneas de venta y de compra guardan la presentación; para anularlas hace falta el producto que la contiene.
internal static class ProductosPorPresentacion
{
    public static async Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosPorPresentacionAsync(
        this LedgerDbContext contexto, IEnumerable<Guid> presentacionIds, CancellationToken cancellationToken)
    {
        var ids = presentacionIds.Distinct().ToList();
        var productos = await contexto.Productos.AsNoTracking()
            .Where(p => p.Presentaciones.Any(x => ids.Contains(x.Id)))
            .ToListAsync(cancellationToken);
        return productos
            .SelectMany(p => p.Presentaciones.Where(x => ids.Contains(x.Id)), (producto, presentacion) => (producto, presentacion))
            .ToDictionary(t => t.presentacion.Id, t => t.producto);
    }
}
