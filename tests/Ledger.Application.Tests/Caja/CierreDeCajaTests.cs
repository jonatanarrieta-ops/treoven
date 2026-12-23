using Ledger.Application.Caja;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;

namespace Ledger.Application.Tests.Caja;

// Cerrar la caja y lo que cambia después de cerrarla.
public sealed class CierreDeCajaTests : PruebasDeCaja
{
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
}
