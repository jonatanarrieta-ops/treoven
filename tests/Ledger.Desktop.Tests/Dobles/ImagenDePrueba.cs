using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ledger.Desktop.Tests.Dobles;

// Un PNG de un píxel en la carpeta temporal, que se borra al terminar la prueba.
internal sealed class ImagenDePrueba : IDisposable
{
    public ImagenDePrueba()
    {
        var pixel = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[4], 4);
        var codificador = new PngBitmapEncoder { Frames = { BitmapFrame.Create(pixel) } };
        using var archivo = File.Create(Ruta);
        codificador.Save(archivo);
    }

    public string Ruta { get; } = Path.Combine(Path.GetTempPath(), $"logo-{Guid.NewGuid():N}.png");

    public void Dispose() => File.Delete(Ruta);
}
