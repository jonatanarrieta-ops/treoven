using System.Globalization;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Common;

// Lo que se escribe en una línea de Vender o de Nueva compra.
public static class TextoDeLinea
{
    public const string CantidadMalEscrita = "La cantidad debe ser un número entero mayor que cero.";

    // 0 si lo escrito no es una cantidad.
    public static int LeerCantidad(string? texto) =>
        int.TryParse(texto, NumberStyles.Integer, CultureInfo.CurrentCulture, out int cantidad) && cantidad > 0 ? cantidad : 0;

    // Nulo si lo escrito no es un valor en pesos.
    public static decimal? LeerValor(string? texto) =>
        FormatoMoneda.TryInterpretar(texto, out decimal valor) && valor >= 0 && valor <= Money.MaximoRegistrable.Valor ? valor : null;

    // El error de una línea, dicho donde no se ve de cuál es.
    public static string Senalar(string producto, string error)
    {
        ArgumentException.ThrowIfNullOrEmpty(error);
        return $"\"{producto}\": {char.ToLowerInvariant(error[0])}{error[1..]}";
    }
}
