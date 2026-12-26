using System.Globalization;
using Ivranoq.Application.Common;

namespace Ivranoq.Application.Tests.Common;

public sealed class FechaDelComputadorTests
{
    private static readonly DateTime Ultimo = new(2026, 12, 15, 18, 0, 0);

    [Theory]
    [InlineData("2026-12-15 18:00", false)]
    [InlineData("2026-12-16 08:00", false)]
    [InlineData("2027-01-15 08:00", false)]
    [InlineData("2027-02-13 18:00", false)]
    [InlineData("2027-02-14 08:00", true)]
    [InlineData("2030-12-15 08:00", true)]
    [InlineData("2026-12-15 17:50", false)]
    [InlineData("2026-12-15 17:49", true)]
    [InlineData("2026-12-15 08:00", true)]
    [InlineData("2015-01-01 08:00", true)]
    public void EsDudosa_SiVaAtrasOSiPasoMasTiempoQueUnasVacaciones(string ahora, bool dudosa) =>
        FechaDelComputador.EsDudosa(DateTime.Parse(ahora, CultureInfo.InvariantCulture), Ultimo).ShouldBe(dudosa);
}
