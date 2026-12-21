using System.Globalization;
using System.Text;

namespace Ledger.Domain.Common;

// SQLite no ignora tildes ni mayúsculas fuera de ASCII, así que se guarda y se busca una versión normalizada:
// "Libreta Rosá" -> "libreta rosa".
public static class TextoDeBusqueda
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        var resultado = new StringBuilder(texto.Length);
        foreach (char c in texto.Trim().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                resultado.Append(char.ToLowerInvariant(c));
            }
        }

        return resultado.ToString().Normalize(NormalizationForm.FormC);
    }
}
