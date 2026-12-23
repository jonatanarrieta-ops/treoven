using Ledger.Domain.Caja;

namespace Ledger.Application.Tests.Caja;

// Lo que hay en el cajón con la caja de hoy cerrada: lo contado y lo que pasó después.
public sealed class CajonDespuesDeCerrarTests : PruebasDeCaja
{
    [Fact]
    public async Task SinCambios_EsLoContado()
    {
        await CerrarContandoAsync(134_000m);

        await EnElCajonHayAsync(134_000m);
    }

    [Fact]
    public async Task ConLaCajaAbierta_NoHayContado()
    {
        await AbrirAsync(100_000m);

        (await EstadoAsync()).DeHoy!.EnElCajon.ShouldBeNull();
    }

    [Fact]
    public async Task VentaDespuesDeCerrar_Suma()
    {
        await CerrarContandoAsync(136_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 62_000m);

        await EnElCajonHayAsync(198_000m);
    }

    [Fact]
    public async Task AnulacionDespuesDeCerrar_Resta()
    {
        await CerrarContandoAsync(136_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, -36_000m, esAnulacion: true);

        await EnElCajonHayAsync(100_000m);
    }

    // Lo que faltaba al cerrar sigue faltando.
    [Fact]
    public async Task CerradaConDiferencia_ParteDeLoContado()
    {
        await CerrarContandoAsync(134_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 62_000m);

        await EnElCajonHayAsync(196_000m);
    }

    [Fact]
    public async Task CambioQueDejaElMismoTotal_EsLoContado()
    {
        await CerrarContandoAsync(134_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 20_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Gastos, -20_000m);

        (await EstadoAsync()).DeHoy!.CuentaCorregida.ShouldNotBeNull();
        await EnElCajonHayAsync(134_000m);
    }

    // De 136.000,40 a 136.000,60 se ve un peso más, y eso es lo que suma.
    [Fact]
    public async Task ConCentavos_SumaLosPesosQueSeVen()
    {
        await CerrarContandoAsync(134_000m, centavos: 0.40m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 0.20m);

        await EnElCajonHayAsync(134_001m);
    }

    // Debe haber 136.000.
    private async Task CerrarContandoAsync(decimal contado, decimal centavos = 0m)
    {
        await AbrirAsync(100_000m);
        Consulta.Agregar(Reloj.Ahora, RubroDeCaja.Ventas, 36_000m + centavos);
        (await Servicio.CerrarAsync(Cajas.Cajas[0].Id, 136_000m, contado, "Nota", Cancelacion)).EsExitoso.ShouldBeTrue();
    }

    private async Task EnElCajonHayAsync(decimal esperado) => (await EstadoAsync()).DeHoy!.EnElCajon.ShouldBe(esperado);
}
