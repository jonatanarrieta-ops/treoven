using Ledger.Application.Productos;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Ledger.Domain.Ventas;

namespace Ledger.Application.Ventas;

public sealed record LineaVentaNueva(int ProductoId, int Cantidad, decimal PrecioUnitario);

// PorcentajeComision nulo = la casilla "Aplicar comisión" no está marcada.
public sealed record NuevaVenta(
    string? Cliente,
    string? Contacto,
    int CanalVentaId,
    bool EsCredito,
    decimal? PorcentajeComision,
    int? MetodoPagoId,
    decimal AbonoInicial,
    IReadOnlyList<LineaVentaNueva> Lineas);

// Lo que se puede cambiar de una venta ya hecha (RF-CON-04). El método solo aplica a ventas de contado.
public sealed record DatosDeVentaEditados(string? Cliente, string? Contacto, int CanalVentaId, int? MetodoPagoDeContado);

public sealed record ClienteResumen(int Id, string Nombre, string? Contacto);

public sealed record CanalResumen(int Id, string Nombre, bool EsVirtual);

public sealed record OpcionesDeVenta(
    IReadOnlyList<CanalResumen> Canales,
    IReadOnlyList<OpcionDeLista> MetodosPago,
    IReadOnlyList<ClienteResumen> Clientes);

public interface IVentaRepository
{
    Task<IReadOnlyList<CanalResumen>> ListarCanalesActivosAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<OpcionDeLista>> ListarMetodosPagoActivosAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<ClienteResumen>> ListarClientesAsync(CancellationToken cancellationToken);

    Task<Cliente?> BuscarClienteAsync(string nombreBusqueda, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<int, Producto>> ObtenerProductosAsync(
        IEnumerable<int> ids, CancellationToken cancellationToken);

    // Venta, cliente, productos y movimientos en una sola transacción.
    Task RegistrarAsync(
        Venta venta,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken);

    // Con sus líneas, pagos y cliente.
    Task<Venta?> ObtenerAsync(int id, CancellationToken cancellationToken);

    // Guarda los cambios de una venta existente (y, al anularla, productos y movimientos) en una transacción.
    Task GuardarCambiosAsync(
        Venta venta,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken);
}
