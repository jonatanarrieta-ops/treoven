using System.Globalization;
using Ledger.Application.Common;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Arranque;

public sealed class RevisionAlAbrir(IConsultaDelUltimoRegistro ultimoRegistro, IDialogos dialogos, TimeProvider reloj)
{
    private const string TituloDeLaFecha = "Fecha del computador";

    private const string ComoCorregirLaFecha =
        "Corríjalas antes de vender: si no, las ventas y la caja quedan con otra fecha.\n\n" +
        "En la Configuración de Windows, entre a Hora e idioma, Fecha y hora. Después cierre y vuelva a abrir Ledger.";

    public async Task HacerAsync()
    {
        var ahora = reloj.GetLocalNow().DateTime;
        if (await ultimoRegistro.LeerAsync() is not { } ultimo || !FechaDelComputador.EsDudosa(ahora, ultimo))
        {
            return;
        }

        bool esCorrecta = await dialogos.ConfirmarAsync(
            TituloDeLaFecha,
            $"El computador dice que es {EnTexto(ahora)}, y lo último que se anotó en Ledger es del {EnTexto(ultimo)}\n\n" +
            "¿Son correctas la fecha y la hora del computador?",
            "Sí, son correctas",
            textoCancelar: "No");
        if (!esCorrecta)
        {
            await dialogos.AvisarAsync(TituloDeLaFecha, ComoCorregirLaFecha);
        }
    }

    private static string EnTexto(DateTime momento) =>
        momento.ToString("dddd d 'de' MMMM 'de' yyyy, h:mm tt", CultureInfo.CurrentCulture);
}
