using System.Text;

namespace Ledger.Domain.Seguridad;

// Sin 0/O ni 1/I/L para que no se confundan al copiarlo a mano. 20 símbolos de 31 posibles: unos 99 bits.
public static class CodigoRecuperacion
{
    public const string Alfabeto = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public const int Longitud = 20;

    private const int TamanoGrupo = 5;
    private const char Separador = '-';

    public static string Formatear(string simbolos)
    {
        ArgumentNullException.ThrowIfNull(simbolos);
        if (simbolos.Length != Longitud)
        {
            throw new ArgumentException($"El código debe tener {Longitud} símbolos.", nameof(simbolos));
        }

        var texto = new StringBuilder(simbolos.Length + (simbolos.Length / TamanoGrupo));
        for (int i = 0; i < simbolos.Length; i++)
        {
            if (i > 0 && i % TamanoGrupo == 0)
            {
                texto.Append(Separador);
            }

            texto.Append(simbolos[i]);
        }

        return texto.ToString();
    }

    public static string Normalizar(string? escrito) =>
        string.Concat((escrito ?? string.Empty)
            .Where(c => !char.IsWhiteSpace(c) && c != Separador)
            .Select(char.ToUpperInvariant));
}
