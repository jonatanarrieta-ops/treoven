using System.Security.Cryptography;
using System.Text;

namespace Ledger.Desktop.Common;

public static class TonoDeFoto
{
    public const int Cantidad = 8;

    // Con SHA-256 y no con GetHashCode, que cambia en cada arranque: un producto conserva siempre su color.
    public static string Recurso(string nombre)
    {
        byte[] huella = SHA256.HashData(Encoding.UTF8.GetBytes(nombre.Trim().ToUpperInvariant()));
        return $"TonoFoto{huella[0] % Cantidad}";
    }
}
