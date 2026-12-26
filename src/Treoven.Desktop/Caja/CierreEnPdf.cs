using System.ComponentModel;
using System.Globalization;
using System.IO;
using Treoven.Application.Caja;
using Treoven.Desktop.Common;
using Microsoft.Extensions.Logging;

namespace Treoven.Desktop.Caja;

public sealed partial class CierreEnPdf(
    IDocumentoDeCaja documento, IDialogos dialogos, IAccionesDelSistema sistema, ILogger<CierreEnPdf> logger)
{
    public async Task GuardarAsync(DiaDeCaja caja, Aviso aviso)
    {
        ArgumentNullException.ThrowIfNull(caja);
        ArgumentNullException.ThrowIfNull(aviso);
        string sugerido = string.Create(CultureInfo.InvariantCulture, $"Caja {caja.Dia:yyyy-MM-dd}.pdf");
        if (dialogos.ElegirDondeGuardar("Guardar el cierre de caja", sugerido, "Documento PDF|*.pdf") is not { } ruta)
        {
            return;
        }

        try
        {
            await documento.GuardarAsync(caja, ruta);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogSinPdf(logger, ex);
            aviso.MostrarError(
                $"No se pudo guardar “{Path.GetFileName(ruta)}”. Si lo tiene abierto en otro programa, ciérrelo. Si no, elija otra carpeta.");
            return;
        }

        try
        {
            sistema.AbrirArchivo(ruta);
        }
        catch (Win32Exception)
        {
            aviso.MostrarAdvertencia(MensajesDePdf.NoSePudoAbrir(ruta));
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo guardar el PDF del cierre de caja")]
    private static partial void LogSinPdf(ILogger logger, Exception excepcion);
}
