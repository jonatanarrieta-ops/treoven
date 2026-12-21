using System.Security.Cryptography;
using Ledger.Application.Seguridad;
using Ledger.Domain.Seguridad;

namespace Ledger.Infrastructure.Seguridad;

// Parámetros recomendados por OWASP. Corre en Task.Run porque tarda a propósito (fuerza bruta lenta).
public sealed class ProtectorPbkdf2 : IProtectorDeSecretos
{
    public const int IteracionesRecomendadas = 600_000;

    private const int BytesSal = 16;
    private const int BytesHash = 32;

    private readonly int _iteraciones;

    public ProtectorPbkdf2(int iteraciones = IteracionesRecomendadas)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(iteraciones);
        _iteraciones = iteraciones;
    }

    public Task<SecretoProtegido> ProtegerAsync(string secreto, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(secreto);
        return Task.Run(
            () =>
            {
                byte[] sal = RandomNumberGenerator.GetBytes(BytesSal);
                byte[] hash = Derivar(secreto, sal, _iteraciones, BytesHash);
                return new SecretoProtegido(hash, sal, _iteraciones);
            },
            cancellationToken);
    }

    public Task<bool> VerificarAsync(string secreto, SecretoProtegido protegido, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(secreto);
        ArgumentNullException.ThrowIfNull(protegido);
        return Task.Run(
            () =>
            {
                // Se usan las iteraciones con que se guardó, no las actuales: así subirlas no invalida nada.
                byte[] calculado = Derivar(secreto, protegido.Sal, protegido.Iteraciones, protegido.Hash.Length);
                return CryptographicOperations.FixedTimeEquals(calculado, protegido.Hash);
            },
            cancellationToken);
    }

    private static byte[] Derivar(string secreto, byte[] sal, int iteraciones, int bytes) =>
        Rfc2898DeriveBytes.Pbkdf2(secreto, sal, iteraciones, HashAlgorithmName.SHA256, bytes);
}
