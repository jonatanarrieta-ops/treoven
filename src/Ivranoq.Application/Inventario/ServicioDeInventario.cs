using Ivranoq.Application.Productos;
using Ivranoq.Domain.Common;
using Ivranoq.Domain.Inventario;
using Ivranoq.Domain.Productos;

namespace Ivranoq.Application.Inventario;

public sealed record MovimientoDeKardex(
    DateTime Fecha,
    TipoMovimiento Tipo,
    int Cantidad,
    int StockResultante,
    string? Motivo,
    int? NumeroCompra,
    int? NumeroVenta,
    decimal CostoResultante,
    decimal? CostoAnterior,
    string? Contraparte);

public sealed record KardexDeProducto(ProductoDetalle Producto, int StockAlEmpezar, IReadOnlyList<MovimientoDeKardex> Movimientos);

public interface IInventarioRepository
{
    Task RegistrarMovimientoAsync(
        Producto producto, MovimientoInventario movimiento, CancellationToken cancellationToken);

    Task<IReadOnlyList<MovimientoDeKardex>> ListarMovimientosAsync(
        Guid productoId, DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken);

    Task<int> StockAntesDeAsync(Guid productoId, DateOnly fecha, CancellationToken cancellationToken);

    Task<IReadOnlyList<MovimientoDeKardex>> UltimosMovimientosAsync(
        Guid productoId, int cantidad, CancellationToken cancellationToken);
}

public interface IServicioDeInventario
{
    Task<KardexDeProducto?> ConsultarKardexAsync(
        Guid productoId, DateOnly? desde = null, DateOnly? hasta = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MovimientoDeKardex>> UltimosMovimientosAsync(
        Guid productoId, int cantidad, CancellationToken cancellationToken = default);

    Task<Resultado> AjustarAsync(
        Guid productoId, int cantidad, string? motivo, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeInventario(
    IProductoRepository productos, IInventarioRepository inventario, TimeProvider reloj) : IServicioDeInventario
{
    public async Task<KardexDeProducto?> ConsultarKardexAsync(
        Guid productoId, DateOnly? desde = null, DateOnly? hasta = null, CancellationToken cancellationToken = default)
    {
        var producto = await productos.ObtenerDetalleAsync(productoId, cancellationToken);
        if (producto is null)
        {
            return null;
        }

        var movimientos = await inventario.ListarMovimientosAsync(productoId, desde, hasta, cancellationToken);
        int alEmpezar = movimientos.Count > 0
            ? movimientos[^1].StockResultante - movimientos[^1].Cantidad
            : desde is DateOnly inicio ? await inventario.StockAntesDeAsync(productoId, inicio, cancellationToken) : 0;
        return new KardexDeProducto(producto, alEmpezar, movimientos);
    }

    public Task<IReadOnlyList<MovimientoDeKardex>> UltimosMovimientosAsync(
        Guid productoId, int cantidad, CancellationToken cancellationToken = default) =>
        inventario.UltimosMovimientosAsync(productoId, cantidad, cancellationToken);

    public async Task<Resultado> AjustarAsync(
        Guid productoId, int cantidad, string? motivo, CancellationToken cancellationToken = default)
    {
        var producto = await productos.ObtenerAsync(productoId, cancellationToken);
        if (producto is null)
        {
            return Resultado.Fallo(ServicioDeProductos.NoExiste);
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
