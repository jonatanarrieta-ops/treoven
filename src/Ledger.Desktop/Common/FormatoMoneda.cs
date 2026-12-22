using System.Globalization;
using System.Text.RegularExpressions;

namespace Ledger.Desktop.Common;

// Pesos colombianos: "$ 35.000" y solo se muestran decimales si los hay ("$ 35.000,50").
public static partial class FormatoMoneda
{
    // Con el signo menos y no el guion, que junto a una cifra grande casi no se ve. Es solo para mostrar: lo que se va a
    // volver a leer sale de ParaEditar.
    public static string Formatear(decimal valor) =>
        valor.ToString(EsEntero(valor) ? "$ #,0;−$ #,0" : "$ #,0.00;−$ #,0.00", CultureInfo.CurrentCulture);

    // Para un costo promedio, que casi nunca da justo, y para los totales: en pesos enteros.
    public static string FormatearPromedio(decimal valor) => Formatear(EnPesos(valor));

    public static decimal EnPesos(decimal valor) => Math.Round(valor, MidpointRounding.AwayFromZero);

    // Con un espacio que no se parte: si no cabe en un renglón, el signo baja con su cifra.
    public static string SinPartir(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);
        return texto.Replace("$ ", "$\u00A0", StringComparison.Ordinal);
    }

    public static string ParaEditar(decimal valor) =>
        valor.ToString(EsEntero(valor) ? "#,0" : "#,0.00", CultureInfo.CurrentCulture);

    // Acepta "35000", "35.000", "$ 35.000" y "35.000,50". El punto solo separa miles: .NET lo ignora esté donde esté, y
    // "45.50" se guardaría como 4.550. Tampoco adivina: en "35,000" y "0.500" no se sabe qué se quiso escribir.
    public static bool TryInterpretar(string? texto, out decimal valor)
    {
        valor = 0m;
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        string limpio = texto.Replace("$", string.Empty, StringComparison.Ordinal).Trim();
        if (DecimalesDeMas().IsMatch(limpio) || (limpio.Contains('.', StringComparison.Ordinal) && !ConMiles().IsMatch(limpio)))
        {
            return false;
        }

        return decimal.TryParse(limpio, NumberStyles.Number, CultureInfo.CurrentCulture, out valor);
    }

    [GeneratedRegex(@"^-?[1-9][0-9]{0,2}(\.[0-9]{3})+(,[0-9]*)?$")]
    private static partial Regex ConMiles();

    [GeneratedRegex(",[0-9]{3}")]
    private static partial Regex DecimalesDeMas();

    private static bool EsEntero(decimal valor) => valor == decimal.Truncate(valor);
}
