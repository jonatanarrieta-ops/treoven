using System.Globalization;
using Ledger.Application.Inventario;
using Ledger.Application.Productos;
using Ledger.Desktop.Inventario;
using Ledger.Desktop.Productos;
using Ledger.Desktop.Tests.Ventas.Vender;
using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using RelojFijo = Ledger.Desktop.Tests.Ventas.Lista.RelojFijo;

namespace Ledger.Desktop.Tests.Productos;

// La bodega con sus dobles, para el ViewModel y para la página.
internal sealed class BodegaDePrueba
{
    public static readonly DateTime Hoy = new(2026, 12, 15, 10, 0, 0);

    public BodegaDePrueba()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var reloj = new RelojFijo(new DateTimeOffset(Hoy, TimeSpan.FromHours(-5)));
        Ficha = new FichaDeProductoViewModel(Inventario, new ImagenesFalsas(), Editor, Visor, reloj);
        ViewModel = new ProductosViewModel(Productos, new ImagenesFalsas(), Editor, Ficha, reloj);
    }

    public ProductosFalsos Productos { get; } = new();

    public MovimientosFalsos Inventario { get; } = new();

    public EditorFalso Editor { get; } = new();

    public VisorFalso Visor { get; } = new();

    public FichaDeProductoViewModel Ficha { get; }

    public ProductosViewModel ViewModel { get; }

    public static ProductoEnBodega Producto(
        string nombre,
        string? categoria = null,
        string? codigo = null,
        int stock = 10,
        int? minimo = null,
        decimal costo = 20_000m,
        decimal precio = 40_000m,
        bool activo = true,
        int? diasSinVender = null,
        int vendidas = 0,
        bool quieto = false) => new(
            new ProductoResumen(Guid.CreateVersion7(), codigo, nombre, categoria, costo, precio, stock, minimo, null, activo),
            Hoy.AddDays(-90),
            diasSinVender is int dias ? Hoy.AddDays(-dias) : null,
            vendidas,
            quieto);

    public ProductoEnBodega Agregar(ProductoEnBodega producto)
    {
        Productos.Bodega.Add(producto);
        return producto;
    }

    public void Cambiar(ProductoEnBodega antes, ProductoEnBodega despues) =>
        Productos.Bodega[Productos.Bodega.IndexOf(antes)] = despues;
}

internal sealed class MovimientosFalsos : IServicioDeInventario
{
    // Lo que contesta cada consulta; una prueba la cambia para demorarla.
    public Func<Guid, Task<IReadOnlyList<MovimientoDeKardex>>> AlConsultar { get; set; } =
        _ => Task.FromResult<IReadOnlyList<MovimientoDeKardex>>([]);

    public int UltimaCantidad { get; private set; }

    public static MovimientoDeKardex Movimiento(
        TipoMovimiento tipo, int cantidad, int queda, DateTime fecha, string? contraparte = null, string? motivo = null) =>
        new(fecha, tipo, cantidad, 20_000m, queda, motivo, 12, 31, 20_000m, null, contraparte);

    public Task<IReadOnlyList<MovimientoDeKardex>> UltimosMovimientosAsync(
        Guid productoId, int cantidad, CancellationToken cancellationToken = default)
    {
        UltimaCantidad = cantidad;
        return AlConsultar(productoId);
    }

    public Task<KardexDeProducto?> ConsultarKardexAsync(
        Guid productoId, DateOnly? desde = null, DateOnly? hasta = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<Resultado> AjustarAsync(Guid productoId, int cantidad, string? motivo, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}

internal sealed class EditorFalso : IEditorDeProductos
{
    public List<Guid?> Editados { get; } = [];

    // Lo que hace la persona en la ventana; nulo si la cierra sin guardar.
    public Action? AlGuardar { get; set; }

    public Task<bool> EditarAsync(Guid? productoId)
    {
        Editados.Add(productoId);
        AlGuardar?.Invoke();
        return Task.FromResult(AlGuardar is not null);
    }
}

internal sealed class VisorFalso : IVisorDeInventario
{
    public List<Guid> Abiertos { get; } = [];

    public Action? AlAjustar { get; set; }

    public Task<bool> AbrirAsync(Guid productoId)
    {
        Abiertos.Add(productoId);
        AlAjustar?.Invoke();
        return Task.FromResult(AlAjustar is not null);
    }
}
