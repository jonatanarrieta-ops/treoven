using Ledger.Application.Productos;
using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;

namespace Ledger.Application.Inventario;

public sealed record MovimientoDeKardex(
    DateTime Fecha,
    TipoMovimiento Tipo,
    int Cantidad,
    decimal CostoUnitario,
    int StockResultante,
    string? Motivo,
    int? NumeroCompra = null,
    int? NumeroVenta = null);

public sealed record KardexDeProducto(
    Guid ProductoId, string? Codigo, string Nombre, int StockActual, IReadOnlyList<MovimientoDeKardex> Movimientos);

public interface IInventarioRepository
{
    // Guarda el producto con su stock nuevo y el movimiento que lo explica, en una sola transacción.
    Task RegistrarMovimientoAsync(
        Producto producto, MovimientoInventario movimiento, CancellationToken cancellationToken);

    // Del más reciente al más antiguo. Las fechas incluyen el día completo.
    Task<IReadOnlyList<MovimientoDeKardex>> ListarMovimientosAsync(
        Guid productoId, DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken);
}

public interface IServicioDeInventario
{
    Task<KardexDeProducto?> ConsultarKardexAsync(
        Guid productoId, DateOnly? desde = null, DateOnly? hasta = null, CancellationToken cancellationToken = default);

    Task<Resultado> AjustarAsync(
        Guid productoId, int cantidad, string? motivo, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeInventario(
    IProductoRepository productos, IInventarioRepository inventario, TimeProvider reloj) : IServicioDeInventario
{
    public async Task<KardexDeProducto?> ConsultarKardexAsync(
        Guid productoId, DateOnly? desde = null, DateOnly? hasta = null, CancellationToken cancellationToken = default)
    {
        if (desde > hasta)
        {
            (desde, hasta) = (hasta, desde);
        }

        var producto = await productos.ObtenerDetalleAsync(productoId, cancellationToken);
        if (producto is null)
        {
            return null;
        }

        var movimientos = await inventario.ListarMovimientosAsync(productoId, desde, hasta, cancellationToken);
        return new KardexDeProducto(producto.Id, producto.Codigo, producto.Nombre, producto.StockActual, movimientos);
    }

    public async Task<Resultado> AjustarAsync(
        Guid productoId, int cantidad, string? motivo, CancellationToken cancellationToken = default)
    {
        var producto = await productos.ObtenerAsync(productoId, cancellationToken);
        if (producto is null)
        {
            return Resultado.Fallo("El producto no existe.");
        }

        var ajuste = producto.Ajustar(cantidad, motivo, reloj.GetLocalNow().DateTime);
        if (!ajuste.EsExitoso)
        {
            return Resultado.Fallo(ajuste.Error!);
        }

        await inventario.RegistrarMovimientoAsync(producto, ajuste.Valor, cancellationToken);
        return Resultado.Exito();
    }
}
