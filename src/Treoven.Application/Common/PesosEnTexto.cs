using System.Globalization;

namespace Treoven.Application.Common;

public static class PesosEnTexto
{
    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");

    // Lleva el signo menos y no el guion, que junto a una cifra grande casi no se ve.
    public static string Formatear(decimal valor) =>
        valor.ToString(valor == decimal.Truncate(valor) ? "$ #,0;−$ #,0" : "$ #,0.00;−$ #,0.00", Colombia);

    public static string ConSigno(decimal valor) => (valor > 0m ? "+" : string.Empty) + Formatear(valor);

    public static string SinPartir(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);
        return texto.Replace("$ ", "$\u00A0", StringComparison.Ordinal);
    }
}
