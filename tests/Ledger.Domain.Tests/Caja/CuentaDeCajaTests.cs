using Ledger.Domain.Caja;
using Ledger.Domain.Common;

namespace Ledger.Domain.Tests.Caja;

public sealed class CuentaDeCajaTests
{
    private static readonly DateTime Momento = new(2026, 12, 22, 10, 0, 0);

    private static HechoDeCaja Hecho(RubroDeCaja rubro, decimal valor, bool esAnulacion = false) =>
        new(Momento, rubro, Money.De(valor), esAnulacion);

    [Fact]
    public void De_ConLosHechosDeLaMaqueta_Da430000()
    {
        var cuenta = CuentaDeCaja.De(
            Money.De(100_000m),
            [
                Hecho(RubroDeCaja.Ventas, 89_000m),
                Hecho(RubroDeCaja.Ventas, 124_000m),
                Hecho(RubroDeCaja.Abonos, 50_000m),
                Hecho(RubroDeCaja.Gastos, -18_000m),
                Hecho(RubroDeCaja.Ventas, 62_000m),
                Hecho(RubroDeCaja.Retiros, -150_000m),
                Hecho(RubroDeCaja.Entradas, 30_000m),
                Hecho(RubroDeCaja.Devoluciones, -35_000m, esAnulacion: true),
                Hecho(RubroDeCaja.Ventas, 178_000m),
            ]);

        cuenta.ShouldBe(new CuentaDeCaja(
            Base: Money.De(100_000m),
            Ventas: Money.De(453_000m),
            Abonos: Money.De(50_000m),
            Gastos: Money.De(-18_000m),
            Entradas: Money.De(30_000m),
            Retiros: Money.De(-150_000m),
            Devoluciones: Money.De(-35_000m)));
        cuenta.Esperado.ShouldBe(Money.De(430_000m));
    }

    [Fact]
    public void De_UnaVentaAnuladaElMismoDia_NoSumaEnVentas()
    {
        var cuenta = CuentaDeCaja.De(
            Money.De(100_000m),
            [
                Hecho(RubroDeCaja.Ventas, 80_000m),
                Hecho(RubroDeCaja.Ventas, 50_000m),
                Hecho(RubroDeCaja.Ventas, -50_000m, esAnulacion: true),
            ]);

        cuenta.Ventas.ShouldBe(Money.De(80_000m));
        cuenta.Devoluciones.ShouldBe(Money.Cero);
        cuenta.Esperado.ShouldBe(Money.De(180_000m));
    }

    [Fact]
    public void De_SinHechos_EsLaBase() =>
        CuentaDeCaja.De(Money.De(100_000m), []).Esperado.ShouldBe(Money.De(100_000m));

    [Fact]
    public void De_UnRubroQueNoExiste_EsUnErrorDePrograma() =>
        Should.Throw<ArgumentOutOfRangeException>(() => CuentaDeCaja.De(Money.Cero, [Hecho((RubroDeCaja)9, 5_000m)]));

    [Fact]
    public void Esperado_PuedeSerNegativo() =>
        CuentaDeCaja.De(Money.De(10_000m), [Hecho(RubroDeCaja.Gastos, -45_000m)]).Esperado.ShouldBe(Money.De(-35_000m));

    // En pesos enteros, como se ve en pantalla.
    [Theory]
    [InlineData(100_000, 0)]
    [InlineData(98_000, -2_000)]
    [InlineData(100_500, 500)]
    [InlineData(100_000.40, 0)]
    [InlineData(99_999.40, -1)]
    public void DiferenciaCon_DiceCuantoFaltaOSobra(double contado, int diferencia) =>
        CuentaDeCaja.De(Money.De(99_999.50m), []).DiferenciaCon(Money.De((decimal)contado)).ShouldBe(Money.De(diferencia));
}
