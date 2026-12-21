using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Ledger.Infrastructure.Persistencia.Repositorios;

namespace Ledger.Infrastructure.Tests.Persistencia;

public sealed class InventarioRepositoryTests : IAsyncLifetime
{
    private static readonly DateTime Dia1 = new(2026, 12, 1, 9, 0, 0);
    private static readonly DateTime Dia2 = new(2026, 12, 2, 23, 59, 0);
    private static readonly DateTime Dia3 = new(2026, 12, 3, 8, 0, 0);

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private ProductoRepository _productos = null!;
    private InventarioRepository _inventario = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        _productos = new ProductoRepository(_baseDeDatos.ComoFabrica());
        _inventario = new InventarioRepository(_baseDeDatos.ComoFabrica());
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task RegistrarAjuste_ActualizaElStockYGuardaElMovimiento()
    {
        Guid id = await CrearConMovimientosAsync();

        var producto = (await _productos.ObtenerAsync(id, Cancelacion))!;
        producto.StockActual.ShouldBe(6);
        var kardex = await _inventario.ListarMovimientosAsync(id, null, null, Cancelacion);
        kardex.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Listar_DelMasRecienteAlMasAntiguoConSaldo()
    {
        Guid id = await CrearConMovimientosAsync();

        var kardex = await _inventario.ListarMovimientosAsync(id, null, null, Cancelacion);

        kardex.Select(m => (m.Tipo, m.Cantidad, m.StockResultante)).ShouldBe(
        [
            (TipoMovimiento.AjusteNegativo, -1, 6),
            (TipoMovimiento.AjustePositivo, 2, 7),
            (TipoMovimiento.StockInicial, 5, 5),
        ]);
        kardex[0].Motivo.ShouldBe("Daño");
        kardex[0].CostoUnitario.ShouldBe(15_600m);
    }

    [Fact]
    public async Task Listar_ConRangoDeFechas_IncluyeElDiaCompleto()
    {
        Guid id = await CrearConMovimientosAsync();

        var soloDia2 = await _inventario.ListarMovimientosAsync(
            id, new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 2), Cancelacion);
        var desdeDia2 = await _inventario.ListarMovimientosAsync(id, new DateOnly(2026, 12, 2), null, Cancelacion);
        var hastaDia1 = await _inventario.ListarMovimientosAsync(id, null, new DateOnly(2026, 12, 1), Cancelacion);

        soloDia2.Single().Fecha.ShouldBe(Dia2);
        desdeDia2.Count.ShouldBe(2);
        hastaDia1.Single().Tipo.ShouldBe(TipoMovimiento.StockInicial);
    }

    [Fact]
    public async Task Listar_SoloDelProductoPedido()
    {
        Guid id = await CrearConMovimientosAsync();
        Guid otro = await CrearProductoAsync("Termo nylon", 3);

        (await _inventario.ListarMovimientosAsync(otro, null, null, Cancelacion)).Count.ShouldBe(1);
        (await _inventario.ListarMovimientosAsync(id, null, null, Cancelacion)).Count.ShouldBe(3);
    }

    // Stock inicial 5 (día 1), entra 2 por conteo (día 2) y sale 1 por daño (día 3).
    private async Task<Guid> CrearConMovimientosAsync()
    {
        Guid id = await CrearProductoAsync("Libreta larga", 5);
        await AjustarAsync(id, 2, "Conteo físico", Dia2);
        await AjustarAsync(id, -1, "Daño", Dia3);
        return id;
    }

    private async Task<Guid> CrearProductoAsync(string nombre, int stock)
    {
        var producto = Producto.Crear(
            new DatosDeProducto(null, nombre, null, Money.De(15_600m), Money.De(48_000m), null), Dia1).Valor;
        await _productos.AgregarAsync(producto, producto.RegistrarStockInicial(stock, Dia1).Valor, Cancelacion);
        return producto.Id;
    }

    private async Task AjustarAsync(Guid id, int cantidad, string motivo, DateTime fecha)
    {
        var producto = (await _productos.ObtenerAsync(id, Cancelacion))!;
        var movimiento = producto.Ajustar(cantidad, motivo, fecha).Valor;
        await _inventario.RegistrarMovimientoAsync(producto, movimiento, Cancelacion);
    }
}
