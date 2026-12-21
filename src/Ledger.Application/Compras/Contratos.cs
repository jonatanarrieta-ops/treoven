using Ledger.Application.Productos;
using Ledger.Domain.Compras;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;

namespace Ledger.Application.Compras;

public sealed record LineaNueva(int ProductoId, int Cantidad, decimal CostoUnitario);

public sealed record NuevaCompra(
    string? Proveedor,
    string? Contacto,
    DateOnly Fecha,
    string? Nota,
    decimal CargosAdicionales,
    IReadOnlyList<LineaNueva> Lineas);

public sealed record FiltroCompras(
    DateOnly? Desde = null, DateOnly? Hasta = null, int? ProveedorId = null, bool IncluirAnuladas = false);

public sealed record CompraResumen(
    int Id, DateOnly Fecha, string Proveedor, int Unidades, decimal Total, bool Anulada, string? Nota);

public sealed record LineaDetalle(string Producto, string? Codigo, int Cantidad, decimal CostoUnitario, decimal CostoUnitarioFinal)
{
    public decimal Subtotal => CostoUnitario * Cantidad;
}

public sealed record CompraDetalle(
    int Id,
    DateOnly Fecha,
    string Proveedor,
    string? Contacto,
    string? Nota,
    decimal CargosAdicionales,
    bool Anulada,
    DateTime? FechaAnulacion,
    string? MotivoAnulacion,
    IReadOnlyList<LineaDetalle> Lineas)
{
    public decimal Subtotal => Lineas.Sum(l => l.Subtotal);

    public decimal Total => Subtotal + CargosAdicionales;
}

public interface ICompraRepository
{
    Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken);

    Task<Proveedor?> BuscarProveedorAsync(string nombreBusqueda, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<int, Producto>> ObtenerProductosAsync(
        IEnumerable<int> ids, CancellationToken cancellationToken);

    // Compra, proveedor, productos y movimientos en una sola transacción.
    Task RegistrarAsync(
        Compra compra,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CompraResumen>> BuscarAsync(FiltroCompras filtro, CancellationToken cancellationToken);

    Task<CompraDetalle?> ObtenerDetalleAsync(int id, CancellationToken cancellationToken);

    Task<Compra?> ObtenerAsync(int id, CancellationToken cancellationToken);

    Task AnularAsync(
        Compra compra,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken);
}
