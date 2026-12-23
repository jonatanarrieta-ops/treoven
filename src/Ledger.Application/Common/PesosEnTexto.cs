using System.Globalization;

namespace Ledger.Application.Common;

// Los pesos colombianos como se escriben en las pantallas y en los documentos: "$ 35.000", "−$ 35.000,50".
public static class PesosEnTexto
{
    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");

    // Los decimales, solo si los hay. Con el signo menos y no el guion, que junto a una cifra grande casi no se ve.
    public static string Formatear(decimal valor) =>
        valor.ToString(valor == decimal.Truncate(valor) ? "$ #,0;−$ #,0" : "$ #,0.00;−$ #,0.00", Colombia);

    // "+$ 35.000" si entra plata.
    public static string ConSigno(decimal valor) => (valor > 0m ? "+" : string.Empty) + Formatear(valor);

    // Con un espacio que no se parte: si no cabe en un renglón, el signo baja con su cifra.
    public static string SinPartir(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);
        return texto.Replace("$ ", "$\u00A0", StringComparison.Ordinal);
    }
}
