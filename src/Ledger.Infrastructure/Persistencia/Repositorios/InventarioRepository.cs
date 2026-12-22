using Ledger.Application.Inventario;
using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

public sealed class InventarioRepository(IDbContextFactory<LedgerDbContext> fabrica) : IInventarioRepository
{
    public async Task RegistrarMovimientoAsync(
        Producto producto, MovimientoInventario movimiento, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Productos.Update(producto);
        contexto.MovimientosInventario.Add(movimiento);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MovimientoDeKardex>> ListarMovimientosAsync(
        Guid productoId, DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var movimientos = DelProducto(contexto, productoId);
        if (hasta is DateOnly fin)
        {
            var antesDe = fin.AddDays(1).ToDateTime(TimeOnly.MinValue);
            movimientos = movimientos.Where(m => m.Fecha < antesDe);
        }

        if (desde is not DateOnly inicio)
        {
            return await LeerAsync(movimientos, null, cancellationToken);
        }

        var desdeFecha = inicio.ToDateTime(TimeOnly.MinValue);
        var previo = await DelProducto(contexto, productoId)
            .Where(m => m.Fecha < desdeFecha)
            .Select(m => (Money?)m.CostoPromedioResultante)
            .FirstOrDefaultAsync(cancellationToken);
        return await LeerAsync(movimientos.Where(m => m.Fecha >= desdeFecha), previo, cancellationToken);
    }

    public async Task<int> StockAntesDeAsync(Guid productoId, DateOnly fecha, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var desde = fecha.ToDateTime(TimeOnly.MinValue);
        return await DelProducto(contexto, productoId)
            .Where(m => m.Fecha < desde)
            .Select(m => m.StockResultante)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MovimientoDeKardex>> UltimosMovimientosAsync(
        Guid productoId, int cantidad, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);

        // Uno de más: el último que se muestra saca de él su costo anterior.
        var leidos = await LeerAsync(DelProducto(contexto, productoId).Take(cantidad + 1), null, cancellationToken);
        return [.. leidos.Take(cantidad)];
    }

    // Del más reciente al más antiguo.
    private static IQueryable<MovimientoInventario> DelProducto(LedgerDbContext contexto, Guid productoId) =>
        contexto.MovimientosInventario.AsNoTracking()
            .Where(m => m.Presentacion.ProductoId == productoId)
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.Id);

    // El costo anterior de cada movimiento es el que dejó el siguiente de la lista; el del último llega de afuera.
    private static async Task<IReadOnlyList<MovimientoDeKardex>> LeerAsync(
        IQueryable<MovimientoInventario> movimientos, Money? costoPrevio, CancellationToken cancellationToken)
    {
        var filas = await movimientos
            .Select(m => new
            {
                m.Fecha, m.Tipo, m.Cantidad, m.StockResultante, m.CostoPromedioResultante, m.Motivo,
                NumeroCompra = m.Compra == null ? (int?)null : m.Compra.Numero,
                NumeroVenta = m.Venta == null ? (int?)null : m.Venta.Numero,
                Proveedor = m.Compra == null ? null : m.Compra.Proveedor.Nombre,
                Cliente = m.Venta == null || m.Venta.Cliente == null ? null : m.Venta.Cliente.Nombre,
            })
            .ToListAsync(cancellationToken);

        return [.. filas.Select((f, i) => new MovimientoDeKardex(
            f.Fecha, f.Tipo, f.Cantidad, f.StockResultante, f.Motivo, f.NumeroCompra, f.NumeroVenta,
            f.CostoPromedioResultante.Valor,
            (i + 1 < filas.Count ? filas[i + 1].CostoPromedioResultante : costoPrevio)?.Valor,
            f.Proveedor ?? f.Cliente))];
    }
}
