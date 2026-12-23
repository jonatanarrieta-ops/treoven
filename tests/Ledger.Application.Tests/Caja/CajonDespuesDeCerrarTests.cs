using Ledger.Domain.Caja;

namespace Ledger.Application.Tests.Caja;

// Lo que hay en el cajón con la caja de hoy cerrada: lo contado y la plata que entró o salió después.
public sealed class CajonDespuesDeCerrarTests : PruebasDeCaja
{
    private HechoDeCaja _venta = null!;
    private HechoDeCaja _gasto = null!;

    [Fact]
    public async Task SinNadaDespues_EsLoContado()
    {
        await CerrarContandoAsync(134_000m);

        await EnElCajonHayAsync(134_000m, trasElCierre: 0m);
    }

    [Fact]
    public async Task ConLaCajaAbierta_NoHayContado()
    {
        await AbrirAsync(100_000m);
        Cobrar(Hoy, 62_000m);

        var estado = await EstadoAsync();
        (estado.EnElCajon, estado.EfectivoTrasElCierre).ShouldBe((null, 0m));
    }

    [Fact]
    public async Task Venta_Suma()
    {
        await CerrarContandoAsync(136_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 62_000m);

        await EnElCajonHayAsync(198_000m, trasElCierre: 62_000m);
    }

    // Lo que faltaba al cerrar sigue faltando.
    [Fact]
    public async Task CerradaConDiferencia_ParteDeLoContado()
    {
        await CerrarContandoAsync(134_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 62_000m);

        await EnElCajonHayAsync(196_000m, trasElCierre: 62_000m);
    }

    [Fact]
    public async Task AnulacionDeUnaVentaDeAntes_Resta()
    {
        await CerrarContandoAsync(136_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, -54_000m, esAnulacion: true);

        await EnElCajonHayAsync(82_000m, trasElCierre: -54_000m);
    }

    // De efectivo a Nequi: la venta deja de estar entre lo que movió el cajón, pero la plata ya estaba contada.
    [Fact]
    public async Task CorregirElMetodoDeUnPago_NoCambiaLoContado()
    {
        await CerrarContandoAsync(136_000m);
        Consulta.Hechos.Remove(_venta);

        await EnElCajonHayAsync(136_000m, trasElCierre: 0m);
        (await EstadoAsync()).DeHoy!.CuentaCorregida.ShouldNotBeNull();
    }

    // El gasto editado conserva el momento en que se registró.
    [Fact]
    public async Task EditarUnGasto_NoCambiaLoContado()
    {
        await CerrarContandoAsync(136_000m);
        Consulta.Hechos.Remove(_gasto);
        Consulta.Agregar(_gasto.Momento, RubroDeCaja.Gastos, -25_000m);

        await EnElCajonHayAsync(136_000m, trasElCierre: 0m);
        (await EstadoAsync()).DeHoy!.CuentaCorregida.ShouldNotBeNull();
    }

    [Fact]
    public async Task VentaYSuAnulacion_QuedaEnLoContado()
    {
        await CerrarContandoAsync(134_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 62_000m);
        Consulta.Agregar(Reloj.Ahora.AddMinutes(5), RubroDeCaja.Ventas, -62_000m, esAnulacion: true);

        await EnElCajonHayAsync(134_000m, trasElCierre: 0m);
    }

    [Fact]
    public async Task ConCentavos_SumaPesosEnteros()
    {
        await CerrarContandoAsync(134_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 62_000.40m);

        await EnElCajonHayAsync(196_000m, trasElCierre: 62_000m);
    }

    // Debe haber 136.000. Después queda una hora más tarde.
    private async Task CerrarContandoAsync(decimal contado)
    {
        await AbrirAsync(100_000m);
        _venta = Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 54_000m);
        _gasto = Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Gastos, -18_000m);
        Reloj.Ahora = Reloj.Ahora.AddHours(1);
        (await Servicio.CerrarAsync(Cajas.Cajas[0].Id, 136_000m, contado, "Nota", Cancelacion)).EsExitoso.ShouldBeTrue();
        Reloj.Ahora = Reloj.Ahora.AddHours(1);
    }

    private async Task EnElCajonHayAsync(decimal esperado, decimal trasElCierre)
    {
        var estado = await EstadoAsync();
        (estado.EnElCajon, estado.EfectivoTrasElCierre).ShouldBe((esperado, trasElCierre));
    }
}
