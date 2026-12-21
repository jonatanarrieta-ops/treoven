using System.Globalization;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Tests.Common;

public sealed class FormatoMonedaTests
{
    public FormatoMonedaTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");

    [Theory]
    [InlineData("35000", 35_000)]
    [InlineData("35.000", 35_000)]
    [InlineData("$ 35.000", 35_000)]
    [InlineData("$35.000", 35_000)]
    [InlineData(" 1.250.000 ", 1_250_000)]
    [InlineData("35.000,50", 35_000.50)]
    [InlineData("7,5", 7.5)]
    [InlineData("0", 0)]
    public void TryInterpretar_FormatoColombiano(string texto, double esperado)
    {
        FormatoMoneda.TryInterpretar(texto, out decimal valor).ShouldBeTrue();
        valor.ShouldBe((decimal)esperado);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("abc")]
    [InlineData("$")]
    public void TryInterpretar_TextoInvalido_Falla(string? texto)
    {
        FormatoMoneda.TryInterpretar(texto, out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData(35_000, "$ 35.000")]
    [InlineData(35_000.5, "$ 35.000,50")]
    [InlineData(-4_900, "-$ 4.900")]
    [InlineData(0, "$ 0")]
    public void Formatear_SinDecimalesSiNoLosHay(double valor, string esperado)
    {
        FormatoMoneda.Formatear((decimal)valor).ShouldBe(esperado);
    }

    [Theory]
    [InlineData(14_900, "14.900")]
    [InlineData(14_900.5, "14.900,50")]
    public void ParaEditar_SinSimboloYConSeparadorDeMiles(double valor, string esperado)
    {
        FormatoMoneda.ParaEditar((decimal)valor).ShouldBe(esperado);
    }
}
