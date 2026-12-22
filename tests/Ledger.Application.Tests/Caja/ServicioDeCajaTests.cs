using Ledger.Application.Caja;
using Ledger.Application.Tests.Dobles;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;

namespace Ledger.Application.Tests.Caja;

public sealed class ServicioDeCajaTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 22);
    private static readonly DateOnly Ayer = new(2026, 12, 21);

    private readonly CajasEnMemoria _cajas = new();
    private readonly HechosEnMemoria _consulta = new();
    private readonly RelojAjustable _reloj = new() { Ahora = Hoy.ToDateTime(new TimeOnly(9, 0)) };
    private readonly ServicioDeCaja _servicio;

    public ServicioDeCajaTests() => _servicio = new ServicioDeCaja(_cajas, _consulta, _reloj);

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Abrir_ConVentasPrevias_LasIncluye()
    {
        _consulta.Agregar(Hoy.ToDateTime(new TimeOnly(7, 30)), RubroDeCaja.Ventas, 213_000m);

        await AbrirAsync(100_000m);

        var estado = await EstadoAsync();
        estado.DeHoy!.Cuenta.Ventas.ShouldBe(Money.De(213_000m));
        estado.DeHoy.Cuenta.Esperado.ShouldBe(Money.De(313_000m));
        estado.EfectivoDeHoy.ShouldBe(213_000m);
        estado.HayVentasHoy.ShouldBeTrue();
    }

    [Fact]
    public async Task Abrir_ConUnaDeAyerSinCerrar_Falla()
    {
        await AbrirElAsync(Ayer);

        (await _servicio.AbrirAsync(100_000m, Cancelacion)).Error.ShouldBe("Primero cierre la caja del lunes 21 de diciembre.");

        _cajas.Cajas.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Abrir_DosVeces_Falla()
    {
        await AbrirAsync(100_000m);

        (await _servicio.AbrirAsync(50_000m, Cancelacion)).Error.ShouldBe("La caja de hoy ya está abierta.");

        _cajas.Cajas.ShouldHaveSingleItem().Base.ShouldBe(Money.De(100_000m));
    }

    [Fact]
    public async Task Abrir_ConLaDeHoyCerrada_NoDiceQueEstaAbierta()
    {
        await AbrirAsync(100_000m);
        await CerrarAsync(100_000m);

        (await _servicio.AbrirAsync(50_000m, Cancelacion)).Error.ShouldBe("La caja de hoy ya está cerrada.");

        _cajas.Cajas.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Abrir_ConBaseNegativa_FallaYNoGuarda()
    {
        (await _servicio.AbrirAsync(-1m, Cancelacion)).Error.ShouldBe("La plata para empezar no puede ser negativa.");

        _cajas.Cajas.ShouldBeEmpty();
    }

    [Fact]
    public async Task BaseSugerida_EsLaDeLaUltimaCaja()
    {
        (await EstadoAsync()).BaseSugerida.ShouldBeNull();

        await AbrirElAsync(Ayer.AddDays(-1), 60_000m, cerrada: true);
        await AbrirElAsync(Ayer, 80_000m, cerrada: true);

        (await EstadoAsync()).BaseSugerida.ShouldBe(80_000m);
    }

    [Fact]
    public async Task Hechos_JuntanLosDeLaConsultaYLosMovimientos_DelMasRecienteAlMasAntiguo()
    {
        await AbrirAsync(100_000m);
        _reloj.Ahora = Hoy.ToDateTime(new TimeOnly(11, 0));
        await MoverAsync(TipoDeMovimientoDeCaja.Entrada, 30_000m);
        var gasto = _consulta.Agregar(Hoy.ToDateTime(new TimeOnly(12, 0)), RubroDeCaja.Gastos, -18_000m);
        var venta = _consulta.Agregar(Hoy.ToDateTime(new TimeOnly(10, 0)), RubroDeCaja.Ventas, 89_000m);
        _consulta.Agregar(Ayer.ToDateTime(new TimeOnly(10, 0)), RubroDeCaja.Ventas, 999m);

        var estado = await EstadoAsync();

        estado.Hechos.ShouldBe([gasto, _cajas.Cajas[0].Movimientos[0].ComoHecho(), venta]);
        estado.DeHoy!.Cuenta.ShouldBe(CuentaDeCaja.De(Money.De(100_000m), estado.Hechos));
        estado.EfectivoDeHoy.ShouldBe(101_000m);
    }

    [Fact]
    public async Task Hechos_EnElMismoInstante_LaAnulacionQuedaDespuesDelCobro()
    {
        var momento = Hoy.ToDateTime(new TimeOnly(8, 0));
        var anulacion = _consulta.Agregar(momento, RubroDeCaja.Ventas, -50_000m, esAnulacion: true);
        var cobro = _consulta.Agregar(momento, RubroDeCaja.Ventas, 50_000m);

        (await EstadoAsync()).Hechos.ShouldBe([anulacion, cobro]);
    }

    [Fact]
    public async Task Mover_SinCajaDeHoy_Falla()
    {
        await AbrirElAsync(Ayer);

        (await _servicio.MoverAsync(TipoDeMovimientoDeCaja.Entrada, 5_000m, "Sencillo", Cancelacion)).Error
            .ShouldBe("Abra la caja de hoy para registrar esto.");

        _cajas.Actualizaciones.ShouldBe(0);
    }

    [Fact]
    public async Task Mover_PuedeSacarLoQueYaEntroHoyPeroNoMas()
    {
        await AbrirAsync(100_000m);
        _consulta.Agregar(_reloj.Ahora, RubroDeCaja.Ventas, 50_000m);

        (await _servicio.MoverAsync(TipoDeMovimientoDeCaja.Retiro, 150_001m, "Banco", Cancelacion)).Error
            .ShouldBe("No puede sacar más de lo que debe haber en el cajón.");
        _cajas.Actualizaciones.ShouldBe(0);

        await MoverAsync(TipoDeMovimientoDeCaja.Retiro, 150_000m);

        _cajas.Actualizaciones.ShouldBe(1);
        (await EstadoAsync()).DeHoy!.Cuenta.Esperado.ShouldBe(Money.Cero);
    }

    [Fact]
    public async Task Cerrar_LaDeAyerConVentasHoy_SoloCuentaAyer()
    {
        await AbrirElAsync(Ayer);
        _consulta.Agregar(Ayer.ToDateTime(new TimeOnly(15, 0)), RubroDeCaja.Ventas, 40_000m);
        _consulta.Agregar(Hoy.ToDateTime(new TimeOnly(8, 0)), RubroDeCaja.Ventas, 25_000m);

        var estado = await EstadoAsync();
        estado.SinCerrar!.Cuenta.Esperado.ShouldBe(Money.De(140_000m));
        estado.EfectivoDeHoy.ShouldBe(25_000m);

        (await _servicio.CerrarAsync(estado.SinCerrar.Id, 140_000m, 140_000m, null, Cancelacion)).EsExitoso.ShouldBeTrue();

        _cajas.Actualizaciones.ShouldBe(1);
        _cajas.Cajas[0].Cierre!.Ventas.ShouldBe(Money.De(40_000m));
        _cajas.Cajas[0].Cerrada.ShouldBe(_reloj.Ahora);
    }

    [Fact]
    public async Task Cerrar_SiEntroUnaVentaMientrasContaba_NoCierra()
    {
        await AbrirAsync(100_000m);
        _consulta.Agregar(_reloj.Ahora, RubroDeCaja.Ventas, 50_000m);

        (await _servicio.CerrarAsync(_cajas.Cajas[0].Id, 100_000m, 100_000m, null, Cancelacion)).Error
            .ShouldBe(ServicioDeCaja.CambioLoEsperado);

        _cajas.Cajas[0].EstaCerrada.ShouldBeFalse();
        _cajas.Actualizaciones.ShouldBe(0);
    }

    // La pantalla muestra pesos enteros: con esos se cierra, aunque la cuenta tenga centavos.
    [Fact]
    public async Task Cerrar_ConCentavos_ComparaLoQueSeVe()
    {
        await AbrirAsync(100_000m);
        _consulta.Agregar(_reloj.Ahora, RubroDeCaja.Ventas, 50_000.50m);

        await CerrarAsync(150_001m);

        _cajas.Cajas[0].Cierre!.Esperado.ShouldBe(Money.De(150_000.50m));
    }

    [Fact]
    public async Task Cerrar_DosVeces_DiceQueYaEstaCerrada()
    {
        await AbrirAsync(100_000m);
        await CerrarAsync(100_000m);
        _consulta.Agregar(_reloj.Ahora, RubroDeCaja.Ventas, 50_000m);

        (await _servicio.CerrarAsync(_cajas.Cajas[0].Id, 100_000m, 100_000m, null, Cancelacion)).Error
            .ShouldBe("La caja ya está cerrada.");

        _cajas.Actualizaciones.ShouldBe(1);
    }

    [Fact]
    public async Task Cerrar_UnaQueNoExiste_Falla() =>
        (await _servicio.CerrarAsync(Guid.Empty, 0m, 0m, null, Cancelacion)).Error.ShouldBe("La caja no existe.");

    [Fact]
    public async Task VentaDespuesDeCerrar_DejaLaGuardadaYDaCuentaCorregida()
    {
        await AbrirAsync(100_000m);
        await CerrarAsync(100_000m);
        (await EstadoAsync()).DeHoy!.CuentaCorregida.ShouldBeNull();

        _consulta.Agregar(_reloj.Ahora, RubroDeCaja.Ventas, 62_000m);

        var caja = (await EstadoAsync()).DeHoy!;
        caja.Cuenta.Esperado.ShouldBe(Money.De(100_000m));
        caja.Contado.ShouldBe(100_000m);
        caja.CuentaCorregida!.Esperado.ShouldBe(Money.De(162_000m));
    }

    [Fact]
    public async Task CambioDeRubroConElMismoTotal_DaCuentaCorregida()
    {
        await AbrirAsync(100_000m);
        var venta = _consulta.Agregar(_reloj.Ahora, RubroDeCaja.Ventas, 62_000m);
        await CerrarAsync(162_000m);

        _consulta.Hechos.Remove(venta);
        _consulta.Agregar(_reloj.Ahora, RubroDeCaja.Abonos, 62_000m);

        var corregida = (await EstadoAsync()).DeHoy!.CuentaCorregida.ShouldNotBeNull();
        corregida.Abonos.ShouldBe(Money.De(62_000m));
        corregida.Esperado.ShouldBe(Money.De(162_000m));
    }

    [Fact]
    public async Task CambiarElMetodoDeUnaVentaDeAyer_NoTocaLaDeHoy()
    {
        var deAyer = _consulta.Agregar(Ayer.ToDateTime(new TimeOnly(9, 0)), RubroDeCaja.Ventas, 40_000m);
        await AbrirElAsync(Ayer, cerrada: true);
        await AbrirAsync(100_000m);
        _consulta.Agregar(_reloj.Ahora, RubroDeCaja.Ventas, 10_000m);

        _consulta.Hechos.Remove(deAyer); // Era Nequi: deja de ser un hecho del cajón.

        var historial = await _servicio.ListarAsync(null, null, Cancelacion);
        historial.Dias.Select(d => d.Dia).ShouldBe([Hoy, Ayer]);
        historial.Dias[0].Cuenta.Esperado.ShouldBe(Money.De(110_000m));
        historial.Dias[0].CuentaCorregida.ShouldBeNull();
        historial.Dias[1].Cuenta.Esperado.ShouldBe(Money.De(140_000m));
        historial.Dias[1].CuentaCorregida!.Esperado.ShouldBe(Money.De(100_000m));
    }

    [Fact]
    public async Task Listar_LosDiasSinCaja_EmpiezanConLaPrimera()
    {
        var primero = Hoy.AddDays(-6);
        await AbrirElAsync(primero, cerrada: true);
        _consulta.Agregar(primero.AddDays(-1).ToDateTime(new TimeOnly(10, 0)), RubroDeCaja.Ventas, 70_000m);
        Cobrar(primero.AddDays(1), 80_000m, 34_000m);
        Cobrar(primero.AddDays(3), 100_000m, 20_000m);
        var anulado = primero.AddDays(3).ToDateTime(new TimeOnly(18, 0));
        _consulta.Agregar(anulado, RubroDeCaja.Ventas, -20_000m, esAnulacion: true);
        _consulta.Agregar(anulado, RubroDeCaja.Gastos, -5_000m);

        (await _servicio.ListarAsync(null, null, Cancelacion)).SinCaja.ShouldBe(
        [
            new DiaSinCaja(primero.AddDays(3), 100_000m, 1),
            new DiaSinCaja(primero.AddDays(1), 114_000m, 2),
        ]);
        (await _servicio.ListarAsync(primero.AddDays(2), Ayer, Cancelacion)).SinCaja
            .ShouldHaveSingleItem().Dia.ShouldBe(primero.AddDays(3));
        (await _servicio.ListarAsync(null, primero.AddDays(2), Cancelacion)).SinCaja
            .ShouldHaveSingleItem().Dia.ShouldBe(primero.AddDays(1));
    }

    [Fact]
    public async Task Listar_SiNadieCobroEnEfectivo_NoEsUnDiaSinCaja()
    {
        await AbrirElAsync(Ayer.AddDays(-3), cerrada: true);
        _consulta.Agregar(Ayer.ToDateTime(new TimeOnly(10, 0)), RubroDeCaja.Gastos, -5_000m);
        Cobrar(Ayer.AddDays(-1), 30_000m);
        _consulta.Agregar(
            Ayer.AddDays(-1).ToDateTime(new TimeOnly(11, 0)), RubroDeCaja.Ventas, -30_000m, esAnulacion: true);

        (await _servicio.ListarAsync(null, null, Cancelacion)).SinCaja.ShouldBeEmpty();
    }

    [Fact]
    public async Task Listar_SinNingunaCaja_NoTraeNada()
    {
        Cobrar(Ayer, 80_000m);

        var historial = await _servicio.ListarAsync(null, null, Cancelacion);

        historial.Dias.ShouldBeEmpty();
        historial.SinCaja.ShouldBeEmpty();
    }

    [Fact]
    public async Task Listar_UnDiaConCaja_NoSaleTambienSinCaja()
    {
        Cobrar(Ayer, 80_000m);
        await AbrirElAsync(Ayer, cerrada: true);

        var historial = await _servicio.ListarAsync(null, null, Cancelacion);

        historial.Dias.ShouldHaveSingleItem().Cuenta.Ventas.ShouldBe(Money.De(80_000m));
        historial.SinCaja.ShouldBeEmpty();
    }

    [Fact]
    public async Task Listar_NoTraeHoySinCaja()
    {
        await AbrirElAsync(Ayer, cerrada: true);
        Cobrar(Hoy, 80_000m);

        var historial = await _servicio.ListarAsync(null, null, Cancelacion);

        historial.Dias.ShouldHaveSingleItem().Dia.ShouldBe(Ayer);
        historial.SinCaja.ShouldBeEmpty();
    }

    [Fact]
    public async Task PasadaLaMedianoche_LaDeAyerQuedaSinCerrar()
    {
        await AbrirAsync(100_000m);
        (await EstadoAsync()).SinCerrar.ShouldBeNull();

        _reloj.Ahora = Hoy.AddDays(1).ToDateTime(new TimeOnly(0, 0, 1));

        var estado = await EstadoAsync();
        estado.Hoy.ShouldBe(Hoy.AddDays(1));
        estado.DeHoy.ShouldBeNull();
        estado.SinCerrar!.Dia.ShouldBe(Hoy);
    }

    [Fact]
    public async Task Reabrir_LaDeHoy_LaGuardaAbierta()
    {
        await AbrirAsync(100_000m);
        await CerrarAsync(100_000m);

        (await _servicio.ReabrirAsync(Cancelacion)).EsExitoso.ShouldBeTrue();

        _cajas.Actualizaciones.ShouldBe(2);
        (await EstadoAsync()).DeHoy!.Cerrada.ShouldBeNull();
    }

    [Fact]
    public async Task Reabrir_PasadaLaMedianoche_Falla()
    {
        await AbrirElAsync(Ayer, cerrada: true);
        int antes = _cajas.Actualizaciones;

        (await _servicio.ReabrirAsync(Cancelacion)).Error.ShouldBe("Solo se puede volver a abrir la caja de hoy.");

        _cajas.Actualizaciones.ShouldBe(antes);
    }

    [Fact]
    public async Task Reabrir_SinNingunaCaja_Falla() =>
        (await _servicio.ReabrirAsync(Cancelacion)).Error.ShouldBe("Todavía no se ha abierto ninguna caja.");

    private Task<EstadoDeCaja> EstadoAsync() => _servicio.ObtenerAsync(Cancelacion);

    private async Task AbrirAsync(decimal baseInicial) =>
        (await _servicio.AbrirAsync(baseInicial, Cancelacion)).EsExitoso.ShouldBeTrue();

    private async Task MoverAsync(TipoDeMovimientoDeCaja tipo, decimal valor) =>
        (await _servicio.MoverAsync(tipo, valor, "Motivo", Cancelacion)).EsExitoso.ShouldBeTrue();

    // La última caja, contando justo lo que debe haber.
    private async Task CerrarAsync(decimal esperado) =>
        (await _servicio.CerrarAsync(_cajas.Cajas[^1].Id, esperado, esperado, null, Cancelacion)).EsExitoso.ShouldBeTrue();

    private async Task AbrirElAsync(DateOnly dia, decimal baseInicial = 100_000m, bool cerrada = false)
    {
        var ahora = _reloj.Ahora;
        _reloj.Ahora = dia.ToDateTime(new TimeOnly(8, 0));
        await AbrirAsync(baseInicial);
        if (cerrada)
        {
            var estado = await EstadoAsync();
            await CerrarAsync(estado.DeHoy!.Cuenta.Esperado.Valor);
        }

        _reloj.Ahora = ahora;
    }

    private void Cobrar(DateOnly dia, params decimal[] valores)
    {
        foreach (decimal valor in valores)
        {
            _consulta.Agregar(dia.ToDateTime(new TimeOnly(10, 0)), RubroDeCaja.Ventas, valor);
        }
    }

    private sealed class RelojAjustable : TimeProvider
    {
        public DateTime Ahora { get; set; }

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(Ahora, TimeSpan.Zero);
    }
}
