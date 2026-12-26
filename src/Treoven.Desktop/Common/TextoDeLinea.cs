using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Treoven.Application.Common;
using Treoven.Domain.Common;

namespace Treoven.Desktop.Common;

public static partial class TextoDeLinea
{
    public const string CantidadMalEscrita = "La cantidad debe ser un número entero mayor que cero.";

    // Un lector de barras escribiría el código en la cantidad si el cursor está en ella.
    public const int CantidadMaxima = 999_999;

    public static string CantidadDeMas => $"La cantidad no puede pasar de {CantidadMaxima:N0}.";

    public static int LeerCantidad(string? texto) => LeerEntero(texto) is int cantidad and > 0 ? cantidad : 0;

    // El código de un producto no cabe en un entero. Se deja en el mayor posible para que pase del tope, y no por mal escrito.
    public static int? LeerEntero(string? texto)
    {
        string limpio = texto?.Trim() ?? string.Empty;
        return Entero().IsMatch(limpio)
            && BigInteger.TryParse(
                limpio.Replace(".", string.Empty, StringComparison.Ordinal), NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out var valor)
            ? (int)BigInteger.Clamp(valor, int.MinValue, int.MaxValue)
            : null;
    }

    public static decimal? LeerValor(string? texto) =>
        FormatoMoneda.TryInterpretar(texto, out decimal valor) && valor >= 0 && valor <= Money.MaximoRegistrable.Valor ? valor : null;

    public static string Senalar(string producto, string error) => $"\"{producto}\": {PrimeraLetra.EnMinuscula(error)}";

    [GeneratedRegex(@"^-?([0-9]+|[1-9][0-9]{0,2}(\.[0-9]{3})+)$")]
    private static partial Regex Entero();
}
