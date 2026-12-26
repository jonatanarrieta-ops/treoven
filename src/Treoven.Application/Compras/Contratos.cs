using Treoven.Application.Productos;
using Treoven.Domain.Compras;
using Treoven.Domain.Inventario;
using Treoven.Domain.Productos;

namespace Treoven.Application.Compras;

public sealed record LineaNueva(Guid ProductoId, int Cantidad, decimal CostoUnitario);

public sealed record NuevaCompra(
    string? Proveedor,
    string? Contacto,
    DateOnly Fecha,
    string? Nota,
    decimal CargosAdicionales,
    IReadOnlyList<LineaNueva> Lineas);

public sealed record FiltroCompras(
    DateOnly? Desde = null, DateOnly? Hasta = null, string? Texto = null, bool IncluirAnuladas = false);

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
    string Producto, int Cantidad, decimal CostoUnitario, decimal CostoUnitarioFinal, string? ImagenId)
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

    Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosPorPresentacionAsync(
        IEnumerable<Guid> presentacionIds, CancellationToken cancellationToken);

    Task RegistrarAsync(
        Compra compra,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CompraResumen>> BuscarAsync(FiltroCompras filtro, CancellationToken cancellationToken);

    Task<bool> HayComprasAsync(CancellationToken cancellationToken);

    Task<CompraDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken);

    Task<Compra?> ObtenerAsync(Guid id, CancellationToken cancellationToken);

    // Cambio posterior: otra compra vigente registrada después, sin importar su fecha, o una anterior anulada después de esta.
    Task<IReadOnlySet<Guid>> ObtenerPresentacionesConCambioPosteriorAsync(Compra compra, CancellationToken cancellationToken);

    Task AnularAsync(
        Compra compra,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken);
}
