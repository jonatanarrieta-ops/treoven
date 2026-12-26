using Ivranoq.Application.Caja;
using Ivranoq.Domain.Caja;
using Ivranoq.Domain.Common;

namespace Ivranoq.Application.Tests.Caja;

public sealed class CuentaEnTextoTests
{
    private static readonly CuentaDeCaja Cuenta = new(
        Money.De(100_000.40m), Money.De(12_500_000m), Money.Cero, Money.De(-0.30m), Money.De(30_000m), Money.De(-150_000m), Money.De(-35_000m));

    [Fact]
    public void Renglones_EnPesosEnteros_SinLosQueQuedanEnCero() =>
        CuentaEnTexto.Renglones(Cuenta).ShouldBe(
        [
            new(null, "Empezó con", "$ 100.000"),
            new(RubroDeCaja.Ventas, "Ventas", "+$ 12.500.000"),
            new(RubroDeCaja.Entradas, "Metió", "+$ 30.000"),
            new(RubroDeCaja.Retiros, "Sacó", "−$ 150.000"),
            new(RubroDeCaja.Devoluciones, "Devoluciones", "−$ 35.000", "de otros días"),
        ]);

    [Theory]
    [InlineData(-1, "Faltaron")]
    [InlineData(1, "Sobraron")]
    [InlineData(0, "Cuadró")]
    public void Rotulo_DiceComoQuedo(int diferencia, string esperado) => CuentaEnTexto.Rotulo(diferencia).ShouldBe(esperado);

    [Fact]
    public void LoQueCambio_SoloDaOtraCifraSiElTotalEsOtro()
    {
        var dia = new DiaDeCaja(Guid.CreateVersion7(), new DateOnly(2026, 12, 19), default, default, 1m, "No sé", Cuenta, null);

        CuentaEnTexto.LoQueCambio(dia).ShouldBeEmpty();
        CuentaEnTexto.LoQueCambio(dia with { CuentaCorregida = Cuenta with { Entradas = Money.De(30_000.10m) } })
            .ShouldBe("Algo cambió después de cerrar.");
        CuentaEnTexto.LoQueCambio(dia with { CuentaCorregida = Cuenta with { Entradas = Money.Cero } })
            .ShouldBe("Con lo que cambió después de cerrar, debía haber $\u00a012.415.000.");
    }
}
