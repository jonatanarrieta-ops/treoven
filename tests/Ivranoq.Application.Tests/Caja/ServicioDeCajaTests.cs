using Ivranoq.Domain.Caja;
using Ivranoq.Domain.Common;

namespace Ivranoq.Application.Tests.Caja;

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

        await CerrarCuadradaAsync(100_000m);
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

        await CerrarCuadradaAsync(100_000m);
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
        await CerrarCuadradaAsync(100_000m);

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

        await CerrarCuadradaAsync(130_000m);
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
        await CerrarCuadradaAsync(100_000m);

        (await Servicio.ReabrirAsync(Cancelacion)).EsExitoso.ShouldBeTrue();

        Cajas.Actualizaciones.ShouldBe(2);
        (await EstadoAsync()).DeHoy!.Cerrada.ShouldBeNull();
    }

    // Queda así si se abrió con la fecha del computador adelantada.
    [Fact]
    public async Task UnaCajaConFechaFutura_NoEstorbaALaDeHoy()
    {
        await AbrirElAsync(Hoy.AddYears(4), 999_000m);
        await AbrirElAsync(Ayer, 80_000m, cerrada: true);
        (await EstadoAsync()).BaseSugerida.ShouldBe(80_000m);

        await AbrirAsync(100_000m);
        await CerrarCuadradaAsync(100_000m);

        (await Servicio.ReabrirAsync(Cancelacion)).EsExitoso.ShouldBeTrue();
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
