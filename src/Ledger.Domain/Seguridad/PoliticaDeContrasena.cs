using Ledger.Domain.Common;

namespace Ledger.Domain.Seguridad;

// Según NIST SP 800-63B lo que importa es el largo; no se exigen mayúsculas, números ni símbolos.
public static class PoliticaDeContrasena
{
    public const int LongitudMinima = 8;

    public const int LongitudMaxima = 128;

    public static Resultado Validar(string? contrasena, string? confirmacion)
    {
        if (string.IsNullOrEmpty(contrasena) || contrasena.Length < LongitudMinima)
        {
            return Resultado.Fallo($"La contraseña debe tener al menos {LongitudMinima} caracteres.");
        }

        if (contrasena.Length > LongitudMaxima)
        {
            return Resultado.Fallo($"La contraseña no puede tener más de {LongitudMaxima} caracteres.");
        }

        if (string.IsNullOrWhiteSpace(contrasena))
        {
            return Resultado.Fallo("La contraseña no puede ser solo espacios.");
        }

        return contrasena == confirmacion
            ? Resultado.Exito()
            : Resultado.Fallo("La confirmación no coincide con la contraseña.");
    }
}
