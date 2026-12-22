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
    [InlineData("0,50", 0.50)]
    [InlineData("35.000,5", 35_000.5)]
    [InlineData("1.250.000", 1_250_000)]
    [InlineData("-4.900", -4_900)]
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

    // El punto solo separa miles: leído de otra forma, "45.50" se guardaría como 4.550.
    [Theory]
    [InlineData("45.50")]
    [InlineData("20.00")]
    [InlineData("1.25")]
    [InlineData("12.3456")]
    [InlineData("35.00,5")]
    [InlineData("1250.000")]
    [InlineData("1..250")]
    [InlineData("35.000.")]
    [InlineData("35,000.50")]
    public void TryInterpretar_PuntoQueNoSeparaMiles_Falla(string texto)
    {
        FormatoMoneda.TryInterpretar(texto, out decimal valor).ShouldBeFalse();
        valor.ShouldBe(0m);
    }

    // Leer 35 donde se quiso escribir 35.000 pesos cobra mal: un monto dudoso se rechaza.
    [Theory]
    [InlineData("35,000")]
    [InlineData("$ 35,000")]
    [InlineData("1250,000")]
    [InlineData("35.000,500")]
    [InlineData("7,125")]
    [InlineData("0.500")]
    [InlineData("-0.500")]
    [InlineData("035.000")]
    public void TryInterpretar_MasDeDosDecimalesOMilesQueEmpiezanEnCero_Falla(string texto)
    {
        FormatoMoneda.TryInterpretar(texto, out decimal valor).ShouldBeFalse();
        valor.ShouldBe(0m);
    }

    [Theory]
    [InlineData(35_000, "$ 35.000")]
    [InlineData(35_000.5, "$ 35.000,50")]
    [InlineData(-4_900, "−$ 4.900")]
    [InlineData(-4_900.5, "−$ 4.900,50")]
    [InlineData(0, "$ 0")]
    public void Formatear_SinDecimalesSiNoLosHay(double valor, string esperado)
    {
        FormatoMoneda.Formatear((decimal)valor).ShouldBe(esperado);
    }

    // Un promedio casi nunca da pesos justos, y sus centavos no le dicen nada a nadie.
    [Theory]
    [InlineData(52_857.14, "$ 52.857")]
    [InlineData(52_857.5, "$ 52.858")]
    [InlineData(52_856.5, "$ 52.857")]
    [InlineData(-52_856.5, "−$ 52.857")]
    [InlineData(35_000, "$ 35.000")]
    public void FormatearPromedio_EnPesosEnteros(double valor, string esperado) =>
        FormatoMoneda.FormatearPromedio((decimal)valor).ShouldBe(esperado);

    [Theory]
    [InlineData(14_900, "14.900")]
    [InlineData(14_900.5, "14.900,50")]
    [InlineData(-4_900, "-4.900")]
    public void ParaEditar_SinSimboloYConSeparadorDeMiles(double valor, string esperado)
    {
        FormatoMoneda.ParaEditar((decimal)valor).ShouldBe(esperado);
        FormatoMoneda.TryInterpretar(esperado, out decimal leido).ShouldBeTrue();
        leido.ShouldBe((decimal)valor);
    }
}
