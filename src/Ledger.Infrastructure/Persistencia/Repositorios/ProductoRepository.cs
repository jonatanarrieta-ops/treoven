using Ledger.Application.Productos;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

public sealed class ProductoRepository(IDbContextFactory<LedgerDbContext> fabrica) : IProductoRepository
{
    public async Task<IReadOnlyList<ProductoResumen>> BuscarAsync(
        FiltroProductos filtro, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);

        var productos = contexto.Productos.AsNoTracking();
        if (!filtro.IncluirInactivos)
        {
            productos = productos.Where(p => p.Activo);
        }

        if (filtro.CategoriaId is Guid categoriaId)
        {
            productos = productos.Where(p => p.CategoriaId == categoriaId);
        }

        string texto = TextoDeBusqueda.Normalizar(filtro.Texto);
        if (texto.Length > 0)
        {
            string patron = $"%{EscaparLike(texto)}%";
            productos = productos.Where(p =>
                p.NombreBusqueda.Contains(texto)
                || p.Presentaciones.Any(x => x.Codigo != null && EF.Functions.Like(x.Codigo, patron, "\\")));
        }

        var filas = await (
            from p in productos
            join presentacion in contexto.Presentaciones on p.Id equals presentacion.ProductoId
            join c in contexto.Categorias on p.CategoriaId equals c.Id into categorias
            from c in categorias.DefaultIfEmpty()
            orderby p.NombreBusqueda
            select new
            {
                p.Id, presentacion.Codigo, p.Nombre, Categoria = c != null ? c.Nombre : null, presentacion.Costo,
                p.PrecioVenta, presentacion.StockActual, p.StockMinimo, p.ImagenId, p.Activo,
            }).ToListAsync(cancellationToken);

        return [.. filas.Select(f => new ProductoResumen(
            f.Id, f.Codigo, f.Nombre, f.Categoria, f.Costo.Valor, f.PrecioVenta.Valor, f.StockActual, f.StockMinimo,
            f.ImagenId, f.Activo))];
    }

    public async Task<ProductoDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var p = await contexto.Productos.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (p is null)
        {
            return null;
        }

        bool tieneHistorial = await TieneHistorialAsync(contexto, id, cancellationToken);
        return new ProductoDetalle(
            p.Id, p.Codigo, p.Nombre, p.CategoriaId, p.Costo.Valor, p.PrecioVenta.Valor, p.StockActual, p.StockMinimo,
            p.ImagenId, p.Activo, PuedeEliminarse: !tieneHistorial);
    }

    public async Task<Producto?> ObtenerAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Productos.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<bool> ExisteCodigoAsync(string codigo, Guid? exceptoId, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Presentaciones.AnyAsync(
            p => p.Codigo == codigo && (exceptoId == null || p.ProductoId != exceptoId), cancellationToken);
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

        // Solo llega aquí sin historial: lo único que puede tener es el stock inicial y cambios de precio real.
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
        LedgerDbContext contexto, Guid id, CancellationToken cancellationToken) =>
        contexto.MovimientosInventario.AnyAsync(
            m => m.Presentacion.ProductoId == id && m.Tipo != TipoMovimiento.StockInicial && m.Tipo != TipoMovimiento.AjusteDeCosto,
            cancellationToken);

    private static string EscaparLike(string texto) =>
        texto.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
