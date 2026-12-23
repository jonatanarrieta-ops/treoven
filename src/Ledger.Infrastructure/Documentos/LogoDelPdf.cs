using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ledger.Infrastructure.Documentos;

public static class LogoDelPdf
{
    // En un PNG corriente: PDFsharp no lee todos los que Windows sí. Lanza EsIlegible si no es una imagen.
    public static MemoryStream Leer(string ruta)
    {
        var marco = BitmapFrame.Create(
            new MemoryStream(File.ReadAllBytes(ruta)), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var codificador = new PngBitmapEncoder
        {
            Frames = { BitmapFrame.Create(new FormatConvertedBitmap(marco, PixelFormats.Bgra32, null, alphaThreshold: 0)) },
        };
        var png = new MemoryStream();
        codificador.Save(png);
        png.Position = 0;
        return png;
    }

    // La misma lista de MarcaDelNegocio.Cargar, en Desktop: si cambia una, cambia la otra.
    public static bool EsIlegible(Exception error) => error is IOException or UnauthorizedAccessException or NotSupportedException
        or FormatException or ArgumentException or InvalidOperationException or OverflowException or COMException;
}
