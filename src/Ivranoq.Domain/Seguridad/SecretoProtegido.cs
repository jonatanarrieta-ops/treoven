namespace Ivranoq.Domain.Seguridad;

public sealed record SecretoProtegido
{
    public SecretoProtegido(byte[] hash, byte[] sal, int iteraciones)
    {
        ArgumentNullException.ThrowIfNull(hash);
        ArgumentNullException.ThrowIfNull(sal);
        ArgumentOutOfRangeException.ThrowIfZero(hash.Length, nameof(hash));
        ArgumentOutOfRangeException.ThrowIfZero(sal.Length, nameof(sal));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(iteraciones);

        Hash = hash;
        Sal = sal;
        Iteraciones = iteraciones;
    }

    public byte[] Hash { get; }

    public byte[] Sal { get; }

    public int Iteraciones { get; }
}
