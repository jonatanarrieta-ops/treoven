using System.Globalization;
using System.Text;

namespace Ledger.Domain.Configuracion;

// Lo que se muestra cuando el negocio no tiene logo propio.
public static class Iniciales
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CO");

    private static readonly HashSet<string> Conectores =
        new(["de", "del", "la", "las", "el", "los", "y"], StringComparer.OrdinalIgnoreCase);

    public static string De(string? nombre)
    {
        string limpio = nombre?.Trim() ?? string.Empty;
        if (limpio.Length == 0)
        {
            return string.Empty;
        }

        var palabras = limpio
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(SinSignosAlInicio)
            .Where(p => p.Length > 0)
            .ToList();
        if (palabras.Count == 0)
        {
            return StringInfo.GetNextTextElement(limpio).ToUpper(Cultura);
        }

        var importantes = palabras.Where(p => !Conectores.Contains(p)).ToList();
        var elegidas = (importantes.Count > 0 ? importantes : palabras).Take(2);
        return string.Concat(elegidas.Select(p => StringInfo.GetNextTextElement(p))).ToUpper(Cultura);
    }

    private static string SinSignosAlInicio(string palabra)
    {
        int inicio = 0;
        foreach (Rune caracter in palabra.EnumerateRunes())
        {
            if (Rune.IsLetterOrDigit(caracter))
            {
                break;
            }

            inicio += caracter.Utf16SequenceLength;
        }

        return palabra[inicio..];
    }
}
