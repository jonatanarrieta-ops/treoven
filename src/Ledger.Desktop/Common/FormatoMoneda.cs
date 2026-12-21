using System.Globalization;

namespace Ledger.Desktop.Common;

// Pesos colombianos: "$ 35.000" y solo se muestran decimales si los hay ("$ 35.000,50").
public static class FormatoMoneda
{
    public static string Formatear(decimal valor) =>
        valor.ToString(EsEntero(valor) ? "$ #,0;-$ #,0" : "$ #,0.00;-$ #,0.00", CultureInfo.CurrentCulture);

    public static string ParaEditar(decimal valor) =>
        valor.ToString(EsEntero(valor) ? "#,0" : "#,0.00", CultureInfo.CurrentCulture);

    // Acepta "35000", "35.000", "$ 35.000" y "35.000,50".
    public static bool TryInterpretar(string? texto, out decimal valor)
    {
        valor = 0m;
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        string limpio = texto.Replace("$", string.Empty, StringComparison.Ordinal).Trim();
        return decimal.TryParse(limpio, NumberStyles.Number, CultureInfo.CurrentCulture, out valor);
    }

    private static bool EsEntero(decimal valor) => valor == decimal.Truncate(valor);
}
