using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;

namespace Ledger.Domain.Ventas;

public enum CondicionDePago
{
    Contado = 1,
    Credito = 2,
}

public sealed record LineaDeVenta(Producto Producto, int Cantidad, Money PrecioUnitario);

// Comision nula = la casilla "Aplicar comisión" no está marcada.
public sealed record DatosDeVenta(
    Cliente? Cliente,
    int CanalVentaId,
    CondicionDePago Condicion,
    Percentage? Comision,
    int? MetodoPagoId,
    Money AbonoInicial,
    IReadOnlyList<LineaDeVenta> Lineas);

public sealed partial class Venta : Entidad
{
    public const int LongitudMaximaMotivo = 200;

    private readonly List<VentaLinea> _lineas = [];
    private readonly List<Pago> _pagos = [];

    private Venta()
    {
    }

    public DateTime Fecha { get; private set; }

    public int? ClienteId { get; private set; }

    public Cliente? Cliente { get; private set; }

    public int CanalVentaId { get; private set; }

    public CondicionDePago Condicion { get; private set; }

    // Lo que el cliente paga por los productos (P-01): la comisión no lo cambia.
    public Money TotalBruto { get; private set; }

    public Percentage PorcentajeComision { get; private set; }

    public Money Comision { get; private set; }

    public Money Saldo { get; private set; }

    public bool Anulada { get; private set; }

    public DateTime? FechaAnulacion { get; private set; }

    public string? MotivoAnulacion { get; private set; }

    public Money Neto => TotalBruto - Comision;

    public IReadOnlyList<VentaLinea> Lineas => _lineas;

    public IReadOnlyList<Pago> Pagos => _pagos;

    public static Resultado<(Venta Venta, IReadOnlyList<MovimientoInventario> Movimientos)> Registrar(
        DatosDeVenta datos, DateTime ahora)
    {
        ArgumentNullException.ThrowIfNull(datos);

        var validacion = Validar(datos);
        if (!validacion.EsExitoso)
        {
            return Resultado.Fallo<(Venta, IReadOnlyList<MovimientoInventario>)>(validacion.Error!);
        }

        var bruto = datos.Lineas.Aggregate(Money.Cero, (total, l) => total + (l.PrecioUnitario * l.Cantidad));
        var porcentaje = datos.Comision ?? Percentage.Cero;
        var venta = new Venta
        {
            Fecha = ahora,
            Cliente = datos.Cliente,
            ClienteId = datos.Cliente?.Id is > 0 ? datos.Cliente.Id : null,
            CanalVentaId = datos.CanalVentaId,
            Condicion = datos.Condicion,
            TotalBruto = bruto,
            PorcentajeComision = porcentaje,
            Comision = porcentaje.AplicarA(bruto),
        };

        var movimientos = new List<MovimientoInventario>(datos.Lineas.Count);
        foreach (var linea in datos.Lineas)
        {
            venta._lineas.Add(new VentaLinea(linea.Producto, linea.Cantidad, linea.PrecioUnitario));
            movimientos.Add(linea.Producto.RegistrarSalidaDeVenta(linea.Cantidad, venta, ahora));
        }

        var pagoInicial = datos.Condicion == CondicionDePago.Contado ? bruto : datos.AbonoInicial;
        if (pagoInicial > Money.Cero)
        {
            venta._pagos.Add(new Pago(pagoInicial, datos.MetodoPagoId!.Value, ahora));
        }

        venta.Saldo = bruto - pagoInicial;
        return Resultado.Exito<(Venta, IReadOnlyList<MovimientoInventario>)>((venta, movimientos));
    }

    private static Resultado Validar(DatosDeVenta datos)
    {
        var lineas = datos.Lineas;
        if (lineas is null || lineas.Count == 0)
        {
            return Resultado.Fallo("Agregue al menos un producto a la venta.");
        }

        var repetido = lineas.GroupBy(l => l.Producto.Id).FirstOrDefault(g => g.Count() > 1);
        if (repetido is not null)
        {
            return Resultado.Fallo($"\"{repetido.First().Producto.Nombre}\" está dos veces: deje una sola línea con la cantidad total.");
        }

        foreach (var linea in lineas)
        {
            var validacion = ValidarLinea(linea);
            if (!validacion.EsExitoso)
            {
                return validacion;
            }
        }

        if (datos.Condicion == CondicionDePago.Credito && datos.Cliente is null)
        {
            return Resultado.Fallo("Una venta a crédito necesita el cliente: escriba su nombre.");
        }

        var bruto = lineas.Aggregate(Money.Cero, (total, l) => total + (l.PrecioUnitario * l.Cantidad));
        if (datos.Condicion == CondicionDePago.Credito)
        {
            if (datos.AbonoInicial < Money.Cero)
            {
                return Resultado.Fallo("El abono no puede ser negativo.");
            }

            if (datos.AbonoInicial > bruto)
            {
                return Resultado.Fallo("El abono no puede ser mayor que el total de la venta.");
            }
        }

        var pagoInicial = datos.Condicion == CondicionDePago.Contado ? bruto : datos.AbonoInicial;
        return pagoInicial > Money.Cero && datos.MetodoPagoId is null
            ? Resultado.Fallo("Elija el método de pago.")
            : Resultado.Exito();
    }

    private static Resultado ValidarLinea(LineaDeVenta linea)
    {
        var producto = linea.Producto;
        if (!producto.Activo)
        {
            return Resultado.Fallo($"\"{producto.Nombre}\" está inactivo y no se puede vender.");
        }

        if (linea.Cantidad <= 0)
        {
            return Resultado.Fallo("La cantidad de cada producto debe ser mayor que cero.");
        }

        if (linea.PrecioUnitario < Money.Cero)
        {
            return Resultado.Fallo("El precio de venta no puede ser negativo.");
        }

        return linea.Cantidad > producto.StockActual
            ? Resultado.Fallo(
                $"No hay suficiente stock de \"{producto.Nombre}\": hay {producto.StockActual} y se quieren vender {linea.Cantidad}.")
            : Resultado.Exito();
    }
}
