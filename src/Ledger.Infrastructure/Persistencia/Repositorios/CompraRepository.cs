using Ledger.Application.Compras;
using Ledger.Application.Productos;
using Ledger.Domain.Common;
using Ledger.Domain.Compras;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

public sealed class CompraRepository(IDbContextFactory<LedgerDbContext> fabrica) : ICompraRepository
{
    public async Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Proveedores.AsNoTracking()
            .OrderBy(p => p.NombreBusqueda)
            .Select(p => new OpcionDeLista(p.Id, p.Nombre))
            .ToListAsync(cancellationToken);
    }

    public async Task<Proveedor?> BuscarProveedorAsync(string nombreBusqueda, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Proveedores.AsNoTracking()
            .SingleOrDefaultAsync(p => p.NombreBusqueda == nombreBusqueda, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        var lista = ids.ToList();
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Productos.AsNoTracking()
            .Where(p => lista.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosPorPresentacionAsync(
        IEnumerable<Guid> presentacionIds, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.ObtenerProductosPorPresentacionAsync(presentacionIds, cancellationToken);
    }

    public async Task RegistrarAsync(
        Compra compra,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);

        // El orden importa: proveedor y productos ya existentes se marcan antes de agregar la compra,
        // para que EF no intente insertarlos de nuevo al recorrer las relaciones.
        await using var transaccion = await contexto.Database.BeginTransactionAsync(cancellationToken);
        await contexto.AgregarOActualizarAsync(compra.Proveedor, cancellationToken);

        // El número que ve la persona usuaria: uno más que el mayor, dentro de la misma transacción.
        compra.AsignarNumero((await contexto.Compras.MaxAsync(c => (int?)c.Numero, cancellationToken) ?? 0) + 1);
        contexto.Productos.UpdateRange(productos);
        contexto.Compras.Add(compra);
        contexto.MovimientosInventario.AddRange(movimientos);
        await contexto.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CompraResumen>> BuscarAsync(
        FiltroCompras filtro, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);

        var filas = await Filtrar(contexto, filtro)
            .OrderByDescending(c => c.Fecha)
            .ThenByDescending(c => c.Id)
            .Select(c => new
            {
                c.Id, c.Numero, c.Fecha, Proveedor = c.Proveedor.Nombre, c.CargosAdicionales, c.Anulada,
                Lineas = c.Lineas.OrderBy(l => l.Id).Select(l => new { l.PresentacionId, l.Cantidad, l.CostoUnitario }).ToList(),
            })
            .ToListAsync(cancellationToken);

        var productos = await contexto.LeerProductosAsync(
            [.. filas.SelectMany(f => f.Lineas).Select(l => l.PresentacionId).Distinct()], cancellationToken);
        return [.. filas.Select(f => new CompraResumen(
            f.Id,
            f.Numero,
            f.Fecha,
            f.Proveedor,
            MuestraDeProductos.Resumir([.. f.Lineas.Select(l => (productos[l.PresentacionId].Nombre, l.Cantidad))]),
            f.Lineas.Sum(l => l.Cantidad),
            f.Lineas.Sum(l => l.CostoUnitario.Valor * l.Cantidad) + f.CargosAdicionales.Valor,
            f.Anulada,
            [.. f.Lineas.Take(MuestraDeProductos.Maximo).Select(l => productos[l.PresentacionId])]))];
    }

    public async Task<bool> HayComprasAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Compras.AsNoTracking().AnyAsync(cancellationToken);
    }

    public async Task<CompraDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var compra = await contexto.Compras.AsNoTracking()
            .Include(c => c.Proveedor)
            .Include(c => c.Lineas)
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (compra is null)
        {
            return null;
        }

        var ids = compra.Lineas.Select(l => l.PresentacionId).ToList();
        var productos = await (
            from presentacion in contexto.Presentaciones.AsNoTracking()
            join producto in contexto.Productos on presentacion.ProductoId equals producto.Id
            where ids.Contains(presentacion.Id)
            select new { presentacion.Id, producto.Nombre, presentacion.Codigo, producto.ImagenId })
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        return new CompraDetalle(
            compra.Id,
            compra.Numero,
            compra.Fecha,
            compra.Proveedor.Nombre,
            compra.Proveedor.Contacto,
            compra.Nota,
            compra.CargosAdicionales.Valor,
            compra.Anulada,
            compra.FechaAnulacion,
            compra.MotivoAnulacion,
            [.. compra.Lineas.OrderBy(l => l.Id).Select(l => new LineaDetalle(
                productos[l.PresentacionId].Nombre,
                productos[l.PresentacionId].Codigo,
                l.Cantidad,
                l.CostoUnitario.Valor,
                l.CostoUnitarioFinal.Valor,
                productos[l.PresentacionId].ImagenId))]);
    }

    public async Task<Compra?> ObtenerAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Compras.AsNoTracking()
            .Include(c => c.Lineas)
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task AnularAsync(
        Compra compra,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Compras.Update(compra);
        contexto.Productos.UpdateRange(productos);
        contexto.MovimientosInventario.AddRange(movimientos);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<Compra> Filtrar(LedgerDbContext contexto, FiltroCompras filtro)
    {
        var compras = contexto.Compras.AsNoTracking();
        if (!filtro.IncluirAnuladas)
        {
            compras = compras.Where(c => !c.Anulada);
        }

        if (filtro.Desde is DateOnly desde)
        {
            compras = compras.Where(c => c.Fecha >= desde);
        }

        if (filtro.Hasta is DateOnly hasta)
        {
            compras = compras.Where(c => c.Fecha <= hasta);
        }

        string texto = TextoDeBusqueda.Normalizar(filtro.Texto);
        if (texto.Length > 0)
        {
            var presentaciones =
                from presentacion in contexto.Presentaciones
                join producto in contexto.Productos on presentacion.ProductoId equals producto.Id
                where producto.NombreBusqueda.Contains(texto)
                select presentacion.Id;
            compras = compras.Where(c =>
                c.Proveedor.NombreBusqueda.Contains(texto) || c.Lineas.Any(l => presentaciones.Contains(l.PresentacionId)));
        }

        return compras;
    }
}
