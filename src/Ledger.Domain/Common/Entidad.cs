namespace Ledger.Domain.Common;

// El Id lo asigna el dominio al crear la entidad (RF-GEN-02): Guid versión 7, ordenado por tiempo.
public abstract class Entidad
{
    private const int SecuenciaMaxima = 0xFFF;

    private static readonly Lock Cerrojo = new();
    private static long _ultimoMilisegundo;
    private static int _secuencia;

    protected Entidad() => Id = NuevoId();

    // Para las tablas de una sola fila, cuyo Id es fijo.
    protected Entidad(Guid id) => Id = id;

    public Guid Id { get; private set; }

    // Dentro de un mismo milisegundo, Guid.CreateVersion7 es aleatorio, y el orden por Id desempata el orden de
    // creación (líneas de una venta, movimientos del kardex). Por eso los 12 bits que siguen a la versión llevan una
    // secuencia dentro del milisegundo (RFC 9562, método 1); solo si se agota se pasa al milisegundo siguiente.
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
