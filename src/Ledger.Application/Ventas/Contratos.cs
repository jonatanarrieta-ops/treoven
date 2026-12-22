using Ledger.Application.Productos;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Ledger.Domain.Ventas;

namespace Ledger.Application.Ventas;

public sealed record LineaVentaNueva(Guid ProductoId, int Cantidad, decimal PrecioUnitario);

// PorcentajeComision nulo = la casilla "Aplicar comisión" no está marcada.
public sealed record NuevaVenta(
    string? Cliente,
    string? Contacto,
    Guid CanalVentaId,
    bool EsCredito,
    decimal? PorcentajeComision,
    Guid? MetodoPagoId,
    decimal AbonoInicial,
    IReadOnlyList<LineaVentaNueva> Lineas,
    DateOnly? FechaAcordada);

// Lo que se puede cambiar de una venta ya hecha (RF-CON-04). El método solo aplica a ventas de contado. Un contacto vacío
// deja el que tenga el cliente; para quitárselo hay que pedirlo con BorrarContacto.
public sealed record DatosDeVentaEditados(
    string? Cliente, string? Contacto, Guid CanalVentaId, Guid? MetodoPagoDeContado, DateOnly? FechaAcordada,
    bool BorrarContacto = false);

public sealed record ClienteResumen(Guid Id, string Nombre, string? Contacto);

public sealed record CanalResumen(Guid Id, string Nombre, bool EsVirtual);

public sealed record MetodoPagoResumen(Guid Id, string Nombre, bool EsEfectivo);

public sealed record OpcionesDeVenta(
    IReadOnlyList<CanalResumen> Canales,
    IReadOnlyList<OpcionDeLista> MetodosPago,
    IReadOnlyList<ClienteResumen> Clientes);

public interface IVentaRepository
{
    Task<IReadOnlyList<CanalResumen>> ListarCanalesActivosAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<MetodoPagoResumen>> ListarMetodosPagoActivosAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<ClienteResumen>> ListarClientesAsync(CancellationToken cancellationToken);

    Task<Cliente?> BuscarClienteAsync(string nombreBusqueda, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken);

    // Los productos de las líneas ya guardadas, por el Id de la presentación de cada línea.
    Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosPorPresentacionAsync(
        IEnumerable<Guid> presentacionIds, CancellationToken cancellationToken);

    // Venta, cliente, productos y movimientos en una sola transacción.
    Task RegistrarAsync(
        Venta venta,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken);

    // Con sus líneas, pagos y cliente.
    Task<Venta?> ObtenerAsync(Guid id, CancellationToken cancellationToken);

    // Guarda los cambios de una venta existente (y, al anularla, productos y movimientos) en una transacción.
    Task GuardarCambiosAsync(
        Venta venta,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken);
}
