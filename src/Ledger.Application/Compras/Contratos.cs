using Ledger.Application.Productos;
using Ledger.Domain.Compras;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;

namespace Ledger.Application.Compras;

public sealed record LineaNueva(Guid ProductoId, int Cantidad, decimal CostoUnitario);

public sealed record NuevaCompra(
    string? Proveedor,
    string? Contacto,
    DateOnly Fecha,
    string? Nota,
    decimal CargosAdicionales,
    IReadOnlyList<LineaNueva> Lineas);

// Texto: parte del proveedor o de un producto, sin tildes ni mayúsculas.
public sealed record FiltroCompras(
    DateOnly? Desde = null, DateOnly? Hasta = null, string? Texto = null, bool IncluirAnuladas = false);

// Productos: el resumen en una línea. Muestra: los primeros, con su foto.
public sealed record CompraResumen(
    Guid Id,
    int Numero,
    DateOnly Fecha,
    string Proveedor,
    string Productos,
    int Unidades,
    decimal Total,
    bool Anulada,
    IReadOnlyList<ProductoDeMuestra> Muestra);

public sealed record LineaDetalle(
    string Producto, string? Codigo, int Cantidad, decimal CostoUnitario, decimal CostoUnitarioFinal, string? ImagenId)
{
    public decimal Subtotal => CostoUnitario * Cantidad;
}

public sealed record CompraDetalle(
    Guid Id,
    int Numero,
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
    public int Unidades => Lineas.Sum(l => l.Cantidad);

    public decimal Subtotal => Lineas.Sum(l => l.Subtotal);

    public decimal Total => Subtotal + CargosAdicionales;
}

public interface ICompraRepository
{
    Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken);

    Task<Proveedor?> BuscarProveedorAsync(string nombreBusqueda, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken);

    // Los productos de las líneas ya guardadas, por el Id de la presentación de cada línea.
    Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosPorPresentacionAsync(
        IEnumerable<Guid> presentacionIds, CancellationToken cancellationToken);

    // Compra, proveedor, productos y movimientos en una sola transacción.
    Task RegistrarAsync(
        Compra compra,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CompraResumen>> BuscarAsync(FiltroCompras filtro, CancellationToken cancellationToken);

    // También cuentan las anuladas.
    Task<bool> HayComprasAsync(CancellationToken cancellationToken);

    Task<CompraDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken);

    Task<Compra?> ObtenerAsync(Guid id, CancellationToken cancellationToken);

    Task AnularAsync(
        Compra compra,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken);
}
