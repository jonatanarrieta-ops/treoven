using System.Windows.Media.Imaging;
using Ledger.Application.Configuracion;
using Ledger.Domain.Common;
using Ledger.Infrastructure.Almacenamiento;
using Microsoft.Extensions.Logging;

namespace Ledger.Infrastructure.Imagenes;

// Va dentro de la carpeta de imágenes para que entre en los respaldos.
// Cada logo nuevo lleva otro nombre para que la pantalla no muestre el anterior desde su caché.
public sealed partial class AlmacenDeLogo(RutasDeDatos rutas, ILogger<AlmacenDeLogo> logger) : IAlmacenDeLogo
{
    public const int LadoMaximo = 800;

    private const long TamanoMaximoBytes = 10L * 1024 * 1024;

    public Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken) =>
        Task.Run(() => Guardar(rutaOrigen), cancellationToken);

    public string Ruta(string nombre) => Path.Combine(rutas.CarpetaMarca, Path.GetFileName(nombre));

    public void Eliminar(string nombre)
    {
        string ruta = Ruta(nombre);
        try
        {
            File.Delete(ruta);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // El cambio de logo ya quedó decidido, y un archivo que no se pudo borrar no debe deshacer eso.
            LogNoSePudoBorrar(logger, ex, ruta);
        }
    }

    private Resultado<string> Guardar(string rutaOrigen)
    {
        var archivo = new FileInfo(rutaOrigen);
        if (!archivo.Exists)
        {
            return Resultado.Fallo<string>("No se encontró el archivo del logo.");
        }

        if (archivo.Length > TamanoMaximoBytes)
        {
            return Resultado.Fallo<string>("El logo es demasiado grande (máximo 10 MB).");
        }

        byte[] logo;
        try
        {
            logo = CodificarPng(LecturaDeImagen.Leer(File.ReadAllBytes(rutaOrigen), LadoMaximo, BitmapCreateOptions.None));
        }
        catch (Exception ex) when (LecturaDeImagen.EsImagenInvalida(ex))
        {
            return Resultado.Fallo<string>("El archivo no es una imagen válida o su formato no es compatible.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogNoSePudoGuardar(logger, ex, archivo.Name);
            return Resultado.Fallo<string>("No se pudo leer el logo. Revise que la memoria siga conectada y vuelva a elegirlo.");
        }

        string nombre = $"logo-{Guid.NewGuid():N}.png";
        try
        {
            Directory.CreateDirectory(rutas.CarpetaMarca);
            File.WriteAllBytes(Ruta(nombre), logo);
            return Resultado.Exito(nombre);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogNoSePudoGuardar(logger, ex, archivo.Name);
            Eliminar(nombre);
            return Resultado.Fallo<string>("No se pudo guardar el logo. Revise que el computador tenga espacio.");
        }
    }

    private static byte[] CodificarPng(BitmapSource imagen)
    {
        var codificador = new PngBitmapEncoder();
        codificador.Frames.Add(BitmapFrame.Create(imagen));
        using var memoria = new MemoryStream();
        codificador.Save(memoria);
        return memoria.ToArray();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "No se pudo borrar el logo {Ruta}")]
    private static partial void LogNoSePudoBorrar(ILogger logger, Exception excepcion, string ruta);

    [LoggerMessage(Level = LogLevel.Warning, Message = "No se pudo leer o guardar el logo {Archivo}")]
    private static partial void LogNoSePudoGuardar(ILogger logger, Exception excepcion, string archivo);
}
