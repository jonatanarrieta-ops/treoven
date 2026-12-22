using Ledger.Application.Caja;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;

namespace Ledger.Application.Tests.Caja;

public sealed class ServicioDeCajaTests : PruebasDeCaja
{
    [Fact]
    public async Task Abrir_ConVentasPrevias_LasIncluye()
    {
        Consulta.Agregar(Hoy.ToDateTime(new TimeOnly(7, 30)), RubroDeCaja.Ventas, 213_000m);

        await AbrirAsync(100_000m);

        var estado = await EstadoAsync();
        estado.DeHoy!.Cuenta.Ventas.ShouldBe(Money.De(213_000m));
        estado.DeHoy.Cuenta.Esperado.ShouldBe(Money.De(313_000m));
        estado.EfectivoDeHoy.ShouldBe(213_000m);
    }

    [Fact]
    public async Task EsPrimeraVentaSinCaja_SoloSinVentasNiCajaNiOtraSinCerrar()
    {
        (await Servicio.EsPrimeraVentaSinCajaAsync(Cancelacion)).ShouldBeTrue();

        await AbrirElAsync(Ayer);
        (await Servicio.EsPrimeraVentaSinCajaAsync(Cancelacion)).ShouldBeFalse();

        await CerrarAsync(100_000m);
        Cobrar(Ayer, 20_000m);
        (await Servicio.EsPrimeraVentaSinCajaAsync(Cancelacion)).ShouldBeTrue();

        Cobrar(Hoy, 20_000m);
        (await Servicio.EsPrimeraVentaSinCajaAsync(Cancelacion)).ShouldBeFalse();
    }

    [Fact]
    public async Task EsPrimeraVentaSinCaja_ConLaDeHoyAbiertaOCerrada_EsFalso()
    {
        await AbrirAsync(100_000m);
        (await Servicio.EsPrimeraVentaSinCajaAsync(Cancelacion)).ShouldBeFalse();

        await CerrarAsync(100_000m);
        (await Servicio.EsPrimeraVentaSinCajaAsync(Cancelacion)).ShouldBeFalse();
    }

    // Se pregunta en cada venta.
    [Fact]
    public async Task EsPrimeraVentaSinCaja_NoLeeLaPlata()
    {
        await Servicio.EsPrimeraVentaSinCajaAsync(Cancelacion);

        Consulta.Lecturas.ShouldBe(0);
    }

    [Fact]
    public async Task Abrir_ConUnaDeAyerSinCerrar_Falla()
    {
        await AbrirElAsync(Ayer);

        (await Servicio.AbrirAsync(100_000m, Cancelacion)).Error.ShouldBe("Primero cierre la caja del lunes 21 de diciembre.");

        Cajas.Cajas.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Abrir_DosVeces_Falla()
    {
        await AbrirAsync(100_000m);

        (await Servicio.AbrirAsync(50_000m, Cancelacion)).Error.ShouldBe("La caja de hoy ya está abierta.");

        Cajas.Cajas.ShouldHaveSingleItem().Base.ShouldBe(Money.De(100_000m));
    }

    [Fact]
    public async Task Abrir_ConLaDeHoyCerrada_NoDiceQueEstaAbierta()
    {
        await AbrirAsync(100_000m);
        await CerrarAsync(100_000m);

        (await Servicio.AbrirAsync(50_000m, Cancelacion)).Error.ShouldBe("La caja de hoy ya está cerrada.");

        Cajas.Cajas.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Abrir_ConBaseNegativa_FallaYNoGuarda()
    {
        (await Servicio.AbrirAsync(-1m, Cancelacion)).Error.ShouldBe("La plata para empezar no puede ser negativa.");

        Cajas.Cajas.ShouldBeEmpty();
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
        Reloj.Ahora = Hoy.ToDateTime(new TimeOnly(11, 0));
        await MoverAsync(TipoDeMovimientoDeCaja.Entrada, 30_000m);
        var gasto = Consulta.Agregar(Hoy.ToDateTime(new TimeOnly(12, 0)), RubroDeCaja.Gastos, -18_000m);
        var venta = Consulta.Agregar(Hoy.ToDateTime(new TimeOnly(10, 0)), RubroDeCaja.Ventas, 89_000m);
        Consulta.Agregar(Ayer.ToDateTime(new TimeOnly(10, 0)), RubroDeCaja.Ventas, 999m);

        var estado = await EstadoAsync();

        estado.Hechos.ShouldBe([gasto, Cajas.Cajas[0].Movimientos[0].ComoHecho(), venta]);
        estado.DeHoy!.Cuenta.ShouldBe(CuentaDeCaja.De(Money.De(100_000m), estado.Hechos));
        estado.EfectivoDeHoy.ShouldBe(101_000m);
    }

    [Fact]
    public async Task Hechos_EnElMismoInstante_LaAnulacionQuedaDespuesDelCobro()
    {
        var momento = Hoy.ToDateTime(new TimeOnly(8, 0));
        var anulacion = Consulta.Agregar(momento, RubroDeCaja.Ventas, -50_000m, esAnulacion: true);
        var cobro = Consulta.Agregar(momento, RubroDeCaja.Ventas, 50_000m);

        (await EstadoAsync()).Hechos.ShouldBe([anulacion, cobro]);
    }

    [Fact]
    public async Task Mover_SinCajaDeHoy_Falla()
    {
        await AbrirElAsync(Ayer);

        (await Servicio.MoverAsync(TipoDeMovimientoDeCaja.Entrada, 5_000m, "Sencillo", Cancelacion)).Error
            .ShouldBe("Abra la caja de hoy para registrar esto.");

        Cajas.Actualizaciones.ShouldBe(0);
    }

    [Fact]
    public async Task Mover_PuedeSacarLoQueYaEntroHoyPeroNoMas()
    {
        await AbrirAsync(100_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 50_000m);

        (await Servicio.MoverAsync(TipoDeMovimientoDeCaja.Retiro, 150_001m, "Banco", Cancelacion)).Error
            .ShouldBe("No puede sacar más de lo que debe haber en el cajón.");
        Cajas.Actualizaciones.ShouldBe(0);

        await MoverAsync(TipoDeMovimientoDeCaja.Retiro, 150_000m);

        Cajas.Actualizaciones.ShouldBe(1);
        (await EstadoAsync()).DeHoy!.Cuenta.Esperado.ShouldBe(Money.Cero);
    }

    [Fact]
    public async Task Cerrar_LaDeAyerConVentasHoy_SoloCuentaAyer()
    {
        await AbrirElAsync(Ayer);
        Consulta.Agregar(Ayer.ToDateTime(new TimeOnly(15, 0)), RubroDeCaja.Ventas, 40_000m);
        Consulta.Agregar(Hoy.ToDateTime(new TimeOnly(8, 0)), RubroDeCaja.Ventas, 25_000m);

        var estado = await EstadoAsync();
        estado.SinCerrar!.Cuenta.Esperado.ShouldBe(Money.De(140_000m));
        estado.EfectivoDeHoy.ShouldBe(25_000m);

        (await Servicio.CerrarAsync(estado.SinCerrar.Id, 140_000m, 140_000m, null, Cancelacion)).EsExitoso.ShouldBeTrue();

        Cajas.Actualizaciones.ShouldBe(1);
        Cajas.Cajas[0].Cierre!.Ventas.ShouldBe(Money.De(40_000m));
        Cajas.Cajas[0].Cerrada.ShouldBe(Reloj.Ahora);
    }

    // La del lunes se cierra el jueves: en el cajón también está lo del martes, lo del miércoles y lo de hoy.
    [Fact]
    public async Task EfectivoDespues_SumaTodosLosDiasQueSiguenALaSinCerrar()
    {
        var lunes = Ayer.AddDays(-2);
        await AbrirElAsync(lunes);
        Cobrar(lunes, 40_000m);
        Cobrar(lunes.AddDays(-1), 7_000m);
        Cobrar(lunes.AddDays(1), 90_000m, 60_000m);
        Consulta.Agregar(lunes.AddDays(1).ToDateTime(new TimeOnly(12, 0)), RubroDeCaja.Gastos, -18_000m);
        Consulta.Agregar(Ayer.ToDateTime(new TimeOnly(23, 59)), RubroDeCaja.Devoluciones, -35_000m, esAnulacion: true);
        Cobrar(Hoy, 25_000m);
        Cobrar(Hoy.AddDays(1), 3_000m);

        var estado = await EstadoAsync();

        (estado.EfectivoDespues, estado.EfectivoDeHoy).ShouldBe((122_000m, 25_000m));
        estado.SinCerrar!.Cuenta.Esperado.ShouldBe(Money.De(140_000m));
    }

    [Fact]
    public async Task EfectivoDespues_DeLaDeAyer_EsElDeHoy()
    {
        await AbrirElAsync(Ayer);
        Cobrar(Ayer, 40_000m);
        Cobrar(Hoy, 25_000m);

        (await EstadoAsync()).EfectivoDespues.ShouldBe(25_000m);
    }

    [Fact]
    public async Task EfectivoDespues_SinCajaSinCerrar_EsCero()
    {
        Cobrar(Ayer, 40_000m);
        await AbrirAsync(100_000m);
        Cobrar(Hoy, 25_000m);

        (await EstadoAsync()).EfectivoDespues.ShouldBe(0m);
    }

    [Fact]
    public async Task Cerrar_SiEntroUnaVentaMientrasContaba_NoCierra()
    {
        await AbrirAsync(100_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 50_000m);

        (await Servicio.CerrarAsync(Cajas.Cajas[0].Id, 100_000m, 100_000m, null, Cancelacion)).Error
            .ShouldBe(ServicioDeCaja.CambioLoEsperado);

        Cajas.Cajas[0].EstaCerrada.ShouldBeFalse();
        Cajas.Actualizaciones.ShouldBe(0);
    }

    // La pantalla muestra pesos enteros: con esos se cierra, aunque la cuenta tenga centavos.
    [Fact]
    public async Task Cerrar_ConCentavos_ComparaLoQueSeVe()
    {
        await AbrirAsync(100_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 50_000.50m);

        await CerrarAsync(150_001m);

        Cajas.Cajas[0].Cierre!.Esperado.ShouldBe(Money.De(150_000.50m));
    }

    [Fact]
    public async Task Cerrar_DosVeces_DiceQueYaEstaCerrada()
    {
        await AbrirAsync(100_000m);
        await CerrarAsync(100_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 50_000m);

        (await Servicio.CerrarAsync(Cajas.Cajas[0].Id, 100_000m, 100_000m, null, Cancelacion)).Error
            .ShouldBe("La caja ya está cerrada.");

        Cajas.Actualizaciones.ShouldBe(1);
    }

    [Fact]
    public async Task Cerrar_UnaQueNoExiste_Falla() =>
        (await Servicio.CerrarAsync(Guid.Empty, 0m, 0m, null, Cancelacion)).Error.ShouldBe("La caja no existe.");

    [Fact]
    public async Task VentaDespuesDeCerrar_DejaLaGuardadaYDaCuentaCorregida()
    {
        await AbrirAsync(100_000m);
        await CerrarAsync(100_000m);
        (await EstadoAsync()).DeHoy!.CuentaCorregida.ShouldBeNull();

        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 62_000m);

        var caja = (await EstadoAsync()).DeHoy!;
        caja.Cuenta.Esperado.ShouldBe(Money.De(100_000m));
        caja.Contado.ShouldBe(100_000m);
        caja.CuentaCorregida!.Esperado.ShouldBe(Money.De(162_000m));
    }

    [Fact]
    public async Task CambioDeRubroConElMismoTotal_DaCuentaCorregida()
    {
        await AbrirAsync(100_000m);
        var venta = Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 62_000m);
        await CerrarAsync(162_000m);

        Consulta.Hechos.Remove(venta);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Abonos, 62_000m);

        var corregida = (await EstadoAsync()).DeHoy!.CuentaCorregida.ShouldNotBeNull();
        corregida.Abonos.ShouldBe(Money.De(62_000m));
        corregida.Esperado.ShouldBe(Money.De(162_000m));
    }

    [Fact]
    public async Task DeNoche_LaCajaSigueSiendoLaDelMismoDia()
    {
        await AbrirAsync(100_000m);

        Reloj.Ahora = Hoy.ToDateTime(new TimeOnly(19, 30));
        await MoverAsync(TipoDeMovimientoDeCaja.Entrada, 30_000m);

        var estado = await EstadoAsync();
        estado.Hoy.ShouldBe(Hoy);
        estado.SinCerrar.ShouldBeNull();
        estado.DeHoy!.Dia.ShouldBe(Hoy);
        estado.Hechos.ShouldHaveSingleItem().Momento.ShouldBe(Reloj.Ahora);

        await CerrarAsync(130_000m);
        (await EstadoAsync()).DeHoy!.Cerrada.ShouldBe(Reloj.Ahora);
        (await Servicio.ReabrirAsync(Cancelacion)).EsExitoso.ShouldBeTrue();
    }

    [Fact]
    public async Task Abrir_DeNoche_EsLaCajaDeEseDia()
    {
        Reloj.Ahora = Hoy.ToDateTime(new TimeOnly(19, 30));

        await AbrirAsync(100_000m);

        var caja = Cajas.Cajas.ShouldHaveSingleItem();
        caja.Dia.ShouldBe(Hoy);
        caja.Abierta.ShouldBe(Reloj.Ahora);
    }

    [Fact]
    public async Task PasadaLaMedianoche_LaDeAyerQuedaSinCerrar()
    {
        await AbrirAsync(100_000m);
        (await EstadoAsync()).SinCerrar.ShouldBeNull();

        Reloj.Ahora = Hoy.AddDays(1).ToDateTime(new TimeOnly(0, 0, 1));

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

        (await Servicio.ReabrirAsync(Cancelacion)).EsExitoso.ShouldBeTrue();

        Cajas.Actualizaciones.ShouldBe(2);
        (await EstadoAsync()).DeHoy!.Cerrada.ShouldBeNull();
    }

    [Fact]
    public async Task Reabrir_PasadaLaMedianoche_Falla()
    {
        await AbrirElAsync(Ayer, cerrada: true);
        int antes = Cajas.Actualizaciones;

        (await Servicio.ReabrirAsync(Cancelacion)).Error.ShouldBe("Solo se puede volver a abrir la caja de hoy.");

        Cajas.Actualizaciones.ShouldBe(antes);
    }

    [Fact]
    public async Task Reabrir_SinNingunaCaja_Falla() =>
        (await Servicio.ReabrirAsync(Cancelacion)).Error.ShouldBe("Todavía no se ha abierto ninguna caja.");
}
