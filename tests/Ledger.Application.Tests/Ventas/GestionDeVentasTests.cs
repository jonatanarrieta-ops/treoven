using Ledger.Application.Tests.Dobles;
using Ledger.Application.Ventas;
using Ledger.Domain.Common;
using Ledger.Domain.Inventario;

namespace Ledger.Application.Tests.Ventas;

public sealed class GestionDeVentasTests
{
    private readonly VentasEnMemoria _repositorio = new();
    private readonly ServicioDeVentas _ventas;
    private readonly ServicioDeCobros _cobros;
    private readonly DateOnly _hoy = new(2026, 12, 15);

    // Reloj fijo: con el del sistema, una prueba que corre a medianoche toma "hoy" de un día y la venta de otro.
    public GestionDeVentasTests()
    {
        var reloj = new RelojFijo(new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5)));
        _ventas = new ServicioDeVentas(_repositorio, reloj);
        _cobros = new ServicioDeCobros(_repositorio, reloj);
        _repositorio.AgregarProducto(1, costo: 15_000m, stock: 5);
    }

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private async Task<int> VenderACreditoAsync(decimal abono = 0m) =>
        (await _ventas.RegistrarAsync(
            new NuevaVenta("Laura", null, VentasEnMemoria.TiendaFisica, true, null, VentasEnMemoria.Efectivo, abono,
                [new LineaVentaNueva(1, 2, 45_000m)]),
            Cancelacion)).Valor;

    [Fact]
    public async Task Abonar_YSaldar_DejanLaVentaPagada()
    {
        int id = await VenderACreditoAsync();

        (await _cobros.RegistrarAbonoAsync(id, 20_000m, VentasEnMemoria.Transferencia, _hoy, Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _cobros.SaldarAsync(id, VentasEnMemoria.Efectivo, _hoy, Cancelacion)).EsExitoso.ShouldBeTrue();

        var venta = _repositorio.Ventas.Single();
        venta.Saldo.ShouldBe(Money.Cero);
        venta.Pagos.Select(p => p.Monto).ShouldBe([Money.De(20_000m), Money.De(70_000m)]);
        _repositorio.Guardados.ShouldBe(2);
    }

    [Fact]
    public async Task Abonar_ConMetodoInexistenteOVentaInexistente_Falla()
    {
        int id = await VenderACreditoAsync();

        (await _cobros.RegistrarAbonoAsync(id, 1m, 99, _hoy, Cancelacion)).Error.ShouldBe("Elija el método de pago.");
        (await _cobros.RegistrarAbonoAsync(99, 1m, VentasEnMemoria.Efectivo, _hoy, Cancelacion)).Error
            .ShouldBe("La venta no existe.");
        _repositorio.Guardados.ShouldBe(0);
    }

    [Fact]
    public async Task AnularAbono_DevuelveElSaldo()
    {
        int id = await VenderACreditoAsync(abono: 30_000m);
        int pagoId = _repositorio.Ventas.Single().Pagos.Single().Id;

        (await _cobros.AnularAbonoAsync(id, pagoId, "Lo registré mal", Cancelacion)).EsExitoso.ShouldBeTrue();

        _repositorio.Ventas.Single().Saldo.ShouldBe(Money.De(90_000m));
    }

    [Fact]
    public async Task Anular_DevuelveElStockYGuardaLosMovimientos()
    {
        int id = await VenderACreditoAsync();

        (await _ventas.AnularAsync(id, "Devolución", Cancelacion)).EsExitoso.ShouldBeTrue();

        _repositorio.Ventas.Single().Anulada.ShouldBeTrue();
        _repositorio.Productos[1].StockActual.ShouldBe(5);
        _repositorio.Movimientos.Last().Tipo.ShouldBe(TipoMovimiento.DevolucionAnulacionVenta);
    }

    [Fact]
    public async Task CorregirComision_ValidaElRangoYGuarda()
    {
        int id = await VenderACreditoAsync();

        (await _ventas.CorregirComisionAsync(id, 120m, Cancelacion)).Error.ShouldBe("La comisión debe estar entre 0 % y 100 %.");
        (await _ventas.CorregirComisionAsync(id, 10m, Cancelacion)).EsExitoso.ShouldBeTrue();

        _repositorio.Ventas.Single().Comision.ShouldBe(Money.De(9_000m));
    }

    [Fact]
    public async Task Editar_CambiaElClienteReutilizandoElExistente()
    {
        int id = await VenderACreditoAsync();
        await _ventas.RegistrarAsync(
            new NuevaVenta("Marta", null, VentasEnMemoria.TiendaFisica, false, null, VentasEnMemoria.Efectivo, 0m,
                [new LineaVentaNueva(1, 1, 45_000m)]),
            Cancelacion);

        var resultado = await _ventas.EditarAsync(
            id, new DatosDeVentaEditados(" MARTA ", "3001234567", VentasEnMemoria.TiendaFisica, null), Cancelacion);

        resultado.EsExitoso.ShouldBeTrue();
        var venta = _repositorio.Ventas[0];
        venta.Cliente!.Nombre.ShouldBe("Marta");
        venta.Cliente.Contacto.ShouldBe("3001234567");
        (await _ventas.EditarAsync(id, new DatosDeVentaEditados("Marta", null, 99, null), Cancelacion)).Error
            .ShouldBe("Elija el canal de venta.");
    }

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        private static readonly TimeZoneInfo Colombia =
            TimeZoneInfo.CreateCustomTimeZone("Colombia", TimeSpan.FromHours(-5), "Colombia", "Colombia");

        public override TimeZoneInfo LocalTimeZone => Colombia;

        public override DateTimeOffset GetUtcNow() => ahora.ToUniversalTime();
    }
}
