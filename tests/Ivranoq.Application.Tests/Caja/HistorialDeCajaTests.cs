using Ivranoq.Application.Caja;
using Ivranoq.Domain.Caja;
using Ivranoq.Domain.Common;

namespace Ivranoq.Application.Tests.Caja;

public sealed class HistorialDeCajaTests : PruebasDeCaja
{
    [Fact]
    public async Task CambiarElMetodoDeUnaVentaDeAyer_NoTocaLaDeHoy()
    {
        var deAyer = Consulta.Agregar(Ayer.ToDateTime(new TimeOnly(9, 0)), RubroDeCaja.Ventas, 40_000m);
        await AbrirElAsync(Ayer, cerrada: true);
        await AbrirAsync(100_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 10_000m);

        Consulta.Hechos.Remove(deAyer); // Era Nequi: deja de ser un hecho del cajón.

        var historial = await Servicio.ListarAsync(null, null, Cancelacion);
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
        Consulta.Agregar(primero.AddDays(-1).ToDateTime(new TimeOnly(10, 0)), RubroDeCaja.Ventas, 70_000m);
        Cobrar(primero.AddDays(1), 80_000m, 34_000m);
        Cobrar(primero.AddDays(3), 100_000m, 20_000m);
        var anulado = primero.AddDays(3).ToDateTime(new TimeOnly(18, 0));
        Consulta.Agregar(anulado, RubroDeCaja.Ventas, -20_000m, esAnulacion: true);
        Consulta.Agregar(anulado, RubroDeCaja.Gastos, -5_000m);

        (await Servicio.ListarAsync(null, null, Cancelacion)).SinCaja.ShouldBe(
        [
            new DiaSinCaja(primero.AddDays(3), 100_000m, 1),
            new DiaSinCaja(primero.AddDays(1), 114_000m, 2),
        ]);
        (await Servicio.ListarAsync(primero.AddDays(2), Ayer, Cancelacion)).SinCaja
            .ShouldHaveSingleItem().Dia.ShouldBe(primero.AddDays(3));
        (await Servicio.ListarAsync(null, primero.AddDays(2), Cancelacion)).SinCaja
            .ShouldHaveSingleItem().Dia.ShouldBe(primero.AddDays(1));
    }

    [Fact]
    public async Task Listar_SiNadieCobroEnEfectivo_NoEsUnDiaSinCaja()
    {
        await AbrirElAsync(Ayer.AddDays(-3), cerrada: true);
        Consulta.Agregar(Ayer.ToDateTime(new TimeOnly(10, 0)), RubroDeCaja.Gastos, -5_000m);
        Cobrar(Ayer.AddDays(-1), 30_000m);
        Consulta.Agregar(
            Ayer.AddDays(-1).ToDateTime(new TimeOnly(11, 0)), RubroDeCaja.Ventas, -30_000m, esAnulacion: true);

        (await Servicio.ListarAsync(null, null, Cancelacion)).SinCaja.ShouldBeEmpty();
    }

    [Fact]
    public async Task Listar_SinNingunaCaja_NoTraeNada()
    {
        Cobrar(Ayer, 80_000m);

        var historial = await Servicio.ListarAsync(null, null, Cancelacion);

        historial.Dias.ShouldBeEmpty();
        historial.SinCaja.ShouldBeEmpty();
    }

    [Fact]
    public async Task Listar_UnDiaConCaja_NoSaleTambienSinCaja()
    {
        Cobrar(Ayer, 80_000m);
        await AbrirElAsync(Ayer, cerrada: true);

        var historial = await Servicio.ListarAsync(null, null, Cancelacion);

        historial.Dias.ShouldHaveSingleItem().Cuenta.Ventas.ShouldBe(Money.De(80_000m));
        historial.SinCaja.ShouldBeEmpty();
    }

    [Fact]
    public async Task Listar_NoTraeHoySinCaja()
    {
        await AbrirElAsync(Ayer, cerrada: true);
        Cobrar(Hoy, 80_000m);

        var historial = await Servicio.ListarAsync(null, null, Cancelacion);

        historial.Dias.ShouldHaveSingleItem().Dia.ShouldBe(Ayer);
        historial.SinCaja.ShouldBeEmpty();
    }
}
