using Ledger.Application.Productos;
using Ledger.Domain.Ventas;

namespace Ledger.Application.Ventas;

public enum EstadoVenta
{
    Pagada = 1,
    ConSaldo = 2,
    Anulada = 3,
}

// Estado nulo = todas, también las anuladas (los totales nunca las cuentan). Texto = número de venta o parte del nombre del cliente.
public sealed record FiltroVentas(
    string? Texto = null, EstadoVenta? Estado = null, DateOnly? Desde = null, DateOnly? Hasta = null, Guid? ClienteId = null);

// Muestra: los primeros productos de la venta, para sus fotos. Son tres como máximo.
public sealed record VentaResumen(
    Guid Id,
    int Numero,
    DateTime Fecha,
    string? Cliente,
    string Canal,
    CondicionDePago Condicion,
    string Productos,
    decimal Bruto,
    decimal Comision,
    decimal Saldo,
    bool Anulada,
    IReadOnlyList<ProductoDeMuestra> Muestra)
{
    public decimal Abonado => Bruto - Saldo;

    public EstadoVenta Estado => Anulada ? EstadoVenta.Anulada : Saldo > 0 ? EstadoVenta.ConSaldo : EstadoVenta.Pagada;
}

// Lo vendido es del filtro; lo que se debe es de toda la cartera, sin importar fechas.
public sealed record ResultadoDeVentas(
    IReadOnlyList<VentaResumen> Ventas, decimal TotalVendido, decimal PorCobrar, int ClientesQueDeben);

public sealed record LineaVendida(Guid ProductoId, string Producto, int Cantidad, decimal PrecioUnitario, string? ImagenId)
{
    public decimal Subtotal => PrecioUnitario * Cantidad;
}

// Registrado: el momento real en que se anotó, aunque Fecha sea de otro día.
public sealed record PagoRegistrado(
    Guid Id,
    DateTime Fecha,
    DateTime Registrado,
    decimal Monto,
    string Metodo,
    Guid MetodoId,
    bool Anulado,
    DateTime? FechaAnulacion,
    string? MotivoAnulacion)
{
    // El de otro día guarda el inicio de ese día, no la hora en que se pagó.
    public bool ConHora => Fecha == Registrado;

    public bool EsDeLaVenta(VentaDetalle venta)
    {
        ArgumentNullException.ThrowIfNull(venta);
        return SeHizoAlVender(Registrado, venta.Fecha);
    }

    // El pago hecho al vender se registra con la misma hora de la venta.
    public static bool SeHizoAlVender(DateTime registrado, DateTime fechaDeLaVenta) => registrado == fechaDeLaVenta;
}

public sealed record VentaDetalle(
    Guid Id,
    int Numero,
    DateTime Fecha,
    string? Cliente,
    string? Contacto,
    string Canal,
    Guid CanalId,
    CondicionDePago Condicion,
    decimal Bruto,
    decimal PorcentajeComision,
    decimal Comision,
    decimal Saldo,
    bool Anulada,
    DateTime? FechaAnulacion,
    string? MotivoAnulacion,
    IReadOnlyList<LineaVendida> Lineas,
    IReadOnlyList<PagoRegistrado> Pagos,
    DateOnly? FechaAcordada)
{
    public decimal Neto => Bruto - Comision;

    public decimal Abonado => Bruto - Saldo;

    public EstadoVenta Estado => Anulada ? EstadoVenta.Anulada : Saldo > 0 ? EstadoVenta.ConSaldo : EstadoVenta.Pagada;
}

public interface IConsultaDeVentas
{
    Task<ResultadoDeVentas> BuscarAsync(FiltroVentas filtro, CancellationToken cancellationToken);

    // Si el negocio ha vendido algo alguna vez, sin contar lo anulado.
    Task<bool> HayVentasAsync(CancellationToken cancellationToken);

    Task<VentaDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken);
}

public interface IServicioDeConsultaDeVentas
{
    Task<ResultadoDeVentas> BuscarAsync(FiltroVentas filtro, CancellationToken cancellationToken = default);

    Task<bool> HayVentasAsync(CancellationToken cancellationToken = default);

    Task<VentaDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeConsultaDeVentas(IConsultaDeVentas consulta) : IServicioDeConsultaDeVentas
{
    public Task<ResultadoDeVentas> BuscarAsync(FiltroVentas filtro, CancellationToken cancellationToken = default) =>
        consulta.BuscarAsync(filtro, cancellationToken);

    public Task<bool> HayVentasAsync(CancellationToken cancellationToken = default) =>
        consulta.HayVentasAsync(cancellationToken);

    public Task<VentaDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken = default) =>
        consulta.ObtenerDetalleAsync(id, cancellationToken);
}
