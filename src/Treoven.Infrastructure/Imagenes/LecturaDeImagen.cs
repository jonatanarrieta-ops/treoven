using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Treoven.Infrastructure.Imagenes;

internal static class LecturaDeImagen
{
    public const string NoEsImagen = "El archivo no es una imagen válida o su formato no es compatible.";

    private const string OrientacionExif = "System.Photo.Orientation";

    public static bool EsImagenInvalida(Exception ex) =>
        ex is NotSupportedException or FileFormatException or ArgumentException
            or COMException or InvalidOperationException or OverflowException;

    public static BitmapSource Leer(byte[] contenido, int ladoMaximo, BitmapCreateOptions opciones)
    {
        var marco = BitmapFrame.Create(
            new MemoryStream(contenido), BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        int ancho = marco.PixelWidth;
        int alto = marco.PixelHeight;

        // Decodificar directamente al tamaño final evita cargar en memoria la foto completa.
        var imagen = new BitmapImage();
        imagen.BeginInit();
        imagen.StreamSource = new MemoryStream(contenido);
        imagen.CacheOption = BitmapCacheOption.OnLoad;
        imagen.CreateOptions = opciones;
        if (Math.Max(ancho, alto) > ladoMaximo)
        {
            if (ancho >= alto)
            {
                imagen.DecodePixelWidth = ladoMaximo;
            }
            else
            {
                imagen.DecodePixelHeight = ladoMaximo;
            }
        }

        imagen.EndInit();
        imagen.Freeze();
        return Orientar(imagen, LeerOrientacion(marco));
    }

    // Los celulares guardan la foto acostada y anotan en EXIF cómo girarla. WPF no lo aplica solo.
    private static ushort LeerOrientacion(BitmapFrame marco)
    {
        try
        {
            return marco.Metadata is BitmapMetadata metadatos
                   && metadatos.ContainsQuery(OrientacionExif)
                   && metadatos.GetQuery(OrientacionExif) is ushort orientacion
                ? orientacion
                : (ushort)1;
        }
        catch (NotSupportedException)
        {
            return 1;
        }
    }

    private static BitmapSource Orientar(BitmapSource imagen, ushort orientacion)
    {
        Transform? transformacion = orientacion switch
        {
            2 => new ScaleTransform(-1, 1),
            3 => new RotateTransform(180),
            4 => new ScaleTransform(1, -1),
            5 => Combinar(new ScaleTransform(-1, 1), new RotateTransform(270)),
            6 => new RotateTransform(90),
            7 => Combinar(new ScaleTransform(-1, 1), new RotateTransform(90)),
            8 => new RotateTransform(270),
            _ => null,
        };

        if (transformacion is null)
        {
            return imagen;
        }

        var orientada = new TransformedBitmap(imagen, transformacion);
        orientada.Freeze();
        return orientada;
    }

    private static TransformGroup Combinar(Transform primera, Transform segunda) =>
        new() { Children = { primera, segunda } };
}
