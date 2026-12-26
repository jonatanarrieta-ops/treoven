using Ivranoq.Domain.Common;
using Ivranoq.Domain.Compras;
using Ivranoq.Domain.Productos;
using Ivranoq.Domain.Ventas;

namespace Ivranoq.Domain.Inventario;

public enum TipoMovimiento
{
    StockInicial = 1,
    EntradaCompra = 2,
    SalidaVenta = 3,
    DevolucionAnulacionVenta = 4,
    ReversionAnulacionCompra = 5,
    AjustePositivo = 6,
    AjusteNegativo = 7,
    AjusteDeCosto = 8,
}

// La cantidad es positiva cuando entra mercancía y negativa cuando sale.
public sealed class MovimientoInventario : Entidad
{
    public const int LongitudMaximaMotivo = 200;

    internal MovimientoInventario(
        Presentacion presentacion,
        TipoMovimiento tipo,
        int cantidad,
        Money costoUnitario,
        DateTime fecha,
        string? motivo,
        Compra? compra = null,
        Venta? venta = null)
    {
        Presentacion = presentacion;
        PresentacionId = presentacion.Id;
        Compra = compra;
        Venta = venta;
        Tipo = tipo;
        Cantidad = cantidad;
        CostoUnitario = costoUnitario;
        StockResultante = presentacion.StockActual;
        CostoPromedioResultante = presentacion.Costo;
        Fecha = fecha;
        Motivo = motivo;
    }

    private MovimientoInventario()
    {
        Presentacion = null!;
    }

    public Guid PresentacionId { get; private set; }

    public Presentacion Presentacion { get; private set; }

    public Guid? CompraId { get; private set; }

    public Compra? Compra { get; private set; }

    public Guid? VentaId { get; private set; }

    public Venta? Venta { get; private set; }

    public TipoMovimiento Tipo { get; private set; }

    public int Cantidad { get; private set; }

    public Money CostoUnitario { get; private set; }

    public int StockResultante { get; private set; }

    // Con este costo y el stock resultante se sabe cuánto valía el inventario en cualquier fecha (RF-BAL-05).
    public Money CostoPromedioResultante { get; private set; }

    public DateTime Fecha { get; private set; }

    public string? Motivo { get; private set; }
}
