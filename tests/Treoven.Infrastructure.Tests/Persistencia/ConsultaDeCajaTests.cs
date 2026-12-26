using Treoven.Application.Caja;
using Treoven.Domain.Caja;
using Treoven.Domain.Common;
using Treoven.Domain.Gastos;
using Treoven.Domain.Productos;
using Treoven.Domain.Ventas;
using Treoven.Infrastructure.Persistencia.Configuraciones;
using Treoven.Infrastructure.Persistencia.Repositorios;

namespace Treoven.Infrastructure.Tests.Persistencia;

public sealed class ConsultaDeCajaTests : IAsyncLifetime
{
    private static readonly DateOnly Hoy = new(2026, 12, 22);
    private static readonly DateOnly Ayer = new(2026, 12, 21);
    private static readonly DateTime AyerALas10 = Ayer.ToDateTime(new TimeOnly(10, 0));
    private static readonly DateTime HoyALas10 = Hoy.ToDateTime(new TimeOnly(10, 0));

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private VentaRepository _ventas = null!;
    private GastoRepository _gastos = null!;
    private ConsultaDeCaja _consulta = null!;
    private Guid _libreta;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        _ventas = new VentaRepository(_baseDeDatos.ComoFabrica());
        _gastos = new GastoRepository(_baseDeDatos.ComoFabrica());
        _consulta = new ConsultaDeCaja(_baseDeDatos.ComoFabrica());

        var producto = Producto.Crear(
            new DatosDeProducto("LIB-01", "Libreta larga", null, Money.De(15_000m), Money.De(50_000m), null), AyerALas10).Valor;
        var stockInicial = producto.RegistrarStockInicial(100, AyerALas10).Valor;
        await new ProductoRepository(_baseDeDatos.ComoFabrica()).AgregarAsync(producto, stockInicial, Cancelacion);
        _libreta = producto.Id;
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task VentaDeContado_EntraEnVentas()
    {
        await VenderAsync(HoyALas10, 50_000m);

        (await HechosDelAsync(Hoy)).ShouldBe(
            [new HechoDeCaja(HoyALas10, RubroDeCaja.Ventas, Money.De(50_000m), NumeroDeVenta: 1)]);
    }

    [Fact]
    public async Task AbonoInicialDeUnCredito_EntraEnVentas()
    {
        await FiarAsync(HoyALas10, 50_000m, abono: 20_000m);

        (await HechosDelAsync(Hoy)).ShouldBe(
            [new HechoDeCaja(HoyALas10, RubroDeCaja.Ventas, Money.De(20_000m), NumeroDeVenta: 1, Detalle: "Laura")]);
    }

    [Fact]
    public async Task AbonoDeHoyConFechaDeAyer_EntraHoyEnAbonos()
    {
        Guid id = await FiarAsync(AyerALas10, 50_000m);

        await AbonarAsync(id, 15_000m, fecha: Ayer, HoyALas10);

        (await HechosDelAsync(Ayer)).ShouldBeEmpty();
        (await HechosDelAsync(Hoy)).ShouldBe(
            [new HechoDeCaja(HoyALas10, RubroDeCaja.Abonos, Money.De(15_000m), NumeroDeVenta: 1, Detalle: "Laura")]);
    }

    [Fact]
    public async Task AbonoAnuladoYLuegoVentaAnulada_SeDevuelveUnaSolaVez()
    {
        Guid id = await FiarAsync(AyerALas10, 50_000m);
        Guid abono = await AbonarAsync(id, 15_000m, Ayer, AyerALas10.AddHours(1));
        await CambiarAsync(id, v => v.AnularAbono(abono, "Error", HoyALas10));

        await AnularAsync(id, HoyALas10.AddDays(1));

        (await _consulta.LeerHechosAsync(null, null, Cancelacion)).ShouldBe(
        [
            new HechoDeCaja(AyerALas10.AddHours(1), RubroDeCaja.Abonos, Money.De(15_000m), false, 1, "Laura"),
            new HechoDeCaja(HoyALas10, RubroDeCaja.Devoluciones, Money.De(-15_000m), true, 1, "Laura"),
        ]);
    }

    [Fact]
    public async Task VentaDeAyerAnuladaHoy_EsDevolucionDeHoyYAyerNoCambia()
    {
        Guid id = await VenderAsync(AyerALas10, 50_000m);
        var deAyer = await HechosDelAsync(Ayer);

        await AnularAsync(id, HoyALas10);

        (await HechosDelAsync(Ayer)).ShouldBe(deAyer);
        (await HechosDelAsync(Hoy)).ShouldBe(
            [new HechoDeCaja(HoyALas10, RubroDeCaja.Devoluciones, Money.De(-50_000m), EsAnulacion: true, NumeroDeVenta: 1)]);
    }

    [Fact]
    public async Task VentaAnuladaElMismoDia_QuedaEnCero()
    {
        Guid id = await VenderAsync(HoyALas10, 50_000m);

        await AnularAsync(id, HoyALas10.AddHours(2));

        var hechos = await HechosDelAsync(Hoy);
        hechos.Select(h => (h.Rubro, h.Valor.Valor, h.EsAnulacion)).ShouldBe(
            [(RubroDeCaja.Ventas, 50_000m, false), (RubroDeCaja.Ventas, -50_000m, true)]);
        CuentaDeCaja.De(Money.Cero, hechos).Ventas.ShouldBe(Money.Cero);
    }

    [Fact]
    public async Task AbonoAnuladoElMismoDia_RestaDeAbonos()
    {
        Guid id = await FiarAsync(AyerALas10, 50_000m);
        Guid abono = await AbonarAsync(id, 15_000m, Hoy, HoyALas10);

        await CambiarAsync(id, v => v.AnularAbono(abono, "Error", HoyALas10.AddHours(1)));

        (await HechosDelAsync(Hoy)).Select(h => (h.Rubro, h.Valor.Valor)).ShouldBe(
            [(RubroDeCaja.Abonos, 15_000m), (RubroDeCaja.Abonos, -15_000m)]);
    }

    [Fact]
    public async Task PagoConNequi_VaEnOtrosPagos()
    {
        await VenderAsync(HoyALas10, 50_000m, FormasDePrueba.Nequi);
        await VenderAsync(HoyALas10, 30_000m, FormasDePrueba.Nequi);
        await VenderAsync(HoyALas10, 95_000m, new FormaDePago(CatalogosIniciales.Tarjeta, EnEfectivo: false));
        await VenderAsync(HoyALas10, 10_000m);
        await VenderAsync(AyerALas10, 70_000m, FormasDePrueba.Nequi);

        (await HechosDelAsync(Hoy)).ShouldHaveSingleItem().Valor.ShouldBe(Money.De(10_000m));
        (await _consulta.LeerOtrosPagosAsync(Hoy, Cancelacion)).ShouldBe(
            [new OtroPago("Tarjeta", 95_000m), new OtroPago("Nequi", 80_000m)]);
    }

    [Fact]
    public async Task OtrosPagos_NoCuentanLosAnuladosEseDia_PeroSiLosAnuladosDespues()
    {
        Guid anuladaHoy = await VenderAsync(HoyALas10, 50_000m, FormasDePrueba.Nequi);
        Guid deAyer = await VenderAsync(AyerALas10, 70_000m, FormasDePrueba.Nequi);

        await AnularAsync(anuladaHoy, HoyALas10.AddHours(1));
        await AnularAsync(deAyer, HoyALas10.AddHours(1));

        (await _consulta.LeerOtrosPagosAsync(Hoy, Cancelacion)).ShouldBeEmpty();
        (await _consulta.LeerOtrosPagosAsync(Ayer, Cancelacion)).ShouldBe([new OtroPago("Nequi", 70_000m)]);
        (await _consulta.LeerHechosAsync(null, null, Cancelacion)).ShouldBeEmpty();
    }

    [Fact]
    public async Task VentaDeAyerQueEraNequi_CorrigeAyerYNoHoy()
    {
        Guid id = await VenderAsync(AyerALas10, 50_000m);

        await CambiarAsync(id, v => v.CambiarDatos(null, CatalogosIniciales.Tienda, FormasDePrueba.Nequi, null, Hoy));

        (await HechosDelAsync(Ayer)).ShouldBeEmpty();
        (await HechosDelAsync(Hoy)).ShouldBeEmpty();
    }

    [Fact]
    public async Task GastoDeCajaConFechaDelLunes_CuentaElDiaEnQueSeRegistro()
    {
        await GastarAsync("Bolsas", fecha: Ayer, HoyALas10, deCaja: true);

        (await HechosDelAsync(Ayer)).ShouldBeEmpty();
        (await HechosDelAsync(Hoy)).ShouldBe(
            [new HechoDeCaja(HoyALas10, RubroDeCaja.Gastos, Money.De(-18_000m), Detalle: "Bolsas")]);
    }

    [Fact]
    public async Task GastoSinMarcar_NoAparece()
    {
        await GastarAsync("Arriendo", Hoy, HoyALas10, deCaja: false);

        (await HechosDelAsync(Hoy)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Rango_IncluyeElPrimerYElUltimoInstanteDelDia()
    {
        var primero = Hoy.ToDateTime(TimeOnly.MinValue);
        var ultimo = Hoy.ToDateTime(new TimeOnly(23, 59, 59, 999));
        Guid deAntes = await VenderAsync(primero.AddMilliseconds(-1), 1_000m);
        Guid tambienDeAntes = await VenderAsync(primero.AddMilliseconds(-1), 2_000m);
        await VenderAsync(primero, 3_000m);
        await VenderAsync(ultimo, 4_000m);
        await VenderAsync(primero.AddDays(1), 5_000m);
        await AnularAsync(deAntes, primero);
        await AnularAsync(tambienDeAntes, ultimo);
        await GastarAsync("Al empezar", Hoy, primero, deCaja: true);
        await GastarAsync("Al terminar", Hoy, ultimo, deCaja: true);
        await GastarAsync("Al otro día", Hoy, primero.AddDays(1), deCaja: true);

        (await HechosDelAsync(Hoy)).Select(h => (h.Momento, h.Rubro, h.Valor.Valor)).ShouldBe(
        [
            (primero, RubroDeCaja.Ventas, 3_000m),
            (ultimo, RubroDeCaja.Ventas, 4_000m),
            (primero, RubroDeCaja.Devoluciones, -1_000m),
            (ultimo, RubroDeCaja.Devoluciones, -2_000m),
            (primero, RubroDeCaja.Gastos, -18_000m),
            (ultimo, RubroDeCaja.Gastos, -18_000m),
        ], ignoreOrder: true);
    }

    [Fact]
    public async Task HayVentas_CuentaLasDelDiaAunqueEstenAnuladas()
    {
        Guid id = await VenderAsync(AyerALas10, 50_000m, FormasDePrueba.Nequi);
        await AnularAsync(id, HoyALas10);

        (await _consulta.HuboVentasAsync(Ayer, Cancelacion)).ShouldBeTrue();
        (await _consulta.HuboVentasAsync(Hoy, Cancelacion)).ShouldBeFalse();
    }

    private Task<IReadOnlyList<HechoDeCaja>> HechosDelAsync(DateOnly dia) => _consulta.LeerHechosAsync(dia, dia, Cancelacion);

    private Task<Guid> VenderAsync(DateTime momento, decimal precio, FormaDePago? forma = null) =>
        RegistrarAsync(momento, precio, CondicionDePago.Contado, forma ?? FormasDePrueba.Efectivo, null, 0m);

    private Task<Guid> FiarAsync(DateTime momento, decimal precio, decimal abono = 0m) =>
        RegistrarAsync(
            momento, precio, CondicionDePago.Credito, FormasDePrueba.Efectivo, Cliente.Crear("Laura", null, momento).Valor, abono);

    private async Task<Guid> RegistrarAsync(
        DateTime momento, decimal precio, CondicionDePago condicion, FormaDePago forma, Cliente? cliente, decimal abono)
    {
        var productos = await _ventas.ObtenerProductosAsync([_libreta], Cancelacion);
        var datos = new DatosDeVenta(
            cliente, CatalogosIniciales.Tienda, condicion, null, forma, Money.De(abono),
            [new LineaDeVenta(productos[_libreta], 1, Money.De(precio))]);
        var (venta, movimientos) = Venta.Registrar(datos, momento).Valor;
        await _ventas.RegistrarAsync(venta, [.. productos.Values], movimientos, Cancelacion);
        return venta.Id;
    }

    private async Task<Guid> AbonarAsync(Guid ventaId, decimal valor, DateOnly fecha, DateTime momento)
    {
        Guid pagoId = Guid.Empty;
        await CambiarAsync(ventaId, v =>
        {
            var abono = v.RegistrarAbono(Money.De(valor), FormasDePrueba.Efectivo, fecha, momento);
            pagoId = abono.Valor.Id;
            return abono;
        });
        return pagoId;
    }

    private async Task CambiarAsync(Guid ventaId, Func<Venta, Resultado> cambio)
    {
        var venta = (await _ventas.ObtenerAsync(ventaId, Cancelacion))!;
        cambio(venta).EsExitoso.ShouldBeTrue();
        await _ventas.GuardarCambiosAsync(venta, [], [], Cancelacion);
    }

    private async Task AnularAsync(Guid ventaId, DateTime momento)
    {
        var venta = (await _ventas.ObtenerAsync(ventaId, Cancelacion))!;
        var productos = await _ventas.ObtenerProductosPorPresentacionAsync(
            venta.Lineas.Select(l => l.PresentacionId), Cancelacion);
        var devolucion = venta.Anular("Error", productos, momento).Valor;
        await _ventas.GuardarCambiosAsync(venta, [.. productos.Values], devolucion, Cancelacion);
    }

    private async Task GastarAsync(string concepto, DateOnly fecha, DateTime momento, bool deCaja)
    {
        var datos = new DatosDeGasto(TipoGasto.Variable, concepto, fecha, Money.De(18_000m), null, null, deCaja);
        await _gastos.AgregarAsync(Gasto.Crear(datos, momento).Valor, Cancelacion);
    }
}
