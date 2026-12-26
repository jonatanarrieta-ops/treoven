using Treoven.Application.Productos;
using Microsoft.EntityFrameworkCore;

namespace Treoven.Infrastructure.Persistencia.Repositorios;

internal static class MuestraDeProductos
{
    public const int MaximoDeFotos = 3;

    private const int MaximoEnResumen = 2;

    public static Task<Dictionary<Guid, ProductoDeMuestra>> LeerProductosAsync(
        this TreovenDbContext contexto, IReadOnlyCollection<Guid> presentaciones, CancellationToken cancellationToken) => (
            from presentacion in contexto.Presentaciones.AsNoTracking()
            join producto in contexto.Productos on presentacion.ProductoId equals producto.Id
            where presentaciones.Contains(presentacion.Id)
            select new { presentacion.Id, producto.Nombre, producto.ImagenId })
        .ToDictionaryAsync(p => p.Id, p => new ProductoDeMuestra(p.Nombre, p.ImagenId), cancellationToken);

    public static string Resumir(IReadOnlyList<(string Nombre, int Cantidad)> lineas)
    {
        var primeras = lineas.Take(MaximoEnResumen).Select(l => l.Cantidad == 1 ? l.Nombre : $"{l.Nombre} × {l.Cantidad}");
        string resumen = string.Join(", ", primeras);
        int resto = lineas.Count - MaximoEnResumen;
        return resto > 0 ? $"{resumen} y {resto} más" : resumen;
    }
}
