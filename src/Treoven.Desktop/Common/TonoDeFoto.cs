using System.Security.Cryptography;
using System.Text;

namespace Treoven.Desktop.Common;

public static class TonoDeFoto
{
    public const int Cantidad = 8;

    // GetHashCode cambia en cada arranque. Con SHA-256 un producto conserva su color.
    public static string Recurso(string nombre)
    {
        byte[] huella = SHA256.HashData(Encoding.UTF8.GetBytes(nombre.Trim().ToUpperInvariant()));
        return $"TonoFoto{huella[0] % Cantidad}";
    }
}
