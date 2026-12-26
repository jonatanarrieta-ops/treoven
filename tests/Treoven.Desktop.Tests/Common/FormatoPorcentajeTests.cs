using System.Globalization;
using Treoven.Desktop.Common;

namespace Treoven.Desktop.Tests.Common;

public sealed class FormatoPorcentajeTests
{
    public FormatoPorcentajeTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");

    [Theory]
    [InlineData("7,5", 7.5)]
    [InlineData("7.5", 7.5)]
    [InlineData("10", 10)]
    [InlineData(" 12.25 ", 12.25)]
    [InlineData("100", 100)]
    public void TryInterpretar_ConPuntoOConComa(string texto, double esperado)
    {
        FormatoPorcentaje.TryInterpretar(texto, out decimal valor).ShouldBeTrue();
        valor.ShouldBe((decimal)esperado);
    }

    [Theory]
    [InlineData(45, "45 %")]
    [InlineData(0, "0 %")]
    [InlineData(-12, "−12 %")]
    public void Formatear_ConEspacioYSignoMenos(int valor, string esperado) =>
        FormatoPorcentaje.Formatear(valor).ShouldBe(esperado);

    [Theory]
    [InlineData("1.000")]
    [InlineData("7.5.1")]
    [InlineData("7,5.1")]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData("7.")]
    [InlineData("")]
    [InlineData(null)]
    public void TryInterpretar_TextoInvalido_Falla(string? texto)
    {
        FormatoPorcentaje.TryInterpretar(texto, out _).ShouldBeFalse();
    }
}
