using Treoven.Domain.Common;
using Treoven.Infrastructure.Persistencia.Conversiones;

namespace Treoven.Infrastructure.Tests.Persistencia;

public sealed class ConversionesTests
{
    [Fact]
    public void MoneyConverter_GuardaCentavosYLosLeeSinPerderNada()
    {
        var convertidor = new MoneyConverter();
        var monto = Money.De(35_000.50m);

        object? guardado = convertidor.ConvertToProvider(monto);
        guardado.ShouldBe(3_500_050L);
        convertidor.ConvertFromProvider(guardado).ShouldBe(monto);
    }

    [Fact]
    public void MoneyConverter_ConservaNegativos()
    {
        var convertidor = new MoneyConverter();

        convertidor.ConvertToProvider(Money.De(-4_900m)).ShouldBe(-490_000L);
    }

    [Fact]
    public void PercentageConverter_GuardaPuntosBasicos()
    {
        var convertidor = new PercentageConverter();
        var porcentaje = Percentage.De(10.5m);

        object? guardado = convertidor.ConvertToProvider(porcentaje);
        guardado.ShouldBe(1050);
        convertidor.ConvertFromProvider(guardado).ShouldBe(porcentaje);
    }
}
