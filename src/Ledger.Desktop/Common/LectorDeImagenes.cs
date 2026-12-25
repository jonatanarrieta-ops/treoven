using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

namespace Ledger.Desktop.Common;

public static class LectorDeImagenes
{
    // OnLoad suelta el archivo apenas se lee, y así se puede reemplazar o restaurar.
    public static BitmapImage? Leer(string? ruta, int anchoDePixeles = 0, Action<Exception>? alFallar = null)
    {
        if (ruta is null || !File.Exists(ruta))
        {
            return null;
        }

        try
        {
            var imagen = new BitmapImage();
            imagen.BeginInit();
            imagen.UriSource = new Uri(Path.GetFullPath(ruta));
            imagen.CacheOption = BitmapCacheOption.OnLoad;
            imagen.DecodePixelWidth = anchoDePixeles;
            imagen.EndInit();
            imagen.Freeze();
            return imagen;
        }
        catch (Exception ex) when (EsIlegible(ex))
        {
            alFallar?.Invoke(ex);
            return null;
        }
    }

    // LogoDelPdf.EsIlegible, en Infrastructure, usa la misma lista de errores.
    private static bool EsIlegible(Exception error) => error is IOException or UnauthorizedAccessException or NotSupportedException
        or FormatException or ArgumentException or InvalidOperationException or OverflowException or COMException;
}
