using Ivranoq.Application.Compras;
using Ivranoq.Domain.Common;
using Ivranoq.Domain.Compras;
using Ivranoq.Domain.Inventario;
using Ivranoq.Domain.Productos;
using Ivranoq.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Ivranoq.Infrastructure.Tests.Persistencia;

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
    public async Task Detalle_TraeLineasConNombresFotosYTotales()
    {
        await PonerFotoAsync(_libreta, "foto-libreta");
        Guid id = await RegistrarAsync("Temu", new DateOnly(2026, 12, 3), 10_000m, (_libreta, 4, 15_000m), (_termo, 5, 8_000m));

        var detalle = (await _compras.ObtenerDetalleAsync(id, Cancelacion))!;

        detalle.Proveedor.ShouldBe("Temu");
        detalle.Lineas.Select(l => (l.Producto, l.Cantidad, l.CostoUnitarioFinal)).ShouldBe(
        [
            ("Libreta larga", 4, 16_500m),
            ("Termo nylon", 5, 8_800m),
        ]);
        detalle.Lineas.Select(l => l.ImagenId).ShouldBe(["foto-libreta", null]);
        detalle.Unidades.ShouldBe(9);
        detalle.Subtotal.ShouldBe(100_000m);
        detalle.Total.ShouldBe(110_000m);
    }

    [Fact]
    public async Task Buscar_FiltraPorFechasYTextoYCalculaTotales()
    {
        await RegistrarAsync("Temu", new DateOnly(2026, 11, 28), 0m, (_libreta, 2, 15_000m));
        await RegistrarAsync("Temu", new DateOnly(2026, 12, 2), 5_000m, (_termo, 3, 8_000m));
        await RegistrarAsync("Shein", new DateOnly(2026, 12, 3), 0m, (_libreta, 1, 16_000m));

        var diciembreTemu = await _compras.BuscarAsync(
            new FiltroCompras(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), "temu"), Cancelacion);

        var compra = diciembreTemu.Single();
        compra.Fecha.ShouldBe(new DateOnly(2026, 12, 2));
        compra.Unidades.ShouldBe(3);
        compra.Total.ShouldBe(29_000m);
    }

    [Theory]
    [InlineData("MEDELLIN", new[] { 2 })]
    [InlineData(" acéro ", new[] { 3, 1 })]
    [InlineData("libreta", new[] { 2, 1 })]
    [InlineData("te", new[] { 3, 2, 1 })]
    [InlineData("  ", new[] { 3, 2, 1 })]
    [InlineData("zapato", new int[0])]
    public async Task Buscar_PorParteDelProveedorODeUnProducto_SinTildesNiMayusculas(string texto, int[] numeros)
    {
        Guid acero = await CrearProductoAsync("Termo de acero", null);
        await RegistrarAsync("Temu Colombia", new DateOnly(2026, 12, 1), 0m, (_libreta, 1, 15_000m), (acero, 1, 8_000m));
        await RegistrarAsync("Textiles de Medellín", new DateOnly(2026, 12, 2), 0m, (_libreta, 1, 15_000m));
        await RegistrarAsync("Shein Colombia", new DateOnly(2026, 12, 3), 0m, (acero, 1, 8_000m));

        (await _compras.BuscarAsync(new FiltroCompras(Texto: texto), Cancelacion)).Select(c => c.Numero).ShouldBe(numeros);
    }

    [Fact]
    public async Task Buscar_TraeElResumenYTresFotosComoMaximo()
    {
        Guid gorra = await CrearProductoAsync("Gorra plana", null);
        Guid bolso = await CrearProductoAsync("Bolso", null);
        await PonerFotoAsync(_libreta, "foto-libreta");
        await RegistrarAsync(
            "Temu", new DateOnly(2026, 12, 3), 0m, (_libreta, 4, 1m), (_termo, 1, 1m), (gorra, 2, 1m), (bolso, 1, 1m));

        var compra = (await _compras.BuscarAsync(new FiltroCompras(), Cancelacion)).Single();

        compra.Productos.ShouldBe("Libreta larga × 4, Termo nylon y 2 más");
        compra.Muestra.ShouldBe([new("Libreta larga", "foto-libreta"), new("Termo nylon", null), new("Gorra plana", null)]);
    }

    [Fact]
    public async Task HayCompras_CuentaTambienLasAnuladas()
    {
        (await _compras.HayComprasAsync(Cancelacion)).ShouldBeFalse();

        await AnularAsync(await RegistrarAsync("Temu", new DateOnly(2026, 12, 3), 0m, (_libreta, 4, 15_000m)));

        (await _compras.HayComprasAsync(Cancelacion)).ShouldBeTrue();
    }

    [Fact]
    public async Task Anular_GuardaElEstadoDevuelveElStockYOcultaLaCompra()
    {
        Guid id = await RegistrarAsync("Temu", new DateOnly(2026, 12, 3), 0m, (_libreta, 4, 15_000m));

        await AnularAsync(id, "Pedido cancelado");

        (await _productos.ObtenerAsync(_libreta, Cancelacion))!.StockActual.ShouldBe(0);
        (await _compras.BuscarAsync(new FiltroCompras(), Cancelacion)).ShouldBeEmpty();
        var anulada = (await _compras.BuscarAsync(new FiltroCompras(IncluirAnuladas: true), Cancelacion)).Single();
        anulada.Anulada.ShouldBeTrue();
        (await _compras.ObtenerDetalleAsync(id, Cancelacion))!.MotivoAnulacion.ShouldBe("Pedido cancelado");
        (await _inventario.ListarMovimientosAsync(_libreta, null, null, Cancelacion))[0].Tipo
            .ShouldBe(TipoMovimiento.ReversionAnulacionCompra);
    }

    [Fact]
    public async Task CambioPosterior_CuentaLasComprasDelMismoProductoQueSiguenVigentes()
    {
        Guid primera = await RegistrarAsync("Temu", new DateOnly(2026, 12, 3), 0m, (_libreta, 10, 42_000m), (_termo, 1, 8_000m));
        // Se escribe después aunque tenga una fecha anterior.
        Guid segunda = await RegistrarAsync("Temu", new DateOnly(2026, 12, 1), 0m, (_libreta, 10, 42_000m));

        var presentacionDeLibreta = (await _compras.ObtenerAsync(segunda, Cancelacion))!.Lineas.Single().PresentacionId;
        (await PosterioresAsync(primera)).ShouldBe([presentacionDeLibreta]);
        (await PosterioresAsync(segunda)).ShouldBeEmpty();

        await AnularAsync(segunda);
        (await PosterioresAsync(primera)).ShouldBeEmpty();
    }

    [Fact]
    public async Task CambioPosterior_CuentaLasAnterioresAnuladasDespuesDeRegistrarla()
    {
        await RegistrarAsync("Temu", new DateOnly(2026, 12, 1), 0m, (_libreta, 10, 20_000m));
        Guid antes = await RegistrarAsync("Temu", new DateOnly(2026, 12, 1), 0m, (_libreta, 5, 30_000m));
        await AnularAsync(antes, cuando: Ahora.AddMinutes(-1));
        Guid primera = await RegistrarAsync("Temu", new DateOnly(2026, 12, 1), 0m, (_libreta, 10, 24_000m), (_termo, 1, 8_000m));
        Guid segunda = await RegistrarAsync("Temu", new DateOnly(2026, 12, 2), 0m, (_libreta, 20, 26_000m), (_termo, 1, 8_000m));
        Guid soloTermo = await RegistrarAsync("Temu", new DateOnly(2026, 12, 2), 0m, (_termo, 1, 8_000m));
        (await PosterioresAsync(segunda)).ShouldHaveSingleItem();
        await AnularAsync(soloTermo, cuando: Ahora.AddMinutes(1));
        (await PosterioresAsync(segunda)).ShouldBeEmpty();

        await AnularAsync(primera, cuando: Ahora.AddMinutes(1));

        (await PosterioresAsync(segunda)).Count.ShouldBe(2);
        await AnularAsync(segunda, cuando: Ahora.AddMinutes(2));
        var libreta = (await _productos.ObtenerAsync(_libreta, Cancelacion))!;
        (libreta.StockActual, libreta.Costo).ShouldBe((10, Money.De(20_000m)));
    }

    [Fact]
    public async Task Numero_EsConsecutivoSeVeEnLaConsultaYNoCambiaAlAnular()
    {
        Guid primera = await RegistrarAsync("Temu", new DateOnly(2026, 12, 1), 0m, (_libreta, 4, 15_000m));
        (await _compras.ObtenerAsync(primera, Cancelacion))!.Numero.ShouldBe(1);
        await AnularAsync(primera);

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

    private async Task AnularAsync(Guid id, string motivo = "Error", DateTime? cuando = null)
    {
        var compra = (await _compras.ObtenerAsync(id, Cancelacion))!;
        var productos = await _compras.ObtenerProductosPorPresentacionAsync(
            compra.Lineas.Select(l => l.PresentacionId), Cancelacion);
        var posteriores = await _compras.ObtenerPresentacionesConCambioPosteriorAsync(compra, Cancelacion);
        await _compras.AnularAsync(
            compra, [.. productos.Values], compra.Anular(motivo, productos, posteriores, cuando ?? Ahora).Valor, Cancelacion);
    }

    private async Task<IReadOnlySet<Guid>> PosterioresAsync(Guid id) =>
        await _compras.ObtenerPresentacionesConCambioPosteriorAsync((await _compras.ObtenerAsync(id, Cancelacion))!, Cancelacion);

    private async Task PonerFotoAsync(Guid producto, string imagen)
    {
        await using var contexto = _baseDeDatos.NuevoContexto();
        (await contexto.Productos.SingleAsync(p => p.Id == producto, Cancelacion)).CambiarImagen(imagen, Ahora);
        await contexto.SaveChangesAsync(Cancelacion);
    }

    private async Task<Guid> CrearProductoAsync(string nombre, string? codigo)
    {
        var producto = Producto.Crear(
            new DatosDeProducto(codigo, nombre, null, Money.De(10_000m), Money.De(30_000m), null), Ahora).Valor;
        await _productos.AgregarAsync(producto, null, Cancelacion);
        return producto.Id;
    }
}
