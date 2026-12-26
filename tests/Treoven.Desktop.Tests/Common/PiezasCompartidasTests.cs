using Treoven.Desktop.Common;

namespace Treoven.Desktop.Tests.Common;

public sealed class PiezasCompartidasTests
{
    [Fact]
    public void TurnoDeConsulta_SoloLaUltimaPedidaEsVigente()
    {
        var turnos = new TurnoDeConsulta();

        int vieja = turnos.Pedir();
        int nueva = turnos.Pedir();

        turnos.EsVigente(vieja).ShouldBeFalse();
        turnos.EsVigente(nueva).ShouldBeTrue();
    }

    [Fact]
    public void RecargaDeLista_EstaEnCursoSoloMientrasRecarga()
    {
        var recarga = new RecargaDeLista();
        bool durante = false;

        recarga.Hacer(() => durante = recarga.EnCurso);

        durante.ShouldBeTrue();
        recarga.EnCurso.ShouldBeFalse();
    }

    [Fact]
    public void RecargaDeLista_SiFallaLaRecarga_NoQuedaEnCurso()
    {
        var recarga = new RecargaDeLista();

        Should.Throw<InvalidOperationException>(() => recarga.Hacer(() => throw new InvalidOperationException()));

        recarga.EnCurso.ShouldBeFalse();
    }

    [Fact]
    public async Task EsperaAlEscribir_SoloSigueLaUltimaTecla()
    {
        var espera = new EsperaAlEscribir();

        var primera = espera.EsperarAsync();
        var segunda = espera.EsperarAsync();

        (await primera).ShouldBeFalse();
        (await segunda).ShouldBeTrue();
    }
}
