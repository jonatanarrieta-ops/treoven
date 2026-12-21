using Ledger.Application.Compras;
using Ledger.Application.Productos;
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

        var compras = contexto.Compras.AsNoTracking();
        if (!filtro.IncluirAnuladas)
        {
            compras = compras.Where(c => !c.Anulada);
        }

        if (filtro.ProveedorId is Guid proveedorId)
        {
            compras = compras.Where(c => c.ProveedorId == proveedorId);
        }

        if (filtro.Desde is DateOnly desde)
        {
            compras = compras.Where(c => c.Fecha >= desde);
        }

        if (filtro.Hasta is DateOnly hasta)
        {
            compras = compras.Where(c => c.Fecha <= hasta);
        }

        var filas = await compras
            .OrderByDescending(c => c.Fecha)
            .ThenByDescending(c => c.Id)
            .Select(c => new
            {
                c.Id, c.Numero, c.Fecha, Proveedor = c.Proveedor.Nombre, c.CargosAdicionales, c.Anulada, c.Nota,
                Lineas = c.Lineas.Select(l => new { l.Cantidad, l.CostoUnitario }).ToList(),
            })
            .ToListAsync(cancellationToken);

        return [.. filas.Select(f => new CompraResumen(
            f.Id,
            f.Numero,
            f.Fecha,
            f.Proveedor,
            f.Lineas.Sum(l => l.Cantidad),
            f.Lineas.Sum(l => l.CostoUnitario.Valor * l.Cantidad) + f.CargosAdicionales.Valor,
            f.Anulada,
            f.Nota))];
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
            select new { presentacion.Id, producto.Nombre, presentacion.Codigo })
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
                l.CostoUnitarioFinal.Valor))]);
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
}
