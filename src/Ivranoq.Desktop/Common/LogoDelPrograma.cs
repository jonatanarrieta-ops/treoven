using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ivranoq.Desktop.Common;

public static class LogoDelPrograma
{
    // El tamaño más grande en que se muestra, 42, con la pantalla al 300 %. Sin esto ocuparía 1 MB.
    private const int AnchoDePixeles = 126;

    public static ImageSource Imagen { get; } = Leer();

    private static BitmapImage Leer()
    {
        var imagen = new BitmapImage();
        imagen.BeginInit();
        imagen.UriSource = new Uri("pack://application:,,,/Ivranoq;component/Tema/Ivranoq.png");
        imagen.CacheOption = BitmapCacheOption.OnLoad;
        imagen.DecodePixelWidth = AnchoDePixeles;
        imagen.EndInit();
        imagen.Freeze();
        return imagen;
    }
}
