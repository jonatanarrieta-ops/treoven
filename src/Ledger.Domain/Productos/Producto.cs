using Ledger.Domain.Common;
using Ledger.Domain.Compras;
using Ledger.Domain.Inventario;
using Ledger.Domain.Ventas;

namespace Ledger.Domain.Productos;

public sealed record DatosDeProducto(
    string? Codigo, string? Nombre, Guid? CategoriaId, Money Costo, Money PrecioVenta, int? StockMinimo);

// Un producto es un modelo con sus presentaciones (RF-PRO-05). En la primera versión tiene exactamente una, creada con
// él y oculta en pantalla: su código, su stock y su precio real son los del producto.
// El stock solo cambia con movimientos de inventario; nunca se edita directamente.
public sealed class Producto : Entidad
{
    public const int LongitudMaximaCodigo = 30;
    public const int LongitudMaximaNombre = 120;

    private readonly List<Presentacion> _presentaciones = [];

    private Producto()
    {
        Nombre = string.Empty;
        NombreBusqueda = string.Empty;
    }

    public IReadOnlyList<Presentacion> Presentaciones => _presentaciones;

    public Presentacion PresentacionUnica =>
        _presentaciones.Count == 1
            ? _presentaciones[0]
            : throw new InvalidOperationException(
                $"El producto \"{Nombre}\" tiene {_presentaciones.Count} presentaciones y se esperaba una sola.");

    public string? Codigo => PresentacionUnica.Codigo;

    public string Nombre { get; private set; }

    public string NombreBusqueda { get; private set; }

    public Guid? CategoriaId { get; private set; }

    // En pantalla se llama "Precio real": lo que le cuesta el producto al negocio.
    public Money Costo => PresentacionUnica.Costo;

    public Money PrecioVenta { get; private set; }

    public int StockActual => PresentacionUnica.StockActual;

    public int? StockMinimo { get; private set; }

    public string? ImagenId { get; private set; }

    public bool Activo { get; private set; }

    public DateTime FechaCreacion { get; private set; }

    public DateTime FechaModificacion { get; private set; }

    public bool StockBajo => EsStockBajo(StockActual, StockMinimo);

    public static bool EsPrecioMenorQueCosto(Money costo, Money precioVenta) => precioVenta < costo;

    public static bool EsStockBajo(int stockActual, int? stockMinimo) =>
        stockMinimo is int minimo && stockActual <= minimo;

    public static Resultado<Producto> Crear(DatosDeProducto datos, DateTime fecha)
    {
        var producto = new Producto { Activo = true, FechaCreacion = fecha };
        producto._presentaciones.Add(new Presentacion(producto.Id));
        var resultado = producto.Actualizar(datos, fecha);
        return resultado.EsExitoso ? Resultado.Exito(producto) : Resultado.Fallo<Producto>(resultado.Error!);
    }

    // Con unidades en la tienda, cambiar el precio real a mano cambia lo que vale el inventario: queda en el kardex
    // como un movimiento sin unidades, en vez de cambiar en silencio (RF-PRO-04).
    public Resultado<MovimientoInventario?> Actualizar(DatosDeProducto datos, DateTime fecha)
    {
        ArgumentNullException.ThrowIfNull(datos);

        var validacion = Validar(datos);
        if (!validacion.EsExitoso)
        {
            return Resultado.Fallo<MovimientoInventario?>(validacion.Error!);
        }

        var presentacion = PresentacionUnica;
        bool cambiaElValorDelInventario = presentacion.StockActual > 0 && datos.Costo != presentacion.Costo;
        presentacion.CambiarCodigo(string.IsNullOrWhiteSpace(datos.Codigo) ? null : datos.Codigo.Trim());
        presentacion.CambiarCosto(datos.Costo);
        Nombre = datos.Nombre!.Trim();
        NombreBusqueda = TextoDeBusqueda.Normalizar(Nombre);
        CategoriaId = datos.CategoriaId;
        PrecioVenta = datos.PrecioVenta;
        StockMinimo = datos.StockMinimo;
        FechaModificacion = fecha;
        return Resultado.Exito(
            cambiaElValorDelInventario
                ? Mover(presentacion, TipoMovimiento.AjusteDeCosto, 0, presentacion.Costo, fecha, null)
                : null);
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

        return Resultado.Exito(Mover(PresentacionUnica, TipoMovimiento.StockInicial, cantidad, Costo, fecha, null));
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
        return Resultado.Exito(Mover(PresentacionUnica, tipo, cantidad, Costo, fecha, motivo.Trim()));
    }

    // El precio real queda en el costo promedio ponderado de la presentación (RF-COM-02).
    internal MovimientoInventario RegistrarEntradaDeCompra(int cantidad, Money costoUnitario, Compra compra, DateTime fecha)
    {
        var presentacion = PresentacionUnica;
        presentacion.PromediarCosto(cantidad, costoUnitario);
        return Mover(presentacion, TipoMovimiento.EntradaCompra, cantidad, costoUnitario, fecha, null, compra);
    }

    internal int UnidadesDe(Guid presentacionId) => PresentacionDe(presentacionId).StockActual;

    internal bool PuedeRevertirCompra(CompraLinea linea) => UnidadesDe(linea.PresentacionId) >= linea.Cantidad;

    internal MovimientoInventario RevertirEntradaDeCompra(CompraLinea linea, Compra compra, DateTime fecha, string motivo)
    {
        var presentacion = PresentacionDe(linea.PresentacionId);
        presentacion.DescontarCompraDelCosto(linea);
        return Mover(
            presentacion, TipoMovimiento.ReversionAnulacionCompra, -linea.Cantidad, linea.CostoUnitarioFinal, fecha, motivo,
            compra);
    }

    // Sale al precio real del momento: es el costo de lo vendido que usa el balance.
    internal MovimientoInventario RegistrarSalidaDeVenta(int cantidad, Venta venta, DateTime fecha) =>
        Mover(PresentacionUnica, TipoMovimiento.SalidaVenta, -cantidad, Costo, fecha, null, venta: venta);

    // Al anular una venta las unidades vuelven con el costo con que salieron, promediado con el stock actual.
    internal MovimientoInventario RegistrarDevolucionDeVenta(VentaLinea linea, Venta venta, DateTime fecha, string motivo)
    {
        var presentacion = PresentacionDe(linea.PresentacionId);
        presentacion.PromediarCosto(linea.Cantidad, linea.CostoUnitario);
        return Mover(
            presentacion, TipoMovimiento.DevolucionAnulacionVenta, linea.Cantidad, linea.CostoUnitario, fecha, motivo,
            venta: venta);
    }

    public void CambiarImagen(string? imagenId, DateTime fecha)
    {
        ImagenId = imagenId;
        FechaModificacion = fecha;
    }

    public void Activar() => Activo = true;

    public void Desactivar() => Activo = false;

    // Único punto donde cambia el stock: siempre queda un movimiento que lo explica.
    private static MovimientoInventario Mover(
        Presentacion presentacion,
        TipoMovimiento tipo,
        int cantidad,
        Money costoUnitario,
        DateTime fecha,
        string? motivo,
        Compra? compra = null,
        Venta? venta = null)
    {
        presentacion.SumarStock(cantidad);
        return new MovimientoInventario(presentacion, tipo, cantidad, costoUnitario, fecha, motivo, compra, venta);
    }

    private Presentacion PresentacionDe(Guid presentacionId) =>
        _presentaciones.SingleOrDefault(p => p.Id == presentacionId)
        ?? throw new InvalidOperationException($"La presentación {presentacionId} no es de \"{Nombre}\".");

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

        if (datos.Costo > Money.MaximoRegistrable)
        {
            return Resultado.Fallo("El precio real es demasiado grande. Revíselo.");
        }

        if (datos.PrecioVenta > Money.MaximoRegistrable)
        {
            return Resultado.Fallo("El precio de venta es demasiado grande. Revíselo.");
        }

        return datos.StockMinimo < 0
            ? Resultado.Fallo("El stock mínimo no puede ser negativo.")
            : Resultado.Exito();
    }
}
