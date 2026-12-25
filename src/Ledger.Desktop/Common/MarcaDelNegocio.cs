using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Application.Configuracion;
using Ledger.Desktop.Tema;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Microsoft.Extensions.Logging;

namespace Ledger.Desktop.Common;

public sealed partial class MarcaDelNegocio(
    IServicioDeConfiguracion configuracion, IAplicadorDeTema tema, ILogger<MarcaDelNegocio> logger) : ObservableObject
{
    private const string NombreAntesDelPrimerUso = "Ledger";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Nombre), nameof(Iniciales))]
    private partial string? NombreGuardado { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneLogo))]
    public partial ImageSource? Logo { get; private set; }

    [ObservableProperty]
    public partial Paleta Paleta { get; private set; } = Paleta.Petroleo;

    public string Nombre => NombreGuardado ?? NombreAntesDelPrimerUso;

    public string Iniciales => Domain.Configuracion.Iniciales.De(Nombre);

    public bool TieneLogo => Logo is not null;

    public async Task CargarAsync()
    {
        var identidad = await configuracion.ObtenerIdentidadAsync();
        NombreGuardado = identidad.NombreNegocio;
        Logo = identidad.RutaDelLogo is null ? null : Cargar(identidad.RutaDelLogo);
        AplicarPaleta(identidad.Paleta);
    }

    public async Task<Resultado> CambiarLogoAsync(string? rutaOrigen)
    {
        var resultado = await configuracion.CambiarLogoAsync(rutaOrigen);
        if (resultado.EsExitoso)
        {
            await CargarAsync();
        }

        return resultado;
    }

    public async Task<Resultado> CambiarPaletaAsync(Paleta paleta)
    {
        var resultado = await configuracion.CambiarPaletaAsync(paleta);
        if (resultado.EsExitoso)
        {
            AplicarPaleta(paleta);
        }

        return resultado;
    }

    private void AplicarPaleta(Paleta paleta)
    {
        tema.Aplicar(paleta);
        Paleta = paleta;
    }

    // LogoDelPdf.EsIlegible, en Infrastructure, usa la misma lista de errores.
    private BitmapImage? Cargar(string ruta)
    {
        try
        {
            return LeerImagen(ruta);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException
                                       or FormatException or ArgumentException or InvalidOperationException
                                       or OverflowException
                                       or System.Runtime.InteropServices.COMException)
        {
            LogLogoIlegible(logger, ex);
            return null;
        }
    }

    // OnLoad suelta el archivo apenas se lee, y así se puede reemplazar o restaurar.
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "No se pudo leer el logo propio; se muestran las iniciales")]
    private static partial void LogLogoIlegible(ILogger logger, Exception excepcion);
}
