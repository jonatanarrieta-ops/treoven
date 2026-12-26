using PdfSharp.Drawing;
using Treoven.Infrastructure.Documentos;

namespace Treoven.Infrastructure.Tests.Documentos;

public class TipografiaDelPdfTests
{
    [Fact]
    public void LosPdf_SeDibujanSinLasLetrasSinLicencia() =>
        File.Exists(Path.Combine(AppContext.BaseDirectory, "PdfSharp.WPFonts.dll")).ShouldBeFalse();

    [Theory]
    [InlineData("Segoe WP")]
    [InlineData("Courier New")]
    [InlineData("Una letra que no existe")]
    public void UnaLetraAjena_EsUnErrorYNoSeCambiaPorOtra(string familia)
    {
        TipografiaDelPdf.Registrar();

        Should.Throw<InvalidOperationException>(() => new XFont(familia, 10)).Message.ShouldContain(familia);
    }
}
