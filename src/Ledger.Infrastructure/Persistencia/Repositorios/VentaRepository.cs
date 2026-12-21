using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Ledger.Domain.Ventas;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

public sealed class VentaRepository(IDbContextFactory<LedgerDbContext> fabrica) : IVentaRepository
{
    public async Task<IReadOnlyList<CanalResumen>> ListarCanalesActivosAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.CanalesVenta.AsNoTracking()
            .Where(c => c.Activo)
            .OrderBy(c => c.Orden)
            .Select(c => new CanalResumen(c.Id, c.Nombre, c.EsVirtual))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OpcionDeLista>> ListarMetodosPagoActivosAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.MetodosPago.AsNoTracking()
            .Where(m => m.Activo)
            .OrderBy(m => m.Orden)
            .Select(m => new OpcionDeLista(m.Id, m.Nombre))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ClienteResumen>> ListarClientesAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Clientes.AsNoTracking()
            .OrderBy(c => c.NombreBusqueda)
            .Select(c => new ClienteResumen(c.Id, c.Nombre, c.Contacto))
            .ToListAsync(cancellationToken);
    }

    public async Task<Cliente?> BuscarClienteAsync(string nombreBusqueda, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Clientes.AsNoTracking()
            .SingleOrDefaultAsync(c => c.NombreBusqueda == nombreBusqueda, cancellationToken);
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
        Venta venta,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        await using var transaccion = await contexto.Database.BeginTransactionAsync(cancellationToken);

        // Cliente y productos ya existentes se marcan antes de agregar la venta,
        // para que EF no intente insertarlos de nuevo al recorrer las relaciones.
        if (venta.Cliente is { } cliente)
        {
            await contexto.AgregarOActualizarAsync(cliente, cancellationToken);
        }

        // El número que ve la persona usuaria: uno más que el mayor, dentro de la misma transacción.
        venta.AsignarNumero((await contexto.Ventas.MaxAsync(v => (int?)v.Numero, cancellationToken) ?? 0) + 1);
        contexto.Productos.UpdateRange(productos);
        contexto.Ventas.Add(venta);
        contexto.MovimientosInventario.AddRange(movimientos);
        await contexto.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
    }

    public async Task<Venta?> ObtenerAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Ventas.AsNoTracking()
            .Include(v => v.Lineas)
            .Include(v => v.Pagos)
            .Include(v => v.Cliente)
            .AsSplitQuery()
            .SingleOrDefaultAsync(v => v.Id == id, cancellationToken);
    }

    public async Task GuardarCambiosAsync(
        Venta venta,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);

        // Update recorre la venta y marca todo como modificado; lo nuevo (cliente, abonos) se inserta.
        if (venta.Cliente is { } cliente)
        {
            await contexto.AgregarOActualizarAsync(cliente, cancellationToken);
        }

        contexto.Productos.UpdateRange(productos);
        contexto.Ventas.Update(venta);
        await contexto.InsertarLasNuevasAsync(venta.Pagos, cancellationToken);
        contexto.MovimientosInventario.AddRange(movimientos);
        await contexto.SaveChangesAsync(cancellationToken);
    }
}
