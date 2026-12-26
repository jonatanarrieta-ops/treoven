namespace Treoven.Domain.Common;

public abstract class Entidad
{
    private const int SecuenciaMaxima = 0xFFF;

    private static readonly Lock Cerrojo = new();
    private static long _ultimoMilisegundo;
    private static int _secuencia;

    protected Entidad() => Id = NuevoId();

    protected Entidad(Guid id) => Id = id;

    public Guid Id { get; private set; }

    // Dentro de un milisegundo Guid.CreateVersion7 es aleatorio, y el Id desempata el orden de creación (líneas, kardex).
    // Por eso los 12 bits que siguen a la versión llevan una secuencia (RFC 9562, método 1).
    private static Guid NuevoId()
    {
        long ahora = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        long milisegundo;
        int secuencia;
        lock (Cerrojo)
        {
            if (ahora > _ultimoMilisegundo)
            {
                _ultimoMilisegundo = ahora;
                _secuencia = 0;
            }
            else if (++_secuencia > SecuenciaMaxima)
            {
                _ultimoMilisegundo++;
                _secuencia = 0;
            }

            milisegundo = _ultimoMilisegundo;
            secuencia = _secuencia;
        }

        var aleatorio = Guid.CreateVersion7(DateTimeOffset.FromUnixTimeMilliseconds(milisegundo));
        Span<byte> bytes = stackalloc byte[16];
        aleatorio.TryWriteBytes(bytes, bigEndian: true, out _);
        bytes[6] = (byte)(0x70 | (secuencia >> 8));
        bytes[7] = (byte)secuencia;
        return new Guid(bytes, bigEndian: true);
    }
}
