using Ledger.Domain.Common;
using Ledger.Domain.Compras;
using Ledger.Domain.Inventario;
using Ledger.Domain.Ventas;

namespace Ledger.Domain.Productos;

public sealed record DatosDeProducto(
    string? Codigo, string? Nombre, Guid? CategoriaId, Money Costo, Money PrecioVenta, int? StockMinimo);

// Un producto es un modelo con su stock total (sin variantes, RF-PRO-09).
// El stock solo cambia con movimientos de inventario; nunca se edita directamente.
public sealed class Producto : Entidad
{
    public const int LongitudMaximaCodigo = 30;
    public const int LongitudMaximaNombre = 120;

    private Producto()
    {
        Nombre = string.Empty;
        NombreBusqueda = string.Empty;
    }

    public string? Codigo { get; private set; }

    public string Nombre { get; private set; }

    public string NombreBusqueda { get; private set; }

    public Guid? CategoriaId { get; private set; }

    // En pantalla se llama "Precio real": lo que le cuesta el producto al negocio.
    public Money Costo { get; private set; }

    public Money PrecioVenta { get; private set; }

    public int StockActual { get; private set; }

    public int? StockMinimo { get; private set; }

    public string? ImagenId { get; private set; }

    public bool Activo { get; private set; }

    public DateTime FechaCreacion { get; private set; }

    public DateTime FechaModificacion { get; private set; }

    public bool PrecioMenorQueCosto => EsPrecioMenorQueCosto(Costo, PrecioVenta);

    public bool StockBajo => EsStockBajo(StockActual, StockMinimo);

    public static bool EsPrecioMenorQueCosto(Money costo, Money precioVenta) => precioVenta < costo;

    public static bool EsStockBajo(int stockActual, int? stockMinimo) =>
        stockMinimo is int minimo && stockActual <= minimo;

    public static Resultado<Producto> Crear(DatosDeProducto datos, DateTime fecha)
    {
        var producto = new Producto { Activo = true, FechaCreacion = fecha };
        var resultado = producto.Actualizar(datos, fecha);
        return resultado.EsExitoso ? Resultado.Exito(producto) : Resultado.Fallo<Producto>(resultado.Error!);
    }

    // Con unidades en la tienda, cambiar el precio real a mano cambia lo que vale el inventario: queda en el kardex
    // como un movimiento sin unidades, en vez de cambiar en silencio (ADR-0016).
    public Resultado<MovimientoInventario?> Actualizar(DatosDeProducto datos, DateTime fecha)
    {
        ArgumentNullException.ThrowIfNull(datos);

        var validacion = Validar(datos);
        if (!validacion.EsExitoso)
        {
            return Resultado.Fallo<MovimientoInventario?>(validacion.Error!);
        }

        bool cambiaElValorDelInventario = StockActual > 0 && datos.Costo != Costo;
        Codigo = string.IsNullOrWhiteSpace(datos.Codigo) ? null : datos.Codigo.Trim();
        Nombre = datos.Nombre!.Trim();
        NombreBusqueda = TextoDeBusqueda.Normalizar(Nombre);
        CategoriaId = datos.CategoriaId;
        Costo = datos.Costo;
        PrecioVenta = datos.PrecioVenta;
        StockMinimo = datos.StockMinimo;
        FechaModificacion = fecha;
        return Resultado.Exito(
            cambiaElValorDelInventario ? Mover(TipoMovimiento.AjusteDeCosto, 0, Costo, fecha, null) : null);
    }

    public Resultado<MovimientoInventario> RegistrarStockInicial(int cantidad, DateTime fecha)
    {
        if (cantidad <= 0)
        {
            return Resultado.Fallo<MovimientoInventario>("El stock inicial debe ser mayor que cero.");
        }

        if (StockActual != 0)
        {
            return Resultado.Fallo<MovimientoInventario>("El producto ya tiene stock registrado.");
        }

        return Resultado.Exito(Mover(TipoMovimiento.StockInicial, cantidad, Costo, fecha, null));
    }

    // Corrección manual del stock (daño, pérdida, conteo físico...). Positivo entra, negativo sale.
    public Resultado<MovimientoInventario> Ajustar(int cantidad, string? motivo, DateTime fecha)
    {
        if (cantidad == 0)
        {
            return Resultado.Fallo<MovimientoInventario>("Escriba cuántas unidades entran o salen.");
        }

        if (string.IsNullOrWhiteSpace(motivo))
        {
            return Resultado.Fallo<MovimientoInventario>("Escriba el motivo del ajuste.");
        }

        if (motivo.Trim().Length > MovimientoInventario.LongitudMaximaMotivo)
        {
            return Resultado.Fallo<MovimientoInventario>(
                $"El motivo no puede tener más de {MovimientoInventario.LongitudMaximaMotivo} caracteres.");
        }

        if (StockActual + cantidad < 0)
        {
            return Resultado.Fallo<MovimientoInventario>(
                $"No se pueden sacar {-cantidad} unidades: solo hay {StockActual}.");
        }

        var tipo = cantidad > 0 ? TipoMovimiento.AjustePositivo : TipoMovimiento.AjusteNegativo;
        return Resultado.Exito(Mover(tipo, cantidad, Costo, fecha, motivo.Trim()));
    }

    // Costo promedio ponderado (RF-COM-02): (stock × costo actual + comprado × costo de compra) ÷ stock nuevo.
    internal MovimientoInventario RegistrarEntradaDeCompra(int cantidad, Money costoUnitario, Compra compra, DateTime fecha)
    {
        Costo = PromediarCosto(cantidad, costoUnitario);
        return Mover(TipoMovimiento.EntradaCompra, cantidad, costoUnitario, fecha, null, compra);
    }

    internal bool PuedeRevertirCompra(int cantidad) => StockActual >= cantidad;

    // Si nada cambió el precio real después de la compra, vuelve exactamente al de antes. Si otra compra lo
    // cambió, se descuenta esta del promedio; y si eso no es posible (sin stock o daría negativo), se conserva.
    internal MovimientoInventario RevertirEntradaDeCompra(CompraLinea linea, Compra compra, DateTime fecha, string motivo)
    {
        int restante = StockActual - linea.Cantidad;
        if (Costo == linea.CostoResultante)
        {
            Costo = linea.CostoAnterior;
        }
        else if (restante > 0)
        {
            decimal costo = ((StockActual * Costo.Valor) - (linea.Cantidad * linea.CostoUnitarioFinal.Valor)) / restante;
            if (costo >= 0)
            {
                Costo = Money.De(costo);
            }
        }

        return Mover(
            TipoMovimiento.ReversionAnulacionCompra, -linea.Cantidad, linea.CostoUnitarioFinal, fecha, motivo, compra);
    }

    // Sale al precio real del momento: es el costo de lo vendido que usa el balance.
    internal MovimientoInventario RegistrarSalidaDeVenta(int cantidad, Venta venta, DateTime fecha) =>
        Mover(TipoMovimiento.SalidaVenta, -cantidad, Costo, fecha, null, venta: venta);

    // Al anular una venta las unidades vuelven con el costo con que salieron, promediado con el stock actual.
    internal MovimientoInventario RegistrarDevolucionDeVenta(VentaLinea linea, Venta venta, DateTime fecha, string motivo)
    {
        Costo = PromediarCosto(linea.Cantidad, linea.CostoUnitario);
        return Mover(
            TipoMovimiento.DevolucionAnulacionVenta, linea.Cantidad, linea.CostoUnitario, fecha, motivo, venta: venta);
    }

    private Money PromediarCosto(int cantidad, Money costoUnitario) =>
        StockActual == 0
            ? costoUnitario
            : Money.De(((StockActual * Costo.Valor) + (cantidad * costoUnitario.Valor)) / (StockActual + cantidad));

    public void CambiarImagen(string? imagenId, DateTime fecha)
    {
        ImagenId = imagenId;
        FechaModificacion = fecha;
    }

    public void Activar() => Activo = true;

    public void Desactivar() => Activo = false;

    // Único punto donde cambia el stock: siempre queda un movimiento que lo explica.
    private MovimientoInventario Mover(
        TipoMovimiento tipo,
        int cantidad,
        Money costoUnitario,
        DateTime fecha,
        string? motivo,
        Compra? compra = null,
        Venta? venta = null)
    {
        StockActual += cantidad;
        return new MovimientoInventario(this, tipo, cantidad, costoUnitario, fecha, motivo, compra, venta);
    }

    private static Resultado Validar(DatosDeProducto datos)
    {
        if (string.IsNullOrWhiteSpace(datos.Nombre))
        {
            return Resultado.Fallo("Escriba el nombre del producto.");
        }

        if (datos.Nombre.Trim().Length > LongitudMaximaNombre)
        {
            return Resultado.Fallo($"El nombre no puede tener más de {LongitudMaximaNombre} caracteres.");
        }

        if (datos.Codigo?.Trim().Length > LongitudMaximaCodigo)
        {
            return Resultado.Fallo($"El código no puede tener más de {LongitudMaximaCodigo} caracteres.");
        }

        if (datos.Costo < Money.Cero || datos.PrecioVenta < Money.Cero)
        {
            return Resultado.Fallo("El precio real y el precio de venta no pueden ser negativos.");
        }

        return datos.StockMinimo < 0
            ? Resultado.Fallo("El stock mínimo no puede ser negativo.")
            : Resultado.Exito();
    }
}
