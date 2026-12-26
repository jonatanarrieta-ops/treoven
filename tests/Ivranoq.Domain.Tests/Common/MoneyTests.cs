using Ivranoq.Domain.Common;

namespace Ivranoq.Domain.Tests.Common;

public sealed class MoneyTests
{
    public static TheoryData<decimal, decimal> CasosDeRedondeo => new()
    {
        { 1.005m, 1.01m },
        { 1.004m, 1.00m },
        { 2.675m, 2.68m },
        { -1.005m, -1.01m },
        { 14900m, 14900m },
    };

    [Theory]
    [MemberData(nameof(CasosDeRedondeo))]
    public void De_RedondeaACentavosConLaMitadHaciaAfuera(decimal pesos, decimal esperado)
    {
        Money.De(pesos).Valor.ShouldBe(esperado);
    }

    [Fact]
    public void DesdeCentavos_YCentavos_SonConversionesExactas()
    {
        var monto = Money.DesdeCentavos(3_500_050);

        monto.Valor.ShouldBe(35_000.50m);
        monto.Centavos.ShouldBe(3_500_050);
    }

    [Fact]
    public void Suma_DecimosDePeso_NoPierdePrecision()
    {
        // Con double, 0.1 + 0.2 da 0.30000000000000004.
        (Money.De(0.1m) + Money.De(0.2m)).ShouldBe(Money.De(0.3m));
    }

    [Fact]
    public void Resta_PuedeDarNegativo()
    {
        (Money.De(10_000m) - Money.De(14_900m)).ShouldBe(Money.De(-4_900m));
    }

    [Fact]
    public void Multiplicacion_PrecioPorCantidad()
    {
        (Money.De(35_000m) * 3).ShouldBe(Money.De(105_000m));
    }

    [Fact]
    public void Igualdad_NoDependeDeLaEscalaDelDecimal()
    {
        Money.De(1.0m).ShouldBe(Money.De(1.00m));
        Money.De(1.0m).GetHashCode().ShouldBe(Money.De(1.00m).GetHashCode());
    }

    [Fact]
    public void Comparaciones_OrdenanPorValor()
    {
        var menor = Money.De(14_900m);
        var mayor = Money.De(35_000m);

        (menor < mayor).ShouldBeTrue();
        (mayor >= menor).ShouldBeTrue();
        menor.CompareTo(mayor).ShouldBeLessThan(0);
    }

    [Fact]
    public void Cero_EsElValorPorDefecto()
    {
        Money.Cero.ShouldBe(default);
        Money.Cero.Centavos.ShouldBe(0);
    }
}
