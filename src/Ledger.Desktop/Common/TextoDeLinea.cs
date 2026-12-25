using System.Globalization;
using System.Text.RegularExpressions;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Common;

public static partial class TextoDeLinea
{
    public const string CantidadMalEscrita = "La cantidad debe ser un número entero mayor que cero.";

    // Un lector de barras escribiría el código en la cantidad si el cursor está en ella.
    public const int CantidadMaxima = 999_999;

    public static string CantidadDeMas => $"La cantidad no puede pasar de {CantidadMaxima:N0}.";

    public static int LeerCantidad(string? texto) => LeerEntero(texto) is int cantidad and > 0 ? cantidad : 0;

    public static int? LeerEntero(string? texto)
    {
        string limpio = texto?.Trim() ?? string.Empty;
        return Entero().IsMatch(limpio)
            && int.TryParse(
                limpio.Replace(".", string.Empty, StringComparison.Ordinal), NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out int valor)
            ? valor
            : null;
    }

    public static decimal? LeerValor(string? texto) =>
        FormatoMoneda.TryInterpretar(texto, out decimal valor) && valor >= 0 && valor <= Money.MaximoRegistrable.Valor ? valor : null;

    public static string Senalar(string producto, string error)
    {
        ArgumentException.ThrowIfNullOrEmpty(error);
        return $"\"{producto}\": {char.ToLowerInvariant(error[0])}{error[1..]}";
    }

    [GeneratedRegex(@"^-?([0-9]+|[1-9][0-9]{0,2}(\.[0-9]{3})+)$")]
    private static partial Regex Entero();
}
