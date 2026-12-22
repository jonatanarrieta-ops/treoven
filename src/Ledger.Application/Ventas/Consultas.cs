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

public sealed record ProductoDeVenta(string Nombre, string? ImagenId);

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
    IReadOnlyList<ProductoDeVenta> Muestra)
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

public sealed record PagoRegistrado(
    Guid Id, DateTime Fecha, decimal Monto, string Metodo, Guid MetodoId, bool Anulado, string? MotivoAnulacion);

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
    public Task<ResultadoDeVentas> BuscarAsync(FiltroVentas filtro, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        return consulta.BuscarAsync(
            filtro.Desde > filtro.Hasta ? filtro with { Desde = filtro.Hasta, Hasta = filtro.Desde } : filtro,
            cancellationToken);
    }

    public Task<bool> HayVentasAsync(CancellationToken cancellationToken = default) =>
        consulta.HayVentasAsync(cancellationToken);

    public Task<VentaDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken = default) =>
        consulta.ObtenerDetalleAsync(id, cancellationToken);
}
