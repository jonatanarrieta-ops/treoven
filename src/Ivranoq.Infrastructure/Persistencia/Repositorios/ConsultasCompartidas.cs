using Ivranoq.Application.Productos;
using Ivranoq.Domain.Compras;
using Ivranoq.Domain.Productos;
using Microsoft.EntityFrameworkCore;

namespace Ivranoq.Infrastructure.Persistencia.Repositorios;

internal static class ConsultasCompartidas
{
    public static async Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(
        this IvranoqDbContext contexto, CancellationToken cancellationToken) =>
        await contexto.Proveedores.AsNoTracking()
            .OrderBy(p => p.NombreBusqueda)
            .Select(p => new OpcionDeLista(p.Id, p.Nombre))
            .ToListAsync(cancellationToken);

    public static Task<Proveedor?> BuscarProveedorAsync(
        this IvranoqDbContext contexto, string nombreBusqueda, CancellationToken cancellationToken) =>
        contexto.Proveedores.AsNoTracking()
            .SingleOrDefaultAsync(p => p.NombreBusqueda == nombreBusqueda, cancellationToken);

    public static async Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosAsync(
        this IvranoqDbContext contexto, IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        var lista = ids.ToList();
        return await contexto.Productos.AsNoTracking()
            .Where(p => lista.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);
    }
}
