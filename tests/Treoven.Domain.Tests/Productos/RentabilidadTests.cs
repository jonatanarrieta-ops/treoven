using Treoven.Domain.Common;
using Treoven.Domain.Productos;

namespace Treoven.Domain.Tests.Productos;

public sealed class RentabilidadTests
{
    [Theory]
    [InlineData(48_500, 89_000, 45)]
    [InlineData(75_000, 100_000, 25)]
    [InlineData(75_100, 100_000, 24)]
    [InlineData(0, 20_000, 100)]
    [InlineData(20_000, 20_000, 0)]
    [InlineData(130_000, 100_000, -30)]
    [InlineData(100_100, 100_000, -1)]
    [InlineData(30_000_000, 1, int.MinValue)]
    public void Porcentaje_EsSobreElPrecioDeVentaYHaciaAbajo(int costo, int precio, int esperado) =>
        Rentabilidad.Porcentaje(Money.De(costo), Money.De(precio)).ShouldBe(esperado);

    [Theory]
    [InlineData(0)]
    [InlineData(5_000)]
    public void Porcentaje_SinPrecioDeVenta_EsNulo(int costo) =>
        Rentabilidad.Porcentaje(Money.De(costo), Money.Cero).ShouldBeNull();

    [Theory]
    [InlineData(48_500, 89_000, false)]
    [InlineData(75_000, 100_000, false)]
    [InlineData(75_100, 100_000, true)]
    [InlineData(130_000, 100_000, true)]
    [InlineData(5_000, 0, true)]
    [InlineData(0, 0, false)]
    public void EsBaja_CuandoNoLlegaAlMinimo(int costo, int precio, bool esperado) =>
        Rentabilidad.EsBaja(Money.De(costo), Money.De(precio)).ShouldBe(esperado);
}
