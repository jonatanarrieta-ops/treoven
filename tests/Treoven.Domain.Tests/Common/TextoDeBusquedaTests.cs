using Treoven.Domain.Common;

namespace Treoven.Domain.Tests.Common;

public sealed class TextoDeBusquedaTests
{
    [Theory]
    [InlineData("Libreta Rosá", "libreta rosa")]
    [InlineData("  ESFERO VINOTINTO ", "esfero vinotinto")]
    [InlineData("Camión Ñandú", "camion nandu")]
    [InlineData("Ter-01", "ter-01")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Normalizar_QuitaTildesMayusculasYEspaciosExternos(string? texto, string esperado)
    {
        TextoDeBusqueda.Normalizar(texto).ShouldBe(esperado);
    }
}
