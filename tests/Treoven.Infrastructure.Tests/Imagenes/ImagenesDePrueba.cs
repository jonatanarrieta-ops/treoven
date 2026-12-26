using System.Security.AccessControl;
using System.Security.Principal;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Treoven.Infrastructure.Tests.Imagenes;

internal static class ImagenesDePrueba
{
    public static string CrearJpeg(string carpeta, int ancho, int alto, ushort? orientacionExif = null)
    {
        int paso = ancho * 3;
        var pixeles = new byte[paso * alto];
        for (int y = 0; y < alto; y++)
        {
            for (int x = 0; x < ancho; x++)
            {
                int i = (y * paso) + (x * 3);
                bool mitadSuperior = y < alto / 2;
                pixeles[i] = mitadSuperior ? (byte)0 : (byte)255;      // azul
                pixeles[i + 2] = mitadSuperior ? (byte)255 : (byte)0;  // rojo
            }
        }

        var imagen = BitmapSource.Create(ancho, alto, 96, 96, PixelFormats.Bgr24, null, pixeles, paso);
        BitmapMetadata? metadatos = null;
        if (orientacionExif is ushort orientacion)
        {
            metadatos = new BitmapMetadata("jpg");
            metadatos.SetQuery("/app1/ifd/{ushort=274}", orientacion);
        }

        var codificador = new JpegBitmapEncoder { QualityLevel = 95 };
        codificador.Frames.Add(BitmapFrame.Create(imagen, null, metadatos, null));
        return Guardar(carpeta, codificador, ".jpg");
    }

    public static string CrearPngTransparente(string carpeta, int ancho, int alto)
    {
        var pixeles = new byte[ancho * 4 * alto];
        var imagen = BitmapSource.Create(ancho, alto, 96, 96, PixelFormats.Bgra32, null, pixeles, ancho * 4);
        var codificador = new PngBitmapEncoder();
        codificador.Frames.Add(BitmapFrame.Create(imagen));
        return Guardar(carpeta, codificador, ".png");
    }

    private static string Guardar(string carpeta, BitmapEncoder codificador, string extension)
    {
        string ruta = Path.Combine(carpeta, Guid.NewGuid().ToString("N") + extension);
        using var archivo = File.Create(ruta);
        codificador.Save(archivo);
        return ruta;
    }

    public static (int Ancho, int Alto) Dimensiones(string ruta)
    {
        using var archivo = File.OpenRead(ruta);
        var marco = BitmapFrame.Create(archivo, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        return (marco.PixelWidth, marco.PixelHeight);
    }

    public static (int Rojo, int Verde, int Azul) ColorEn(string ruta, int x, int y)
    {
        using var archivo = File.OpenRead(ruta);
        var marco = new FormatConvertedBitmap(
            BitmapFrame.Create(archivo, BitmapCreateOptions.None, BitmapCacheOption.OnLoad), PixelFormats.Bgr24, null, 0);
        var pixel = new byte[3];
        marco.CopyPixels(new System.Windows.Int32Rect(x, y, 1, 1), pixel, 3, 0);
        return (pixel[2], pixel[1], pixel[0]);
    }

    // Imita un disco lleno: la carpeta existe, pero no deja crear archivos.
    public static void NoDejarEscribir(string carpeta, Action mientras)
    {
        var info = new DirectoryInfo(carpeta);
        var regla = new FileSystemAccessRule(
            WindowsIdentity.GetCurrent().User!, FileSystemRights.CreateFiles, AccessControlType.Deny);
        var permisos = info.GetAccessControl();
        permisos.AddAccessRule(regla);
        info.SetAccessControl(permisos);
        try
        {
            mientras();
        }
        finally
        {
            permisos.RemoveAccessRule(regla);
            info.SetAccessControl(permisos);
        }
    }
}
