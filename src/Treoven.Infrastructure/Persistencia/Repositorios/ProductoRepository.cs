using Treoven.Application.Productos;
using Treoven.Domain.Configuracion;
using Treoven.Domain.Inventario;
using Treoven.Domain.Productos;
using Microsoft.EntityFrameworkCore;

namespace Treoven.Infrastructure.Persistencia.Repositorios;

public sealed class ProductoRepository(IDbContextFactory<TreovenDbContext> fabrica) : IProductoRepository
{
    public async Task<IReadOnlyList<ProductoResumen>> ListarActivosAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var activos = await LeerAsync(contexto, contexto.Productos.Where(p => p.Activo), cancellationToken);
        return [.. activos.Select(p => p.Resumen)];
    }

    public async Task<ProductoDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var p = await contexto.Productos.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (p is null)
        {
            return null;
        }

        string? categoria = await contexto.Categorias
            .Where(c => c.Id == p.CategoriaId)
            .Select(c => c.Nombre)
            .SingleOrDefaultAsync(cancellationToken);
        bool tieneHistorial = await TieneHistorialAsync(contexto, id, cancellationToken);
        return new ProductoDetalle(
            p.Id, p.Codigo, p.Nombre, p.CategoriaId, categoria, p.Costo.Valor, p.PrecioVenta.Valor, p.StockActual,
            p.StockMinimo, p.ImagenId, p.Activo, PuedeEliminarse: !tieneHistorial);
    }

    public async Task<Producto?> ObtenerAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Productos.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<bool> ExisteCodigoAsync(string codigo, Guid? exceptoId, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var codigos = await contexto.Presentaciones.AsNoTracking()
            .Where(p => p.Codigo != null && (exceptoId == null || p.ProductoId != exceptoId))
            .Select(p => p.Codigo)
            .ToListAsync(cancellationToken);

        // Se compara aquí porque SQLite solo iguala mayúsculas y minúsculas sin ñ ni tildes.
        return codigos.Contains(codigo, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<bool> TieneHistorialAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await TieneHistorialAsync(contexto, id, cancellationToken);
    }

    public async Task AgregarAsync(
        Producto producto, MovimientoInventario? stockInicial, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Productos.Add(producto);
        if (stockInicial is not null)
        {
            contexto.MovimientosInventario.Add(stockInicial);
        }

        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task ActualizarAsync(
        Producto producto, MovimientoInventario? ajusteDeCosto, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Productos.Update(producto);
        if (ajusteDeCosto is not null)
        {
            contexto.MovimientosInventario.Add(ajusteDeCosto);
        }

        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task EliminarAsync(Producto producto, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        await using var transaccion = await contexto.Database.BeginTransactionAsync(cancellationToken);

        // Solo llegan aquí productos sin historial, que a lo sumo tienen el stock inicial y cambios de precio real.
        await contexto.MovimientosInventario
            .Where(m => m.Presentacion.ProductoId == producto.Id)
            .ExecuteDeleteAsync(cancellationToken);
        await contexto.Presentaciones.Where(p => p.ProductoId == producto.Id).ExecuteDeleteAsync(cancellationToken);
        await contexto.Productos.Where(p => p.Id == producto.Id).ExecuteDeleteAsync(cancellationToken);

        await transaccion.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OpcionDeLista>> ListarCategoriasActivasAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Categorias.AsNoTracking()
            .Where(c => c.Activo)
            .OrderBy(c => c.Orden)
            .Select(c => new OpcionDeLista(c.Id, c.Nombre))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Categoria>> ListarTodasLasCategoriasAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Categorias.AsNoTracking().OrderBy(c => c.Orden).ToListAsync(cancellationToken);
    }

    public async Task AgregarCategoriaAsync(Categoria categoria, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Categorias.Add(categoria);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task ActualizarCategoriaAsync(Categoria categoria, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Categorias.Update(categoria);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    private static Task<bool> TieneHistorialAsync(
        TreovenDbContext contexto, Guid id, CancellationToken cancellationToken) =>
        contexto.MovimientosInventario.AnyAsync(
            m => m.Presentacion.ProductoId == id && m.Tipo != TipoMovimiento.StockInicial && m.Tipo != TipoMovimiento.AjusteDeCosto,
            cancellationToken);

    internal static async Task<List<(Guid PresentacionId, DateTime Creado, ProductoResumen Resumen)>> LeerAsync(
        TreovenDbContext contexto, IQueryable<Producto> productos, CancellationToken cancellationToken)
    {
        var filas = await (
            from p in productos.AsNoTracking()
            join presentacion in contexto.Presentaciones on p.Id equals presentacion.ProductoId
            join c in contexto.Categorias on p.CategoriaId equals c.Id into categorias
            from c in categorias.DefaultIfEmpty()
            orderby p.NombreBusqueda
            select new
            {
                p.Id,
                PresentacionId = presentacion.Id,
                presentacion.Codigo,
                p.Nombre,
                Categoria = c != null ? c.Nombre : null,
                presentacion.Costo,
                p.PrecioVenta,
                presentacion.StockActual,
                p.StockMinimo,
                p.ImagenId,
                p.Activo,
                p.FechaCreacion,
            }).ToListAsync(cancellationToken);

        return [.. filas.Select(f => (f.PresentacionId, f.FechaCreacion, new ProductoResumen(
            f.Id, f.Codigo, f.Nombre, f.Categoria, f.Costo.Valor, f.PrecioVenta.Valor, f.StockActual, f.StockMinimo,
            f.ImagenId, f.Activo)))];
    }
}
