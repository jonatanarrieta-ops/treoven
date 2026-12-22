using System.Globalization;
using Ledger.Application.Inventario;
using Ledger.Application.Productos;
using Ledger.Desktop.Inventario;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Clientes;
using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using ImagenesFalsas = Ledger.Desktop.Tests.Ventas.Vender.ImagenesFalsas;
using RelojFijo = Ledger.Desktop.Tests.Ventas.Lista.RelojFijo;

namespace Ledger.Desktop.Tests.Inventario;

// La página de movimientos de un producto con sus dobles, para el ViewModel y para la página.
internal sealed class KardexDePrueba
{
    public static readonly DateTime Ahora = new(2026, 12, 22, 16, 30, 0);

    public KardexDePrueba(bool ajustar = false)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        PorAbrir.Pedir(Inventario.Producto.Id, ajustar);
        var reloj = new RelojFijo(new DateTimeOffset(Ahora, TimeSpan.FromHours(-5)));
        ViewModel = new KardexViewModel(
            Inventario,
            new ImagenesFalsas(),
            Dialogos,
            Navegador,
            PorAbrir,
            new AjusteDeStockViewModel(Inventario, reloj),
            reloj);
    }

    public InventarioFalso Inventario { get; } = new();

    public DialogosFalsos Dialogos { get; } = new();

    public NavegadorFalso Navegador { get; } = new();

    public ProductoPorAbrir PorAbrir { get; } = new();

    public KardexViewModel ViewModel { get; }
}

// Un solo producto. Los ajustes pasan por las reglas del dominio, como en el servicio de verdad.
internal sealed class InventarioFalso : IServicioDeInventario
{
    public ProductoDetalle Producto { get; set; } = new(
        Guid.CreateVersion7(), "JE-001", "Jean clásico azul", null, "Jeans", 52_592m, 89_000m, 26, 6, null, true, false);

    // Del más reciente al más antiguo; en principio, los de la plantilla aprobada.
    public List<MovimientoDeKardex> Movimientos { get; } =
    [
        De(TipoMovimiento.SalidaVenta, -2, 26, new DateTime(2026, 12, 22, 10, 14, 0), 52_592m, 52_592m, venta: 31, contraparte: "Laura"),
        De(TipoMovimiento.EntradaCompra, 20, 28, new DateTime(2026, 12, 21, 9, 0, 0), 52_592m, 50_000m, compra: 12, contraparte: "Textiles del Norte"),
        De(TipoMovimiento.SalidaVenta, -1, 8, new DateTime(2026, 12, 19, 16, 40, 0), venta: 27),
        De(TipoMovimiento.DevolucionAnulacionVenta, 1, 9, new DateTime(2026, 12, 19, 11, 0, 0), venta: 24, motivo: "Error"),
        De(TipoMovimiento.AjusteNegativo, -1, 8, new DateTime(2026, 12, 15, 9, 20, 0), motivo: "Cierre dañado"),
        De(TipoMovimiento.SalidaVenta, -6, 9, new DateTime(2026, 11, 28, 15, 15, 0), venta: 11),
        De(TipoMovimiento.StockInicial, 15, 15, new DateTime(2026, 11, 20, 8, 0, 0), anterior: null),
    ];

    public bool Existe { get; set; } = true;

    // Con una tarea pendiente, el servicio sigue "trabajando" hasta que la prueba la termine.
    public Task Guardado { get; set; } = Task.CompletedTask;

    public Func<Task> AlConsultar { get; set; } = () => Task.CompletedTask;

    public List<(DateOnly? Desde, DateOnly? Hasta)> Consultas { get; } = [];

    public List<(Guid Producto, int Cantidad, string? Motivo)> Ajustes { get; } = [];

    public static MovimientoDeKardex De(
        TipoMovimiento tipo,
        int cantidad,
        int queda,
        DateTime fecha,
        decimal costo = 50_000m,
        decimal? anterior = 50_000m,
        int? compra = null,
        int? venta = null,
        string? contraparte = null,
        string? motivo = null) =>
        new(fecha, tipo, cantidad, queda, motivo, compra, venta, costo, anterior, contraparte);

    public async Task<KardexDeProducto?> ConsultarKardexAsync(
        Guid productoId, DateOnly? desde = null, DateOnly? hasta = null, CancellationToken cancellationToken = default)
    {
        Consultas.Add((desde, hasta));
        var producto = Producto;
        var movimientos = Movimientos
            .Where(m => (desde is not { } d || DateOnly.FromDateTime(m.Fecha) >= d) && (hasta is not { } h || DateOnly.FromDateTime(m.Fecha) <= h))
            .ToList();
        int alEmpezar = movimientos.Count > 0
            ? movimientos[^1].StockResultante - movimientos[^1].Cantidad
            : Movimientos.FirstOrDefault(m => DateOnly.FromDateTime(m.Fecha) < desde)?.StockResultante ?? 0;
        await AlConsultar();
        return Existe && productoId == producto.Id ? new KardexDeProducto(producto, alEmpezar, movimientos) : null;
    }

    public Task<IReadOnlyList<MovimientoDeKardex>> UltimosMovimientosAsync(
        Guid productoId, int cantidad, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public async Task<Resultado> AjustarAsync(
        Guid productoId, int cantidad, string? motivo, CancellationToken cancellationToken = default)
    {
        Ajustes.Add((productoId, cantidad, motivo));
        await Guardado;
        var enTienda = Domain.Productos.Producto.Crear(
            new DatosDeProducto(null, Producto.Nombre, null, Money.De(Producto.Costo), Money.De(Producto.PrecioVenta), null),
            KardexDePrueba.Ahora).Valor;
        enTienda.RegistrarStockInicial(Producto.StockActual, KardexDePrueba.Ahora);
        var ajuste = enTienda.Ajustar(cantidad, motivo, KardexDePrueba.Ahora);
        if (!ajuste.EsExitoso)
        {
            return Resultado.Fallo(ajuste.Error!);
        }

        Producto = Producto with { StockActual = enTienda.StockActual };
        Movimientos.Insert(0, De(
            ajuste.Valor.Tipo, cantidad, enTienda.StockActual, KardexDePrueba.Ahora, Producto.Costo, Producto.Costo, motivo: ajuste.Valor.Motivo));
        return Resultado.Exito();
    }
}
