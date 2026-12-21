using Ledger.Application.Compras;
using Ledger.Application.Inventario;
using Ledger.Domain.Common;
using Ledger.Domain.Compras;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Ledger.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Tests.Persistencia;

public sealed class CompraRepositoryTests : IAsyncLifetime
{
    private static readonly DateTime Ahora = new(2026, 12, 3, 10, 0, 0);

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private CompraRepository _compras = null!;
    private ProductoRepository _productos = null!;
    private InventarioRepository _inventario = null!;
    private Guid _libreta;
    private Guid _termo;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        _compras = new CompraRepository(_baseDeDatos.ComoFabrica());
        _productos = new ProductoRepository(_baseDeDatos.ComoFabrica());
        _inventario = new InventarioRepository(_baseDeDatos.ComoFabrica());
        _libreta = await CrearProductoAsync("Libreta larga", "LIB-01");
        _termo = await CrearProductoAsync("Termo nylon", null);
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task Registrar_GuardaCompraProveedorStockYMovimientos()
    {
        Guid id = await RegistrarAsync("Temu", new DateOnly(2026, 12, 3), 10_000m, (_libreta, 4, 15_000m), (_termo, 5, 8_000m));

        var libreta = (await _productos.ObtenerAsync(_libreta, Cancelacion))!;
        libreta.StockActual.ShouldBe(4);
        libreta.Costo.ShouldBe(Money.De(16_500m));
        var kardex = await _inventario.ListarMovimientosAsync(_libreta, null, null, Cancelacion);
        kardex.Single().ShouldSatisfyAllConditions(
            m => m.Tipo.ShouldBe(TipoMovimiento.EntradaCompra),
            m => m.NumeroCompra.ShouldBe(1));
        (await _compras.ListarProveedoresAsync(Cancelacion)).Single().Nombre.ShouldBe("Temu");
    }

    [Fact]
    public async Task Registrar_ConProveedorExistente_NoLoDuplica()
    {
        await RegistrarAsync("Temu", new DateOnly(2026, 12, 1), 0m, (_libreta, 1, 15_000m));

        await RegistrarAsync("Temu", new DateOnly(2026, 12, 2), 0m, (_termo, 1, 8_000m));

        (await _compras.ListarProveedoresAsync(Cancelacion)).Count.ShouldBe(1);
        (await _compras.BuscarAsync(new FiltroCompras(), Cancelacion)).Count.ShouldBe(2);
    }

    [Fact]
    public async Task Detalle_TraeLineasConNombresYTotales()
    {
        Guid id = await RegistrarAsync("Temu", new DateOnly(2026, 12, 3), 10_000m, (_libreta, 4, 15_000m), (_termo, 5, 8_000m));

        var detalle = (await _compras.ObtenerDetalleAsync(id, Cancelacion))!;

        detalle.Proveedor.ShouldBe("Temu");
        detalle.Lineas.Select(l => (l.Producto, l.Codigo, l.Cantidad, l.CostoUnitarioFinal)).ShouldBe(
        [
            ("Libreta larga", "LIB-01", 4, 16_500m),
            ("Termo nylon", null, 5, 8_800m),
        ]);
        detalle.Subtotal.ShouldBe(100_000m);
        detalle.Total.ShouldBe(110_000m);
    }

    [Fact]
    public async Task Buscar_FiltraPorFechasYProveedorYCalculaTotales()
    {
        await RegistrarAsync("Temu", new DateOnly(2026, 11, 28), 0m, (_libreta, 2, 15_000m));
        await RegistrarAsync("Temu", new DateOnly(2026, 12, 2), 5_000m, (_termo, 3, 8_000m));
        await RegistrarAsync("Shein", new DateOnly(2026, 12, 3), 0m, (_libreta, 1, 16_000m));
        Guid temu = (await _compras.ListarProveedoresAsync(Cancelacion)).Single(p => p.Nombre == "Temu").Id;

        var diciembreTemu = await _compras.BuscarAsync(
            new FiltroCompras(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), temu), Cancelacion);

        var compra = diciembreTemu.Single();
        compra.Fecha.ShouldBe(new DateOnly(2026, 12, 2));
        compra.Unidades.ShouldBe(3);
        compra.Total.ShouldBe(29_000m);
    }

    [Fact]
    public async Task Anular_GuardaElEstadoDevuelveElStockYOcultaLaCompra()
    {
        Guid id = await RegistrarAsync("Temu", new DateOnly(2026, 12, 3), 0m, (_libreta, 4, 15_000m));
        var compra = (await _compras.ObtenerAsync(id, Cancelacion))!;
        var productos = await _compras.ObtenerProductosPorPresentacionAsync(
            compra.Lineas.Select(l => l.PresentacionId), Cancelacion);
        var movimientos = compra.Anular("Pedido cancelado", productos, Ahora).Valor;

        await _compras.AnularAsync(compra, [.. productos.Values], movimientos, Cancelacion);

        (await _productos.ObtenerAsync(_libreta, Cancelacion))!.StockActual.ShouldBe(0);
        (await _compras.BuscarAsync(new FiltroCompras(), Cancelacion)).ShouldBeEmpty();
        var anulada = (await _compras.BuscarAsync(new FiltroCompras(IncluirAnuladas: true), Cancelacion)).Single();
        anulada.Anulada.ShouldBeTrue();
        (await _compras.ObtenerDetalleAsync(id, Cancelacion))!.MotivoAnulacion.ShouldBe("Pedido cancelado");
        (await _inventario.ListarMovimientosAsync(_libreta, null, null, Cancelacion))[0].Tipo
            .ShouldBe(TipoMovimiento.ReversionAnulacionCompra);
    }

    [Fact]
    public async Task Numero_EsConsecutivoSeVeEnLaConsultaYNoCambiaAlAnular()
    {
        Guid primera = await RegistrarAsync("Temu", new DateOnly(2026, 12, 1), 0m, (_libreta, 4, 15_000m));
        var compra = (await _compras.ObtenerAsync(primera, Cancelacion))!;
        compra.Numero.ShouldBe(1);
        var productos = await _compras.ObtenerProductosPorPresentacionAsync(
            compra.Lineas.Select(l => l.PresentacionId), Cancelacion);
        await _compras.AnularAsync(
            compra, [.. productos.Values], compra.Anular("Error", productos, Ahora).Valor, Cancelacion);

        Guid segunda = await RegistrarAsync("Temu", new DateOnly(2026, 12, 2), 0m, (_termo, 1, 7_000m));

        (await _compras.ObtenerDetalleAsync(primera, Cancelacion))!.Numero.ShouldBe(1);
        (await _compras.ObtenerDetalleAsync(segunda, Cancelacion))!.Numero.ShouldBe(2);
        (await _compras.BuscarAsync(new FiltroCompras(IncluirAnuladas: true), Cancelacion))
            .Select(c => (c.Id, c.Numero)).ShouldBe([(segunda, 2), (primera, 1)]);
    }

    [Fact]
    public async Task NumeroRepetido_LoRechazaLaBaseDeDatos()
    {
        await RegistrarAsync("Temu", new DateOnly(2026, 12, 1), 0m, (_libreta, 1, 15_000m));
        var productos = await _compras.ObtenerProductosAsync([_libreta], Cancelacion);
        var repetida = Compra.Registrar(
            Proveedor.Crear("Shein", null).Valor, new DateOnly(2026, 12, 2), null, Money.Cero,
            [new LineaDeCompra(productos[_libreta], 1, Money.De(15_000m))], Ahora).Valor.Compra;
        repetida.AsignarNumero(1);

        await using var contexto = _baseDeDatos.NuevoContexto();
        contexto.Compras.Add(repetida);
        var excepcion = await Should.ThrowAsync<DbUpdateException>(() => contexto.SaveChangesAsync(Cancelacion));
        excepcion.InnerException!.Message.ShouldContain("UNIQUE");
    }

    private async Task<Guid> RegistrarAsync(
        string proveedor, DateOnly fecha, decimal cargos, params (Guid Id, int Cantidad, decimal Costo)[] lineas)
    {
        var existente = await _compras.BuscarProveedorAsync(TextoDeBusqueda.Normalizar(proveedor), Cancelacion);
        var elegido = existente ?? Proveedor.Crear(proveedor, null).Valor;
        var productos = await _compras.ObtenerProductosAsync(lineas.Select(l => l.Id), Cancelacion);
        var detalle = lineas.Select(l => new LineaDeCompra(productos[l.Id], l.Cantidad, Money.De(l.Costo))).ToList();
        var (compra, movimientos) = Compra.Registrar(elegido, fecha, null, Money.De(cargos), detalle, Ahora).Valor;

        await _compras.RegistrarAsync(compra, [.. productos.Values], movimientos, Cancelacion);
        return compra.Id;
    }

    private async Task<Guid> CrearProductoAsync(string nombre, string? codigo)
    {
        var producto = Producto.Crear(
            new DatosDeProducto(codigo, nombre, null, Money.De(10_000m), Money.De(30_000m), null), Ahora).Valor;
        await _productos.AgregarAsync(producto, null, Cancelacion);
        return producto.Id;
    }
}
