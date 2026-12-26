using Ivranoq.Application.Productos;
using Ivranoq.Domain.Inventario;
using Ivranoq.Domain.Productos;
using Ivranoq.Domain.Ventas;

namespace Ivranoq.Application.Ventas;

public sealed record LineaVentaNueva(Guid ProductoId, int Cantidad, decimal PrecioUnitario);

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

// Un contacto vacío deja el que tenga el cliente. Para quitárselo está BorrarContacto.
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

    Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosPorPresentacionAsync(
        IEnumerable<Guid> presentacionIds, CancellationToken cancellationToken);

    Task RegistrarAsync(
        Venta venta,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken);

    Task<Venta?> ObtenerAsync(Guid id, CancellationToken cancellationToken);

    Task GuardarCambiosAsync(
        Venta venta,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken);
}
