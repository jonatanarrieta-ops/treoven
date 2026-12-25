using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ledger.Application.Productos;
using Ledger.Domain.Common;
using Ledger.Infrastructure.Almacenamiento;
using Microsoft.Extensions.Logging;

namespace Ledger.Infrastructure.Imagenes;

public sealed partial class AlmacenDeImagenes(RutasDeDatos rutas, ILogger<AlmacenDeImagenes> logger) : IAlmacenDeImagenes
{
    public const int LadoDetalle = 1280;
    public const int LadoMiniatura = 160;

    private const int CalidadJpeg = 85;
    private const long TamanoMaximoBytes = 30L * 1024 * 1024;
    private const string Extension = ".jpg";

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
                // El producto ya quedó guardado, y un archivo que no se pudo borrar no debe deshacer eso.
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

        byte[] detalle;
        byte[] miniatura;
        try
        {
            byte[] contenido = File.ReadAllBytes(rutaOrigen);
            detalle = Procesar(contenido, LadoDetalle);
            miniatura = Procesar(contenido, LadoMiniatura);
        }
        catch (Exception ex) when (LecturaDeImagen.EsImagenInvalida(ex))
        {
            LogImagenInvalida(logger, ex, archivo.Name);
            return Resultado.Fallo<string>("El archivo no es una imagen válida o su formato no es compatible.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogNoSePudoGuardar(logger, ex, archivo.Name);
            return Resultado.Fallo<string>("No se pudo leer la foto. Revise que la memoria siga conectada y vuelva a elegirla.");
        }

        string id = Guid.NewGuid().ToString("N");
        try
        {
            Directory.CreateDirectory(rutas.CarpetaMiniaturas);
            File.WriteAllBytes(RutaDetalle(id), detalle);
            File.WriteAllBytes(RutaMiniatura(id), miniatura);
            return Resultado.Exito(id);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogNoSePudoGuardar(logger, ex, archivo.Name);
            Eliminar(id);
            return Resultado.Fallo<string>("No se pudo guardar la foto. Revise que el computador tenga espacio.");
        }
    }

    private static byte[] Procesar(byte[] contenido, int ladoMaximo) =>
        CodificarJpeg(AplanarSobreBlanco(
            LecturaDeImagen.Leer(contenido, ladoMaximo, BitmapCreateOptions.IgnoreColorProfile)));

    // JPEG no tiene transparencia, y las zonas transparentes de un PNG quedarían negras.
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

    private static byte[] CodificarJpeg(BitmapSource imagen)
    {
        var codificador = new JpegBitmapEncoder { QualityLevel = CalidadJpeg };
        codificador.Frames.Add(BitmapFrame.Create(imagen));
        using var memoria = new MemoryStream();
        codificador.Save(memoria);
        return memoria.ToArray();
    }

    // El identificador termina siendo parte de una ruta, por eso solo se aceptan GUID y nunca texto arbitrario.
    private static string ValidarId(string imagenId) =>
        Guid.TryParseExact(imagenId, "N", out _)
            ? imagenId
            : throw new ArgumentException("Identificador de imagen inválido.", nameof(imagenId));

    [LoggerMessage(Level = LogLevel.Warning, Message = "No se pudo borrar el archivo de imagen {Ruta}")]
    private static partial void LogNoSePudoBorrar(ILogger logger, Exception excepcion, string ruta);

    [LoggerMessage(Level = LogLevel.Warning, Message = "No se pudo leer o guardar la imagen {Archivo}")]
    private static partial void LogNoSePudoGuardar(ILogger logger, Exception excepcion, string archivo);

    [LoggerMessage(Level = LogLevel.Information, Message = "Se rechazó el archivo {Archivo}: no es una imagen válida")]
    private static partial void LogImagenInvalida(ILogger logger, Exception excepcion, string archivo);
}
