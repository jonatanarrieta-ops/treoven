using Ledger.Application.Productos;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

// Las fotos y el resumen en una línea de lo que lleva una venta o una compra.
internal static class MuestraDeProductos
{
    // Fotos por fila de la lista.
    public const int Maximo = 3;

    private const int MaximoEnResumen = 2;

    // Una sola lectura para todas las filas de la lista.
    public static Task<Dictionary<Guid, ProductoDeMuestra>> LeerProductosAsync(
        this LedgerDbContext contexto, IReadOnlyCollection<Guid> presentaciones, CancellationToken cancellationToken) => (
            from presentacion in contexto.Presentaciones.AsNoTracking()
            join producto in contexto.Productos on presentacion.ProductoId equals producto.Id
            where presentaciones.Contains(presentacion.Id)
            select new { presentacion.Id, producto.Nombre, producto.ImagenId })
        .ToDictionaryAsync(p => p.Id, p => new ProductoDeMuestra(p.Nombre, p.ImagenId), cancellationToken);

    // "Libreta larga × 2, Termo acero y 2 más".
    public static string Resumir(IReadOnlyList<(string Nombre, int Cantidad)> lineas)
    {
        var primeras = lineas.Take(MaximoEnResumen).Select(l => l.Cantidad == 1 ? l.Nombre : $"{l.Nombre} × {l.Cantidad}");
        string resumen = string.Join(", ", primeras);
        int resto = lineas.Count - MaximoEnResumen;
        return resto > 0 ? $"{resumen} y {resto} más" : resumen;
    }
}
