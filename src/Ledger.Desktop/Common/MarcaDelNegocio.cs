using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Application.Configuracion;
using Ledger.Domain.Common;
using Microsoft.Extensions.Logging;

namespace Ledger.Desktop.Common;

// El logo que se ve en la entrada y en el menú: el propio del negocio si lo eligió, o el de la marca (Tema/Marca.xaml).
// Se publica como recurso "MarcaDelNegocio" al arrancar, para que cambie en vivo en todas las ventanas.
public sealed partial class MarcaDelNegocio(IServicioDeConfiguracion configuracion, ILogger<MarcaDelNegocio> logger)
    : ObservableObject
{
    [ObservableProperty]
    public partial ImageSource? Logo { get; set; }

    [ObservableProperty]
    public partial bool TieneLogoPropio { get; set; }

    public async Task CargarAsync() => Aplicar((await configuracion.ObtenerIdentidadAsync()).RutaDelLogo);

    public async Task<Resultado> CambiarAsync(string? rutaOrigen)
    {
        var resultado = await configuracion.CambiarLogoAsync(rutaOrigen);
        if (resultado.EsExitoso)
        {
            await CargarAsync();
        }

        return resultado;
    }

    private void Aplicar(string? ruta)
    {
        var propio = ruta is null ? null : Cargar(ruta);
        TieneLogoPropio = propio is not null;
        Logo = propio ?? System.Windows.Application.Current?.TryFindResource("Logo") as ImageSource;
    }

    // Un logo dañado o ilegible no debe impedir abrir el programa: se usa el de la marca.
    private BitmapImage? Cargar(string ruta)
    {
        try
        {
            return LeerImagen(ruta);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException
                                       or FormatException or ArgumentException or InvalidOperationException
                                       or System.Runtime.InteropServices.COMException)
        {
            LogLogoIlegible(logger, ex);
            return null;
        }
    }

    // OnLoad suelta el archivo apenas se lee, así se puede reemplazar o restaurar sin que quede bloqueado.
    private static BitmapImage LeerImagen(string ruta)
    {
        var imagen = new BitmapImage();
        imagen.BeginInit();
        imagen.UriSource = new Uri(Path.GetFullPath(ruta));
        imagen.CacheOption = BitmapCacheOption.OnLoad;
        imagen.EndInit();
        imagen.Freeze();
        return imagen;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "No se pudo leer el logo propio; se muestra el de la marca")]
    private static partial void LogLogoIlegible(ILogger logger, Exception excepcion);
}
