using Treoven.Domain.Common;

namespace Treoven.Domain.Tests.Common;

public sealed class PercentageTests
{
    [Fact]
    public void De_ConvierteAPuntosBasicos()
    {
        var porcentaje = Percentage.De(10.5m);

        porcentaje.PuntosBasicos.ShouldBe(1050);
        porcentaje.Valor.ShouldBe(10.5m);
    }

    [Fact]
    public void De_RedondeaADosDecimales()
    {
        Percentage.De(7.125m).PuntosBasicos.ShouldBe(713);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10_001)]
    public void DesdePuntosBasicos_FueraDeRango_Lanza(int puntosBasicos)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Percentage.DesdePuntosBasicos(puntosBasicos));
    }

    [Fact]
    public void De_LimitesValidos_SeAceptan()
    {
        Percentage.De(0m).ShouldBe(Percentage.Cero);
        Percentage.De(100m).PuntosBasicos.ShouldBe(10_000);
    }

    public static TheoryData<decimal, decimal, decimal> CasosDeAplicacion => new()
    {
        { 10m, 100_000m, 10_000m },
        { 7.5m, 33_333m, 2_499.98m }, // 2 499,975 se redondea hacia afuera
        { 0m, 50_000m, 0m },
        { 100m, 35_000m, 35_000m },
    };

    [Theory]
    [MemberData(nameof(CasosDeAplicacion))]
    public void AplicarA_CalculaElPorcentajeRedondeadoACentavos(decimal porcentaje, decimal monto, decimal esperado)
    {
        Percentage.De(porcentaje).AplicarA(Money.De(monto)).ShouldBe(Money.De(esperado));
    }
}
