using Ivranoq.Domain.Productos;
using Microsoft.EntityFrameworkCore;

namespace Ivranoq.Infrastructure.Persistencia.Repositorios;

internal static class ProductosPorPresentacion
{
    public static async Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosPorPresentacionAsync(
        this IvranoqDbContext contexto, IEnumerable<Guid> presentacionIds, CancellationToken cancellationToken)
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
