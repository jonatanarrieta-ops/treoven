using System.Globalization;
using System.Text.RegularExpressions;

namespace Ivranoq.Desktop.Common;

public static partial class FormatoPorcentaje
{
    public static string Formatear(int valor) => $"{valor.ToString("0;−0", CultureInfo.InvariantCulture)} %";

    // Un porcentaje no lleva miles, así que la coma y el punto son ambos el separador decimal.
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
