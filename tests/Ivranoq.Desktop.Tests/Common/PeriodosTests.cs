using System.Globalization;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Tests.Common;

public sealed class PeriodosTests
{
    [Theory]
    [InlineData(Periodo.Hoy, "2026-12-15", "2026-12-15")]
    [InlineData(Periodo.UltimosSieteDias, "2026-12-09", "2026-12-15")]
    [InlineData(Periodo.EsteMes, "2026-12-01", "2026-12-31")]
    [InlineData(Periodo.MesAnterior, "2026-11-01", "2026-11-30")]
    [InlineData(Periodo.EsteAnio, "2026-01-01", "2026-12-31")]
    public void Periodos_SeResuelvenDesdeHoy(Periodo periodo, string desde, string hasta)
    {
        var (inicio, fin) = Periodos.Resolver(periodo, new DateOnly(2026, 12, 15), null, null);

        inicio.ShouldBe(DateOnly.Parse(desde, CultureInfo.InvariantCulture));
        fin.ShouldBe(DateOnly.Parse(hasta, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Periodos_TodoNoTieneLimites() =>
        Periodos.Resolver(Periodo.Todo, new DateOnly(2026, 12, 15), null, null).ShouldBe((null, null));

    // Hasta el fin del mes en curso, para no esconder lo registrado con fecha futura.
    [Fact]
    public void Resolver_UltimosTresMeses() =>
        Periodos.Resolver(Periodo.UltimosTresMeses, new DateOnly(2026, 12, 22), null, null)
            .ShouldBe((new DateOnly(2026, 9, 22), new DateOnly(2026, 12, 31)));

    [Fact]
    public void Opciones_TodasTienenNombreYNingunaSeRepite()
    {
        Periodos.Opciones.Select(o => o.Periodo).ShouldBe(Enum.GetValues<Periodo>());
        Periodos.Opciones.Single(o => o.Periodo == Periodo.UltimosTresMeses).Nombre.ShouldBe("Últimos 3 meses");
    }
}
