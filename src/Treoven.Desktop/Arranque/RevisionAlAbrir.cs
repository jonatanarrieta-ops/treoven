using System.Globalization;
using Treoven.Application.Common;
using Treoven.Desktop.Common;

namespace Treoven.Desktop.Arranque;

public sealed class RevisionAlAbrir(IConsultaDelUltimoRegistro ultimoRegistro, IDialogos dialogos, TimeProvider reloj)
{
    private const long Mega = 1024 * 1024;
    private const long EspacioMinimo = 1024 * Mega;

    private const string TituloDeLaFecha = "Fecha del computador";

    private const string ComoCorregirLaFecha =
        "Corríjalas antes de vender: si no, las ventas y la caja quedan con otra fecha.\n\n" +
        "En la Configuración de Windows, entre a Hora e idioma, Fecha y hora. Después cierre y vuelva a abrir Treoven.";

    public async Task HacerAsync(long? bytesLibres)
    {
        if (bytesLibres < EspacioMinimo)
        {
            await AvisarDelEspacioAsync(bytesLibres.Value);
        }

        await RevisarLaFechaAsync();
    }

    private Task AvisarDelEspacioAsync(long bytesLibres) => dialogos.AvisarAsync(
        "Queda poco espacio",
        $"Al disco donde Treoven guarda sus datos le quedan {bytesLibres / Mega} MB. Si se llena, no se podrán guardar ventas " +
        "ni respaldos.\n\nVacíe la papelera y pase a una memoria USB las fotos y los videos que no use. No borre nada de la " +
        "carpeta de Treoven.");

    private async Task RevisarLaFechaAsync()
    {
        var ahora = reloj.GetLocalNow().DateTime;
        if (await ultimoRegistro.LeerAsync() is not { } ultimo || !FechaDelComputador.EsDudosa(ahora, ultimo))
        {
            return;
        }

        bool esCorrecta = await dialogos.ConfirmarAsync(
            TituloDeLaFecha,
            $"El computador dice que es {EnTexto(ahora)}, y lo último que se anotó en Treoven es del {EnTexto(ultimo)}\n\n" +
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
