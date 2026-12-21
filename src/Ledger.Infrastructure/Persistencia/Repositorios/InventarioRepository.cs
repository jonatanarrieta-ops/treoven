using Ledger.Application.Inventario;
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
        var movimientos = contexto.MovimientosInventario.AsNoTracking()
            .Where(m => m.Presentacion.ProductoId == productoId);

        if (desde is DateOnly inicio)
        {
            var desdeFecha = inicio.ToDateTime(TimeOnly.MinValue);
            movimientos = movimientos.Where(m => m.Fecha >= desdeFecha);
        }

        if (hasta is DateOnly fin)
        {
            var antesDe = fin.AddDays(1).ToDateTime(TimeOnly.MinValue);
            movimientos = movimientos.Where(m => m.Fecha < antesDe);
        }

        var filas = await movimientos
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.Id)
            .Select(m => new
            {
                m.Fecha, m.Tipo, m.Cantidad, m.CostoUnitario, m.StockResultante, m.Motivo,
                NumeroCompra = m.Compra == null ? (int?)null : m.Compra.Numero,
                NumeroVenta = m.Venta == null ? (int?)null : m.Venta.Numero,
            })
            .ToListAsync(cancellationToken);

        return [.. filas.Select(f => new MovimientoDeKardex(
            f.Fecha, f.Tipo, f.Cantidad, f.CostoUnitario.Valor, f.StockResultante, f.Motivo, f.NumeroCompra, f.NumeroVenta))];
    }
}
