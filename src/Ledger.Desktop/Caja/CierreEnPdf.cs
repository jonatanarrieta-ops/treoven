using System.ComponentModel;
using System.Globalization;
using System.IO;
using Ledger.Application.Caja;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Caja;

public sealed class CierreEnPdf(IDocumentoDeCaja documento, IDialogos dialogos, IAccionesDelSistema sistema)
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
            aviso.MostrarAdvertencia($"El PDF quedó guardado en {ruta}, pero no se pudo abrir.");
        }
    }
}
