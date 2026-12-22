using System.Globalization;
using System.Text.RegularExpressions;

namespace Ledger.Desktop.Common;

// Pesos colombianos: "$ 35.000" y solo se muestran decimales si los hay ("$ 35.000,50").
public static partial class FormatoMoneda
{
    public static string Formatear(decimal valor) =>
        valor.ToString(EsEntero(valor) ? "$ #,0;-$ #,0" : "$ #,0.00;-$ #,0.00", CultureInfo.CurrentCulture);

    public static string ParaEditar(decimal valor) =>
        valor.ToString(EsEntero(valor) ? "#,0" : "#,0.00", CultureInfo.CurrentCulture);

    // Acepta "35000", "35.000", "$ 35.000" y "35.000,50". El punto solo separa miles: .NET lo ignora esté donde esté, y
    // "45.50" se guardaría como 4.550.
    public static bool TryInterpretar(string? texto, out decimal valor)
    {
        valor = 0m;
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        string limpio = texto.Replace("$", string.Empty, StringComparison.Ordinal).Trim();
        if (limpio.Contains('.', StringComparison.Ordinal) && !ConMiles().IsMatch(limpio))
        {
            return false;
        }

        return decimal.TryParse(limpio, NumberStyles.Number, CultureInfo.CurrentCulture, out valor);
    }

    [GeneratedRegex(@"^-?[0-9]{1,3}(\.[0-9]{3})+(,[0-9]*)?$")]
    private static partial Regex ConMiles();

    private static bool EsEntero(decimal valor) => valor == decimal.Truncate(valor);
}
