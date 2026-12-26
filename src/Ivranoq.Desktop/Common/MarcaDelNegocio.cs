using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Ivranoq.Application.Configuracion;
using Ivranoq.Desktop.Tema;
using Ivranoq.Domain.Common;
using Ivranoq.Domain.Configuracion;
using Microsoft.Extensions.Logging;

namespace Ivranoq.Desktop.Common;

public sealed partial class MarcaDelNegocio(
    IServicioDeConfiguracion configuracion, IAplicadorDeTema tema, ILogger<MarcaDelNegocio> logger) : ObservableObject
{
    private const string NombreAntesDelPrimerUso = "Ivranoq";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Nombre), nameof(Iniciales), nameof(EsDeLaTienda))]
    private partial string? NombreGuardado { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneLogo), nameof(EsDeLaTienda))]
    public partial ImageSource? Logo { get; private set; }

    [ObservableProperty]
    public partial Paleta Paleta { get; private set; } = Paleta.Petroleo;

    public string Nombre => NombreGuardado ?? NombreAntesDelPrimerUso;

    public string Iniciales => Domain.Configuracion.Iniciales.De(Nombre);

    public bool TieneLogo => Logo is not null;

    public bool EsDeLaTienda => NombreGuardado is not null || TieneLogo;

    public async Task CargarAsync()
    {
        var identidad = await configuracion.ObtenerIdentidadAsync();
        NombreGuardado = identidad.NombreNegocio;
        Logo = LectorDeImagenes.Leer(identidad.RutaDelLogo, alFallar: error => LogLogoIlegible(logger, error));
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "No se pudo leer el logo propio; se muestran las iniciales")]
    private static partial void LogLogoIlegible(ILogger logger, Exception excepcion);
}
