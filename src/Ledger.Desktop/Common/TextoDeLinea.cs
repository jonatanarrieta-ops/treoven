using System.Globalization;

namespace Ledger.Desktop.Common;

// Lo que se escribe en una línea de Vender o de Nueva compra.
public static class TextoDeLinea
{
    public const string CantidadMalEscrita = "La cantidad debe ser un número entero mayor que cero.";

    // Muy por encima de cualquier precio real; más allá, la cifra no cabría en la base.
    private const decimal ValorMaximo = 999_999_999_999m;

    // 0 si lo escrito no es una cantidad.
    public static int LeerCantidad(string? texto) =>
        int.TryParse(texto, NumberStyles.Integer, CultureInfo.CurrentCulture, out int cantidad) && cantidad > 0 ? cantidad : 0;

    // Nulo si lo escrito no es un valor en pesos.
    public static decimal? LeerValor(string? texto) =>
        FormatoMoneda.TryInterpretar(texto, out decimal valor) && valor is >= 0 and <= ValorMaximo ? valor : null;

    // El error de una línea, dicho donde no se ve de cuál es.
    public static string Senalar(string producto, string error)
    {
        ArgumentException.ThrowIfNullOrEmpty(error);
        return $"\"{producto}\": {char.ToLowerInvariant(error[0])}{error[1..]}";
    }
}
