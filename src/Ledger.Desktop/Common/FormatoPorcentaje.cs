using System.Globalization;
using System.Text.RegularExpressions;

namespace Ledger.Desktop.Common;

public static partial class FormatoPorcentaje
{
    // Con el signo menos, como las cifras de dinero.
    public static string Formatear(int valor) => $"{valor.ToString("0;−0", CultureInfo.InvariantCulture)} %";

    // Un porcentaje no lleva miles: la coma y el punto son ambos el separador decimal. Con más de dos decimales no se
    // acepta, porque se guarda con dos.
    public static bool TryInterpretar(string? texto, out decimal valor)
    {
        valor = 0m;
        string limpio = texto?.Trim() ?? string.Empty;
        return Porcentaje().IsMatch(limpio)
            && decimal.TryParse(
                limpio.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor);
    }

    [GeneratedRegex(@"^[0-9]{1,3}([.,][0-9]{1,2})?$")]
    private static partial Regex Porcentaje();
}
