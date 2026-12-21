using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using Ledger.Application.Configuracion;
using Ledger.Domain.Common;
using Ledger.Infrastructure.Almacenamiento;

namespace Ledger.Infrastructure.Imagenes;

// El logo se guarda en PNG para conservar la transparencia, dentro de la carpeta de imágenes para que entre en los
// respaldos. Cada logo nuevo lleva otro nombre, así la pantalla no muestra el anterior desde su caché.
public sealed class AlmacenDeLogo(RutasDeDatos rutas) : IAlmacenDeLogo
{
    public const int LadoMaximo = 800;

    private const long TamanoMaximoBytes = 10L * 1024 * 1024;

    public Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken) =>
        Task.Run(() => Guardar(rutaOrigen), cancellationToken);

    public string Ruta(string nombre) => Path.Combine(rutas.CarpetaMarca, Path.GetFileName(nombre));

    public void Eliminar(string nombre)
    {
        string ruta = Ruta(nombre);
        if (File.Exists(ruta))
        {
            File.Delete(ruta);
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

        BitmapSource imagen;
        try
        {
            imagen = Reducir(File.ReadAllBytes(rutaOrigen));
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or ArgumentException
                                       or COMException or InvalidOperationException or OverflowException)
        {
            return Resultado.Fallo<string>("El archivo no es una imagen válida o su formato no es compatible.");
        }

        string nombre = $"logo-{Guid.NewGuid():N}.png";
        Directory.CreateDirectory(rutas.CarpetaMarca);
        var codificador = new PngBitmapEncoder();
        codificador.Frames.Add(BitmapFrame.Create(imagen));
        using (var salida = File.Create(Ruta(nombre)))
        {
            codificador.Save(salida);
        }

        return Resultado.Exito(nombre);
    }

    private static BitmapImage Reducir(byte[] contenido)
    {
        var marco = BitmapFrame.Create(new MemoryStream(contenido), BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        var imagen = new BitmapImage();
        imagen.BeginInit();
        imagen.StreamSource = new MemoryStream(contenido);
        imagen.CacheOption = BitmapCacheOption.OnLoad;
        if (Math.Max(marco.PixelWidth, marco.PixelHeight) > LadoMaximo)
        {
            if (marco.PixelWidth >= marco.PixelHeight)
            {
                imagen.DecodePixelWidth = LadoMaximo;
            }
            else
            {
                imagen.DecodePixelHeight = LadoMaximo;
            }
        }

        imagen.EndInit();
        imagen.Freeze();
        return imagen;
    }
}
