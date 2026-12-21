using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ledger.Application.Productos;
using Ledger.Domain.Common;
using Ledger.Infrastructure.Almacenamiento;
using Microsoft.Extensions.Logging;

namespace Ledger.Infrastructure.Imagenes;

// Cada imagen se guarda en dos tamaños (RF-PRO-03): detalle y miniatura, en JPEG, con la proporción original,
// la orientación EXIF corregida y la transparencia sobre fondo blanco. La original no se conserva.
public sealed partial class AlmacenDeImagenes(RutasDeDatos rutas, ILogger<AlmacenDeImagenes> logger) : IAlmacenDeImagenes
{
    public const int LadoDetalle = 1280;
    public const int LadoMiniatura = 160;

    private const int CalidadJpeg = 85;
    private const long TamanoMaximoBytes = 30L * 1024 * 1024;
    private const string Extension = ".jpg";
    private const string OrientacionExif = "System.Photo.Orientation";

    public Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken) =>
        Task.Run(() => Guardar(rutaOrigen), cancellationToken);

    public void Eliminar(string imagenId)
    {
        foreach (string ruta in new[] { RutaDetalle(imagenId), RutaMiniatura(imagenId) })
        {
            try
            {
                File.Delete(ruta);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // El producto ya quedó guardado; un archivo que no se pudo borrar no debe deshacer eso.
                LogNoSePudoBorrar(logger, ex, ruta);
            }
        }
    }

    public string RutaDetalle(string imagenId) =>
        Path.Combine(rutas.CarpetaImagenesProductos, ValidarId(imagenId) + Extension);

    public string RutaMiniatura(string imagenId) =>
        Path.Combine(rutas.CarpetaMiniaturas, ValidarId(imagenId) + Extension);

    private Resultado<string> Guardar(string rutaOrigen)
    {
        var archivo = new FileInfo(rutaOrigen);
        if (!archivo.Exists)
        {
            return Resultado.Fallo<string>("No se encontró el archivo de la imagen.");
        }

        if (archivo.Length > TamanoMaximoBytes)
        {
            return Resultado.Fallo<string>("La imagen es demasiado grande (máximo 30 MB).");
        }

        byte[] contenido = File.ReadAllBytes(rutaOrigen);
        BitmapSource detalle;
        BitmapSource miniatura;
        try
        {
            detalle = Procesar(contenido, LadoDetalle);
            miniatura = Procesar(contenido, LadoMiniatura);
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or ArgumentException
                                       or COMException or InvalidOperationException or OverflowException)
        {
            LogImagenInvalida(logger, ex, archivo.Name);
            return Resultado.Fallo<string>("El archivo no es una imagen válida o su formato no es compatible.");
        }

        string id = Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(rutas.CarpetaMiniaturas);
        GuardarJpeg(detalle, RutaDetalle(id));
        GuardarJpeg(miniatura, RutaMiniatura(id));
        return Resultado.Exito(id);
    }

    private static BitmapSource Procesar(byte[] contenido, int ladoMaximo)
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
        imagen.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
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

        return AplanarSobreBlanco(Orientar(imagen, LeerOrientacion(marco)));
    }

    // Los celulares guardan la foto "acostada" y anotan en EXIF cómo girarla; WPF no lo aplica solo.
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

    // JPEG no tiene transparencia: sin esto, las zonas transparentes de un PNG quedarían negras.
    private static BitmapSource AplanarSobreBlanco(BitmapSource imagen)
    {
        var bgra = new FormatConvertedBitmap(imagen, PixelFormats.Bgra32, null, 0);
        int ancho = bgra.PixelWidth;
        int alto = bgra.PixelHeight;
        int pasoOrigen = ancho * 4;
        var origen = new byte[pasoOrigen * alto];
        bgra.CopyPixels(origen, pasoOrigen, 0);

        int pasoDestino = ((ancho * 3) + 3) & ~3;
        var destino = new byte[pasoDestino * alto];
        for (int y = 0; y < alto; y++)
        {
            for (int x = 0; x < ancho; x++)
            {
                int i = (y * pasoOrigen) + (x * 4);
                int j = (y * pasoDestino) + (x * 3);
                int alfa = origen[i + 3];
                for (int canal = 0; canal < 3; canal++)
                {
                    destino[j + canal] = (byte)(((origen[i + canal] * alfa) + (255 * (255 - alfa))) / 255);
                }
            }
        }

        var resultado = BitmapSource.Create(ancho, alto, 96, 96, PixelFormats.Bgr24, null, destino, pasoDestino);
        resultado.Freeze();
        return resultado;
    }

    private static void GuardarJpeg(BitmapSource imagen, string ruta)
    {
        var codificador = new JpegBitmapEncoder { QualityLevel = CalidadJpeg };
        codificador.Frames.Add(BitmapFrame.Create(imagen));
        using var archivo = File.Create(ruta);
        codificador.Save(archivo);
    }

    // El identificador termina siendo parte de una ruta: solo se aceptan GUID, nunca texto arbitrario.
    private static string ValidarId(string imagenId) =>
        Guid.TryParseExact(imagenId, "N", out _)
            ? imagenId
            : throw new ArgumentException("Identificador de imagen inválido.", nameof(imagenId));

    [LoggerMessage(Level = LogLevel.Warning, Message = "No se pudo borrar el archivo de imagen {Ruta}")]
    private static partial void LogNoSePudoBorrar(ILogger logger, Exception excepcion, string ruta);

    [LoggerMessage(Level = LogLevel.Information, Message = "Se rechazó el archivo {Archivo}: no es una imagen válida")]
    private static partial void LogImagenInvalida(ILogger logger, Exception excepcion, string archivo);
}
