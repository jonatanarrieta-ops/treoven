using Ivranoq.Application.Configuracion;
using Microsoft.Extensions.Logging;
using PdfSharp.Drawing;

namespace Ivranoq.Infrastructure.Documentos;

public sealed partial class IdentidadEnPdf : IDisposable
{
    private IdentidadEnPdf(string nombre, XColor color, XImage? logo) => (Nombre, Color, Logo) = (nombre, color, logo);

    public string Nombre { get; }

    public string Iniciales => Domain.Configuracion.Iniciales.De(Nombre);

    public XColor Color { get; }

    public XImage? Logo { get; }

    public static IdentidadEnPdf Leer(IdentidadDelNegocio identidad, IColorDeLaPaleta colores, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(identidad);
        ArgumentNullException.ThrowIfNull(colores);
        var color = colores.De(identidad.Paleta);
        return new(
            TextoDelPdf.Dibujable(identidad.NombreNegocio) ?? string.Empty,
            XColor.FromArgb(color.Rojo, color.Verde, color.Azul),
            LeerLogo(identidad.RutaDelLogo, logger));
    }

    public void Dispose() => Logo?.Dispose();

    private static XImage? LeerLogo(string? ruta, ILogger logger)
    {
        try
        {
            return ruta is null ? null : XImage.FromStream(LogoDelPdf.Leer(ruta));
        }
        catch (Exception ex) when (LogoDelPdf.EsIlegible(ex))
        {
            LogLogoIlegible(logger, ex);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "No se pudo leer el logo para el PDF; se pusieron las iniciales")]
    private static partial void LogLogoIlegible(ILogger logger, Exception excepcion);
}
