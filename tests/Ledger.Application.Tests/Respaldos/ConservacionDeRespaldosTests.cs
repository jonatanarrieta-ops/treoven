using System.Globalization;
using Ledger.Application.Respaldos;

namespace Ledger.Application.Tests.Respaldos;

public sealed class ConservacionDeRespaldosTests
{
    [Fact]
    public void Sobrantes_ConservaElMasRecienteDeCadaUnaDeLasUltimasCuatroSemanas()
    {
        // Martes 1 de diciembre de 2026 hacia atrás, un respaldo por día durante cinco semanas.
        var respaldos = Enumerable.Range(0, 35).Select(i => Automatico(new DateTime(2026, 12, 1).AddDays(-i))).ToList();

        var sobrantes = ConservacionDeRespaldos.Sobrantes(respaldos);
        var conservados = respaldos.Except(sobrantes).Select(r => r.Fecha).ToList();

        // Semanas 49 y 48: los siete diarios. Semanas 47 y 46: solo su domingo. La 45 ya no entra en las cuatro
        // semanas, y de octubre queda el 31, el más reciente del mes.
        conservados.Where(f => ISOWeek.GetWeekOfYear(f) == 47).ShouldBe([new DateTime(2026, 11, 22)]);
        conservados.Where(f => ISOWeek.GetWeekOfYear(f) == 46).ShouldBe([new DateTime(2026, 11, 15)]);
        conservados.ShouldNotContain(f => ISOWeek.GetWeekOfYear(f) == 45);
        conservados.ShouldContain(new DateTime(2026, 10, 31));
        conservados.Count.ShouldBe(ConservacionDeRespaldos.Diarios + 3);
    }

    [Fact]
    public void Sobrantes_PocosRespaldos_NoBorraNinguno()
    {
        var respaldos = Enumerable.Range(0, 5).Select(i => Automatico(new DateTime(2026, 12, 1).AddDays(-i))).ToList();

        ConservacionDeRespaldos.Sobrantes(respaldos).ShouldBeEmpty();
    }

    private static RespaldoResumen Automatico(DateTime dia)
    {
        string nombre = $"respaldo-automatico-{dia:yyyy-MM-dd}.zip";
        return new RespaldoResumen(nombre, nombre, dia, TipoDeRespaldo.Automatico, 100);
    }
}
