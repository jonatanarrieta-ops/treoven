using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Treoven.Desktop.Common;

namespace Treoven.Desktop.Tests.Common;

public sealed class LectorDeImagenesTests : IDisposable
{
    private readonly string _ruta = Path.Combine(Path.GetTempPath(), $"lector-{Guid.NewGuid():N}.png");

    public void Dispose() => File.Delete(_ruta);

    [Fact]
    public void Leer_ReduceAlAnchoPedido()
    {
        Guardar(ancho: 80);

        LectorDeImagenes.Leer(_ruta, 40)!.PixelWidth.ShouldBe(40);
        LectorDeImagenes.Leer(_ruta)!.PixelWidth.ShouldBe(80);
    }

    [Fact]
    public void Leer_DejaElArchivoLibre()
    {
        Guardar(ancho: 80);

        var imagen = LectorDeImagenes.Leer(_ruta);

        using (new FileStream(_ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            imagen!.IsFrozen.ShouldBeTrue();
        }
    }

    [Fact]
    public void Leer_SiElArchivoCambio_TraeElNuevo()
    {
        Guardar(ancho: 80);
        var anterior = LectorDeImagenes.Leer(_ruta);
        Guardar(ancho: 50);

        LectorDeImagenes.Leer(_ruta)!.PixelWidth.ShouldBe(50);
        anterior!.PixelWidth.ShouldBe(80);
    }

    [Fact]
    public void Leer_UnaVaciaODanada_AvisaYNoFalla()
    {
        foreach (string contenido in new[] { string.Empty, "esto no es una imagen" })
        {
            File.WriteAllText(_ruta, contenido);

            FallaAlLeer().ShouldBeTrue();
        }
    }

    [Fact]
    public void Leer_UnaBloqueada_AvisaYNoFalla()
    {
        Guardar(ancho: 80);

        using (new FileStream(_ruta, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            FallaAlLeer().ShouldBeTrue();
        }
    }

    private bool FallaAlLeer()
    {
        bool aviso = false;
        return LectorDeImagenes.Leer(_ruta, alFallar: _ => aviso = true) is null && aviso;
    }

    private void Guardar(int ancho)
    {
        var pixeles = BitmapSource.Create(ancho, 10, 96, 96, PixelFormats.Bgr32, null, new byte[ancho * 10 * 4], ancho * 4);
        using var archivo = File.Create(_ruta);
        new PngBitmapEncoder { Frames = { BitmapFrame.Create(pixeles) } }.Save(archivo);
    }
}
