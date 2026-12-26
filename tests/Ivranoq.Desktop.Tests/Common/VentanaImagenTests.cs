using System.IO;
using System.Windows.Controls;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Tests.Dobles;
using static Ivranoq.Desktop.Tests.Dobles.ArbolVisual;

namespace Ivranoq.Desktop.Tests.Common;

[Collection(nameof(AplicacionDePrueba))]
public sealed class VentanaImagenTests(AplicacionDePrueba aplicacion) : IDisposable
{
    private const string NoSeLee = "No se pudo leer esta foto. Elija otra en los datos del producto.";

    private readonly ImagenDePrueba _imagen = new();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ampliar_UnaFotoDanada_LoDiceEnVezDeFallar(bool cortada) => aplicacion.Ejecutar(() =>
    {
        byte[] sana = File.ReadAllBytes(_imagen.Ruta);
        File.WriteAllBytes(_imagen.Ruta, cortada ? sana[..(sana.Length / 2)] : [1, 2, 3]);

        LoQueMuestra().ShouldBe((false, true));
    });

    [Fact]
    public void Ampliar_UnaFotoSana_LaMuestra() => aplicacion.Ejecutar(() => LoQueMuestra().ShouldBe((true, false)));

    public void Dispose() => _imagen.Dispose();

    private (bool Foto, bool Aviso) LoQueMuestra()
    {
        var ventana = VentanaImagen.Crear(_imagen.Ruta, "Bota");
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            return (Descendientes<Image>(ventana).Any(i => i.Name == "Foto" && i.IsVisible && i.Source is not null),
                Descendientes<TextBlock>(ventana).Any(t => t.Text == NoSeLee && t.IsVisible));
        }
        finally
        {
            ventana.Close();
        }
    }
}
