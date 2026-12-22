using Ledger.Application.Inventario;
using Ledger.Application.Productos;
using Ledger.Application.Tests.Dobles;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;

namespace Ledger.Application.Tests.Inventario;

public sealed class ServicioDeInventarioTests
{
    private readonly ProductosEnMemoria _productos = new();
    private readonly InventarioEnMemoria _inventario = new();
    private readonly ServicioDeInventario _servicio;

    public ServicioDeInventarioTests() =>
        _servicio = new ServicioDeInventario(_productos, _inventario, TimeProvider.System);

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ajustar_GuardaElProductoYElMovimiento()
    {
        Guid id = await CrearProductoAsync(stock: 5);

        var resultado = await _servicio.AjustarAsync(id, -2, "Daño", Cancelacion);

        resultado.EsExitoso.ShouldBeTrue();
        _productos.Unico.StockActual.ShouldBe(3);
        var movimiento = _inventario.Registrados.Single();
        movimiento.Tipo.ShouldBe(TipoMovimiento.AjusteNegativo);
        movimiento.Motivo.ShouldBe("Daño");
    }

    [Fact]
    public async Task Ajustar_Invalido_NoGuardaNada()
    {
        Guid id = await CrearProductoAsync(stock: 1);

        var resultado = await _servicio.AjustarAsync(id, -5, "Pérdida", Cancelacion);

        resultado.Error.ShouldBe("No se pueden sacar 5 unidades: solo hay 1.");
        _inventario.Registrados.ShouldBeEmpty();
    }

    [Fact]
    public async Task Ajustar_ProductoInexistente_Falla()
    {
        (await _servicio.AjustarAsync(Guid.CreateVersion7(), 1, "Conteo", Cancelacion)).Error.ShouldBe("El producto no existe.");
    }

    [Fact]
    public async Task ConsultarKardex_TraeElProductoYSusMovimientos()
    {
        Guid id = await CrearProductoAsync(stock: 5);

        var kardex = (await _servicio.ConsultarKardexAsync(id, cancellationToken: Cancelacion))!;

        kardex.Producto.Nombre.ShouldBe("Libreta larga");
        kardex.Producto.StockActual.ShouldBe(5);
        _inventario.UltimaConsulta.ShouldBe((id, null, null));
    }

    [Fact]
    public async Task ConsultarKardex_ConMovimientos_ElStockAlEmpezarEsElDeAntesDelPrimero()
    {
        Guid id = await CrearProductoAsync(stock: 5);
        _inventario.Movimientos = [Movimiento(TipoMovimiento.SalidaVenta, -2, queda: 21), Movimiento(TipoMovimiento.EntradaCompra, 20, queda: 23)];

        var kardex = (await _servicio.ConsultarKardexAsync(id, new DateOnly(2026, 12, 1), cancellationToken: Cancelacion))!;

        kardex.StockAlEmpezar.ShouldBe(3);
    }

    [Fact]
    public async Task ConsultarKardex_PeriodoVacio_ElStockAlEmpezarEsElQueVeniaDeAntes()
    {
        Guid id = await CrearProductoAsync(stock: 5);
        var desde = new DateOnly(2026, 12, 1);
        _inventario.StockDeAntes = (desde, 7);

        (await _servicio.ConsultarKardexAsync(id, desde, null, Cancelacion))!.StockAlEmpezar.ShouldBe(7);

        // Sin fecha de inicio no hay nada antes: el producto todavía no tenía movimientos.
        (await _servicio.ConsultarKardexAsync(id, null, desde, Cancelacion))!.StockAlEmpezar.ShouldBe(0);
    }

    [Fact]
    public async Task ConsultarKardex_FechasAlReves_LasOrdena()
    {
        Guid id = await CrearProductoAsync(stock: 1);
        var desde = new DateOnly(2026, 12, 31);
        var hasta = new DateOnly(2026, 12, 1);

        await _servicio.ConsultarKardexAsync(id, desde, hasta, Cancelacion);

        _inventario.UltimaConsulta.ShouldBe((id, hasta, desde));
    }

    [Fact]
    public async Task ConsultarKardex_ProductoInexistente_DevuelveNulo()
    {
        (await _servicio.ConsultarKardexAsync(Guid.CreateVersion7(), cancellationToken: Cancelacion)).ShouldBeNull();
    }

    [Fact]
    public async Task UltimosMovimientos_PideSoloLosQueCaben()
    {
        var id = Guid.CreateVersion7();

        await _servicio.UltimosMovimientosAsync(id, 3, Cancelacion);

        _inventario.UltimosPedidos.ShouldBe((id, 3));
    }

    private async Task<Guid> CrearProductoAsync(int stock)
    {
        var servicio = new ServicioDeProductos(_productos, new BodegaFalsa(), new AlmacenDeImagenesFalso(), TimeProvider.System);
        var datos = new ProductoEditado(null, "Libreta larga", null, 15_600m, 48_000m, null);
        return (await servicio.CrearAsync(datos, stock, Cancelacion)).Valor;
    }

    private static MovimientoDeKardex Movimiento(TipoMovimiento tipo, int cantidad, int queda) =>
        new(new DateTime(2026, 12, 2), tipo, cantidad, queda, null, null, null, 15_600m, null, null);

    private sealed class InventarioEnMemoria : IInventarioRepository
    {
        public IReadOnlyList<MovimientoDeKardex> Movimientos { get; set; } = [];

        public (DateOnly Fecha, int Unidades) StockDeAntes { get; set; }

        public List<MovimientoInventario> Registrados { get; } = [];

        public (Guid, DateOnly?, DateOnly?)? UltimaConsulta { get; private set; }

        public (Guid, int)? UltimosPedidos { get; private set; }

        public Task<IReadOnlyList<MovimientoDeKardex>> UltimosMovimientosAsync(
            Guid productoId, int cantidad, CancellationToken cancellationToken)
        {
            UltimosPedidos = (productoId, cantidad);
            return Task.FromResult<IReadOnlyList<MovimientoDeKardex>>([]);
        }

        public Task RegistrarMovimientoAsync(
            Producto producto, MovimientoInventario movimiento, CancellationToken cancellationToken)
        {
            Registrados.Add(movimiento);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<MovimientoDeKardex>> ListarMovimientosAsync(
            Guid productoId, DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken)
        {
            UltimaConsulta = (productoId, desde, hasta);
            return Task.FromResult(Movimientos);
        }

        public Task<int> StockAntesDeAsync(Guid productoId, DateOnly fecha, CancellationToken cancellationToken) =>
            Task.FromResult(fecha == StockDeAntes.Fecha ? StockDeAntes.Unidades : 0);
    }
}
