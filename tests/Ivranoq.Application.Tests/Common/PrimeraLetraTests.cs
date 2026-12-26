using Ivranoq.Application.Common;

namespace Ivranoq.Application.Tests.Common;

public sealed class PrimeraLetraTests
{
    [Theory]
    [InlineData("Última compra de Laura", "última compra de Laura")]
    [InlineData("hoy", "hoy")]
    [InlineData("Ñ", "ñ")]
    [InlineData("", "")]
    public void EnMinuscula_SoloCambiaLaPrimera(string texto, string esperado) => PrimeraLetra.EnMinuscula(texto).ShouldBe(esperado);

    [Theory]
    [InlineData("éxito de Laura", "Éxito de Laura")]
    [InlineData("lunes 21", "Lunes 21")]
    [InlineData("", "")]
    public void EnMayuscula_SoloCambiaLaPrimera(string texto, string esperado) => PrimeraLetra.EnMayuscula(texto).ShouldBe(esperado);
}
