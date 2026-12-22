using Ledger.Application.Caja;
using Ledger.Application.Ventas;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;
using Ledger.Domain.Productos;
using Ledger.Infrastructure.Persistencia.Configuraciones;
using Ledger.Infrastructure.Persistencia.Repositorios;

namespace Ledger.Infrastructure.Tests.Persistencia;

// El servicio, el repositorio y la consulta juntos, con ventas hechas por el servicio de ventas.
public sealed class ServicioDeCajaConBaseTests : IAsyncLifetime
{
    private readonly RelojAjustable _reloj = new() { Ahora = new DateTime(2026, 12, 22, 8, 0, 0) };

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private ServicioDeCaja _caja = null!;
    private ServicioDeVentas _ventas = null!;
    private Guid _libreta;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        var fabrica = _baseDeDatos.ComoFabrica();
        _caja = new ServicioDeCaja(new CajaRepository(fabrica), new ConsultaDeCaja(fabrica), _reloj);
        _ventas = new ServicioDeVentas(new VentaRepository(fabrica), _reloj);

        var producto = Producto.Crear(
            new DatosDeProducto("LIB-01", "Libreta larga", null, Money.De(15_000m), Money.De(50_000m), null), _reloj.Ahora).Valor;
        var stockInicial = producto.RegistrarStockInicial(10, _reloj.Ahora).Valor;
        await new ProductoRepository(fabrica).AgregarAsync(producto, stockInicial, Cancelacion);
        _libreta = producto.Id;
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task VenderYAnularDespuesDeCerrar_NoCambiaLoGuardadoYDaLaCuentaCorregida()
    {
        (await _caja.AbrirAsync(100_000m, Cancelacion)).EsExitoso.ShouldBeTrue();
        Guid primera = await VenderAsync(50_000m);
        _reloj.Ahora = _reloj.Ahora.AddHours(1);
        (await _caja.MoverAsync(TipoDeMovimientoDeCaja.Entrada, 30_000m, "Sencillo", Cancelacion)).EsExitoso.ShouldBeTrue();
        var alCerrar = Cuenta(ventas: 50_000m);
        (await _caja.CerrarAsync((await DeHoyAsync()).Id, 180_000m, 180_000m, null, Cancelacion)).EsExitoso.ShouldBeTrue();
        await ComprobarAsync(alCerrar, corregida: null);

        _reloj.Ahora = _reloj.Ahora.AddHours(1);
        await VenderAsync(20_000m);
        await ComprobarAsync(alCerrar, Cuenta(ventas: 70_000m));

        _reloj.Ahora = _reloj.Ahora.AddHours(1);
        (await _ventas.AnularAsync(primera, "Error", Cancelacion)).EsExitoso.ShouldBeTrue();
        await ComprobarAsync(alCerrar, Cuenta(ventas: 20_000m));
    }

    // Revisar arma la venta entera, con su cliente y la salida del producto: nada de eso puede llegar a la base.
    [Fact]
    public async Task RevisarLaPrimeraVenta_NoGuardaNada_YRegistrarlaDespuesDescuentaUnaVez()
    {
        var venta = Venta(50_000m) with { Cliente = "Laura", Contacto = "3001234567" };

        (await _ventas.RevisarAsync(venta, Cancelacion)).EsExitoso.ShouldBeTrue();

        (await _caja.EsPrimeraVentaSinCajaAsync(Cancelacion)).ShouldBeTrue();
        (await _ventas.ObtenerOpcionesAsync(Cancelacion)).Clientes.ShouldBeEmpty();
        (await StockAsync()).ShouldBe(10);

        (await _ventas.RegistrarAsync(venta, Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _caja.EsPrimeraVentaSinCajaAsync(Cancelacion)).ShouldBeFalse();
        (await StockAsync()).ShouldBe(9);
    }

    private static CuentaDeCaja Cuenta(decimal ventas) => new(
        Base: Money.De(100_000m),
        Ventas: Money.De(ventas),
        Abonos: Money.Cero,
        Gastos: Money.Cero,
        Entradas: Money.De(30_000m),
        Retiros: Money.Cero,
        Devoluciones: Money.Cero);

    private async Task ComprobarAsync(CuentaDeCaja guardada, CuentaDeCaja? corregida)
    {
        var caja = await DeHoyAsync();
        caja.Cuenta.ShouldBe(guardada);
        caja.Contado.ShouldBe(180_000m);
        caja.CuentaCorregida.ShouldBe(corregida);
    }

    private async Task<DiaDeCaja> DeHoyAsync() => (await _caja.ObtenerAsync(Cancelacion)).DeHoy.ShouldNotBeNull();

    private async Task<int> StockAsync() =>
        (await new ProductoRepository(_baseDeDatos.ComoFabrica()).ObtenerAsync(_libreta, Cancelacion))!.StockActual;

    private NuevaVenta Venta(decimal precio) => new(
        null, null, CatalogosIniciales.Tienda, EsCredito: false, null, CatalogosIniciales.Efectivo, 0m,
        [new LineaVentaNueva(_libreta, 1, precio)], null);

    private async Task<Guid> VenderAsync(decimal precio) =>
        (await _ventas.RegistrarAsync(Venta(precio), Cancelacion)).Valor.Id;

    private sealed class RelojAjustable : TimeProvider
    {
        public DateTime Ahora { get; set; }

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(Ahora, TimeSpan.Zero);
    }
}
