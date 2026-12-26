using Treoven.Domain.Productos;

namespace Treoven.Domain.Tests.Productos;

public sealed class RotacionTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 22);

    [Theory]
    [InlineData(0, 5, false)]
    [InlineData(59, 5, false)]
    [InlineData(60, 5, true)]
    [InlineData(200, 1, true)]
    [InlineData(200, 0, false)]
    public void EstaQuieto_DesdeLosSesentaDiasYSoloConUnidades(int dias, int stock, bool esperado) =>
        Rotacion.EstaQuieto(Hoy.AddDays(-dias), stock, Hoy).ShouldBe(esperado);
}
