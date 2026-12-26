using Ivranoq.Domain.Seguridad;
using Ivranoq.Infrastructure.Seguridad;

namespace Ivranoq.Infrastructure.Tests.Seguridad;

public sealed class GeneradorDeCodigosTests
{
    private readonly GeneradorDeCodigos _generador = new();

    [Fact]
    public void Generar_TieneLaLongitudYSoloSimbolosPermitidos()
    {
        string codigo = _generador.GenerarCodigoRecuperacion();

        codigo.Length.ShouldBe(CodigoRecuperacion.Longitud);
        codigo.ShouldAllBe(c => CodigoRecuperacion.Alfabeto.Contains(c));
    }

    [Fact]
    public void Generar_MuchasVeces_NoRepite()
    {
        var codigos = Enumerable.Range(0, 1_000).Select(_ => _generador.GenerarCodigoRecuperacion()).ToHashSet();

        codigos.Count.ShouldBe(1_000);
    }
}
