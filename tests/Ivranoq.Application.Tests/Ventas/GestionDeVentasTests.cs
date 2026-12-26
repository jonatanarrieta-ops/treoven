using Ivranoq.Application.Tests.Dobles;
using Ivranoq.Application.Ventas;
using Ivranoq.Domain.Common;
using Ivranoq.Domain.Inventario;

namespace Ivranoq.Application.Tests.Ventas;

public sealed class GestionDeVentasTests
{
    private readonly VentasEnMemoria _repositorio = new();
    private readonly ServicioDeVentas _ventas;
    private readonly ServicioDeCobros _cobros;
    private readonly DateOnly _hoy = new(2026, 12, 15);
    private readonly Guid _libreta;

    // Con el reloj del sistema, una prueba a medianoche tomaría "hoy" de un día y la venta de otro.
    public GestionDeVentasTests()
    {
        var reloj = new RelojFijo(new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5)));
        _ventas = new ServicioDeVentas(_repositorio, reloj);
        _cobros = new ServicioDeCobros(_repositorio, reloj);
        _libreta = _repositorio.AgregarProducto(costo: 15_000m, stock: 5);
    }

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private async Task<Guid> VenderACreditoAsync(decimal abono = 0m) =>
        (await _ventas.RegistrarAsync(
            new NuevaVenta("Laura", null, VentasEnMemoria.TiendaFisica, true, null, VentasEnMemoria.Efectivo, abono,
                [new LineaVentaNueva(_libreta, 2, 45_000m)], null),
            Cancelacion)).Valor.Id;

    [Fact]
    public async Task Abonar_YSaldar_DejanLaVentaPagada()
    {
        Guid id = await VenderACreditoAsync();

        (await _cobros.RegistrarAbonoAsync(id, 20_000m, VentasEnMemoria.Transferencia, _hoy, Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _cobros.SaldarAsync(id, VentasEnMemoria.Efectivo, _hoy, Cancelacion)).EsExitoso.ShouldBeTrue();

        var venta = _repositorio.Ventas.Single();
        venta.Saldo.ShouldBe(Money.Cero);
        venta.Pagos.Select(p => (p.Monto, p.EnEfectivo)).ShouldBe([(Money.De(20_000m), false), (Money.De(70_000m), true)]);
        _repositorio.Guardados.ShouldBe(2);
    }

    [Fact]
    public async Task RegistrarAbono_DevuelveElPagoCreado()
    {
        Guid id = await VenderACreditoAsync(abono: 10_000m);

        var resultado = await _cobros.RegistrarAbonoAsync(id, 20_000m, VentasEnMemoria.Transferencia, _hoy, Cancelacion);

        resultado.Valor.ShouldBe(_repositorio.Ventas.Single().Pagos.Single(p => p.Monto == Money.De(20_000m)).Id);
    }

    [Fact]
    public async Task Saldar_DevuelveElPagoCreado()
    {
        Guid id = await VenderACreditoAsync(abono: 10_000m);

        var resultado = await _cobros.SaldarAsync(id, VentasEnMemoria.Efectivo, _hoy, Cancelacion);

        resultado.Valor.ShouldBe(_repositorio.Ventas.Single().Pagos.Single(p => p.Monto == Money.De(80_000m)).Id);
    }

    [Fact]
    public async Task Abonar_ConMetodoInexistenteOVentaInexistente_Falla()
    {
        Guid id = await VenderACreditoAsync();

        (await _cobros.RegistrarAbonoAsync(id, 1m, Guid.CreateVersion7(), _hoy, Cancelacion)).Error.ShouldBe("Elija el método de pago.");
        (await _cobros.RegistrarAbonoAsync(Guid.CreateVersion7(), 1m, VentasEnMemoria.Efectivo, _hoy, Cancelacion)).Error
            .ShouldBe("La venta no existe.");
        _repositorio.Guardados.ShouldBe(0);
    }

    [Fact]
    public async Task AnularAbono_DevuelveElSaldo()
    {
        Guid id = await VenderACreditoAsync(abono: 30_000m);
        Guid pagoId = _repositorio.Ventas.Single().Pagos.Single().Id;

        (await _cobros.AnularAbonoAsync(id, pagoId, "Lo registré mal", Cancelacion)).EsExitoso.ShouldBeTrue();

        _repositorio.Ventas.Single().Saldo.ShouldBe(Money.De(90_000m));
    }

    [Fact]
    public async Task Anular_DevuelveElStockYGuardaLosMovimientos()
    {
        Guid id = await VenderACreditoAsync();

        (await _ventas.AnularAsync(id, "Devolución", Cancelacion)).EsExitoso.ShouldBeTrue();

        _repositorio.Ventas.Single().Anulada.ShouldBeTrue();
        _repositorio.Productos[_libreta].StockActual.ShouldBe(5);
        _repositorio.Movimientos.Last().Tipo.ShouldBe(TipoMovimiento.DevolucionAnulacionVenta);
    }

    [Fact]
    public async Task CorregirComision_ValidaElRangoYGuarda()
    {
        Guid id = await VenderACreditoAsync();

        (await _ventas.CorregirComisionAsync(id, 120m, Cancelacion)).Error.ShouldBe("La comisión debe estar entre 0 % y 100 %.");
        (await _ventas.CorregirComisionAsync(id, 10m, Cancelacion)).EsExitoso.ShouldBeTrue();

        _repositorio.Ventas.Single().Comision.ShouldBe(Money.De(9_000m));
    }

    [Fact]
    public async Task Editar_CambiaElClienteReutilizandoElExistente()
    {
        Guid id = await VenderACreditoAsync();
        await _ventas.RegistrarAsync(
            new NuevaVenta("Marta", null, VentasEnMemoria.TiendaFisica, false, null, VentasEnMemoria.Efectivo, 0m,
                [new LineaVentaNueva(_libreta, 1, 45_000m)], null),
            Cancelacion);

        var resultado = await _ventas.EditarAsync(
            id, new DatosDeVentaEditados(" MARTA ", "3001234567", VentasEnMemoria.TiendaFisica, null, null), Cancelacion);

        resultado.EsExitoso.ShouldBeTrue();
        var venta = _repositorio.Ventas[0];
        venta.Cliente!.Nombre.ShouldBe("Marta");
        venta.Cliente.Contacto.ShouldBe("3001234567");
        (await _ventas.EditarAsync(id, new DatosDeVentaEditados("Marta", null, Guid.CreateVersion7(), null, null), Cancelacion)).Error
            .ShouldBe("Elija el canal de venta.");
    }

    [Fact]
    public async Task Editar_ConElCanalDesactivado_CorrigeElClienteYConservaElCanal()
    {
        Guid id = await VenderACreditoAsync();
        var otroDesactivado = Guid.CreateVersion7();
        _repositorio.Canales.Clear();

        var datos = new DatosDeVentaEditados("Marta", null, VentasEnMemoria.TiendaFisica, null, null);
        (await _ventas.EditarAsync(id, datos, Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _ventas.EditarAsync(id, datos with { CanalVentaId = otroDesactivado }, Cancelacion)).Error
            .ShouldBe("Elija el canal de venta.");

        var venta = _repositorio.Ventas.Single();
        venta.Cliente!.Nombre.ShouldBe("Marta");
        venta.CanalVentaId.ShouldBe(VentasEnMemoria.TiendaFisica);
    }

    [Fact]
    public async Task Editar_ElMetodo_TomaSuMarcaYConElMismoLaConserva()
    {
        var datos = new DatosDeVentaEditados(null, null, VentasEnMemoria.TiendaFisica, VentasEnMemoria.Transferencia, null);
        Guid id = (await _ventas.RegistrarAsync(
            new NuevaVenta(null, null, VentasEnMemoria.TiendaFisica, false, null, VentasEnMemoria.Efectivo, 0m,
                [new LineaVentaNueva(_libreta, 1, 45_000m)], null),
            Cancelacion)).Valor.Id;

        (await _ventas.EditarAsync(id, datos, Cancelacion)).EsExitoso.ShouldBeTrue();
        _repositorio.Ventas.Single().Pagos.Single().EnEfectivo.ShouldBeFalse();

        _repositorio.MetodosPago[1] = _repositorio.MetodosPago[1] with { EsEfectivo = true };
        (await _ventas.EditarAsync(id, datos, Cancelacion)).EsExitoso.ShouldBeTrue();
        _repositorio.Ventas.Single().Pagos.Single().EnEfectivo.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(false, "3001234567")]
    public async Task Editar_ConElContactoVacio_SoloLoBorraSiSePide(bool borrar, string? esperado)
    {
        Guid id = await VenderACreditoAsync();
        var datos = new DatosDeVentaEditados("Laura", "3001234567", VentasEnMemoria.TiendaFisica, null, null);
        (await _ventas.EditarAsync(id, datos, Cancelacion)).EsExitoso.ShouldBeTrue();

        var resultado = await _ventas.EditarAsync(id, datos with { Contacto = "", BorrarContacto = borrar }, Cancelacion);

        resultado.EsExitoso.ShouldBeTrue();
        _repositorio.Ventas.Single().Cliente!.Contacto.ShouldBe(esperado);
    }

    [Fact]
    public async Task Vender_ConElContactoVacio_NoBorraElGuardado()
    {
        Guid id = await VenderACreditoAsync();
        var datos = new DatosDeVentaEditados("Laura", "3001234567", VentasEnMemoria.TiendaFisica, null, null);
        (await _ventas.EditarAsync(id, datos, Cancelacion)).EsExitoso.ShouldBeTrue();

        await VenderACreditoAsync();

        _repositorio.Ventas.Count.ShouldBe(2);
        _repositorio.Ventas.ShouldAllBe(v => v.Cliente!.Contacto == "3001234567");
    }

    [Fact]
    public async Task Editar_PoneLaFechaAcordadaYRechazaUnaAnteriorAlDiaDelReloj()
    {
        Guid id = await VenderACreditoAsync();
        var hoyDelReloj = new DateOnly(2026, 12, 15);
        var datos = new DatosDeVentaEditados("Laura", null, VentasEnMemoria.TiendaFisica, null, hoyDelReloj);

        (await _ventas.EditarAsync(id, datos, Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _ventas.EditarAsync(id, datos with { FechaAcordada = hoyDelReloj.AddDays(-1) }, Cancelacion)).Error
            .ShouldBe("La fecha acordada no puede ser anterior a hoy.");

        _repositorio.Ventas.Single().FechaAcordada.ShouldBe(hoyDelReloj);
    }

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        private static readonly TimeZoneInfo Colombia =
            TimeZoneInfo.CreateCustomTimeZone("Colombia", TimeSpan.FromHours(-5), "Colombia", "Colombia");

        public override TimeZoneInfo LocalTimeZone => Colombia;

        public override DateTimeOffset GetUtcNow() => ahora.ToUniversalTime();
    }
}
