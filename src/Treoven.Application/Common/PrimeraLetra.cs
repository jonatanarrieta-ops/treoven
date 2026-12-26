using System.Globalization;

namespace Treoven.Application.Common;

public static class PrimeraLetra
{
    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");

    public static string EnMinuscula(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);
        return texto.Length == 0 ? texto : char.ToLower(texto[0], Colombia) + texto[1..];
    }

    public static string EnMayuscula(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);
        return texto.Length == 0 ? texto : char.ToUpper(texto[0], Colombia) + texto[1..];
    }
}
