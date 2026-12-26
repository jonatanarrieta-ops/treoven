using Treoven.Application.Productos;
using Treoven.Domain.Compras;
using Treoven.Domain.Productos;
using Microsoft.EntityFrameworkCore;

namespace Treoven.Infrastructure.Persistencia.Repositorios;

internal static class ConsultasCompartidas
{
    public static async Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(
        this TreovenDbContext contexto, CancellationToken cancellationToken) =>
        await contexto.Proveedores.AsNoTracking()
            .OrderBy(p => p.NombreBusqueda)
            .Select(p => new OpcionDeLista(p.Id, p.Nombre))
            .ToListAsync(cancellationToken);

    public static Task<Proveedor?> BuscarProveedorAsync(
        this TreovenDbContext contexto, string nombreBusqueda, CancellationToken cancellationToken) =>
        contexto.Proveedores.AsNoTracking()
            .SingleOrDefaultAsync(p => p.NombreBusqueda == nombreBusqueda, cancellationToken);

    public static async Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosAsync(
        this TreovenDbContext contexto, IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        var lista = ids.ToList();
        return await contexto.Productos.AsNoTracking()
            .Where(p => lista.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);
    }
}
